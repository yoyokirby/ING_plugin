using Sakuno;
using Sakuno.KanColle.Amatsukaze.Game;
using System;
using System.Reflection;
using System.Windows;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Resets the in-memory quest state to the state ING has before it receives
    /// its first api_get_member/questlist packet:
    ///   - QuestManager table / active list / counts / IsLoaded;
    ///   - QuestsViewModel.IsLoaded (the Quests tab shows its "not loaded" text);
    ///   - OverviewViewModel.ActiveQuests = null (Overview shows
    ///     "未获取执行中的任务").
    ///
    /// The quest data is cleared as well. ING's QuestListParser only adds or
    /// updates entries and never removes IDs absent from a new packet, so
    /// merely refreshing the UI would make the stale quest reappear on the next
    /// questlist. With the table cleared, the next packet repopulates only the
    /// quests that are actually still active.
    /// </summary>
    internal static class QuestResetService
    {
        static readonly BindingFlags PublicInstance = BindingFlags.Instance | BindingFlags.Public;
        static readonly BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static bool TryReset()
        {
            try
            {
                var application = Application.Current;
                if (application == null)
                {
                    QuestEnhanceLog.Write("Reset skipped: Application.Current is null.");
                    return false;
                }

                if (!application.Dispatcher.CheckAccess())
                    return (bool)application.Dispatcher.Invoke(new Func<bool>(TryResetOnUiThread));

                return TryResetOnUiThread();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Reset failed: " + exception);
                return false;
            }
        }

        static bool TryResetOnUiThread()
        {
            var gameInformation = FindGameInformationViewModel();
            if (gameInformation == null)
            {
                QuestEnhanceLog.Write("Reset skipped: GameInformationViewModel not found.");
                return false;
            }

            var questsViewModel = GetPublicProperty(gameInformation, "Quests");
            var overviewViewModel = GetPublicProperty(gameInformation, "Overview");
            var game = KanColleGame.Current;
            var questManager = game != null && game.Port != null ? game.Port.Quests : null;

            if (questsViewModel == null || overviewViewModel == null || questManager == null)
            {
                QuestEnhanceLog.Write("Reset skipped: quest views or QuestManager not available.");
                return false;
            }

            ResetQuestManager(questManager);

            // Setting QuestManager.IsLoaded to false makes QuestsViewModel's
            // PropertyChanged listener set its own IsLoaded to true (the
            // listener does not inspect the new value). Reset the view model
            // afterwards and explicitly notify so its "not loaded" template is
            // restored.
            SetNonPublicProperty(questsViewModel, "IsLoaded", false);
            RaisePropertyChanged(questsViewModel, "IsLoaded");

            // The Overview's "未获取执行中的任务" template is selected by
            // ActiveQuests == null. The property setter raises PropertyChanged.
            SetNonPublicProperty(overviewViewModel, "ActiveQuests", null);

            QuestEnhanceLog.Write("Quest state reset: cleared table/active quests and reset loaded flags.");
            return true;
        }

        internal static void ResetQuestManager(QuestManager manager)
        {
            if (manager == null)
                throw new ArgumentNullException("manager");

            SetNonPublicProperty(manager, "IsLoaded", false);
            SetNonPublicProperty(manager, "TotalCount", 0);
            SetNonPublicProperty(manager, "ActiveQuestCount", 0);

            ClearQuestTable(manager);
            InvokeNonPublicMethod(manager, "UpdateQuestList");
        }

        internal static void ClearQuestTable(QuestManager manager)
        {
            if (manager == null)
                throw new ArgumentNullException("manager");

            InvokeNonPublicMethod(manager.Table, "Clear");
        }

        internal static object FindGameInformationViewModel()
        {
            var application = Application.Current;
            if (application == null)
                return null;

            var result = GetGameInformationViewModel(application.MainWindow);
            if (result != null)
                return result;

            foreach (Window window in application.Windows)
            {
                result = GetGameInformationViewModel(window);
                if (result != null)
                    return result;
            }

            return null;
        }

        static object GetGameInformationViewModel(Window window)
        {
            if (window == null)
                return null;

            var dataContext = window.DataContext;
            if (dataContext == null)
                return null;

            return GetPublicProperty(dataContext, "GameInformation");
        }

        internal static object GetPublicProperty(object instance, string propertyName)
        {
            if (instance == null)
                return null;

            var property = instance.GetType().GetProperty(propertyName, PublicInstance);
            if (property == null)
                return null;

            return property.GetValue(instance, null);
        }

        internal static void SetNonPublicProperty(object instance, string propertyName, object value)
        {
            if (instance == null)
                throw new ArgumentNullException("instance");

            var property = instance.GetType().GetProperty(propertyName, PublicInstance);
            if (property == null)
                throw new MissingMemberException(instance.GetType().FullName, propertyName + " (getter)");

            var setter = property.GetSetMethod(true);
            if (setter == null)
                throw new MissingMemberException(instance.GetType().FullName, propertyName + " (setter)");

            setter.Invoke(instance, new object[] { value });
        }

        internal static void InvokeNonPublicMethod(object instance, string methodName)
        {
            if (instance == null)
                throw new ArgumentNullException("instance");

            var method = instance.GetType().GetMethod(
                methodName,
                PublicInstance | NonPublicInstance,
                null,
                Type.EmptyTypes,
                null);

            if (method == null)
                throw new MissingMethodException(instance.GetType().FullName, methodName);

            method.Invoke(instance, null);
        }

        internal static void RaisePropertyChanged(object instance, string propertyName)
        {
            if (instance == null)
                return;

            var method = typeof(ModelBase).GetMethod(
                "OnPropertyChanged",
                NonPublicInstance,
                null,
                new[] { typeof(string) },
                null);

            if (method == null)
                throw new MissingMethodException(typeof(ModelBase).FullName, "OnPropertyChanged");

            method.Invoke(instance, new object[] { propertyName });
        }
    }
}
