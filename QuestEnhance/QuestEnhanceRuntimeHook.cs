using Sakuno.KanColle.Amatsukaze.Game.Services;
using System;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Waits until GameInformationViewModel/QuestsViewModel exist, then
    /// registers an api_get_member/questlist after-process callback. Registering
    /// late is intentional: QuestsViewModel registers its own callback while
    /// being constructed, and our callback needs to run after it to filter the
    /// freshly built quest lists.
    /// </summary>
    internal sealed class QuestEnhanceRuntimeHook
    {
        const int RetryIntervalMilliseconds = 250;
        static readonly object InstanceLock = new object();
        static QuestEnhanceRuntimeHook s_Instance;

        DispatcherTimer _timer;
        IDisposable _questListSubscription;
        bool _initialized;

        internal static QuestEnhanceRuntimeHook Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new QuestEnhanceRuntimeHook();

                    return s_Instance;
                }
            }
        }

        internal void Initialize()
        {
            if (_initialized || _timer != null)
                return;

            var dispatcher = System.Windows.Application.Current != null
                ? System.Windows.Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            _timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(RetryIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            try
            {
                var gameInformation = QuestResetService.FindGameInformationViewModel();
                if (gameInformation == null)
                    return;

                var questsViewModel = QuestResetService.GetPublicProperty(gameInformation, "Quests");
                if (questsViewModel == null)
                    return;

                _questListSubscription = ApiService.Subscribe(
                    "api_get_member/questlist",
                    delegate
                    {
                        QuestBlockDisplay.FilterAfterQuestList(gameInformation, questsViewModel);
                        QuestDisplayService.Instance.RefreshAfterQuestList();
                    });

                _initialized = true;
                _timer.Stop();

                // Apply the currently saved settings if quests were already
                // loaded in this process.
                QuestBlockDisplay.RebuildFromTable();
                QuestDisplayService.Instance.RefreshAfterQuestList();

                QuestEnhanceLog.Write("Quest display filter callback installed after QuestsViewModel.");
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest runtime hook failed: " + exception);
            }
        }
    }
}
