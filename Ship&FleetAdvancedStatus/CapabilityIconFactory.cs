using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Windows;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal static class CapabilityIconFactory
    {
        internal static Func<EquipmentIconType, FrameworkElement> Factory = CreateDefault;

        internal static FrameworkElement Create(EquipmentIconType type)
        {
            return Factory(type);
        }

        static FrameworkElement CreateDefault(EquipmentIconType type)
        {
            // Reuse ING's own EquipmentIcon, so the icons follow the same
            // equipment_icon DataStore data as the rest of the UI (including
            // icons added by EquipmentIconFix).
            return new Sakuno.KanColle.Amatsukaze.Controls.EquipmentIcon
            {
                Type = type,
            };
        }
    }
}
