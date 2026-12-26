using Sakuno.Collections;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// The quest list binds titles/descriptions through ExtraStringResource,
    /// which prefers StringResources.Instance.Extra dictionaries and falls back
    /// to the raw Quest text. To add composition icons and BasicString keywords
    /// without modifying the game data, the plugin writes transformed strings
    /// into those dictionaries and asks the existing Extra binding to refresh.
    /// </summary>
    internal sealed class QuestExtraStringOverlay
    {
        ExtraStringResources _extra;
        readonly Dictionary<int, string> _originalTitles = new Dictionary<int, string>();
        readonly Dictionary<int, string> _originalDescriptions = new Dictionary<int, string>();
        bool _extraCreatedByUs;

        internal void Reset()
        {
            _extra = null;
            _originalTitles.Clear();
            _originalDescriptions.Clear();
            _extraCreatedByUs = false;
        }

        internal string GetBaseTitle(int id, string rawTitle)
        {
            EnsureExtra();
            string original;
            if (_originalTitles.TryGetValue(id, out original))
                return original;

            if (_extra != null && _extra.Quests != null &&
                _extra.Quests.TryGetValue(id, out original))
            {
            }
            else
            {
                original = rawTitle ?? string.Empty;
            }

            _originalTitles[id] = original;
            return original;
        }

        internal string GetBaseDescription(int id, string rawDescription)
        {
            EnsureExtra();
            string original;
            if (_originalDescriptions.TryGetValue(id, out original))
                return original;

            if (_extra != null && _extra.QuestDescriptions != null &&
                _extra.QuestDescriptions.TryGetValue(id, out original))
            {
            }
            else
            {
                original = rawDescription ?? string.Empty;
            }

            _originalDescriptions[id] = original;
            return original;
        }

        internal bool SetTitle(int id, string text)
        {
            EnsureExtra();
            var dictionary = EnsureDictionary("Quests");
            if (dictionary == null)
                return false;

            string current;
            if (dictionary.TryGetValue(id, out current) &&
                string.Equals(current, text, StringComparison.Ordinal))
            {
                return false;
            }

            dictionary[id] = text ?? string.Empty;
            return true;
        }

        internal bool SetDescription(int id, string text)
        {
            EnsureExtra();
            var dictionary = EnsureDictionary("QuestDescriptions");
            if (dictionary == null)
                return false;

            string current;
            if (dictionary.TryGetValue(id, out current) &&
                string.Equals(current, text, StringComparison.Ordinal))
            {
                return false;
            }

            dictionary[id] = text ?? string.Empty;
            return true;
        }

        internal void NotifyChanged()
        {
            if (!_extraCreatedByUs)
                return;

            QuestResetService.RaisePropertyChanged(StringResources.Instance, "Extra");
            _extraCreatedByUs = false;
        }

        internal void NotifyIfChanged(bool changed)
        {
            if (!changed && !_extraCreatedByUs)
                return;

            QuestResetService.RaisePropertyChanged(StringResources.Instance, "Extra");
            _extraCreatedByUs = false;
        }

        void EnsureExtra()
        {
            var current = StringResources.Instance.Extra;
            if (current != null)
            {
                if (!ReferenceEquals(current, _extra))
                {
                    _extra = current;
                    _originalTitles.Clear();
                    _originalDescriptions.Clear();
                    _extraCreatedByUs = false;
                }
                return;
            }

            if (_extra != null)
            {
                _extra = null;
                _originalTitles.Clear();
                _originalDescriptions.Clear();
                _extraCreatedByUs = false;
            }

            var type = typeof(ExtraStringResources);
            var constructor = type.GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);
            if (constructor == null)
                return;

            var created = constructor.Invoke(null) as ExtraStringResources;
            if (created == null)
                return;

            QuestResetService.SetNonPublicProperty(StringResources.Instance, "Extra", created);
            _extra = created;
            _originalTitles.Clear();
            _originalDescriptions.Clear();
            _extraCreatedByUs = true;
        }

        HybridDictionary<int, string> EnsureDictionary(string propertyName)
        {
            if (_extra == null)
                return null;

            HybridDictionary<int, string> dictionary;
            if (propertyName == "Quests")
                dictionary = _extra.Quests;
            else
                dictionary = _extra.QuestDescriptions;

            if (dictionary != null)
                return dictionary;

            dictionary = new HybridDictionary<int, string>();
            QuestResetService.SetNonPublicProperty(_extra, propertyName, dictionary);
            return dictionary;
        }
    }
}
