using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Events;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SortieReconLog
{
    /// <summary>
    /// One aviation-reconnaissance result captured from a sortie node.
    /// Only immutable primitives are kept so the API thread and the WPF thread
    /// never share a model object.
    /// </summary>
    sealed class ReconRecord
    {
        public string NodeLabel { get; set; }
        public AviationReconnaissanceResult Result { get; set; }
        public List<ReconReward> Rewards { get; set; }
    }

    sealed class ReconReward
    {
        public bool IsMaterial { get; set; }
        public MaterialType Material { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>
    /// A display-only description of the title suffix. It deliberately contains
    /// no node IDs or success grades: only "航空侦査" plus the rewards of each
    /// reconnaissance event.
    /// </summary>
    public sealed class ReconSummaryContent
    {
        public string Label { get; set; }

        public string Signature { get; set; }

        public List<ReconSummaryGroup> Groups { get; set; }
    }

    public sealed class ReconSummaryGroup
    {
        public List<ReconSummaryItem> Items { get; set; }
    }

    public sealed class ReconSummaryItem
    {
        /// <summary>
        /// MaterialType name when ING can render a material icon. Null for other
        /// rewards, which are displayed using <see cref="Name"/>.
        /// </summary>
        public string IconKey { get; set; }

        /// <summary>Localized resource/item name, used by tooltips and fallback.</summary>
        public string Name { get; set; }

        public int Quantity { get; set; }
    }

    /// <summary>
    /// Formats the 1-2 reconnaissance results into display groups. The existing
    /// ING event view is authoritative for what counts as a reward:
    /// TypeID 4 is a MaterialIcon (MaterialType), everything else uses RawReward.Name.
    /// </summary>
    static class ReconSummaryFormatter
    {
        public static ReconSummaryContent BuildContent(IList<ReconRecord> records)
        {
            if (records == null || records.Count == 0)
                return null;

            var groups = new List<ReconSummaryGroup>();

            foreach (var record in records)
            {
                if (record == null || record.Rewards == null)
                    continue;

                var items = new List<ReconSummaryItem>();

                foreach (var reward in record.Rewards)
                {
                    if (reward == null || reward.Quantity <= 0)
                        continue;

                    if (reward.IsMaterial)
                    {
                        var materialName = GetString("Material_" + reward.Material, reward.Material.ToString());
                        items.Add(new ReconSummaryItem
                        {
                            IconKey = reward.Material == MaterialType.None ? null : reward.Material.ToString(),
                            Name = materialName,
                            Quantity = reward.Quantity,
                        });
                    }
                    else
                    {
                        items.Add(new ReconSummaryItem
                        {
                            Name = string.IsNullOrEmpty(reward.Name)
                                ? GetString("Sortie_Event_Unknown", "Unknown")
                                : reward.Name,
                            Quantity = reward.Quantity,
                        });
                    }
                }

                if (items.Count > 0)
                    groups.Add(new ReconSummaryGroup { Items = items });
            }

            if (groups.Count == 0)
                return null;

            var eventName = GetString("Sortie_Event_AviationReconnaissance", "Aviation Reconnaissance");
            var content = new ReconSummaryContent
            {
                Label = "　｜ " + eventName + " ",
                Groups = groups,
            };
            content.Signature = BuildSignature(content.Label, groups);

            return content;
        }

        static string BuildSignature(string label, List<ReconSummaryGroup> groups)
        {
            var builder = new StringBuilder();
            builder.Append(label).Append('\u001e');

            foreach (var group in groups)
            {
                foreach (var item in group.Items)
                {
                    builder.Append(item.IconKey ?? "\u0000")
                        .Append('\u001f')
                        .Append(item.Name ?? string.Empty)
                        .Append('\u001f')
                        .Append(item.Quantity)
                        .Append('\u001d');
                }

                builder.Append('\u001c');
            }

            return builder.ToString();
        }

        static string GetString(string key, string fallback)
        {
            try
            {
                if (!StringResources.Instance.IsLoaded)
                    return fallback;

                var main = StringResources.Instance.Main;
                if (main == null)
                    return fallback;

                var value = main.GetString(key);
                return string.IsNullOrEmpty(value) || value == key ? fallback : value;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
