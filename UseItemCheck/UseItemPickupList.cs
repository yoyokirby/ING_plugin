using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    internal sealed class UseItemPickupList
    {
        internal const string StoreKey = "useitemcheck.pickup.ids";

        readonly List<int> _ids = new List<int>();
        readonly bool _persist;

        internal UseItemPickupList(bool persist)
        {
            _persist = persist;
            if (_persist)
                Load();
        }

        internal IList<int> IDs
        {
            get { return _ids.AsReadOnly(); }
        }

        internal bool Contains(int id)
        {
            return _ids.Contains(id);
        }

        internal void Toggle(int id)
        {
            if (id <= 0)
                return;

            if (_ids.Contains(id))
                _ids.Remove(id);
            else
                _ids.Add(id);

            if (_persist)
                Save();
        }

        internal static List<int> Parse(string text)
        {
            var result = new List<int>();
            if (string.IsNullOrEmpty(text))
                return result;

            var parts = text.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
            {
                int id;
                if (!int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                    continue;
                if (id <= 0 || result.Contains(id))
                    continue;
                result.Add(id);
            }
            return result;
        }

        internal static string Serialize(IList<int> ids)
        {
            if (ids == null || ids.Count == 0)
                return string.Empty;

            var builder = new StringBuilder();
            for (var i = 0; i < ids.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append(ids[i].ToString(CultureInfo.InvariantCulture));
            }
            return builder.ToString();
        }

        void Load()
        {
            try
            {
                byte[] content;
                if (DataStore.TryGet(StoreKey, out content) && content != null)
                {
                    var ids = Parse(Encoding.UTF8.GetString(content));
                    _ids.Clear();
                    _ids.AddRange(ids);
                }
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("pickup-load", "Loading pickup items failed: " + exception.Message);
            }
        }

        void Save()
        {
            try
            {
                DataStore.Set(StoreKey, Serialize(_ids));
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("pickup-save", "Saving pickup items failed: " + exception.Message);
            }
        }
    }
}
