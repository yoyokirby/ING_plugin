using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck
{
    internal sealed class ExpeditionName
    {
        internal string JP;
        internal string KO;
        internal string EN;
        internal string SCN;
        internal string TCN;
    }

    internal sealed class ExpeditionRewardItem
    {
        internal int ItemType;
        internal int MaxNumber;
    }

    internal sealed class ExpeditionShiptypeRule
    {
        internal int[] Shiptype;
        internal int Count;
    }

    internal sealed class ExpeditionExtraRequirement
    {
        internal int Firepower;
        internal int AA;
        internal int ASW;
        internal int LoS;
    }

    internal sealed class ExpeditionRequirement
    {
        internal int ID;
        internal string Code;
        internal int Area;
        internal ExpeditionName Name;
        internal int RewardFuel;
        internal int RewardBullet;
        internal int RewardSteel;
        internal int RewardAlum;
        internal List<ExpeditionRewardItem> RewardItems = new List<ExpeditionRewardItem>();
        internal int FlagshipLv;
        internal int FleetLv;
        internal int FlagshipShiptype;
        internal int ShipCount;
        internal int DrumShipCount;
        internal int DrumCount;
        internal List<ExpeditionShiptypeRule> RequiredShiptypes = new List<ExpeditionShiptypeRule>();
        internal List<List<ExpeditionShiptypeRule>> RequiredShiptypeSchemes =
            new List<List<ExpeditionShiptypeRule>>();
        internal ExpeditionExtraRequirement RequiredExtra = new ExpeditionExtraRequirement();

        internal string DisplayName
        {
            get
            {
                if (Name != null)
                {
                    // Expedition names are shown in their original Japanese
                    // form; do not replace them with the translated names.
                    if (!string.IsNullOrEmpty(Name.JP))
                        return Name.JP;
                    if (!string.IsNullOrEmpty(Name.EN))
                        return Name.EN;
                    if (!string.IsNullOrEmpty(Name.SCN))
                        return Name.SCN;
                }
                return "远征 " + ID.ToString(CultureInfo.InvariantCulture);
            }
        }

        internal string FormatReward()
        {
            var parts = new List<string>();
            if (RewardFuel > 0)
                parts.Add("燃" + RewardFuel.ToString(CultureInfo.InvariantCulture));
            if (RewardBullet > 0)
                parts.Add("弹" + RewardBullet.ToString(CultureInfo.InvariantCulture));
            if (RewardSteel > 0)
                parts.Add("钢" + RewardSteel.ToString(CultureInfo.InvariantCulture));
            if (RewardAlum > 0)
                parts.Add("铝" + RewardAlum.ToString(CultureInfo.InvariantCulture));
            return parts.Count > 0 ? string.Join(" ", parts.ToArray()) : "无资源";
        }
    }

    internal sealed class ExpeditionShipState
    {
        internal string Name = string.Empty;
        internal int Type;
        internal int Level;
        internal int Firepower;
        internal int AA;
        internal int ASW;
        internal int LoS;
        internal int Condition;
        internal bool NeedsResupply;
        internal int Drums;
    }

    internal sealed class ExpeditionFleetState
    {
        internal int DeckID;
        internal readonly List<ExpeditionShipState> Ships = new List<ExpeditionShipState>();
    }

    internal sealed class ExpeditionState
    {
        readonly Dictionary<int, ExpeditionFleetState> _fleets =
            new Dictionary<int, ExpeditionFleetState>();

        internal void SetFleet(ExpeditionFleetState fleet)
        {
            if (fleet == null)
                return;
            _fleets[fleet.DeckID] = fleet;
        }

        internal ExpeditionFleetState GetFleet(int deckID)
        {
            ExpeditionFleetState fleet;
            return _fleets.TryGetValue(deckID, out fleet) ? fleet : null;
        }
    }

    internal static class ExpeditionRequirementData
    {
        const string ResourceName = "ExpeditionCheck.expedition_req.json";

        internal static List<ExpeditionRequirement> Load()
        {
            using (var stream = typeof(ExpeditionRequirementData).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Embedded expedition requirement data not found: " + ResourceName);

                using (var reader = new StreamReader(stream))
                    return Parse(reader.ReadToEnd());
            }
        }

        internal static List<ExpeditionRequirement> Parse(string json)
        {
            var array = JArray.Parse(json);
            var result = new List<ExpeditionRequirement>();
            foreach (var token in array)
            {
                var obj = token as JObject;
                if (obj == null)
                    continue;

                var requirement = new ExpeditionRequirement
                {
                    ID = ReadInt(obj["id"]),
                    Code = ReadString(obj["code"]),
                    Area = ReadInt(obj["area"]),
                    RewardFuel = ReadInt(obj["reward_fuel"]),
                    RewardBullet = ReadInt(obj["reward_bullet"]),
                    RewardSteel = ReadInt(obj["reward_steel"]),
                    RewardAlum = ReadInt(obj["reward_alum"]),
                    FlagshipLv = ReadInt(obj["flagship_lv"]),
                    FleetLv = ReadInt(obj["fleet_lv"]),
                    FlagshipShiptype = ReadInt(obj["flagship_shiptype"]),
                    ShipCount = ReadInt(obj["ship_count"]),
                    DrumShipCount = ReadInt(obj["drum_ship_count"]),
                    DrumCount = ReadInt(obj["drum_count"]),
                };
                if (requirement.ID <= 0)
                    continue;

                var name = obj["name"] as JObject;
                if (name != null)
                {
                    requirement.Name = new ExpeditionName
                    {
                        JP = ReadString(name["jp"]),
                        KO = ReadString(name["ko"]),
                        EN = ReadString(name["en"]),
                        SCN = ReadString(name["scn"]),
                        TCN = ReadString(name["tcn"]),
                    };
                }

                var rewardItems = obj["reward_items"] as JArray;
                if (rewardItems != null)
                {
                    foreach (var rewardToken in rewardItems)
                    {
                        var rewardObject = rewardToken as JObject;
                        if (rewardObject != null)
                        {
                            requirement.RewardItems.Add(new ExpeditionRewardItem
                            {
                                ItemType = ReadInt(rewardObject["itemtype"]),
                                MaxNumber = ReadInt(rewardObject["max_number"]),
                            });
                        }
                    }
                }

                ReadRules(obj["required_shiptypes"] as JArray, requirement.RequiredShiptypes);
                var schemes = obj["required_shiptype_schemes"] as JArray;
                if (schemes != null)
                {
                    foreach (var schemeToken in schemes)
                    {
                        var schemeRules = new List<ExpeditionShiptypeRule>();
                        ReadRules(schemeToken as JArray, schemeRules);
                        requirement.RequiredShiptypeSchemes.Add(schemeRules);
                    }
                }

                var extra = obj["required_extra"] as JObject;
                if (extra != null)
                {
                    requirement.RequiredExtra = new ExpeditionExtraRequirement
                    {
                        Firepower = ReadInt(extra["firepower"]),
                        AA = ReadInt(extra["aa"]),
                        ASW = ReadInt(extra["asw"]),
                        LoS = ReadInt(extra["los"]),
                    };
                }

                result.Add(requirement);
            }

            return result;
        }

        static void ReadRules(JArray array, List<ExpeditionShiptypeRule> target)
        {
            if (array == null)
                return;

            foreach (var token in array)
            {
                var rule = token as JObject;
                if (rule == null)
                    continue;

                var types = new List<int>();
                var typeArray = rule["shiptype"] as JArray;
                if (typeArray != null)
                {
                    foreach (var type in typeArray)
                        types.Add(ReadInt(type));
                }

                target.Add(new ExpeditionShiptypeRule
                {
                    Shiptype = types.ToArray(),
                    Count = ReadInt(rule["count"]),
                });
            }
        }

        static string ReadString(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return string.Empty;
            return token.ToString();
        }

        static int ReadInt(JToken token)
        {
            int value;
            if (token != null && int.TryParse(token.ToString(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out value))
                return value;
            return 0;
        }
    }
}
