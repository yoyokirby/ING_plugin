using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Battle;
using Sakuno.KanColle.Amatsukaze.Game.Parsers;
using Sakuno.KanColle.Amatsukaze.Game.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.NosakiAlarm
{
    /// <summary>
    /// Watches the port/fleet state and injects the compact Nosaki countdown
    /// element into FleetOverview rows. The native FleetOverview content is
    /// hidden only for rows where the Nosaki timer is currently displayed and
    /// is restored as soon as eligibility ends.
    /// </summary>
    internal sealed class NosakiOverviewController
    {
        const string FleetOverviewTypeName = "Sakuno.KanColle.Amatsukaze.Views.Game.FleetOverview";
        const string RowContentName = "Content";
        const int TimerIntervalMilliseconds = 250;

        static readonly object InstanceLock = new object();
        static NosakiOverviewController s_Instance;

        readonly object _cacheLock = new object();
        readonly Dictionary<Type, PropertyInfo> _sourceProperties = new Dictionary<Type, PropertyInfo>();
        readonly ConcurrentDictionary<ApiInfo, bool> _formationBefore =
            new ConcurrentDictionary<ApiInfo, bool>();
        readonly NosakiHarborClock _clock = new NosakiHarborClock();

        Dispatcher _dispatcher;
        DispatcherTimer _timer;
        IDisposable _portSubscription;
        IDisposable _formationSubscription;
        bool _initialized;
        bool _loggedInjection;

        internal static NosakiOverviewController Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new NosakiOverviewController();
                    return s_Instance;
                }
            }
        }

        internal void Initialize()
        {
            lock (InstanceLock)
            {
                if (_initialized)
                    return;
                _initialized = true;
            }

            try
            {
                _dispatcher = Application.Current != null
                    ? Application.Current.Dispatcher
                    : Dispatcher.CurrentDispatcher;

                try
                {
                    _portSubscription = ApiService.Subscribe("api_port/port", OnPortAfterProcess);
                }
                catch (Exception exception)
                {
                    NosakiAlarmLog.WriteOnce("nosaki-port-subscription",
                        "Subscribing to api_port/port failed: " + exception);
                }

                try
                {
                    _formationSubscription = ApiService.Subscribe(
                        "api_req_hensei/change",
                        OnFormationChangeStarted,
                        OnFormationChangeCompleted);
                }
                catch (Exception exception)
                {
                    NosakiAlarmLog.WriteOnce("nosaki-formation-subscription",
                        "Subscribing to api_req_hensei/change failed: " + exception);
                }

                _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher);
                _timer.Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds);
                _timer.Tick += OnTimerTick;
                _timer.Start();

                Apply();
                NosakiAlarmLog.Write("Nosaki alarm controller initialized.");
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-init", "Initializing Nosaki alarm failed: " + exception);
            }
        }

        internal void Shutdown()
        {
            try
            {
                if (_timer != null)
                    _timer.Stop();
                if (_portSubscription != null)
                    _portSubscription.Dispose();
                if (_formationSubscription != null)
                    _formationSubscription.Dispose();
            }
            catch
            {
            }
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            Apply();
        }

        void Apply()
        {
            try
            {
                if (_dispatcher == null || !_dispatcher.CheckAccess())
                {
                    if (_dispatcher != null)
                        _dispatcher.BeginInvoke(new Action(Apply));
                    return;
                }

                var now = DateTimeOffset.Now;
                var eligibleDecks = GetEligibleDecks();
                _clock.Observe(eligibleDecks.Count > 0, now);

                TimeSpan first;
                TimeSpan second;
                var hasTimes = _clock.TryGetRemaining(now, out first, out second);

                UpdateOverviews(eligibleDecks, hasTimes, first, second);
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-apply", "Updating Nosaki alarm failed: " + exception);
            }
        }

        void OnPortAfterProcess(ApiInfo info)
        {
            try
            {
                var now = DateTimeOffset.Now;
                var anyEligible = GetEligibleDecks().Count > 0;
                _clock.Observe(anyEligible, now);

                var before = _clock.StartedAt;
                _clock.OnPort(now);
                var after = _clock.StartedAt;
                if (before.HasValue && after.HasValue && after.Value > before.Value)
                {
                    NosakiAlarmLog.Write(
                        "Port return after 15 minutes reset the Nosaki timer.");
                }
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-port", "Handling port snapshot failed: " + exception);
            }
        }

        void OnFormationChangeStarted(ApiInfo info)
        {
            try
            {
                var before = false;
                if (!IsBulkRemoval(info))
                {
                    int deckID;
                    if (TryGetDeckID(info, out deckID))
                        before = HasNosakiFlagship(GetFleetByDeckID(deckID));
                }
                _formationBefore[info] = before;
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-formation-start",
                    "Inspecting fleet before formation change failed: " + exception);
            }
        }

        void OnFormationChangeCompleted(ApiInfo info)
        {
            try
            {
                var before = false;
                _formationBefore.TryRemove(info, out before);

                if (IsBulkRemoval(info))
                    return;

                int deckID;
                if (!TryGetDeckID(info, out deckID))
                    return;

                var after = HasNosakiFlagship(GetFleetByDeckID(deckID));
                if (before || after)
                    _clock.Reset(DateTimeOffset.Now);
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-formation-done",
                    "Handling formation change failed: " + exception);
            }
        }

        static bool IsBulkRemoval(ApiInfo info)
        {
            if (info == null || info.Parameters == null)
                return false;

            string text;
            if (!info.Parameters.TryGetValue("api_ship_id", out text))
                return false;

            int shipID;
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out shipID) &&
                shipID == -2;
        }

        static bool TryGetDeckID(ApiInfo info, out int deckID)
        {
            deckID = 0;
            if (info == null || info.Parameters == null)
                return false;

            string text;
            if (!info.Parameters.TryGetValue("api_id", out text))
                return false;

            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out deckID) &&
                deckID > 0;
        }

        static Fleet GetFleetByDeckID(int deckID)
        {
            var game = KanColleGame.Current;
            if (game == null || game.Port == null || game.Port.Fleets == null)
                return null;

            foreach (var fleet in game.Port.Fleets)
            {
                if (fleet != null && fleet.ID == deckID)
                    return fleet;
            }
            return null;
        }

        static bool HasNosakiFlagship(Fleet fleet)
        {
            if (fleet == null || fleet.Ships == null || fleet.Ships.Count == 0)
                return false;
            var flagship = fleet.Ships[0];
            if (flagship == null || flagship.Info == null)
                return false;
            return NosakiHarborEligibility.IsNosakiFlagshipName(flagship.Info.Name);
        }

        Dictionary<int, bool> GetEligibleDecks()
        {
            // deck ID -> whether a 30-minute stage is needed.
            var result = new Dictionary<int, bool>();
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null || game.Port.Fleets == null)
                    return result;

                var practiceFleets = new HashSet<int>();
                AddPracticeFleetIDs(game, practiceFleets);

                var fuel = game.Port.Materials != null ? game.Port.Materials.Fuel : 0;
                foreach (var fleet in game.Port.Fleets)
                {
                    if (fleet == null || fleet.Ships == null || fleet.Ships.Count == 0)
                        continue;

                    var isAway = practiceFleets.Contains(fleet.ID) ||
                        (fleet.State & FleetState.Idle) == 0 ||
                        (fleet.State & (FleetState.Sortie | FleetState.Expedition)) != 0;

                    var snapshot = new NosakiHarborFleet
                    {
                        DeckID = fleet.ID,
                        IsAway = isAway,
                    };
                    for (var i = 0; i < fleet.Ships.Count; i++)
                        snapshot.Ships.Add(BuildShipSnapshot(fleet.Ships[i]));

                    if (NosakiHarborEligibility.IsEligible(snapshot, fuel))
                    {
                        var rounds = NosakiHarborEligibility.GetMaxRecipientRounds(snapshot);
                        result.Add(fleet.ID, rounds > 1);
                    }
                }
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-eligibility",
                    "Building Nosaki eligibility snapshot failed: " + exception);
            }
            return result;
        }

        static void AddPracticeFleetIDs(KanColleGame game, HashSet<int> fleetIDs)
        {
            if (game == null || game.Practice == null || game.Practice.Battle == null)
                return;
            var participants = game.Practice.Battle.Participants;
            if (participants == null)
                return;

            AddFriendParticipants(participants.FriendMain, fleetIDs);
            AddFriendParticipants(participants.FriendEscort, fleetIDs);
        }

        static void AddFriendParticipants(IList<IParticipant> participants, HashSet<int> fleetIDs)
        {
            if (participants == null)
                return;

            for (var i = 0; i < participants.Count; i++)
            {
                var participant = participants[i];
                if (participant == null)
                    continue;

                try
                {
                    var property = participant.GetType().GetProperty(
                        "Ship", BindingFlags.Instance | BindingFlags.Public);
                    if (property == null)
                        continue;
                    var ship = property.GetValue(participant, null) as Ship;
                    if (ship != null && ship.OwnerFleet != null)
                        fleetIDs.Add(ship.OwnerFleet.ID);
                }
                catch
                {
                    // Practice participants are an optional refinement; never
                    // let them disable the timer entirely.
                }
            }
        }

        static NosakiHarborShip BuildShipSnapshot(Ship ship)
        {
            var snapshot = new NosakiHarborShip();
            if (ship == null)
                return snapshot;

            snapshot.Name = ship.Info != null ? (ship.Info.Name ?? string.Empty) : string.Empty;
            snapshot.HpCurrent = ship.HP != null ? ship.HP.Current : 0;
            snapshot.HpMaximum = ship.HP != null ? ship.HP.Maximum : 0;
            snapshot.Condition = ship.Condition;
            snapshot.FuelCurrent = ship.Fuel != null ? ship.Fuel.Current : 0;
            snapshot.FuelMaximum = ship.Fuel != null ? ship.Fuel.Maximum : 0;
            snapshot.AmmoCurrent = ship.Bullet != null ? ship.Bullet.Current : 0;
            snapshot.AmmoMaximum = ship.Bullet != null ? ship.Bullet.Maximum : 0;
            snapshot.InRepairDock = ship.OwnerRepairDock != null;
            return snapshot;
        }

        void UpdateOverviews(
            Dictionary<int, bool> eligibleDecks,
            bool hasTimes,
            TimeSpan first,
            TimeSpan second)
        {
            var application = Application.Current;
            if (application == null)
                return;

            var overviews = new List<FrameworkElement>();
            foreach (Window window in application.Windows)
            {
                if (window == null)
                    continue;
                CollectByTypeName(window, FleetOverviewTypeName, overviews);
            }

            for (var i = 0; i < overviews.Count; i++)
            {
                var rowControls = new List<Control>();
                CollectRowContents(overviews[i], rowControls);
                for (var j = 0; j < rowControls.Count; j++)
                {
                    UpdateRow(
                        rowControls[j],
                        eligibleDecks,
                        hasTimes,
                        first,
                        second);
                }
            }
        }

        static void CollectByTypeName(
            DependencyObject parent,
            string typeName,
            List<FrameworkElement> results)
        {
            if (parent == null)
                return;

            var element = parent as FrameworkElement;
            if (element != null && string.Equals(element.GetType().FullName, typeName, StringComparison.Ordinal))
                results.Add(element);

            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < count; i++)
                CollectByTypeName(VisualTreeHelper.GetChild(parent, i), typeName, results);
        }

        void CollectRowContents(DependencyObject parent, List<Control> results)
        {
            if (parent == null)
                return;

            var control = parent as Control;
            if (control != null &&
                string.Equals(control.Name, RowContentName, StringComparison.Ordinal) &&
                GetFleetFromDataContext(control.DataContext) != null)
            {
                results.Add(control);
            }

            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < count; i++)
                CollectRowContents(VisualTreeHelper.GetChild(parent, i), results);
        }

        void UpdateRow(
            Control content,
            Dictionary<int, bool> eligibleDecks,
            bool hasTimes,
            TimeSpan first,
            TimeSpan second)
        {
            if (content == null)
                return;

            var fleet = GetFleetFromDataContext(content.DataContext);
            if (fleet == null)
                return;

            bool showSecond = false;
            var show = hasTimes && eligibleDecks.TryGetValue(fleet.ID, out showSecond);
            ApplyRowTimer(content, show, show ? showSecond : false, first, second);
        }

        /// <summary>
        /// Injects/updates the timer element in the row Grid and toggles the
        /// native status control. Kept separate from fleet lookup so the
        /// visual behavior can be tested without a live game state.
        /// </summary>
        internal void ApplyRowTimer(
            Control content,
            bool show,
            bool showSecond,
            TimeSpan first,
            TimeSpan second)
        {
            if (content == null)
                return;

            var rowGrid = VisualTreeHelper.GetParent(content) as Grid;
            if (rowGrid == null || rowGrid.ColumnDefinitions.Count < 2)
                return;

            var timer = FindTimer(rowGrid);
            if (timer == null)
            {
                timer = new NosakiTimerElement();
                Grid.SetColumn(timer, 1);
                Grid.SetRow(timer, Grid.GetRow(content));
                rowGrid.Children.Add(timer);
                if (!_loggedInjection)
                {
                    _loggedInjection = true;
                    NosakiAlarmLog.Write("Injected Nosaki timer into a fleet overview row.");
                }
            }

            if (show)
            {
                timer.SetRemaining(first, second, showSecond);
                if (!ReferenceEquals(timer.HiddenContent, content))
                {
                    if (timer.HiddenContent != null)
                        timer.HiddenContent.Visibility = Visibility.Visible;
                    content.Visibility = Visibility.Collapsed;
                    timer.HiddenContent = content;
                }
                timer.Visibility = Visibility.Visible;
            }
            else
            {
                if (timer.HiddenContent != null)
                {
                    var hidden = timer.HiddenContent;
                    hidden.Visibility = Visibility.Visible;
                    timer.HiddenContent = null;
                }
                timer.Visibility = Visibility.Collapsed;
            }
        }

        static NosakiTimerElement FindTimer(Grid rowGrid)
        {
            var children = rowGrid.Children;
            for (var i = 0; i < children.Count; i++)
            {
                var timer = children[i] as NosakiTimerElement;
                if (timer != null)
                    return timer;
            }
            return null;
        }

        Fleet GetFleetFromDataContext(object dataContext)
        {
            if (dataContext == null)
                return null;

            var fleet = dataContext as Fleet;
            if (fleet != null)
                return fleet;

            var type = dataContext.GetType();
            PropertyInfo property;
            lock (_cacheLock)
            {
                if (!_sourceProperties.TryGetValue(type, out property))
                {
                    property = type.GetProperty("Source", BindingFlags.Instance | BindingFlags.Public);
                    _sourceProperties[type] = property;
                }
            }

            if (property == null)
                return null;
            try
            {
                return property.GetValue(dataContext, null) as Fleet;
            }
            catch
            {
                return null;
            }
        }
    }
}
