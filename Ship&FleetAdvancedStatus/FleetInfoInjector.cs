using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Views.Game;
using Sakuno.UserInterface.Controls;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Inserts the fleet-level contact/night-scout/AACI/smoke modules into the
    /// FleetDetail header, and appends the two TP values to the total-status
    /// dropdown's content.
    /// </summary>
    internal static class FleetInfoInjector
    {
        const string FleetTotalStatusPresenterTypeName =
            "Sakuno.KanColle.Amatsukaze.Views.Game.FleetTotalStatusPresenter";

        internal static void Process(DependencyObject fleetDetail)
        {
            if (fleetDetail == null)
                return;

            var presenters = new List<DependencyObject>();
            FindElementsOfType(fleetDetail, FleetTotalStatusPresenterTypeName, presenters);

            foreach (var node in presenters)
            {
                var presenter = node as FleetTotalStatusPresenter;
                if (presenter != null)
                    ProcessPresenter(presenter);
            }
        }

        internal static void ProcessPresenter(FleetTotalStatusPresenter presenter)
        {
            if (presenter == null)
                return;

            EnsureHeader(presenter);
            EnsureTransportPowerPanel(presenter);
        }

        static void EnsureHeader(FleetTotalStatusPresenter presenter)
        {
            var stack = VisualTreeHelper.GetParent(presenter) as StackPanel;
            if (stack == null)
                return;

            EnsureHeader(stack);
        }

        internal static void EnsureHeader(StackPanel stack)
        {
            if (stack == null)
                return;

            var speed = FindSpeedTextBlock(stack);
            if (speed == null)
                return;

            var contact = FindDirectChild<FleetContactRateControl>(stack);
            var night = FindDirectChild<FleetNightContactRateControl>(stack);
            var antiAirCutIn = FindDirectChild<FleetAntiAirCutInRateControl>(stack);
            var smoke = FindDirectChild<FleetSmokeRateControl>(stack);

            if (contact == null)
                contact = new FleetContactRateControl();
            if (night == null)
                night = new FleetNightContactRateControl();
            if (antiAirCutIn == null)
                antiAirCutIn = new FleetAntiAirCutInRateControl();
            if (smoke == null)
                smoke = new FleetSmokeRateControl();

            // Match the native header text size. Plain TextBlocks inside the
            // modules receive the application's implicit TextBlock style.
            var fontSize = speed.FontSize;
            contact.FontSize = fontSize;
            night.FontSize = fontSize;
            antiAirCutIn.FontSize = fontSize;
            smoke.FontSize = fontSize;

            if (!IsHeaderOrderCorrect(stack, contact, night, speed, antiAirCutIn, smoke))
            {
                stack.Children.Remove(contact);
                stack.Children.Remove(night);
                stack.Children.Remove(antiAirCutIn);
                stack.Children.Remove(smoke);

                var speedIndex = stack.Children.IndexOf(speed);
                if (speedIndex < 0)
                    return;

                // Insert contact and night scout before the speed text. After
                // those two insertions the speed text is at speedIndex + 2, so
                // the two new modules go immediately after it.
                stack.Children.Insert(speedIndex, contact);
                stack.Children.Insert(speedIndex + 1, night);
                stack.Children.Insert(speedIndex + 3, antiAirCutIn);
                stack.Children.Insert(speedIndex + 4, smoke);
            }

            foreach (UIElement child in stack.Children)
            {
                var refreshable = child as IFleetInfoRefreshable;
                if (refreshable != null)
                    refreshable.Refresh();
            }
        }

        static bool IsHeaderOrderCorrect(
            StackPanel stack,
            FleetContactRateControl contact,
            FleetNightContactRateControl night,
            TextBlock speed,
            FleetAntiAirCutInRateControl antiAirCutIn,
            FleetSmokeRateControl smoke)
        {
            var contactIndex = stack.Children.IndexOf(contact);
            var nightIndex = stack.Children.IndexOf(night);
            var speedIndex = stack.Children.IndexOf(speed);
            var aaciIndex = stack.Children.IndexOf(antiAirCutIn);
            var smokeIndex = stack.Children.IndexOf(smoke);

            return contactIndex >= 0 && nightIndex >= 0 && speedIndex >= 0 &&
                   aaciIndex >= 0 && smokeIndex >= 0 &&
                   contactIndex < nightIndex && nightIndex < speedIndex &&
                   speedIndex < aaciIndex && aaciIndex < smokeIndex;
        }

        static TextBlock FindSpeedTextBlock(StackPanel stack)
        {
            foreach (UIElement child in stack.Children)
            {
                var text = child as TextBlock;
                if (text != null && !(child is IFleetInfoRefreshable))
                    return text;
            }
            return null;
        }

        static void EnsureTransportPowerPanel(FleetTotalStatusPresenter presenter)
        {
            var listBox = presenter.Content as ListBox;
            if (listBox == null)
                listBox = FindDescendant<ListBox>(presenter);
            if (listBox == null)
                return;

            listBox.ApplyTemplate();
            var button = FindDescendant<DropDownButton>(listBox);
            if (button == null)
                return;

            var stack = FindDropDownContentStackPanel(button);
            if (stack == null)
                return;

            var panel = FindDirectChild<FleetTpPanel>(stack);
            if (panel == null)
            {
                panel = new FleetTpPanel();

                var insertIndex = stack.Children.Count;
                for (var i = 0; i < stack.Children.Count; i++)
                {
                    if (stack.Children[i] is TextBlock)
                    {
                        insertIndex = i;
                        break;
                    }
                }

                stack.Children.Insert(insertIndex, panel);
            }

            panel.DataContext = presenter.DataContext ?? listBox.DataContext;
            TextElement.SetFontSize(panel, listBox.FontSize);
            panel.Refresh();
        }

        static StackPanel FindDropDownContentStackPanel(DropDownButton button)
        {
            var border = button.Content as Border;
            if (border == null)
                return null;

            var stack = border.Child as StackPanel;
            if (stack != null)
                return stack;

            return FindDescendant<StackPanel>(border);
        }

        static T FindDirectChild<T>(Panel panel) where T : UIElement
        {
            foreach (UIElement child in panel.Children)
            {
                var match = child as T;
                if (match != null)
                    return match;
            }
            return null;
        }

        static T FindDescendant<T>(DependencyObject node) where T : DependencyObject
        {
            if (node == null)
                return null;

            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                var match = child as T;
                if (match != null)
                    return match;

                var nested = FindDescendant<T>(child);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        static void FindElementsOfType(
            DependencyObject node,
            string typeName,
            List<DependencyObject> results)
        {
            if (node == null)
                return;

            var element = node as FrameworkElement;
            if (element != null && element.GetType().FullName == typeName)
            {
                results.Add(node);
                return;
            }

            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
                FindElementsOfType(VisualTreeHelper.GetChild(node, i), typeName, results);
        }
    }
}
