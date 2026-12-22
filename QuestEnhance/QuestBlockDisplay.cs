using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Removes blocked quests (and quest placeholders caused by filtering the
    /// packet) from ING's quest presentation. ING's own parser builds snapshot
    /// arrays in QuestsViewModel after every questlist; this class refreshes and
    /// filters those arrays after the parser's update.
    ///
    /// The QuestManager table itself is not cleared here. The proxy filter and
    /// full-list replacement ensure new packets do not contain blocked quests;
    /// this layer also covers quests loaded before the block list changed and
    /// removes the "unknown quest" placeholders that ING adds when
    /// api_exec_count exceeds the remaining active entries.
    /// </summary>
    internal static class QuestBlockDisplay
    {
        static readonly string[] QuestListPropertyNames =
        {
            "All",
            "Daily",
            "Weekly",
            "Monthly",
            "Once",
            "Others",
            "Active",
        };

        /// <summary>
        /// Called from the late-registered questlist after-process callback, so
        /// QuestsViewModel has already rebuilt its lists for this packet.
        /// </summary>
        internal static void FilterAfterQuestList(object gameInformation, object questsViewModel)
        {
            if (gameInformation == null || questsViewModel == null || !QuestBlockSettings.Instance.IsFilterActive)
                return;

            try
            {
                var overview = QuestResetService.GetPublicProperty(gameInformation, "Overview");
                if (overview == null || !GetIsLoaded(questsViewModel))
                    return;

                ApplyFilter(questsViewModel, overview, QuestBlockSettings.Instance.GetIDsSnapshot());
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Filtering quest display after questlist failed: " + exception);
            }
        }

        /// <summary>
        /// Rebuilds the view-model snapshots from QuestManager and applies (or,
        /// when the switch is off, removes) the display filter. Used when the
        /// settings page changes the block list or the switch.
        /// </summary>
        internal static void RebuildFromTable()
        {
            try
            {
                var gameInformation = QuestResetService.FindGameInformationViewModel();
                if (gameInformation == null)
                    return;

                var questsViewModel = QuestResetService.GetPublicProperty(gameInformation, "Quests");
                var overview = QuestResetService.GetPublicProperty(gameInformation, "Overview");
                if (questsViewModel == null || overview == null || !GetIsLoaded(questsViewModel))
                    return;

                QuestResetService.InvokeNonPublicMethod(questsViewModel, "UpdateQuestTypes");

                if (QuestBlockSettings.Instance.IsFilterActive)
                    ApplyFilter(questsViewModel, overview, QuestBlockSettings.Instance.GetIDsSnapshot());
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Rebuilding quest display failed: " + exception);
            }
        }

        internal static void ApplyFilter(object questsViewModel, object overview, int[] blockedIDArray)
        {
            var blockedIDs = new HashSet<int>(blockedIDArray);
            object filteredActive = null;

            foreach (var propertyName in QuestListPropertyNames)
            {
                var filtered = FilterProperty(questsViewModel, propertyName, blockedIDs);
                if (propertyName == "Active")
                    filteredActive = filtered;
            }

            if (filteredActive != null)
                QuestResetService.SetNonPublicProperty(overview, "ActiveQuests", filteredActive);
        }

        static object FilterProperty(object questsViewModel, string propertyName, HashSet<int> blockedIDs)
        {
            var value = QuestResetService.GetPublicProperty(questsViewModel, propertyName) as IEnumerable;
            if (value == null)
                return null;

            var runtimeType = value.GetType();
            var elementType = runtimeType.IsArray ? runtimeType.GetElementType() : null;
            if (elementType == null)
            {
                var genericArguments = runtimeType.GetGenericArguments();
                if (genericArguments.Length == 1)
                    elementType = genericArguments[0];
            }

            if (elementType == null)
                return null;

            var filteredItems = new List<object>();
            foreach (var item in value)
            {
                if (item == null)
                    continue;

                var id = GetQuestID(item);
                if (id < 0 || blockedIDs.Contains(id))
                    continue;

                filteredItems.Add(item);
            }

            var filteredArray = Array.CreateInstance(elementType, filteredItems.Count);
            for (var i = 0; i < filteredItems.Count; i++)
                filteredArray.SetValue(filteredItems[i], i);

            QuestResetService.SetNonPublicProperty(questsViewModel, propertyName, filteredArray);
            QuestResetService.RaisePropertyChanged(questsViewModel, propertyName);
            return filteredArray;
        }

        static int GetQuestID(object questViewModel)
        {
            try
            {
                var id = QuestResetService.GetPublicProperty(questViewModel, "ID");
                if (id == null)
                    return -1;

                return Convert.ToInt32(id, CultureInfo.InvariantCulture);
            }
            catch
            {
                return -1;
            }
        }

        static bool GetIsLoaded(object questsViewModel)
        {
            var value = QuestResetService.GetPublicProperty(questsViewModel, "IsLoaded");
            return value is bool && (bool)value;
        }
    }
}
