using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck
{
    internal static class SlotItemCheckPresentation
    {
        internal static string RequirementStatus(SlotItemCheckRequirementResult result)
        {
            if (result == null)
                return "输入有误";
            if (!result.Valid)
                return string.IsNullOrEmpty(result.Error) ? "输入有误" : result.Error;

            string status;
            switch (result.State)
            {
                case SlotItemCheckRequirementState.Ready:
                    status = "达标";
                    break;
                case SlotItemCheckRequirementState.Strip:
                    status = "需要解除装备";
                    break;
                default:
                    status = "装备不足";
                    break;
            }

            return "未上锁" + result.UnlockedTotal.ToString(CultureInfo.InvariantCulture) +
                "(未装备" + result.UnlockedUnequipped.ToString(CultureInfo.InvariantCulture) +
                "/已装备" + result.UnlockedEquipped.ToString(CultureInfo.InvariantCulture) + ") " +
                status;
        }

        internal static string ChecklistStatus(SlotItemChecklistState state)
        {
            switch (state)
            {
                case SlotItemChecklistState.Ready:
                    return "达标";
                case SlotItemChecklistState.Strip:
                    return "需要解除装备";
                case SlotItemChecklistState.Shortage:
                    return "装备不足";
                case SlotItemChecklistState.Invalid:
                    return "输入有误";
                default:
                    return "未设置要求";
            }
        }

        internal static string RequirementToolTip(SlotItemCheckRequirementResult result)
        {
            if (result == null || !result.Valid)
                return result == null ? string.Empty : result.Error;

            return "目标 " + result.Target.ToString(CultureInfo.InvariantCulture) +
                "；已上锁 " + result.LockedTotal.ToString(CultureInfo.InvariantCulture) +
                "（未装备 " + result.LockedUnequipped.ToString(CultureInfo.InvariantCulture) +
                " / 已装备 " + result.LockedEquipped.ToString(CultureInfo.InvariantCulture) + "）";
        }
    }

    internal static class SlotItemCheckIconFactory
    {
        internal static Func<EquipmentIconType, System.Windows.FrameworkElement> Factory = CreateDefault;

        internal static System.Windows.FrameworkElement Create(EquipmentIconType type)
        {
            return Factory != null ? Factory(type) : null;
        }

        static System.Windows.FrameworkElement CreateDefault(EquipmentIconType type)
        {
            return new Sakuno.KanColle.Amatsukaze.Controls.EquipmentIcon
            {
                Type = type,
                Width = 18,
                Height = 18,
                Margin = new System.Windows.Thickness(0, 0, 3, 0),
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            };
        }
    }
}
