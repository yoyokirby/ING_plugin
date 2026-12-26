namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Holds the latest immutable BasicString rule set so Fiddler callbacks on
    /// non-UI threads can replace quest descriptions in the game's questlist
    /// responses without touching WPF state.
    /// </summary>
    internal static class QuestTextRuntime
    {
        static volatile QuestTextReplacer s_Replacer;

        internal static QuestTextReplacer Current
        {
            get { return s_Replacer; }
        }

        internal static void Set(QuestTextReplacer replacer)
        {
            s_Replacer = replacer;
        }
    }
}
