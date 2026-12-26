using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Embedded ship-class (api_ctype) and country lookup data. The quest
    /// requirement database uses numeric ship classes and short country names
    /// (美/英/...). ING's ShipInfo exposes api_stype but not api_ctype, so the
    /// class lookup is embedded.
    /// </summary>
    internal sealed class QuestShipClassData
    {
        const string ResourceName = "QuestEnhance.QuestShipClasses.json";

        internal static readonly QuestShipClassData Instance = Load();

        readonly Dictionary<int, int> _shipClasses = new Dictionary<int, int>();
        readonly Dictionary<int, string> _classCountries = new Dictionary<int, string>();
        readonly Dictionary<string, List<int>> _countryClasses =
            new Dictionary<string, List<int>>(StringComparer.Ordinal);

        internal int GetShipClass(int shipID)
        {
            int value;
            return _shipClasses.TryGetValue(shipID, out value) ? value : 0;
        }

        internal string GetCountry(int classType)
        {
            string value;
            return _classCountries.TryGetValue(classType, out value) ? value : string.Empty;
        }

        internal IList<int> GetCountryClasses(string token)
        {
            var key = NormalizeCountry(token);
            if (string.IsNullOrEmpty(key))
                return new int[0];

            List<int> classes;
            if (!_countryClasses.TryGetValue(key, out classes))
                return new int[0];

            return classes;
        }

        static string NormalizeCountry(string token)
        {
            if (token == null)
                return string.Empty;

            var text = token.Trim();
            switch (text)
            {
                case "日":
                case "日本":
                    return "日";
                case "美":
                case "美国":
                case "アメリカ":
                    return "美";
                case "英":
                case "英国":
                case "イギリス":
                    return "英";
                case "意":
                case "意大利":
                case "イタリア":
                    return "意";
                case "荷":
                case "荷兰":
                case "オランダ":
                    return "荷";
                case "澳":
                case "澳大利亚":
                case "オーストラリア":
                    return "澳";
                case "瑞":
                case "瑞典":
                case "スウェーデン":
                    return "瑞";
                case "德":
                case "德国":
                case "ドイツ":
                    return "德";
                case "法":
                case "法国":
                case "フランス":
                    return "法";
                case "苏":
                case "苏联":
                case "ロシア":
                    return "苏";
                case "挪":
                case "挪威":
                case "ノルウェー":
                    return "挪";
                default:
                    return text;
            }
        }

        static QuestShipClassData Load()
        {
            var result = new QuestShipClassData();

            try
            {
                var assembly = typeof(QuestShipClassData).Assembly;
                using (var stream = assembly.GetManifestResourceStream(ResourceName))
                {
                    if (stream == null)
                    {
                        QuestEnhanceLog.Write("Embedded quest ship class resource not found: " + ResourceName);
                        return result;
                    }

                    using (var reader = new StreamReader(stream))
                    {
                        var root = JObject.Parse(reader.ReadToEnd());
                        var ships = root["shipClasses"] as JObject;
                        if (ships != null)
                        {
                            foreach (var property in ships.Properties())
                            {
                                int shipID;
                                int classType;
                                if (int.TryParse(property.Name, out shipID) &&
                                    int.TryParse(property.Value.ToString(), out classType))
                                {
                                    result._shipClasses[shipID] = classType;
                                }
                            }
                        }

                        var countries = root["classCountries"] as JObject;
                        if (countries != null)
                        {
                            foreach (var property in countries.Properties())
                            {
                                int classType;
                                if (!int.TryParse(property.Name, out classType))
                                    continue;

                                var country = property.Value.ToString();
                                result._classCountries[classType] = country;

                                List<int> classes;
                                if (!result._countryClasses.TryGetValue(country, out classes))
                                {
                                    classes = new List<int>();
                                    result._countryClasses[country] = classes;
                                }
                                if (!classes.Contains(classType))
                                    classes.Add(classType);
                            }
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Failed to load embedded quest ship class data: " + exception);
            }

            return result;
        }
    }

    internal sealed class QuestShipMasterEntry
    {
        internal int ID;
        internal string Name;
        internal int ShipType;
        internal int ClassType;
        internal int AfterID;
    }

    internal sealed class QuestFleetShip
    {
        internal int ID;
        internal string Name;
        internal int Level;
        internal int ShipType;
        internal int ClassType;
    }

    /// <summary>
    /// Name/class resolution matching Kanxy's QuestRequirementsCheck:
    /// exact ship-name tokens resolve to the exact form, its forward remodel
    /// chain and all forms whose names start with the token. All remodeled
    /// forms of a name are accepted unless the starting form is one of the
    /// reversible-remodel exceptions.
    /// </summary>
    internal sealed class QuestShipCatalogue
    {
        static readonly HashSet<int> ExactOnlyShipIDs = new HashSet<int>
        {
            628, 629, // Fletcher改 Mod.2 / Fletcher Mk.II
            911, 916, // 大和改二 / 大和改二重
            503, 508, // 鈴谷改二 / 鈴谷航改二
        };

        readonly Dictionary<int, QuestShipMasterEntry> _byID;
        readonly List<QuestShipMasterEntry> _ordered;
        readonly Dictionary<string, int> _firstIDByName =
            new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, int[]> _nameCache =
            new Dictionary<string, int[]>(StringComparer.Ordinal);

        internal QuestShipCatalogue(IList<QuestShipMasterEntry> ships)
        {
            _byID = new Dictionary<int, QuestShipMasterEntry>();
            if (ships != null)
            {
                foreach (var ship in ships)
                {
                    if (ship != null && ship.ID > 0 && !_byID.ContainsKey(ship.ID))
                        _byID.Add(ship.ID, ship);
                }
            }

            _ordered = new List<QuestShipMasterEntry>(_byID.Values);
            _ordered.Sort(delegate(QuestShipMasterEntry a, QuestShipMasterEntry b)
            {
                return a.ID.CompareTo(b.ID);
            });

            var previousByNext = new Dictionary<int, int>();
            foreach (var ship in _ordered)
            {
                if (!string.IsNullOrEmpty(ship.Name) && !_firstIDByName.ContainsKey(ship.Name))
                    _firstIDByName[ship.Name] = ship.ID;
                if (ship.AfterID > 0 && !previousByNext.ContainsKey(ship.AfterID))
                    previousByNext[ship.AfterID] = ship.ID;
            }

            // Fill gaps in the embedded class data for new remodeled forms by
            // following the forward remodel chain backwards.
            foreach (var ship in _ordered)
            {
                if (ship.ClassType > 0)
                    continue;

                var currentID = ship.ID;
                for (var i = 0; i < 12; i++)
                {
                    int previousID;
                    if (!previousByNext.TryGetValue(currentID, out previousID))
                        break;

                    QuestShipMasterEntry previous;
                    if (!_byID.TryGetValue(previousID, out previous) || previous.ID == ship.ID)
                        break;
                    if (previous.ClassType > 0)
                    {
                        ship.ClassType = previous.ClassType;
                        break;
                    }
                    currentID = previousID;
                }
            }
        }

        internal static QuestShipCatalogue TryBuildFromGame()
        {
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.MasterInfo == null || game.MasterInfo.Ships == null)
                    return null;

                var ships = game.MasterInfo.Ships;
                if (ships.Count == 0)
                    return null;

                var classData = QuestShipClassData.Instance;
                var entries = new List<QuestShipMasterEntry>();
                foreach (var ship in ships.Values)
                {
                    if (ship == null || ship.ID <= 0 || ship.IsAbyssalShip)
                        continue;

                    var afterID = 0;
                    try
                    {
                        var next = ship.ShipAfterRemodeling;
                        if (next != null)
                            afterID = next.ID;
                    }
                    catch
                    {
                    }

                    entries.Add(new QuestShipMasterEntry
                    {
                        ID = ship.ID,
                        Name = ship.Name ?? string.Empty,
                        ShipType = ship.Type != null ? ship.Type.ID : 0,
                        ClassType = classData.GetShipClass(ship.ID),
                        AfterID = afterID,
                    });
                }

                if (entries.Count == 0)
                    return null;

                return new QuestShipCatalogue(entries);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Failed to build quest ship catalogue: " + exception);
                return null;
            }
        }

        internal int GetClassType(int shipID)
        {
            QuestShipMasterEntry ship;
            return _byID.TryGetValue(shipID, out ship) ? ship.ClassType : 0;
        }

        internal int[] ResolveNameIds(string name)
        {
            if (name == null)
                return new int[0];

            var token = name.Trim();
            if (token.Length == 0)
                return new int[0];

            int[] cached;
            if (_nameCache.TryGetValue(token, out cached))
                return cached;

            int firstID;
            if (!_firstIDByName.TryGetValue(token, out firstID))
            {
                _nameCache[token] = new int[0];
                return new int[0];
            }

            if (ExactOnlyShipIDs.Contains(firstID))
            {
                var exact = new[] { firstID };
                _nameCache[token] = exact;
                return exact;
            }

            var result = new List<int>();
            var seen = new HashSet<int>();
            var currentID = firstID;
            for (var i = 0; i < 12; i++)
            {
                QuestShipMasterEntry current;
                if (!_byID.TryGetValue(currentID, out current) || !seen.Add(currentID))
                    break;

                result.Add(currentID);
                if (current.AfterID <= 0)
                    break;
                currentID = current.AfterID;
            }

            foreach (var ship in _ordered)
            {
                if (ship.Name != null &&
                    ship.Name.StartsWith(token, StringComparison.Ordinal) &&
                    seen.Add(ship.ID))
                {
                    result.Add(ship.ID);
                }
            }

            var ids = result.ToArray();
            _nameCache[token] = ids;
            return ids;
        }
    }
}
