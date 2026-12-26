using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Adds the composition check icons and BasicString keyword replacements to
    /// ING's quest presentation. The actual display strings are written into
    /// ExtraStringResources.Quests/QuestDescriptions and the existing Extra
    /// property-change binding is raised.
    /// </summary>
    internal sealed class QuestDisplayService
    {
        const int TimerIntervalMilliseconds = 1000;
        internal const string PassPrefix = "\u2705 ";
        internal const string FailPrefix = "\u274C ";
        internal const string MissingPrefix = "\u2753 ";

        static readonly object InstanceLock = new object();
        static QuestDisplayService s_Instance;

        readonly QuestDataFiles _files;
        readonly QuestRequirementStore _requirements;
        readonly QuestExtraStringOverlay _overlay = new QuestExtraStringOverlay();

        QuestShipCatalogue _catalogue;
        QuestTextReplacer _textReplacer;
        DateTime _basicStamp;
        long _basicLength;
        bool _basicLoaded;
        int _basicVersion;

        Dispatcher _dispatcher;
        DispatcherTimer _timer;
        bool _initialized;
        string _lastSignature;

        internal static QuestDisplayService Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new QuestDisplayService(QuestDataFiles.ForPlugin());
                    return s_Instance;
                }
            }
        }

        internal QuestDisplayService(QuestDataFiles files)
        {
            if (files == null)
                throw new ArgumentNullException("files");

            _files = files;
            _requirements = new QuestRequirementStore(files);
        }

        internal QuestRequirementStore Requirements
        {
            get { return _requirements; }
        }

        internal QuestShipCatalogue Catalogue
        {
            get { return _catalogue; }
        }

        internal void Initialize()
        {
            if (_initialized)
                return;
            _initialized = true;

            _files.EnsureDefaults();

            _dispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            QuestEnhanceLog.Write("Quest display data directory: " + _files.DirectoryPath);

            RefreshNow();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            RefreshNow();
        }

        internal void RefreshAfterQuestList()
        {
            RefreshNow();
        }

        internal void RefreshNow()
        {
            try
            {
                var application = Application.Current;
                if (application != null && !application.Dispatcher.CheckAccess())
                {
                    application.Dispatcher.BeginInvoke(new Action(RefreshNow));
                    return;
                }

                if (_dispatcher != null && !_dispatcher.CheckAccess())
                {
                    _dispatcher.BeginInvoke(new Action(RefreshNow));
                    return;
                }

                RefreshOnUiThread();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.WriteOnce("quest-display-refresh", "Quest display refresh failed: " + exception);
            }
        }

        void RefreshOnUiThread()
        {
            var featureSettings = QuestFeatureSettings.Instance;
            var textReplacementEnabled = featureSettings.TextReplacementEnabled;
            var fleetCheckEnabled = featureSettings.FleetCheckEnabled;

            if (fleetCheckEnabled)
            {
                if (_catalogue == null)
                {
                    _catalogue = QuestShipCatalogue.TryBuildFromGame();
                    if (_catalogue != null)
                    {
                        _requirements.SetCatalogue(_catalogue, QuestShipClassData.Instance);
                        QuestEnhanceLog.Write("Built quest ship/class catalogue from ING master data.");
                    }
                }

                _requirements.Poll();
            }

            if (textReplacementEnabled)
                PollBasicString();
            QuestTextRuntime.Set(textReplacementEnabled ? _textReplacer : null);

            var game = KanColleGame.Current;
            if (game == null || game.Port == null || game.Port.Quests == null)
                return;

            var questManager = game.Port.Quests;
            var quests = new List<Quest>();
            foreach (var quest in questManager.Table.Values)
            {
                if (quest != null)
                    quests.Add(quest);
            }

            if (quests.Count == 0)
                return;

            IList<QuestFleetShip> fleet = null;
            if (fleetCheckEnabled && _catalogue != null)
                fleet = BuildFirstFleet(_catalogue);

            var signature = BuildSignature(
                quests,
                fleet,
                StringResources.Instance.Extra,
                textReplacementEnabled,
                fleetCheckEnabled);
            if (string.Equals(signature, _lastSignature, StringComparison.Ordinal))
                return;

            var changed = false;
            var missing = new List<QuestMissingQuest>();

            foreach (var quest in quests)
            {
                var category = quest.Category;
                var isSortie = QuestCategoryRules.IsSortie(category);
                var isPractice = QuestCategoryRules.IsPractice(category);
                var isExpedition = QuestCategoryRules.IsExpedition(category);
                if (!isSortie && !isPractice && !isExpedition)
                    continue;

                var baseTitle = _overlay.GetBaseTitle(quest.ID, quest.Name);
                var title = baseTitle;

                var iconPrefix = string.Empty;
                if (fleetCheckEnabled && (isSortie || isPractice))
                {
                    IList<QuestRequirementEntry> entries;
                    if (_requirements.DatabaseAvailable &&
                        (_requirements.TryGetMainEntries(quest.ID, out entries) ||
                         _requirements.TryGetSupplementEntries(quest.ID, out entries)))
                    {
                        iconPrefix = GetCompositionIcon(entries, fleet) ?? string.Empty;
                    }
                    else if (_requirements.DatabaseAvailable)
                    {
                        iconPrefix = MissingPrefix;
                        missing.Add(new QuestMissingQuest
                        {
                            ID = quest.ID,
                            Title = baseTitle,
                        });
                    }
                }

                if (iconPrefix.Length > 0)
                    title = iconPrefix + title;

                if (_overlay.SetTitle(quest.ID, title))
                    changed = true;

                if (isSortie || isExpedition)
                {
                    var description = _overlay.GetBaseDescription(quest.ID, quest.Description);
                    if (textReplacementEnabled && _textReplacer != null)
                        description = _textReplacer.Replace(description, category);

                    if (_overlay.SetDescription(quest.ID, description))
                        changed = true;
                }
            }

            var placeholderFailure = false;
            if (fleetCheckEnabled && missing.Count > 0 && _requirements.DatabaseAvailable && _catalogue != null)
            {
                int writtenCount;
                _requirements.EnsureMissingPlaceholders(missing, out writtenCount);
                if (writtenCount > 0)
                {
                    QuestEnhanceLog.Write(
                        "Generated quest requirement placeholders: " + writtenCount +
                        " file=" + _files.MissingPath);
                }

                for (var i = 0; i < missing.Count; i++)
                {
                    if (!_requirements.HasSupplementEntry(missing[i].ID))
                    {
                        placeholderFailure = true;
                        break;
                    }
                }
            }

            _overlay.NotifyIfChanged(changed);

            // Missing-file generation can change the requirement-store version;
            // always store the final signature after it has been attempted.
            _lastSignature = placeholderFailure
                ? null
                : BuildSignature(
                    quests,
                    fleet,
                    StringResources.Instance.Extra,
                    textReplacementEnabled,
                    fleetCheckEnabled);
        }

        internal static string GetCompositionIcon(
            IList<QuestRequirementEntry> entries,
            IList<QuestFleetShip> fleet)
        {
            if (entries == null || entries.Count == 0)
                return null;

            if (QuestRequirementEvaluator.HasUnconditionalEntry(entries))
                return PassPrefix;

            if (fleet == null)
                return null;

            return QuestRequirementEvaluator.EvaluateEntries(entries, fleet)
                ? PassPrefix
                : FailPrefix;
        }

        void PollBasicString()
        {
            try
            {
                var info = new FileInfo(_files.BasicStringPath);
                if (!info.Exists)
                {
                    if (_basicLoaded)
                    {
                        _basicLoaded = false;
                        _textReplacer = null;
                        QuestTextRuntime.Set(null);
                        _basicVersion++;
                        _lastSignature = null;
                    }
                    return;
                }

                if (_basicLoaded &&
                    info.LastWriteTimeUtc.Ticks == _basicStamp.Ticks &&
                    info.Length == _basicLength)
                {
                    return;
                }

                _textReplacer = QuestTextReplacer.LoadFile(_files.BasicStringPath);
                QuestTextRuntime.Set(_textReplacer);
                _basicStamp = info.LastWriteTimeUtc;
                _basicLength = info.Length;
                _basicLoaded = true;
                _basicVersion++;
                _lastSignature = null;
                QuestEnhanceLog.Write("Loaded BasicString.json: " + _files.BasicStringPath);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.WriteOnce(
                    "quest-basic-string-load",
                    "Failed to load BasicString.json: " + exception);
            }
        }

        IList<QuestFleetShip> BuildFirstFleet(QuestShipCatalogue catalogue)
        {
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null || game.Port.Fleets == null)
                    return null;

                var fleets = game.Port.Fleets;
                if (fleets.Items == null || fleets.Items.Count == 0)
                    return null;

                var fleet = fleets.Items[0];
                if (fleet == null || fleet.Ships == null || fleet.Ships.Count == 0)
                    return null;

                var result = new List<QuestFleetShip>();
                foreach (var ship in fleet.Ships)
                {
                    if (ship == null || ship.Info == null || ship.Info.ID <= 0)
                        continue;

                    var shipTypeID = ship.Info.Type != null ? ship.Info.Type.ID : 0;
                    result.Add(new QuestFleetShip
                    {
                        ID = ship.Info.ID,
                        Name = ship.Info.Name ?? string.Empty,
                        Level = ship.Level,
                        ShipType = shipTypeID,
                        ClassType = catalogue != null ? catalogue.GetClassType(ship.Info.ID) : 0,
                    });
                }

                return result.Count > 0 ? result : null;
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.WriteOnce("quest-fleet-build", "Failed to read first fleet: " + exception);
                return null;
            }
        }

        string BuildSignature(
            IList<Quest> quests,
            IList<QuestFleetShip> fleet,
            ExtraStringResources extra,
            bool textReplacementEnabled,
            bool fleetCheckEnabled)
        {
            var builder = new StringBuilder();
            builder.Append(textReplacementEnabled ? "T1|" : "T0|");
            builder.Append(fleetCheckEnabled ? "F1|" : "F0|");
            builder.Append(_requirements.Version);
            builder.Append('|');
            builder.Append(_basicVersion);
            builder.Append('|');
            builder.Append(_catalogue != null ? 1 : 0);
            builder.Append('|');
            builder.Append(extra != null ? RuntimeHelpers.GetHashCode(extra) : 0);
            builder.Append('|');

            if (fleet == null)
            {
                builder.Append("nofleet");
            }
            else
            {
                for (var i = 0; i < fleet.Count; i++)
                {
                    if (i > 0)
                        builder.Append(',');
                    builder.Append(fleet[i].ID);
                    builder.Append(':');
                    builder.Append(fleet[i].Level);
                }
            }

            builder.Append('|');
            for (var i = 0; i < quests.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append(quests[i].ID);
                builder.Append(':');
                builder.Append((int)quests[i].Category);
            }

            return builder.ToString();
        }
    }
}
