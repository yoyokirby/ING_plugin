using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Creates the compact table-like tooltip content used for anti-air
    /// cut-in and smoke information.
    /// </summary>
    internal static class CapabilityTableFactory
    {
        const double CellMargin = 6;
        const double TooltipVerticalMargin = 1;
        const double MenuVerticalMargin = 4;

        internal static UIElement BuildSingleShipAntiAirCutInTable(IList<int> ids)
        {
            var sorted = new List<int>();
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    if (id > 0)
                        sorted.Add(id);
                }
            }

            sorted.Sort(CompareCutInIds);

            var grid = new Grid();
            AddColumn(grid);
            AddColumn(grid);
            AddColumn(grid);
            AddRow(grid);

            AddCell(grid, 0, 0, "类型", true, false, TooltipVerticalMargin);
            AddCell(grid, 0, 1, "固定", true, true, TooltipVerticalMargin);
            AddCell(grid, 0, 2, "变动", true, true, TooltipVerticalMargin);

            foreach (var id in sorted)
            {
                AntiAirCutInDefinition definition;
                if (!AntiAirCutInDefinitions.TryGet(id, out definition))
                    continue;

                AddRow(grid);
                var row = grid.RowDefinitions.Count - 1;

                AddCell(grid, row, 0, AntiAirCutInDefinitions.FormatType(id), false, false, TooltipVerticalMargin);
                AddCell(grid, row, 1, definition.Fixed.ToString(CultureInfo.InvariantCulture), false, true, TooltipVerticalMargin);
                AddCell(grid, row, 2, FormatVariable(definition.RateCorr), false, true, TooltipVerticalMargin);
            }

            return Wrap(grid);
        }

        internal static UIElement BuildFleetAntiAirCutInTable(FleetAntiAirCutInResult result)
        {
            var grid = new Grid();
            for (var i = 0; i < 5; i++)
                AddColumn(grid);
            AddRow(grid);

            AddCell(grid, 0, 0, "发动舰", true, false, MenuVerticalMargin);
            AddCell(grid, 0, 1, "类别", true, false, MenuVerticalMargin);
            AddCell(grid, 0, 2, "固定", true, true, MenuVerticalMargin);
            AddCell(grid, 0, 3, "变动", true, true, MenuVerticalMargin);
            AddCell(grid, 0, 4, "发动率", true, true, MenuVerticalMargin);

            if (result != null && result.Rows != null)
            {
                foreach (var item in result.Rows)
                {
                    AddRow(grid);
                    var row = grid.RowDefinitions.Count - 1;

                    AddCell(grid, row, 0, item.ShipName ?? string.Empty, false, false, MenuVerticalMargin);
                    AddCell(grid, row, 1, AntiAirCutInDefinitions.FormatType(item.CutInID), false, false, MenuVerticalMargin);
                    AddCell(grid, row, 2, item.Fixed.ToString(CultureInfo.InvariantCulture), false, true, MenuVerticalMargin);
                    AddCell(grid, row, 3, FormatVariable(item.Variable), false, true, MenuVerticalMargin);
                    AddCell(grid, row, 4, FormatRate(item.RatePercent), false, true, MenuVerticalMargin);
                }
            }

            return Wrap(grid);
        }

        internal static UIElement BuildSmokeTable(FleetSmokeResult result)
        {
            var grid = new Grid();
            AddColumn(grid);
            AddColumn(grid);
            AddRow(grid);

            AddCell(grid, 0, 0, "烟幕层", true, false, MenuVerticalMargin);
            AddCell(grid, 0, 1, "发动率", true, true, MenuVerticalMargin);

            for (var i = 0; i < 3; i++)
            {
                AddRow(grid);
                var row = grid.RowDefinitions.Count - 1;
                AddCell(grid, row, 0, (i + 1).ToString(CultureInfo.InvariantCulture) + "层", false, false, MenuVerticalMargin);
                var rate = result != null && result.LayerRatePercents != null && i < result.LayerRatePercents.Length
                    ? result.LayerRatePercents[i]
                    : 0;
                AddCell(grid, row, 1, FormatRate(rate), false, true, MenuVerticalMargin);
            }

            return Wrap(grid);
        }

        internal static UIElement BuildNightScoutTable(FleetNightContactResult result)
        {
            var grid = new Grid();
            AddColumn(grid);
            AddColumn(grid);
            AddRow(grid);

            AddCell(grid, 0, 0, "舰船", true, false, MenuVerticalMargin);
            AddCell(grid, 0, 1, "夜侦率", true, true, MenuVerticalMargin);

            if (result != null && result.ShipRates != null)
            {
                foreach (var item in result.ShipRates)
                {
                    AddRow(grid);
                    var row = grid.RowDefinitions.Count - 1;
                    AddCell(grid, row, 0, item.ShipName ?? string.Empty, false, false, MenuVerticalMargin);
                    AddCell(grid, row, 1, FormatRate(item.RatePercent), false, true, MenuVerticalMargin);
                }
            }

            return Wrap(grid);
        }

        internal static string FormatRate(double value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        internal static string FormatVariable(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        static int CompareCutInIds(int a, int b)
        {
            var priority = AntiAirCutInDefinitions.GetPriorityIndex(a)
                .CompareTo(AntiAirCutInDefinitions.GetPriorityIndex(b));
            if (priority != 0)
                return priority;
            return a.CompareTo(b);
        }

        static void AddColumn(Grid grid)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        static void AddRow(Grid grid)
        {
            grid.RowDefinitions.Add(new RowDefinition());
        }

        static void AddCell(
            Grid grid,
            int row,
            int column,
            string text,
            bool header,
            bool rightAligned,
            double verticalMargin)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                Margin = new Thickness(CellMargin, verticalMargin, CellMargin, verticalMargin),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = rightAligned ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                TextAlignment = rightAligned ? TextAlignment.Right : TextAlignment.Left,
            };
            if (header)
                textBlock.FontWeight = FontWeights.SemiBold;

            Grid.SetRow(textBlock, row);
            Grid.SetColumn(textBlock, column);
            grid.Children.Add(textBlock);
        }

        static UIElement Wrap(Grid grid)
        {
            return new Border
            {
                Padding = new Thickness(2),
                Child = grid,
            };
        }
    }
}
