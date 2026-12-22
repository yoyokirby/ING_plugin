using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Events;
using Sakuno.KanColle.Amatsukaze.Game.Parsers;
using Sakuno.KanColle.Amatsukaze.Game.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SortieReconLog
{
    /// <summary>
    /// Legacy ING plugin entry point.
    ///
    /// Collects AviationReconnaissance events during the current sortie and
    /// appends their results to the map title in the Sortie tab. ING only keeps
    /// CurrentNode / PreviousNode on SortieInfo and clears PreviousNode.Event on
    /// every node move, so the history is captured from the API event stream.
    /// The suffix is cleared when the player returns to port or starts a new
    /// sortie.
    /// </summary>
    [PluginExport("SortieReconLog", "yoyokirby", "1.1.1", "014731C0-060C-479B-8A9A-F80D6EE3B99E")]
    public sealed class SortieReconLogPlugin : IPlugin
    {
        const int UiRefreshIntervalMilliseconds = 500;

        static readonly object InitializationLock = new object();
        static bool s_Initialized;

        readonly object _stateLock = new object();
        readonly object _logLock = new object();
        readonly List<ReconRecord> _records = new List<ReconRecord>();

        SortieInfo _activeSortie;
        SortieNodeInfo _lastCapturedNode;
        Dispatcher _uiDispatcher;
        DispatcherTimer _uiTimer;
        string _logPath;

        public SortieReconLogPlugin()
        {
            try
            {
                var assemblyDirectory = Path.GetDirectoryName(typeof(SortieReconLogPlugin).Assembly.Location);
                if (string.IsNullOrEmpty(assemblyDirectory))
                    assemblyDirectory = AppDomain.CurrentDomain.BaseDirectory;

                _logPath = Path.Combine(assemblyDirectory, "sortierecon.log");
            }
            catch
            {
                _logPath = null;
            }
        }

        public void Initialize()
        {
            lock (InitializationLock)
            {
                if (s_Initialized)
                    return;
                s_Initialized = true;
            }

            _uiDispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            _uiTimer = new DispatcherTimer(DispatcherPriority.Background, _uiDispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(UiRefreshIntervalMilliseconds),
            };
            _uiTimer.Tick += OnUiTimerTick;

            ApiService.Subscribe("api_req_map/start", OnSortieStarted);
            ApiService.Subscribe("api_req_map/next", OnNodeExplored);
            ApiService.Subscribe("api_port/port", OnReturnedToPort);

            Log("Initialized; API hooks installed.");
        }

        void OnSortieStarted(ApiInfo apiInfo)
        {
            var sortie = GetCurrentSortie();

            lock (_stateLock)
            {
                _records.Clear();
                _lastCapturedNode = null;
                _activeSortie = sortie;
            }

            if (sortie != null)
                TryCaptureAviationReconnaissance(sortie);

            // Also clears a suffix left over from an unusual previous sortie.
            ScheduleUiRefresh();
        }

        void OnNodeExplored(ApiInfo apiInfo)
        {
            var sortie = GetCurrentSortie();
            if (sortie == null)
                return;

            var sortieChanged = false;
            lock (_stateLock)
            {
                if (!ReferenceEquals(_activeSortie, sortie))
                {
                    _activeSortie = sortie;
                    _records.Clear();
                    _lastCapturedNode = null;
                    sortieChanged = true;
                }
            }

            if (sortieChanged)
                ScheduleUiRefresh();

            TryCaptureAviationReconnaissance(sortie);
        }

        void OnReturnedToPort(ApiInfo apiInfo)
        {
            lock (_stateLock)
            {
                _records.Clear();
                _lastCapturedNode = null;
                _activeSortie = null;
            }

            ScheduleUiRefresh();
        }

        void TryCaptureAviationReconnaissance(SortieInfo sortie)
        {
            SortieNodeInfo node;
            AviationReconnaissanceEvent recon;

            try
            {
                node = sortie.Node;
                recon = node == null ? null : node.Event as AviationReconnaissanceEvent;
            }
            catch (Exception exception)
            {
                Log("Reading SortieInfo.Node failed: " + exception.Message);
                return;
            }

            if (recon == null)
                return;

            ReconRecord record;
            try
            {
                record = CreateRecord(node, recon);
            }
            catch (Exception exception)
            {
                Log("Reading AviationReconnaissanceEvent failed: " + exception.Message);
                return;
            }

            lock (_stateLock)
            {
                // Subscriptions are after the parser, but guard against a
                // duplicate callback for the same node object.
                if (ReferenceEquals(_lastCapturedNode, node))
                    return;

                _lastCapturedNode = node;
                _records.Add(record);
            }

            Log("Captured aviation reconnaissance: node=" + record.NodeLabel +
                " result=" + record.Result +
                " rewards=" + record.Rewards.Count);
            ScheduleUiRefresh();
        }

        static ReconRecord CreateRecord(SortieNodeInfo node, AviationReconnaissanceEvent recon)
        {
            var record = new ReconRecord
            {
                NodeLabel = !string.IsNullOrEmpty(node.WikiID) ? node.WikiID : node.ID.ToString(),
                Result = recon.Result,
                Rewards = new List<ReconReward>(),
            };

            var rewards = recon.Rewards;
            if (rewards == null)
                return record;

            foreach (var reward in rewards)
            {
                if (reward == null || reward.Quantity <= 0)
                    continue;

                var item = new ReconReward { Quantity = reward.Quantity };

                if (reward.TypeID == 4)
                {
                    item.IsMaterial = true;
                    item.Material = reward.ID;
                }
                else
                {
                    try
                    {
                        item.Name = reward.Name;
                    }
                    catch
                    {
                        item.Name = null;
                    }
                }

                record.Rewards.Add(item);
            }

            return record;
        }

        static SortieInfo GetCurrentSortie()
        {
            try
            {
                return KanColleGame.Current == null ? null : KanColleGame.Current.Sortie;
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[SortieReconLog] Reading KanColleGame.Current.Sortie failed: " + exception.Message);
                return null;
            }
        }

        void ScheduleUiRefresh()
        {
            var dispatcher = _uiDispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                return;

            try
            {
                dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RefreshUi));
            }
            catch (Exception exception)
            {
                Log("Scheduling UI refresh failed: " + exception.Message);
            }
        }

        void OnUiTimerTick(object sender, EventArgs e)
        {
            RefreshUi();
        }

        void RefreshUi()
        {
            if (_uiTimer == null)
                return;

            List<ReconRecord> snapshot;
            lock (_stateLock)
                snapshot = _records.ToList();

            try
            {
                if (snapshot.Count == 0)
                {
                    if (_uiTimer.IsEnabled)
                        _uiTimer.Stop();

                    SortieTitleOverlay.ClearSummary();
                    return;
                }

                var content = ReconSummaryFormatter.BuildContent(snapshot);
                if (content == null || content.Groups == null || content.Groups.Count == 0)
                {
                    if (_uiTimer.IsEnabled)
                        _uiTimer.Stop();

                    SortieTitleOverlay.ClearSummary();
                    return;
                }

                if (!_uiTimer.IsEnabled)
                    _uiTimer.Start();

                SortieTitleOverlay.ApplyContent(content);
            }
            catch (Exception exception)
            {
                Log("UI refresh failed: " + exception.Message);
            }
        }

        void Log(string message)
        {
            var line = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message;
            Trace.WriteLine("[SortieReconLog] " + line);

            if (string.IsNullOrEmpty(_logPath))
                return;

            try
            {
                lock (_logLock)
                    File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // Logging must never take the plugin or ING down.
            }
        }
    }
}
