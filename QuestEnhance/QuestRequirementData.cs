using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    internal sealed class QuestRequirementGroup
    {
        internal readonly List<int> ShipIDs = new List<int>();
        internal readonly List<int> ShipTypes = new List<int>();
        internal readonly List<int> ClassTypes = new List<int>();
        internal readonly List<int> CountryClassTypes = new List<int>();
        internal bool HasFilter;
        internal int Equal = -1;
        internal int LessOrEqual = -1;
        internal int GreaterOrEqual = -1;
        internal int Position;
        internal int Level;
    }

    internal sealed class QuestRequirementEntry
    {
        internal int ID;
        internal readonly List<QuestRequirementGroup> Groups = new List<QuestRequirementGroup>();
        internal bool RequirementsProvided;

        internal bool IsUnconditional
        {
            get { return Groups.Count == 0; }
        }
    }

    internal static class QuestRequirementParser
    {
        static readonly Dictionary<string, int> ShipTypes = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "NULL", 0 },
            { "DE", 1 },
            { "DD", 2 },
            { "CL", 3 },
            { "CLT", 4 },
            { "CA", 5 },
            { "CAV", 6 },
            { "CVL", 7 },
            { "FBB", 8 },
            { "BB", 9 },
            { "BBV", 10 },
            { "CV", 11 },
            { "超弩級戦艦", 12 },
            { "SS", 13 },
            { "SSV", 14 },
            { "敌AO", 15 },
            { "AV", 16 },
            { "LHA", 17 },
            { "CVB", 18 },
            { "AR", 19 },
            { "AS", 20 },
            { "CT", 21 },
            { "AO", 22 },
        };

        internal static List<QuestRequirementEntry> Parse(
            JArray root,
            QuestShipCatalogue catalogue,
            QuestShipClassData classData)
        {
            var result = new List<QuestRequirementEntry>();
            if (root == null)
                return result;

            foreach (var token in root)
            {
                var obj = token as JObject;
                if (obj == null)
                    continue;

                var id = ParseInt(obj["ID"], 0);
                if (id <= 0)
                    continue;

                var entry = new QuestRequirementEntry
                {
                    ID = id,
                };

                var requirements = obj["要求"];
                entry.RequirementsProvided = requirements != null && requirements.Type == JTokenType.Array;

                if (entry.RequirementsProvided)
                {
                    foreach (var groupToken in (JArray)requirements)
                    {
                        var groupObj = groupToken as JObject;
                        if (groupObj == null)
                            continue;

                        entry.Groups.Add(ParseGroup(groupObj, catalogue, classData));
                    }
                }

                result.Add(entry);
            }

            return result;
        }

        static QuestRequirementGroup ParseGroup(
            JObject obj,
            QuestShipCatalogue catalogue,
            QuestShipClassData classData)
        {
            var group = new QuestRequirementGroup
            {
                Equal = ParseInt(obj["等于"], -1),
                LessOrEqual = ParseInt(obj["小于等于"], -1),
                GreaterOrEqual = ParseInt(obj["大于等于"], -1),
                Position = ParseInt(obj["位置"], 0),
                Level = ParseInt(obj["等级"], 0),
            };

            var shipTokens = GetTokens(obj["舰"]);
            if (shipTokens.Count > 0)
            {
                group.HasFilter = true;

                foreach (var token in shipTokens)
                {
                    var text = token == null ? string.Empty : token.ToString().Trim();
                    if (text.Length == 0)
                        continue;

                    int shipType;
                    if (ShipTypes.TryGetValue(text, out shipType))
                    {
                        AddUnique(group.ShipTypes, shipType);
                        continue;
                    }

                    int shipID;
                    if (int.TryParse(text, out shipID))
                    {
                        AddUnique(group.ShipIDs, shipID);
                        continue;
                    }

                    if (catalogue != null)
                    {
                        var ids = catalogue.ResolveNameIds(text);
                        for (var i = 0; i < ids.Length; i++)
                            AddUnique(group.ShipIDs, ids[i]);
                    }
                }
            }

            var classTokens = GetTokens(obj["舰型"]);
            if (classTokens.Count > 0)
            {
                group.HasFilter = true;

                foreach (var token in classTokens)
                {
                    int classType;
                    if (token != null &&
                        int.TryParse(token.ToString().Trim(), out classType) &&
                        classType > 0)
                    {
                        AddUnique(group.ClassTypes, classType);
                    }
                }
            }

            var countryTokens = GetTokens(obj["国籍"]);
            if (countryTokens.Count > 0)
            {
                group.HasFilter = true;

                foreach (var token in countryTokens)
                {
                    if (token == null)
                        continue;

                    var classes = classData != null
                        ? classData.GetCountryClasses(token.ToString())
                        : new int[0];
                    for (var i = 0; i < classes.Count; i++)
                        AddUnique(group.CountryClassTypes, classes[i]);
                }
            }

            return group;
        }

        static List<JToken> GetTokens(JToken token)
        {
            var result = new List<JToken>();
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                return result;

            var array = token as JArray;
            if (array != null)
            {
                foreach (var item in array)
                {
                    if (item != null && item.Type != JTokenType.Null)
                        result.Add(item);
                }
                return result;
            }

            result.Add(token);
            return result;
        }

        static void AddUnique(List<int> list, int value)
        {
            if (!list.Contains(value))
                list.Add(value);
        }

        static int ParseInt(JToken token, int fallback)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                return fallback;

            int value;
            if (int.TryParse(token.ToString().Trim(), out value))
                return value;

            return fallback;
        }
    }

    internal static class QuestRequirementEvaluator
    {
        internal static bool HasUnconditionalEntry(IList<QuestRequirementEntry> entries)
        {
            if (entries == null)
                return false;

            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].IsUnconditional)
                    return true;
            }

            return false;
        }

        internal static bool EvaluateEntries(
            IList<QuestRequirementEntry> entries,
            IList<QuestFleetShip> fleet)
        {
            if (entries == null)
                return false;

            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && EvaluateEntry(entries[i], fleet))
                    return true;
            }

            return false;
        }

        internal static bool EvaluateEntry(
            QuestRequirementEntry entry,
            IList<QuestFleetShip> fleet)
        {
            if (entry == null)
                return false;

            for (var i = 0; i < entry.Groups.Count; i++)
            {
                if (!EvaluateGroup(entry.Groups[i], fleet))
                    return false;
            }

            return true;
        }

        internal static bool EvaluateGroup(
            QuestRequirementGroup group,
            IList<QuestFleetShip> fleet)
        {
            var count = 0;
            var fleetCount = fleet != null ? fleet.Count : 0;

            for (var i = 0; i < fleetCount; i++)
            {
                if (MatchGroup(group, fleet[i], i))
                    count++;
            }

            if (group.Equal >= 0)
                return count == group.Equal;
            if (group.LessOrEqual >= 0)
                return count <= group.LessOrEqual;
            if (group.GreaterOrEqual >= 0)
                return count >= group.GreaterOrEqual;
            return true;
        }

        internal static bool MatchGroup(
            QuestRequirementGroup group,
            QuestFleetShip ship,
            int index)
        {
            if (group == null || ship == null)
                return false;

            if (group.Level > 0 && ship.Level < group.Level)
                return false;

            if (group.Position > 0 && index != group.Position - 1)
                return false;

            if (!group.HasFilter)
                return true;

            var typeOK = false;
            if (group.ShipIDs.Contains(ship.ID))
            {
                typeOK = true;
            }
            else
            {
                if (group.ShipTypes.Contains(ship.ShipType))
                    typeOK = true;

                if (group.ClassTypes.Contains(ship.ClassType))
                    typeOK = true;

                if (group.CountryClassTypes.Count > 0 &&
                    group.ShipIDs.Count == 0 &&
                    group.ShipTypes.Count == 0 &&
                    group.ClassTypes.Count == 0 &&
                    group.CountryClassTypes.Contains(ship.ClassType))
                {
                    typeOK = true;
                }
            }

            if (!typeOK)
                return false;

            if (group.CountryClassTypes.Count == 0)
                return true;

            return group.CountryClassTypes.Contains(ship.ClassType);
        }
    }
}
