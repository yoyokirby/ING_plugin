using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix
{
    /// <summary>
    /// Merges an icon pack into the JSON stored under DataStore's
    /// "equipment_icon" item.
    ///
    /// Merge order:
    ///   1. existing ING data (preserved)
    ///   2. embedded base pack (only fills keys that do not exist)
    ///   3. optional extra JSON pack (overrides)
    ///   4. SVG-derived templates (overrides)
    /// </summary>
    public static class IconPackMerger
    {
        public static JObject Merge(
            JObject current,
            JObject basePack,
            JObject extraPack,
            IDictionary<int, string> svgTemplates,
            IList<string> messages)
        {
            var result = current == null ? new JObject() : (JObject)current.DeepClone();

            var typeObject = EnsureObject(result, "type", messages);
            var sharedObject = EnsureObject(result, "shared", messages);

            int baseTypesAdded = 0, baseSharedAdded = 0;
            int extraTypes = 0, extraShared = 0;
            int svgTypes = 0;

            if (basePack != null)
            {
                var baseTypes = basePack["type"] as JObject;
                if (baseTypes != null)
                {
                    foreach (var property in baseTypes.Properties())
                    {
                        if (!IsValidTypeEntry(property))
                        {
                            AddWarning(messages, "base pack type '" + property.Name + "' was skipped (key/value must be numeric id -> XAML string).");
                            continue;
                        }

                        if (typeObject.Property(property.Name) == null)
                        {
                            typeObject.Add(property.Name, property.Value.DeepClone());
                            baseTypesAdded++;
                        }
                    }
                }

                var baseShared = basePack["shared"] as JObject;
                if (baseShared != null)
                {
                    foreach (var property in baseShared.Properties())
                    {
                        if (!IsStringValue(property))
                        {
                            AddWarning(messages, "base pack shared resource '" + property.Name + "' was skipped (value must be a string).");
                            continue;
                        }

                        if (sharedObject.Property(property.Name) == null)
                        {
                            sharedObject.Add(property.Name, property.Value.DeepClone());
                            baseSharedAdded++;
                        }
                    }
                }
            }

            if (extraPack != null)
            {
                var extraTypesObject = extraPack["type"] as JObject;
                if (extraTypesObject != null)
                {
                    foreach (var property in extraTypesObject.Properties())
                    {
                        if (!IsValidTypeEntry(property))
                        {
                            AddWarning(messages, "extra JSON type '" + property.Name + "' was skipped (key/value must be numeric id -> XAML string).");
                            continue;
                        }

                        typeObject[property.Name] = property.Value.DeepClone();
                        extraTypes++;
                    }
                }

                var extraSharedObject = extraPack["shared"] as JObject;
                if (extraSharedObject != null)
                {
                    foreach (var property in extraSharedObject.Properties())
                    {
                        if (!IsStringValue(property))
                        {
                            AddWarning(messages, "extra JSON shared resource '" + property.Name + "' was skipped (value must be a string).");
                            continue;
                        }

                        sharedObject[property.Name] = property.Value.DeepClone();
                        extraShared++;
                    }
                }
            }

            if (svgTemplates != null)
            {
                foreach (var pair in svgTemplates)
                {
                    typeObject[pair.Key.ToString(CultureInfo.InvariantCulture)] = pair.Value;
                    svgTypes++;
                }
            }

            if (messages != null)
            {
                messages.Add(string.Format(
                    "base: +{0} types, +{1} shared; extra JSON: {2} types, {3} shared; SVG: {4} types",
                    baseTypesAdded, baseSharedAdded, extraTypes, extraShared, svgTypes));
            }

            return result;
        }

        static bool IsValidTypeEntry(JProperty property)
        {
            int id;
            return int.TryParse(property.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) &&
                   id >= 0 && IsStringValue(property);
        }

        static bool IsStringValue(JProperty property)
        {
            return property.Value.Type == JTokenType.String;
        }

        static void AddWarning(IList<string> messages, string message)
        {
            if (messages != null)
                messages.Add(message);
        }

        static JObject EnsureObject(JObject root, string name, IList<string> messages)
        {
            var value = root[name] as JObject;
            if (value != null)
                return value;

            if (root[name] != null && messages != null)
                messages.Add("DataStore JSON had a non-object '" + name + "' value; it was replaced.");

            value = new JObject();
            root[name] = value;
            return value;
        }
    }
}
