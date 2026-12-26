using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus;
using Sakuno.KanColle.Amatsukaze.Views.Game;
using Sakuno.UserInterface.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ShipAndFleetAdvancedStatusTests
{
    internal sealed class Program
    {
        [ImportMany]
        public IEnumerable<Lazy<IPlugin, IPluginMetadata>> Plugins { get; set; }

        [ImportMany]
        public IEnumerable<Lazy<IToolPane, IPluginMetadata>> ToolPanes { get; set; }

        static int _failures;

        static readonly CapabilityEquipment Sonar = Gear(46, 14, 18, 0, 8, 0, 0);
        static readonly CapabilityEquipment DepthCharge = Gear(226, 15, 17, 0, 6, 0, 0);

        static readonly CapabilityEquipment Kokaku = Gear(10, 4, 16, 4, 0, 0, 0);
        static readonly CapabilityEquipment SpKokaku = Gear(122, 1, 16, 10, 0, 0, 0);
        static readonly CapabilityEquipment KokakuHouka = Gear(71, 4, 16, 7, 0, 0, 0);
        static readonly CapabilityEquipment Kokaku8cmZosetsu = Gear(220, 4, 16, 7, 0, 0, 0);
        static readonly CapabilityEquipment Kokaku10cmZosetsu = Gear(275, 4, 16, 9, 0, 0, 0);
        static readonly CapabilityEquipment AkizukiGun = Gear(533, 1, 16, 11, 0, 0, 0);
        static readonly CapabilityEquipment Kokaku10cmKai = Gear(553, 1, 16, 7, 0, 0, 0);
        static readonly CapabilityEquipment Syuchu10cm = Gear(464, 4, 16, 12, 0, 0, 0);
        static readonly CapabilityEquipment Mk30 = Gear(284, 1, 16, 6, 0, 0, 0);
        static readonly CapabilityEquipment Mk30Kai = Gear(313, 1, 16, 7, 0, 0, 0);
        static readonly CapabilityEquipment Mk30KaiGfcs = Gear(308, 1, 16, 11, 0, 0, 0);
        static readonly CapabilityEquipment AtlantaGun = Gear(362, 2, 16, 11, 0, 0, 0);
        static readonly CapabilityEquipment AtlantaGfcsGun = Gear(363, 2, 16, 14, 0, 0, 0);
        static readonly CapabilityEquipment CKai3H = Gear(529, 1, 1, 5, 0, 0, 0);
        static readonly CapabilityEquipment BigGun = Gear(8, 3, 3, 4, 0, 0, 0);
        static readonly CapabilityEquipment Mk1Fcr = Gear(300, 3, 3, 7, 0, 0, 0);
        static readonly CapabilityEquipment HarunaGun = Gear(502, 3, 3, 6, 0, 0, 0);
        static readonly CapabilityEquipment HarunaGunKai4 = Gear(503, 3, 3, 5, 0, 0, 0);
        static readonly CapabilityEquipment Kiju = Gear(39, 21, 15, 5, 0, 0, 0);
        static readonly CapabilityEquipment KijuWeak = Gear(37, 21, 15, 2, 0, 0, 0);
        static readonly CapabilityEquipment KijuAA3 = Gear(38, 21, 15, 3, 0, 0, 0);
        static readonly CapabilityEquipment KijuAA4 = Gear(49, 21, 15, 4, 0, 0, 0);
        static readonly CapabilityEquipment KijuAA6 = Gear(40, 21, 15, 6, 0, 0, 0);
        static readonly CapabilityEquipment SpKiju = Gear(131, 21, 15, 9, 0, 0, 0);
        static readonly CapabilityEquipment KijuZobi = Gear(505, 21, 15, 7, 0, 0, 0);
        static readonly CapabilityEquipment Pompom = Gear(191, 21, 15, 10, 0, 0, 0);
        static readonly CapabilityEquipment UpRocket = Gear(301, 21, 15, 7, 0, 0, 0);
        static readonly CapabilityEquipment HunshinKai2 = Gear(274, 21, 15, 8, 0, 0, 0);
        static readonly CapabilityEquipment Radar13 = Gear(27, 12, 11, 2, 0, 0, 0);
        static readonly CapabilityEquipment Radar21 = Gear(30, 13, 11, 4, 0, 0, 0);
        static readonly CapabilityEquipment SurfaceRadar = Gear(28, 12, 11, 0, 0, 0, 0);
        static readonly CapabilityEquipment YamatoRadar = Gear(142, 13, 11, 8, 0, 0, 0);
        static readonly CapabilityEquipment YamatoRadarKai = Gear(460, 13, 11, 8, 0, 0, 0);
        static readonly CapabilityEquipment GfcsMk37 = Gear(307, 12, 11, 7, 0, 0, 0);
        static readonly CapabilityEquipment Sanshiki = Gear(35, 18, 12, 5, 0, 0, 0);
        static readonly CapabilityEquipment Kosha94 = Gear(121, 36, 30, 3, 0, 0, 0);

        [STAThread]
        static void Main()
        {
            Run("MefExportsAndMetadata", MefExportsAndMetadata);
            Run("DisplaySwitchPageDefaults", DisplaySwitchPageDefaults);
            Run("AppliesDisplayItemSwitches", AppliesDisplayItemSwitches);
            Run("LoadsEmbeddedShipMaster", LoadsEmbeddedShipMaster);
            Run("DetectsGenericAntiAirCutIns", DetectsGenericAntiAirCutIns);
            Run("DetectsAkizukiAntiAirCutIns", DetectsAkizukiAntiAirCutIns);
            Run("DetectsShipSpecificAntiAirCutIns", DetectsShipSpecificAntiAirCutIns);
            Run("DetectsAdditionalAntiAirRules", DetectsAdditionalAntiAirRules);
            Run("LoadsAntiAirCutInDefinitions", LoadsAntiAirCutInDefinitions);
            Run("CalculatesContactRates", CalculatesContactRates);
            Run("CalculatesNightContactRate", CalculatesNightContactRate);
            Run("InjectsRangeModuleBetweenConditionAndFuel", InjectsRangeModuleBetweenConditionAndFuel);
            Run("KeepsRangeFontStableWhenConditionShrinks", KeepsRangeFontStableWhenConditionShrinks);
            Run("CalculatesHiddenRangeBonuses", CalculatesHiddenRangeBonuses);
            Run("CalculatesSmokeRates", CalculatesSmokeRates);
            Run("CalculatesTransportPower", CalculatesTransportPower);
            Run("CalculatesFleetAntiAirCutInRates", CalculatesFleetAntiAirCutInRates);
            Run("DetectsOpeningAswBasics", DetectsOpeningAswBasics);
            Run("DetectsOpeningAswLightCarrierAndSpecialShips", DetectsOpeningAswLightCarrierAndSpecialShips);
            Run("CalculatesRocketBarrageRate", CalculatesRocketBarrageRate);
            Run("OrdersCapabilitiesBottomToTop", OrdersCapabilitiesBottomToTop);
            Run("BuildsIconLayouts", BuildsIconLayouts);
            Run("InjectsCapacityColumnBetweenNameAndLevel", InjectsCapacityColumnBetweenNameAndLevel);
            Run("LoadedFleetRowsAreInjectedImmediately", LoadedFleetRowsAreInjectedImmediately);
            Run("InjectsFleetHeaderModulesInOrder", InjectsFleetHeaderModulesInOrder);
            Run("AppliesNativeMenuForeground", AppliesNativeMenuForeground);
            Run("InjectsTransportPowerIntoTotalStatusDropdown", InjectsTransportPowerIntoTotalStatusDropdown);
            Run("BuildsCapabilityTables", BuildsCapabilityTables);
            Run("PresenterLoadInjectsFleetHeader", PresenterLoadInjectsFleetHeader);

            Console.WriteLine("failures=" + _failures);
            Environment.ExitCode = _failures == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception exception)
            {
                _failures++;
                Console.WriteLine("FAIL " + name + ": " + exception);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        static void AssertIds(IList<int> actual, int[] expected, string label)
        {
            var expectedText = string.Join(",", expected.Select(v => v.ToString()).ToArray());
            var actualText = string.Join(",", actual.Select(v => v.ToString()).ToArray());
            Assert(expectedText == actualText,
                label + ": expected [" + expectedText + "], got [" + actualText + "]");
        }

        static void AssertApproximately(double actual, double expected, string label)
        {
            Assert(Math.Abs(actual - expected) < 0.0000001,
                label + ": expected " + expected + ", got " + actual);
        }

        static CapabilityEquipment Gear(
            int id,
            int type,
            int icon,
            int antiAir,
            int asw,
            int diveBomber,
            int remodel)
        {
            return new CapabilityEquipment
            {
                ID = id,
                Type = type,
                Icon = icon,
                AntiAir = antiAir,
                ASW = asw,
                DiveBomberAttack = diveBomber,
                Remodel = remodel,
            };
        }

        static CapabilityShip FromMaster(int id)
        {
            ShipMasterEntry entry;
            Assert(ShipMasterData.TryGet(id, out entry), "Ship " + id + " is missing from ship_master.json.");
            return new CapabilityShip
            {
                ID = entry.ID,
                Name = entry.Name,
                Type = entry.Type,
                Type2 = entry.Type2,
                Version = entry.Version,
                MinAsw = entry.MinAsw,
                MaxAsw = entry.MaxAsw,
                AntiAir = entry.AntiAir,
            };
        }

        static CapabilityEquipment PlaneGear(
            int id,
            int type,
            int icon,
            int scout,
            int accuracy,
            int remodel)
        {
            return new CapabilityEquipment
            {
                ID = id,
                Type = type,
                Icon = icon,
                Scout = scout,
                Accuracy = accuracy,
                IsPlane = true,
                Remodel = remodel,
            };
        }

        static CapabilityShip MakeShip(
            int id,
            int type,
            int type2,
            int version,
            string name,
            int minAsw,
            int antiAir)
        {
            return new CapabilityShip
            {
                ID = id,
                Name = name,
                Type = type,
                Type2 = type2,
                Version = version,
                MinAsw = minAsw,
                AntiAir = antiAir,
            };
        }

        static void Add(CapabilityShip ship, CapabilityEquipment gear, int fullSlot)
        {
            ship.Slots.Add(new CapabilitySlot
            {
                Equipment = gear,
                FullSlot = fullSlot,
            });
        }

        static IList<int> CutIns(int shipId, params CapabilityEquipment[] equipment)
        {
            var ship = FromMaster(shipId);
            if (equipment != null)
            {
                foreach (var item in equipment)
                    Add(ship, item, 0);
            }
            return AntiAirCutInDetector.GetAvailableIds(ship);
        }

        static void MefExportsAndMetadata()
        {
            var catalog = new AssemblyCatalog(typeof(ShipAndFleetAdvancedStatusPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var host = new Program();
                container.ComposeParts(host);

                var plugin = host.Plugins.FirstOrDefault();
                Assert(plugin != null, "MEF did not export IPlugin.");
                Assert(
                    plugin.Metadata.Name == "Ship&FleetAdvancedStatus" &&
                    plugin.Metadata.Version == "1.3.1" &&
                    plugin.Metadata.Guid == "8B947EE1-3496-4925-9CCD-74A5C8F9E47F",
                    "Unexpected IPlugin metadata.");

                var toolPane = host.ToolPanes.FirstOrDefault();
                Assert(toolPane != null, "MEF did not export an IToolPane.");
                Assert(toolPane.Metadata.Name == "Ship&FleetAdvancedStatus",
                    "Unexpected IToolPane metadata.");
                Assert(toolPane.Value.Name == "更多参数", "Unexpected Tools button label.");
                Assert(toolPane.Value.View != null, "The Tools page view is missing.");
            }
        }

        static void DisplaySwitchPageDefaults()
        {
            var page = new ShipAndFleetAdvancedStatusToolPane();
            var checkBoxes = new List<CheckBox>();
            CollectCheckBoxes(page, checkBoxes);

            Assert(ShipAndFleetAdvancedStatusSettings.AllItems.Length == 10,
                "The plugin should expose ten display switches.");
            Assert(checkBoxes.Count == ShipAndFleetAdvancedStatusSettings.AllItems.Length,
                "The Tools page is missing display switches: " + checkBoxes.Count);

            for (var i = 0; i < checkBoxes.Count; i++)
            {
                Assert(checkBoxes[i].IsChecked == true,
                    "Every display switch should default to on: " + checkBoxes[i].Content);
            }

            for (var i = 0; i < ShipAndFleetAdvancedStatusSettings.AllItems.Length; i++)
            {
                var label = ShipAndFleetAdvancedStatusSettings.GetDisplayName(ShipAndFleetAdvancedStatusSettings.AllItems[i]);
                Assert(checkBoxes.Any(v => string.Equals(v.Content as string, label, StringComparison.Ordinal)),
                    "Missing display switch: " + label);
            }
        }

        static void AppliesDisplayItemSwitches()
        {
            var settings = ShipAndFleetAdvancedStatusSettings.Instance;
            var original = new Dictionary<ShipCapabilityDisplayItem, bool>();
            for (var i = 0; i < ShipAndFleetAdvancedStatusSettings.AllItems.Length; i++)
                original[ShipAndFleetAdvancedStatusSettings.AllItems[i]] = settings.IsEnabled(ShipAndFleetAdvancedStatusSettings.AllItems[i]);

            try
            {
                var result = new ShipCapabilityResult
                {
                    CanOpeningAsw = true,
                    AntiAirCutInIds = new List<int> { 7 },
                    RocketBarrageRate = 10.0,
                };

                settings.SetEnabled(ShipCapabilityDisplayItem.OpeningAsw, false);
                var kinds = ShipCapabilityArea.GetEnabledKinds(result);
                Assert(kinds.Count == 2 && !kinds.Contains(ShipCapabilityKind.OpeningAsw),
                    "Disabling opening ASW did not filter the capability icons.");
                settings.SetEnabled(ShipCapabilityDisplayItem.OpeningAsw, true);

                var rangeGrid = CreateRangeGrid();
                var condition = rangeGrid.Children.OfType<TextBlock>().First(v => v.Name == "Condition");
                settings.SetEnabled(ShipCapabilityDisplayItem.Range, false);
                FleetCapabilityController.EnsureRangeModule(rangeGrid);
                var range = rangeGrid.Children.OfType<TextBlock>()
                    .First(v => object.Equals(v.Tag, FleetCapabilityController.RangeModuleTag));
                Assert(range.Visibility == Visibility.Collapsed, "Disabled range should be hidden.");
                var disabledRangeDefinition = rangeGrid.ColumnDefinitions[Grid.GetColumn(range)];
                Assert(disabledRangeDefinition.Width.Value == 0 &&
                       string.IsNullOrEmpty(disabledRangeDefinition.SharedSizeGroup),
                    "Disabled range should not reserve a column.");
                Assert(rangeGrid.ColumnDefinitions[Grid.GetColumn(condition)].Width.Value == 30,
                    "Disabled range should keep the original condition width.");
                settings.SetEnabled(ShipCapabilityDisplayItem.Range, true);
                FleetCapabilityController.EnsureRangeModule(rangeGrid);
                Assert(range.Visibility == Visibility.Visible, "Re-enabled range should be visible.");
                var enabledRangeDefinition = rangeGrid.ColumnDefinitions[Grid.GetColumn(range)];
                Assert(enabledRangeDefinition.Width.IsAuto &&
                       !string.IsNullOrEmpty(enabledRangeDefinition.SharedSizeGroup),
                    "Re-enabled range should auto-size in a shared column.");
                Assert(rangeGrid.ColumnDefinitions[Grid.GetColumn(condition)].Width.Value == 30,
                    "The condition column must keep the native 30 DIP width.");

                settings.SetEnabled(ShipCapabilityDisplayItem.ContactRate, false);
                var contact = new FleetContactRateControl();
                contact.Refresh();
                Assert(contact.Visibility == Visibility.Collapsed, "Disabled contact module should be hidden.");
                settings.SetEnabled(ShipCapabilityDisplayItem.ContactRate, true);
                contact.Refresh();
                Assert(contact.Visibility == Visibility.Visible, "Re-enabled contact module should be visible.");

                settings.SetEnabled(ShipCapabilityDisplayItem.TransportPower, false);
                settings.SetEnabled(ShipCapabilityDisplayItem.TransportPowerVehicle, false);
                var tp = new FleetTpPanel();
                tp.Refresh();
                var tpRows = tp.Children.OfType<Border>().ToArray();
                Assert(tpRows.Length == 2 && tpRows.All(v => v.Visibility == Visibility.Collapsed) &&
                       tp.Visibility == Visibility.Collapsed,
                    "Disabled TP rows should be hidden.");
                settings.SetEnabled(ShipCapabilityDisplayItem.TransportPower, true);
                tp.Refresh();
                Assert(tpRows[0].Visibility == Visibility.Visible &&
                       tpRows[1].Visibility == Visibility.Collapsed &&
                       tp.Visibility == Visibility.Visible,
                    "Only the enabled TP row should remain visible.");

                settings.SetEnabled(ShipCapabilityDisplayItem.OpeningAsw, false);
                settings.SetEnabled(ShipCapabilityDisplayItem.AntiAirCutIn, false);
                settings.SetEnabled(ShipCapabilityDisplayItem.RocketBarrage, false);
                var areaGrid = new Grid();
                for (var i = 0; i < 8; i++)
                    areaGrid.ColumnDefinitions.Add(new ColumnDefinition());
                ShipCapabilityArea area;
                FleetCapabilityController.InjectRow(areaGrid, out area);
                Assert(area.Visibility == Visibility.Collapsed &&
                       areaGrid.ColumnDefinitions[Grid.GetColumn(area)].Width.Value == 0,
                    "All capability icons disabled should hide the reserved icon column.");

                settings.SetEnabled(ShipCapabilityDisplayItem.OpeningAsw, true);
                settings.SetEnabled(ShipCapabilityDisplayItem.AntiAirCutIn, true);
                settings.SetEnabled(ShipCapabilityDisplayItem.RocketBarrage, true);
                FleetCapabilityController.ApplyCapabilityAreaVisibility(areaGrid, area);
                Assert(area.Visibility == Visibility.Visible &&
                       areaGrid.ColumnDefinitions[Grid.GetColumn(area)].Width.Value == 20,
                    "Re-enabled capability icons should restore the reserved icon column.");
            }
            finally
            {
                for (var i = 0; i < ShipAndFleetAdvancedStatusSettings.AllItems.Length; i++)
                {
                    var item = ShipAndFleetAdvancedStatusSettings.AllItems[i];
                    settings.SetEnabled(item, original[item]);
                }
            }
        }

        static Grid CreateRangeGrid()
        {
            var grid = new Grid();
            for (var i = 0; i < 8; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions[0].SharedSizeGroup = "ShipName";
            grid.ColumnDefinitions[1].SharedSizeGroup = "ShipLevel";
            grid.ColumnDefinitions[4].Width = new GridLength(30);
            TextElement.SetFontSize(grid, 14.0);

            var condition = new TextBlock
            {
                Name = "Condition",
                Text = "56",
                FontSize = 14,
                Margin = new Thickness(3, 0, 0, 0),
                TextAlignment = TextAlignment.Center,
            };
            Grid.SetColumn(condition, 4);
            Grid.SetRowSpan(condition, 2);
            grid.Children.Add(condition);
            return grid;
        }

        static void CollectCheckBoxes(DependencyObject root, IList<CheckBox> results)
        {
            if (root == null)
                return;

            var checkBox = root as CheckBox;
            if (checkBox != null)
            {
                results.Add(checkBox);
                return;
            }

            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null)
                    CollectCheckBoxes(dependencyObject, results);
            }
        }

        static void LoadsEmbeddedShipMaster()
        {
            Assert(ShipMasterData.Count > 800, "Unexpected ship master entry count: " + ShipMasterData.Count);

            ShipMasterEntry akizuki;
            Assert(ShipMasterData.TryGet(421, out akizuki), "Akizuki (421) should be present.");
            Assert(akizuki.Type == 2 && akizuki.Type2 == 54 && akizuki.Version == 0,
                "Unexpected Akizuki master data.");

            ShipMasterEntry kitakami;
            Assert(ShipMasterData.TryGet(1071, out kitakami), "Kitakami Kai 3 (1071) should be present.");
            Assert(kitakami.Type == 4 && kitakami.Type2 == 4 && kitakami.Version == 3,
                "Unexpected Kitakami Kai 3 master data.");

            ShipMasterEntry missing;
            Assert(!ShipMasterData.TryGet(999999, out missing), "An unknown ship id must not resolve.");
            Assert(!string.IsNullOrEmpty(ShipMasterData.DataRevision),
                "The embedded data revision should be recorded.");
        }

        static void DetectsGenericAntiAirCutIns()
        {
            AssertIds(CutIns(1), new int[0], "No equipment");
            AssertIds(CutIns(1, BigGun, Sanshiki, Kosha94), new[] { 6 }, "6 only");
            AssertIds(CutIns(1, BigGun, Sanshiki, Kosha94, Radar13), new[] { 4, 6 }, "4 and 6");
            AssertIds(CutIns(1, Kokaku, Kosha94, Radar13), new[] { 7, 9 }, "7 and 9");
            AssertIds(CutIns(1, SpKiju, Kiju, Radar13), new[] { 12 }, "12");
            AssertIds(CutIns(488, Kokaku, Radar13), new[] { 21 }, "extra slot / Yura 21");
        }

        static void DetectsAkizukiAntiAirCutIns()
        {
            AssertIds(CutIns(421, Kokaku, Kokaku, Radar13), new[] { 1, 2, 3 }, "Akizuki 1/2/3");
            AssertIds(CutIns(421, Kokaku, SurfaceRadar), new int[0], "surface radar is not an AA radar");
            AssertIds(CutIns(421, SpKokaku, SpKokaku, Kosha94, Radar13), new[] { 1, 2, 3, 9 },
                "Akizuki special high-angle guns");
            AssertIds(CutIns(330, AkizukiGun, AkizukiGun, Radar21), new[] { 1, 2, 3, 48 },
                "Akizuki Kai (version >= 1) 48");
            AssertIds(CutIns(421, AkizukiGun, AkizukiGun, Radar21), new[] { 1, 2, 3 },
                "Akizuki (version 0) must not gain 48");
            AssertIds(CutIns(421, Kokaku10cmKai, Kokaku10cmKai, Kosha94), new[] { 3, 9, 52 },
                "Akizuki 52");
        }

        static void DetectsShipSpecificAntiAirCutIns()
        {
            AssertIds(CutIns(428, Kokaku, SpKiju, Radar13), new[] { 10, 11 }, "Maya 10/11");
            AssertIds(CutIns(428, SpKokaku, SpKiju, Radar13), new[] { 8, 10, 11 }, "Maya 8/10/11");

            AssertIds(
                CutIns(911, YamatoRadar, Syuchu10cm, Syuchu10cm, SpKiju),
                new[] { 5, 8, 13, 42, 43, 44, 45 },
                "Yamato 42-45");

            AssertIds(CutIns(1040, Kokaku, Radar13), new[] { 2, 21 }, "Fubuki Kai 3 Go 2/21");
            AssertIds(
                CutIns(1040, Mk30KaiGfcs, Mk30KaiGfcs, Radar21),
                new[] { 2, 5, 8, 21, 34, 49 },
                "Fubuki Kai 3 Go 34/49");
            AssertIds(
                CutIns(1040, AkizukiGun, AkizukiGun, Radar21),
                new[] { 2, 5, 8, 21, 48, 49 },
                "Fubuki Kai 3 Go 48/49");

            AssertIds(CutIns(149, UpRocket, Pompom), new[] { 32 }, "Kongou Kai 2 type32");
            AssertIds(CutIns(209, UpRocket, Pompom), new int[0], "Kongou Kai (version 1) no type32");
        }

        static void DetectsAdditionalAntiAirRules()
        {
            AssertIds(CutIns(141, Kokaku, Kiju, Radar13), new[] { 14, 15 }, "Isuzu 14/15");
            AssertIds(CutIns(141, Kokaku, SpKiju), new[] { 15 }, "Isuzu 15 without radar");

            AssertIds(CutIns(321, HunshinKai2, Radar13, KokakuHouka), new[] { 27 }, "Ooyodo 27 (Houka)");
            AssertIds(CutIns(321, HunshinKai2, Radar13, Kokaku8cmZosetsu), new[] { 27 }, "Ooyodo 27 (8cm)");
            AssertIds(CutIns(321, HunshinKai2, Radar13, Kokaku10cmZosetsu), new[] { 8, 27 },
                "Ooyodo 8/27 (10cm)");
            AssertIds(CutIns(321, HunshinKai2, Radar13, Kokaku), new int[0], "Ooyodo no 27 with normal gun");

            AssertIds(CutIns(562, Mk30KaiGfcs, Mk30KaiGfcs), new[] { 34 }, "Fletcher 34");
            AssertIds(CutIns(562, Mk30, Mk30Kai, GfcsMk37), new[] { 36 }, "Fletcher 36");
            AssertIds(CutIns(562, Mk30Kai, Mk30Kai), new[] { 37 }, "Fletcher 37");

            AssertIds(CutIns(597, AtlantaGfcsGun, AtlantaGfcsGun), new[] { 38, 41 }, "Atlanta 38/41");
            AssertIds(
                CutIns(597, AtlantaGfcsGun, AtlantaGun, GfcsMk37),
                new[] { 5, 8, 39, 40, 41 },
                "Atlanta 5/8/39/40/41");
        }

        static void LoadsAntiAirCutInDefinitions()
        {
            Assert(AntiAirCutInDefinitions.All.Count == 54,
                "The AACI definition table should contain 53 types plus the no-cut-in row.");

            for (var id = 1; id <= 53; id++)
            {
                AntiAirCutInDefinition definition;
                Assert(AntiAirCutInDefinitions.TryGet(id, out definition), "AACI type " + id + " is missing.");
                Assert(definition.PriorityIndex < 99, "AACI type " + id + " has no priority.");
            }

            AntiAirCutInDefinition type7;
            AntiAirCutInDefinition type9;
            Assert(AntiAirCutInDefinitions.TryGet(7, out type7), "AACI type 7 is missing.");
            Assert(AntiAirCutInDefinitions.TryGet(9, out type9), "AACI type 9 is missing.");
            Assert(type7.Fixed == 4 && type7.RateCorr == 1.35 && type7.RatePercent == 45,
                "Unexpected type 7 parameters.");
            Assert(type9.Fixed == 3 && type9.RateCorr == 1.3 && type9.RatePercent == 40,
                "Unexpected type 9 parameters.");
            Assert(AntiAirCutInDefinitions.GetPriorityIndex(7) <
                   AntiAirCutInDefinitions.GetPriorityIndex(9),
                "Type 7 should be evaluated before type 9.");
        }

        static void CalculatesContactRates()
        {
            var ship = MakeShip(900300, 2, 0, 0, "contact", 0, 0);
            Add(ship, PlaneGear(54, 9, 9, 9, 2, 0), 4);       // 彩雲: recon, accuracy 2
            Add(ship, PlaneGear(900301, 8, 8, 10, 3, 0), 1);  // accuracy >= 3
            Add(ship, PlaneGear(900302, 8, 8, 6, 1, 0), 1);   // accuracy < 2

            var rates = FleetInfoCalculator.CalculateContactRates(new[] { ship });
            Assert(rates.Count == 3, "Contact rates should contain three air states.");

            AssertApproximately(rates[0].StartRatePercent, 76.0, "Contact start (ensure)");
            AssertApproximately(rates[0].Contact120Percent, 54.28571428571429, "Contact x1.2 (ensure)");
            AssertApproximately(rates[0].Contact117Percent, 13.959183673469386, "Contact x1.17 (ensure)");
            AssertApproximately(rates[0].Contact112Percent, 3.3236151603498527, "Contact x1.12 (ensure)");
            AssertApproximately(rates[0].TotalRatePercent, 71.56851311953353, "Contact total (ensure)");

            AssertApproximately(rates[1].StartRatePercent, 47.5, "Contact start (advantage)");
            AssertApproximately(rates[1].Contact120Percent, 29.6875, "Contact x1.2 (advantage)");
            AssertApproximately(rates[1].Contact117Percent, 10.01953125, "Contact x1.17 (advantage)");
            AssertApproximately(rates[1].Contact112Percent, 2.92236328125, "Contact x1.12 (advantage)");
            AssertApproximately(rates[1].TotalRatePercent, 42.62939453125, "Contact total (advantage)");

            AssertApproximately(rates[2].StartRatePercent, 34.54545454545455, "Contact start (disadvantage)");
            AssertApproximately(rates[2].Contact120Percent, 19.191919191919194, "Contact x1.2 (disadvantage)");
            AssertApproximately(rates[2].Contact117Percent, 7.6767676767676765, "Contact x1.17 (disadvantage)");
            AssertApproximately(rates[2].Contact112Percent, 2.5589225589225584, "Contact x1.12 (disadvantage)");
            AssertApproximately(rates[2].TotalRatePercent, 29.42760942760943, "Contact total (disadvantage)");

            // ID 102 has a remodeled scout bonus (ceil(scout + 0.1 * remodel)).
            var nightRecon = MakeShip(900310, 2, 0, 0, "night recon", 0, 0);
            Add(nightRecon, PlaneGear(102, 10, 50, 9, 2, 10), 4);
            var boosted = FleetInfoCalculator.CalculateContactRates(new[] { nightRecon });
            AssertApproximately(boosted[0].StartRatePercent, 76.0, "Improved recon start rate");
            AssertApproximately(boosted[0].Contact117Percent, 54.28571428571429,
                "Improved night recon selection rate");
        }

        static void CalculatesNightContactRate()
        {
            var nightScout = PlaneGear(102, 10, 50, 9, 2, 0);
            var ship1 = MakeShip(900320, 2, 0, 0, "night1", 0, 0);
            ship1.Level = 20;
            Add(ship1, nightScout, 4);
            Add(ship1, nightScout, 0); // capacity 0 must not count

            var ship2 = MakeShip(900321, 2, 0, 0, "night2", 0, 0);
            ship2.Level = 10;
            Add(ship2, PlaneGear(102, 10, 50, 4, 1, 0), 1);

            var result = FleetInfoCalculator.CalculateNightContactRate(new[] { ship1, ship2 });
            Assert(result.HasNightScout, "Night scout presence was not detected.");
            AssertApproximately(result.RatePercent, 63.52, "Fleet night contact rate");
            Assert(result.ShipRates.Count == 2, "Both night-scout ships should be listed.");
            AssertApproximately(result.ShipRates[0].RatePercent, 52.0, "Ship 1 night contact rate");
            AssertApproximately(result.ShipRates[1].RatePercent, 24.0, "Ship 2 night contact rate");

            var noNightScout = MakeShip(900322, 2, 0, 0, "no night", 0, 0);
            Add(noNightScout, PlaneGear(54, 9, 9, 9, 2, 0), 4);
            var empty = FleetInfoCalculator.CalculateNightContactRate(new[] { noNightScout });
            Assert(!empty.HasNightScout && empty.RatePercent == 0, "A normal recon plane is not a night scout.");
        }

        static void InjectsRangeModuleBetweenConditionAndFuel()
        {
            var grid = new Grid();
            for (var i = 0; i < 8; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions[0].SharedSizeGroup = "ShipName";
            grid.ColumnDefinitions[1].SharedSizeGroup = "ShipLevel";
            grid.ColumnDefinitions[4].Width = new GridLength(30);

            var condition = new TextBlock
            {
                Name = "Condition",
                Text = "49",
                FontSize = 14,
                Margin = new Thickness(3, 0, 0, 0),
                TextAlignment = TextAlignment.Center,
            };
            TextElement.SetFontSize(grid, 14.0);
            Grid.SetColumn(condition, 4);
            Grid.SetRowSpan(condition, 2);
            grid.Children.Add(condition);

            var fuel = new Border();
            Grid.SetColumn(fuel, 5);
            grid.Children.Add(fuel);

            ShipCapabilityArea area;
            Assert(FleetCapabilityController.InjectRow(grid, out area), "Capability injection failed.");
            FleetCapabilityController.EnsureRangeModule(grid);

            var rangeColumn = Grid.GetColumn(condition) + 1;
            var range = grid.Children.OfType<TextBlock>()
                .FirstOrDefault(v => object.Equals(v.Tag, FleetCapabilityController.RangeModuleTag));
            Assert(range != null, "The range module was not inserted.");
            Assert(grid.ColumnDefinitions.Count == 10, "Capability and range columns should both be inserted.");
            Assert(Grid.GetColumn(range) == rangeColumn && Grid.GetRowSpan(range) == 2,
                "The range module should be immediately after the condition value and span both rows.");
            Assert(Grid.GetColumn(fuel) == rangeColumn + 1,
                "The fuel column should be shifted after the range module.");
            Assert(range.TextAlignment == TextAlignment.Center, "The range value should be centered.");
            Assert(range.Margin == condition.Margin, "The range module should use the same margin style as condition.");
            Assert(Math.Abs(range.FontSize - (TextElement.GetFontSize(grid) - 1.0)) < 0.001,
                "The range text should be one DIP smaller than the row's inherited base text.");

            var conditionDefinition = grid.ColumnDefinitions[Grid.GetColumn(condition)];
            var rangeDefinition = grid.ColumnDefinitions[rangeColumn];
            Assert(conditionDefinition.Width.IsAbsolute &&
                   Math.Abs(conditionDefinition.Width.Value - 30) < 0.01,
                "The original condition column must stay 30 DIP wide.");
            Assert(rangeDefinition.Width.IsAuto && !string.IsNullOrEmpty(rangeDefinition.SharedSizeGroup),
                "The range column should auto-size in a shared group.");
            Assert(Math.Abs(range.MinWidth - 27) < 0.01,
                "The range cell should start from the original condition content width plus its left margin.");

            // The test element is not attached to a PresentationSource, so set
            // the text directly and invalidate its measure before measuring.
            // A short value should use the original 30 DIP cell, while
            // 超長+ may grow only as much as its text needs.
            range.Text = "短";
            range.InvalidateMeasure();
            grid.InvalidateMeasure();
            grid.Measure(new Size(1000, 1000));
            grid.Arrange(new Rect(new Point(0, 0), grid.DesiredSize));
            var shortRangeWidth = rangeDefinition.ActualWidth;
            Assert(Math.Abs(conditionDefinition.ActualWidth - 30) < 0.01,
                "The condition column should render at its original 30 DIP width.");
            Assert(Math.Abs(shortRangeWidth - 30) < 0.01,
                "A short range value should occupy the same 30 DIP cell as condition.");

            range.Text = "超長+";
            range.InvalidateMeasure();
            grid.InvalidateMeasure();
            grid.Measure(new Size(1000, 1000));
            grid.Arrange(new Rect(new Point(0, 0), grid.DesiredSize));
            Assert(rangeDefinition.ActualWidth > shortRangeWidth,
                "The range column should grow only when the text needs more room.");
            Assert(Math.Abs(conditionDefinition.ActualWidth - 30) < 0.01,
                "Growing the range text must not widen the native condition column.");
            Assert(rangeDefinition.ActualWidth >= range.ActualWidth,
                "The auto-sized range column should fit the full 超長+ text.");

            Assert(ShipRangeTextConverter.Format(1) == "短" &&
                   ShipRangeTextConverter.Format(2) == "中" &&
                   ShipRangeTextConverter.Format(3) == "長" &&
                   ShipRangeTextConverter.Format(4) == "超長" &&
                   ShipRangeTextConverter.Format(5) == "超長+" &&
                   ShipRangeTextConverter.Format(6) == "極" &&
                   ShipRangeTextConverter.Format(7) == "極+" &&
                   ShipRangeTextConverter.Format(8) == "極長" &&
                   ShipRangeTextConverter.Format(9) == "極長+",
                "Range text mapping is wrong.");

            FleetCapabilityController.EnsureRangeModule(grid);
            Assert(grid.ColumnDefinitions.Count == 10 &&
                   grid.Children.OfType<TextBlock>().Count(
                       v => object.Equals(v.Tag, FleetCapabilityController.RangeModuleTag)) == 1,
                "A second range-module pass must not duplicate the column or text block.");
        }

        static void KeepsRangeFontStableWhenConditionShrinks()
        {
            var grid = new Grid();
            for (var i = 0; i < 8; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions[0].SharedSizeGroup = "ShipName";
            grid.ColumnDefinitions[1].SharedSizeGroup = "ShipLevel";
            grid.ColumnDefinitions[4].Width = new GridLength(30);
            TextElement.SetFontSize(grid, 14.0);

            // ING's FleetDetail triggers set Condition.FontSize to 13 when
            // cond is 100. The range font must not follow that row-specific
            // shrink or 100-cond rows will show a smaller range label.
            var condition = new TextBlock
            {
                Name = "Condition",
                Text = "100",
                FontSize = 13,
                Margin = new Thickness(3, 0, 0, 0),
                TextAlignment = TextAlignment.Center,
            };
            Grid.SetColumn(condition, 4);
            Grid.SetRowSpan(condition, 2);
            grid.Children.Add(condition);

            var fuel = new Border();
            Grid.SetColumn(fuel, 5);
            grid.Children.Add(fuel);

            ShipCapabilityArea area;
            Assert(FleetCapabilityController.InjectRow(grid, out area), "Capability injection failed.");
            FleetCapabilityController.EnsureRangeModule(grid);

            var range = grid.Children.OfType<TextBlock>()
                .FirstOrDefault(v => object.Equals(v.Tag, FleetCapabilityController.RangeModuleTag));
            Assert(range != null, "The range module was not inserted.");
            Assert(Math.Abs(range.FontSize - 13.0) < 0.001,
                "The range font should follow the row base font, not the shrunk condition font.");
        }

        static void CalculatesHiddenRangeBonuses()
        {
            var type2Recon = Gear(61, 9, 9, 0, 0, 0, 0);
            var sgEarly = Gear(315, 12, 11, 0, 0, 0, 0);
            var sgLate = Gear(456, 12, 11, 0, 0, 0, 0);

            var ise = FromMaster(553);
            ise.Range = 4;
            Add(ise, type2Recon, 1);
            Add(ise, type2Recon, 1);
            Assert(ShipRangeCalculator.Calculate(ise) == 5,
                "Ise Kai Ni with Type 2 Recon should receive one hidden range point.");

            var hiryu = FromMaster(1031);
            hiryu.Range = 4;
            Add(hiryu, type2Recon, 1);
            Assert(ShipRangeCalculator.Calculate(hiryu) == 5,
                "Hiryuu Kai San with Type 2 Recon should receive one hidden range point.");

            var nonBonusShip = FromMaster(9);
            nonBonusShip.Range = 4;
            Add(nonBonusShip, type2Recon, 1);
            Assert(ShipRangeCalculator.Calculate(nonBonusShip) == 4,
                "Type 2 Recon must not add range to other ships.");

            var fletcher = FromMaster(596);
            fletcher.Range = 2;
            Add(fletcher, sgEarly, 0);
            Add(fletcher, sgLate, 0);
            Assert(ShipRangeCalculator.Calculate(fletcher) == 4,
                "Each SG Radar type should add one hidden range point to an applicable USN destroyer.");

            var danyang = FromMaster(651);
            danyang.Range = 2;
            Add(danyang, sgEarly, 0);
            Assert(ShipRangeCalculator.Calculate(danyang) == 3,
                "SG Radar should add one hidden range point to Dan Yang.");

            var nonBonusSgShip = FromMaster(9);
            nonBonusSgShip.Range = 2;
            Add(nonBonusSgShip, sgEarly, 0);
            Add(nonBonusSgShip, sgLate, 0);
            Assert(ShipRangeCalculator.Calculate(nonBonusSgShip) == 2,
                "SG Radars must not add range to ships outside the kc-web bonus conditions.");

            Assert(ShipRangeCalculator.Calculate(new CapabilityShip { ID = 9999, Range = 0 }) == 1,
                "A ship with no equipment range should still have at least short range.");
        }

        static void CalculatesSmokeRates()
        {
            var flagship = MakeShip(900330, 2, 0, 0, "flagship", 0, 0);
            flagship.Luck = 20;
            Add(flagship, Gear(500, 0, 0, 0, 0, 0, 0), 0);
            Add(flagship, Gear(500, 0, 0, 0, 0, 0, 0), 0);

            var twoSmoke = FleetInfoCalculator.CalculateSmoke(new[] { flagship });
            Assert(twoSmoke.HasSmoke, "Two smoke generators should be detected.");
            AssertApproximately(twoSmoke.LayerRatePercents[0], 50.4, "Two-smoke layer 1");
            AssertApproximately(twoSmoke.LayerRatePercents[1], 29.6, "Two-smoke layer 2");
            AssertApproximately(twoSmoke.LayerRatePercents[2], 0.0, "Two-smoke layer 3");
            AssertApproximately(twoSmoke.TotalRatePercent, 80.0, "Two-smoke total");

            Add(flagship, Gear(500, 0, 0, 0, 0, 0, 0), 0);
            var threeSmoke = FleetInfoCalculator.CalculateSmoke(new[] { flagship });
            AssertApproximately(threeSmoke.LayerRatePercents[0], 48.0, "Three-smoke layer 1");
            AssertApproximately(threeSmoke.LayerRatePercents[1], 30.0, "Three-smoke layer 2");
            AssertApproximately(threeSmoke.LayerRatePercents[2], 22.0, "Three-smoke layer 3");
            AssertApproximately(threeSmoke.TotalRatePercent, 100.0, "Three-smoke total");

            var noSmoke = MakeShip(900331, 2, 0, 0, "no smoke", 0, 0);
            var empty = FleetInfoCalculator.CalculateSmoke(new[] { noSmoke });
            Assert(!empty.HasSmoke && empty.TotalRatePercent == 0, "No smoke equipment should hide the module.");
        }

        static void CalculatesTransportPower()
        {
            var dd = MakeShip(900340, 2, 0, 0, "transport dd", 0, 0);
            Add(dd, Gear(166, 24, 0, 0, 0, 0, 0), 1); // 大発動艇(八九式中戦車&陸戦隊)

            var result = FleetInfoCalculator.CalculateTransportPower(new[] { dd });
            AssertApproximately(result.Tp, 13.0, "TP with Daihatsu");
            Assert(result.TpA == 9, "TP A with Daihatsu");
            AssertApproximately(result.Tp2, 17.0, "TP(tank) with Daihatsu");
            Assert(result.Tp2A == 11, "TP(tank) A with Daihatsu");

            var kinu = MakeShip(487, 3, 0, 0, "Kinu", 0, 0);
            var kinuResult = FleetInfoCalculator.CalculateTransportPower(new[] { kinu });
            AssertApproximately(kinuResult.Tp, 10.0, "Kinu Kai 2 TP bonus");
            AssertApproximately(kinuResult.Tp2, 9.0, "Kinu Kai 2 TP(tank) bonus");
            Assert(kinuResult.TpA == 7 && kinuResult.Tp2A == 6, "Kinu Kai 2 A-rank TP values");
        }

        static void CalculatesFleetAntiAirCutInRates()
        {
            var withRadar = MakeShip(900350, 1, 0, 0, "A", 0, 0);
            withRadar.DisplayName = "A";
            Add(withRadar, Kokaku, 0);
            Add(withRadar, Kosha94, 0);
            Add(withRadar, Radar13, 0);

            var withoutRadar = MakeShip(900351, 1, 0, 0, "B", 0, 0);
            withoutRadar.DisplayName = "B";
            Add(withoutRadar, Kokaku, 0);
            Add(withoutRadar, Kosha94, 0);

            var result = FleetInfoCalculator.CalculateAntiAirCutIn(new[] { withRadar, withoutRadar });
            Assert(result.HasAntiAirCutIn, "The fleet should have anti-air cut-ins.");
            Assert(result.Rows.Count == 3, "Expected two AACI types on A and one on B.");

            Assert(result.Rows[0].ShipName == "A" && result.Rows[0].CutInID == 7, "First row should be A type 7.");
            Assert(result.Rows[0].Fixed == 4 && Math.Abs(result.Rows[0].Variable - 1.35) < 0.0000001,
                "Unexpected type 7 row parameters.");
            Assert(result.Rows[1].ShipName == "A" && result.Rows[1].CutInID == 9, "Second row should be A type 9.");
            Assert(result.Rows[2].ShipName == "B" && result.Rows[2].CutInID == 9, "Third row should be B type 9.");
            AssertApproximately(result.Rows[0].RatePercent, 44.554455445544555, "AACI row 7 rate");
            AssertApproximately(result.Rows[1].RatePercent, 21.958631506715033, "AACI row 9 on A rate");
            AssertApproximately(result.Rows[2].RatePercent, 13.262143781283333, "AACI row 9 on B rate");
            AssertApproximately(result.TotalRatePercent, 79.77523073354291, "Fleet AACI total");
        }

        static void DetectsOpeningAswBasics()
        {
            var cl = MakeShip(900001, 3, 0, 0, "test", 50, 0);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(cl), "CL with minimum ASW 50 should be unconditional.");

            var cvl = MakeShip(900002, 7, 0, 0, "test", 50, 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(cvl), "A CVL must be excluded from the unconditional rule.");

            var bbv = MakeShip(900003, 10, 0, 0, "test", 50, 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(bbv), "A BBV must be excluded from the unconditional rule.");

            var dd = MakeShip(900010, 2, 0, 0, "test", 0, 0);
            dd.DisplayASW = 100;
            Add(dd, Sonar, 0);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(dd), "DD with sonar and displayed ASW 100 should be true.");

            var ddNoSonar = MakeShip(900011, 2, 0, 0, "test", 0, 0);
            ddNoSonar.DisplayASW = 100;
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(ddNoSonar), "DD without sonar must be false.");

            var ddLow = MakeShip(900012, 2, 0, 0, "test", 0, 0);
            ddLow.DisplayASW = 99;
            Add(ddLow, Sonar, 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(ddLow), "DD with displayed ASW 99 must be false.");

            var deHigh = MakeShip(900013, 1, 0, 0, "test", 0, 0);
            deHigh.DisplayASW = 75;
            Add(deHigh, Gear(46, 14, 18, 0, 4, 0, 0), 0);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(deHigh), "DE at 75 ASW with item ASW 4 should be true.");

            var deLowItems = MakeShip(900014, 1, 0, 0, "test", 0, 0);
            deLowItems.DisplayASW = 75;
            Add(deLowItems, Gear(226, 15, 17, 0, 3, 0, 0), 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(deLowItems), "DE at 75 ASW with item ASW 3 is insufficient.");

            var deSonar = MakeShip(900015, 1, 0, 0, "test", 0, 0);
            deSonar.DisplayASW = 60;
            Add(deSonar, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(deSonar), "DE with sonar at 60 ASW should be true.");
        }

        static void DetectsOpeningAswLightCarrierAndSpecialShips()
        {
            var cvlFull = MakeShip(900020, 7, 0, 0, "test", 0, 0);
            cvlFull.DisplayASW = 100;
            Add(cvlFull, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Add(cvlFull, Gear(326, 26, 23, 0, 7, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(cvlFull), "CVL with sonar and ASW plane at 100 ASW.");

            var cvl65 = MakeShip(900021, 7, 0, 0, "test", 0, 0);
            cvl65.DisplayASW = 65;
            Add(cvl65, Gear(326, 26, 23, 0, 7, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(cvl65), "CVL low route at 65 ASW.");

            var cvl64 = MakeShip(900022, 7, 0, 0, "test", 0, 0);
            cvl64.DisplayASW = 64;
            Add(cvl64, Gear(326, 26, 23, 0, 7, 0, 0), 3);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(cvl64), "CVL low route at 64 ASW must be false.");

            var cvlEmptyPlane = MakeShip(900023, 7, 0, 0, "test", 0, 0);
            cvlEmptyPlane.DisplayASW = 65;
            Add(cvlEmptyPlane, Gear(326, 26, 23, 0, 7, 0, 0), 0);
            Add(cvlEmptyPlane, Gear(55, 8, 8, 0, 5, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(cvlEmptyPlane),
                "CVL empty ASW plane plus a capacity attacker at 65 ASW.");

            var zuihou = MakeShip(508, 7, 0, 0, "test", 0, 0);
            zuihou.DisplayASW = 100;
            Add(zuihou, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Add(zuihou, Gear(326, 26, 23, 0, 7, 0, 0), 3);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(zuihou), "Suzuya/Kumano CVL forms are not opening ASW.");

            var taiyou = MakeShip(900024, 7, 76, 0, "大鷹改", 0, 0);
            taiyou.DisplayASW = 0;
            Add(taiyou, Gear(326, 26, 23, 0, 7, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(taiyou), "Taiyou-type modified CVL branch.");

            var taiyouNoPlane = MakeShip(900025, 7, 76, 0, "大鷹改", 0, 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(taiyouNoPlane), "Taiyou-type without ASW plane.");

            var hyuugaTwo = MakeShip(554, 10, 2, 2, "日向改二", 0, 0);
            Add(hyuugaTwo, Gear(69, 25, 21, 0, 1, 0, 0), 0);
            Add(hyuugaTwo, Gear(324, 25, 21, 0, 1, 0, 0), 0);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(hyuugaTwo), "Hyuuga Kai 2 with two KAs.");

            var hyuugaOne = MakeShip(554, 10, 2, 2, "日向改二", 0, 0);
            Add(hyuugaOne, Gear(69, 25, 21, 0, 1, 0, 0), 0);
            Assert(!ShipCapabilityCalculator.GetOpeningAsw(hyuugaOne), "Hyuuga Kai 2 with one KA must be false.");

            var fusou = MakeShip(411, 10, 26, 2, "扶桑改二", 0, 0);
            fusou.DisplayASW = 100;
            Add(fusou, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Add(fusou, Gear(500, 11, 11, 0, 0, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(fusou), "Fusou Kai 2 with sonar and seaplane bomber.");

            var bbv = MakeShip(900026, 10, 0, 0, "test", 0, 0);
            bbv.DisplayASW = 100;
            Add(bbv, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Add(bbv, Gear(55, 8, 8, 0, 1, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(bbv), "BBV with sonar and attacker ASW 1.");

            var yamashio = MakeShip(717, 22, 115, 1, "山汐丸改", 0, 0);
            yamashio.DisplayASW = 100;
            Add(yamashio, Gear(46, 14, 18, 0, 0, 0, 0), 0);
            Add(yamashio, Gear(55, 8, 8, 0, 1, 0, 0), 3);
            Assert(ShipCapabilityCalculator.GetOpeningAsw(yamashio), "Yamashio Maru Kai with attacker and sonar.");
        }

        static void CalculatesRocketBarrageRate()
        {
            var ship = MakeShip(900100, 6, 99, 0, "test", 0, 0);
            ship.BaseAA = 0;
            ship.Luck = 0;
            Add(ship, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(ship), 17.08185053380783,
                "One rocket launcher at base AA 0 / luck 0");

            var two = MakeShip(900101, 6, 99, 0, "test", 0, 0);
            two.BaseAA = 0;
            two.Luck = 0;
            Add(two, HunshinKai2, 0);
            Add(two, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(two), 49.16370106761566,
                "Two rocket launchers");

            var ise = MakeShip(900102, 6, 2, 0, "test", 0, 0);
            ise.BaseAA = 0;
            ise.Luck = 0;
            Add(ise, HunshinKai2, 0);
            Add(ise, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(ise), 74.16370106761566,
                "Ise-class bonus");

            var highBase = MakeShip(900103, 6, 99, 0, "test", 0, 0);
            highBase.BaseAA = 80;
            highBase.Luck = 40;
            Add(highBase, HunshinKai2, 0);
            Add(highBase, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(highBase), 90.44483985765125,
                "Base AA / luck formula");

            var luckCap = MakeShip(900104, 6, 99, 0, "test", 0, 0);
            luckCap.BaseAA = 0;
            luckCap.Luck = 60;
            Add(luckCap, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(luckCap), 33.096085409252666,
                "Luck is capped at 50");

            var three = MakeShip(900105, 6, 99, 0, "test", 0, 0);
            three.BaseAA = 0;
            three.Luck = 0;
            Add(three, HunshinKai2, 0);
            Add(three, HunshinKai2, 0);
            Add(three, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(three), 81.24555160142349,
                "Three launcher bonus");

            var remodeled = MakeShip(900106, 6, 99, 0, "test", 0, 0);
            remodeled.BaseAA = 0;
            remodeled.Luck = 0;
            Add(remodeled, Gear(274, 21, 15, 8, 0, 0, 10), 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(remodeled), 23.487544483985765,
                "Remodel bonus");

            var unsupported = MakeShip(900107, 2, 99, 0, "test", 0, 0);
            unsupported.BaseAA = 0;
            unsupported.Luck = 0;
            Add(unsupported, HunshinKai2, 0);
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(unsupported), 0,
                "DD is not a rocket barrage ship type");

            var noRocket = MakeShip(900108, 6, 99, 0, "test", 0, 0);
            noRocket.BaseAA = 100;
            noRocket.Luck = 50;
            AssertApproximately(ShipCapabilityCalculator.GetRocketBarrageRate(noRocket), 0,
                "Without the launcher the rate is zero");
        }

        static void OrdersCapabilitiesBottomToTop()
        {
            var onlyRocket = new ShipCapabilityResult
            {
                RocketBarrageRate = 1,
                AntiAirCutInIds = new List<int>(),
            };
            AssertKinds(ShipCapabilityArea.GetKindsBottomToTop(onlyRocket),
                new[] { ShipCapabilityKind.RocketBarrage }, "Only rocket");

            var combination = new ShipCapabilityResult
            {
                CanOpeningAsw = true,
                RocketBarrageRate = 1,
                AntiAirCutInIds = new List<int> { 1 },
            };
            AssertKinds(ShipCapabilityArea.GetKindsBottomToTop(combination),
                new[]
                {
                    ShipCapabilityKind.OpeningAsw,
                    ShipCapabilityKind.AntiAirCutIn,
                    ShipCapabilityKind.RocketBarrage,
                },
                "1/2/3 ascending");

            Assert((int)ShipCapabilityArea.GetIconType(ShipCapabilityKind.OpeningAsw) == 18,
                "Opening ASW must use equipment icon type 18.");
            Assert((int)ShipCapabilityArea.GetIconType(ShipCapabilityKind.AntiAirCutIn) == 16,
                "Anti-air cut-in must use equipment icon type 16.");
            Assert((int)ShipCapabilityArea.GetIconType(ShipCapabilityKind.RocketBarrage) == 15,
                "Rocket barrage must use equipment icon type 15.");
        }

        static void AssertKinds(
            IList<ShipCapabilityKind> actual,
            ShipCapabilityKind[] expected,
            string label)
        {
            var expectedText = string.Join(",", expected.Select(v => ((int)v).ToString()).ToArray());
            var actualText = string.Join(",", actual.Select(v => ((int)v).ToString()).ToArray());
            Assert(expectedText == actualText,
                label + ": expected [" + expectedText + "], got [" + actualText + "]");
        }

        static void BuildsIconLayouts()
        {
            var previousFactory = CapabilityIconFactory.Factory;
            var requestedTypes = new List<EquipmentIconType>();

            try
            {
                CapabilityIconFactory.Factory = type =>
                {
                    requestedTypes.Add(type);
                    return new Border { Tag = type };
                };

                var area = new ShipCapabilityArea();

                var one = new ShipCapabilityResult
                {
                    AntiAirCutInIds = new List<int> { 1 },
                };
                area.BuildIcons(one);
                Assert(area.RowDefinitions.Count == 2 && area.Children.Count == 1,
                    "One icon should use two slots and draw a single icon.");
                Assert(Grid.GetRow((UIElement)area.Children[0]) == 1,
                    "A single icon must be anchored to the bottom slot.");
                Assert(Math.Abs(((FrameworkElement)area.Children[0]).Height - 16) < 0.001,
                    "A normal two-slot icon must be 16 px high.");
                Assert(requestedTypes.Count == 1 && requestedTypes[0] == EquipmentIconType.HighAngleGun,
                    "The anti-air cut-in icon type was not requested.");

                requestedTypes.Clear();
                var two = new ShipCapabilityResult
                {
                    CanOpeningAsw = true,
                    RocketBarrageRate = 10,
                    AntiAirCutInIds = new List<int>(),
                };
                area.BuildIcons(two);
                Assert(area.RowDefinitions.Count == 2 && area.Children.Count == 2,
                    "Two icons should use two slots.");
                Assert(Grid.GetRow((UIElement)area.Children[0]) == 1 &&
                       Grid.GetRow((UIElement)area.Children[1]) == 0,
                    "Capability 1 must be below capability 3.");
                Assert(requestedTypes.SequenceEqual(
                    new[] { EquipmentIconType.Soner, EquipmentIconType.AAGun }),
                    "Two-icon order should be 1 then 3.");

                requestedTypes.Clear();
                var three = new ShipCapabilityResult
                {
                    CanOpeningAsw = true,
                    RocketBarrageRate = 10,
                    AntiAirCutInIds = new List<int> { 1 },
                };
                area.BuildIcons(three);
                Assert(area.RowDefinitions.Count == 3 && area.Children.Count == 3,
                    "Three icons should use the three-row fallback.");
                Assert(Grid.GetRow((UIElement)area.Children[0]) == 2 &&
                       Grid.GetRow((UIElement)area.Children[1]) == 1 &&
                       Grid.GetRow((UIElement)area.Children[2]) == 0,
                    "Three-icon fallback order must be 1 (bottom), 2, 3 (top).");
                Assert(Math.Abs(((FrameworkElement)area.Children[0]).Height - (32.0 / 3.0)) < 0.001,
                    "Three-icon fallback icons must be smaller.");
                Assert(requestedTypes.SequenceEqual(
                    new[]
                    {
                        EquipmentIconType.Soner,
                        EquipmentIconType.HighAngleGun,
                        EquipmentIconType.AAGun,
                    }),
                    "Three-icon order should be 1, 2, 3.");
            }
            finally
            {
                CapabilityIconFactory.Factory = previousFactory;
            }
        }

        static void LoadedFleetRowsAreInjectedImmediately()
        {
            // Initialize registers the Grid.Loaded class handler that is used
            // when FleetDetail creates fresh rows after a fleet switch.
            FleetCapabilityController.Instance.Initialize();

            var grid = new Grid();
            for (var i = 0; i < 8; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions[0].SharedSizeGroup = "ShipName";
            grid.ColumnDefinitions[1].SharedSizeGroup = "ShipLevel";

            var level = new Border();
            Grid.SetColumn(level, 1);
            grid.Children.Add(level);

            // No DataContext is needed: the row must already get its reserved
            // column when it is loaded, even before ING assigns the Ship.
            grid.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));

            ShipCapabilityArea area = null;
            foreach (UIElement child in grid.Children)
            {
                area = child as ShipCapabilityArea;
                if (area != null)
                    break;
            }

            Assert(area != null, "The Grid.Loaded handler did not inject the capability area.");
            Assert(grid.ColumnDefinitions.Count == 9,
                "The Loaded handler did not insert the reserved column.");
            Assert(Grid.GetColumn(level) == 2,
                "The existing level column was not shifted by the Loaded handler.");

            grid.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
            var count = 0;
            foreach (UIElement child in grid.Children)
            {
                if (child is ShipCapabilityArea)
                    count++;
            }
            Assert(count == 1, "A second Loaded event must not inject a duplicate area.");
        }

        static void PresenterLoadInjectsFleetHeader()
        {
            FleetCapabilityController.Instance.Initialize();

            var stack = new StackPanel();
            var presenter = new FleetTotalStatusPresenter();
            var speed = new TextBlock { Text = "高速" };
            stack.Children.Add(presenter);
            stack.Children.Add(speed);

            presenter.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));

            var controls = stack.Children.OfType<IFleetInfoRefreshable>().ToList();
            Assert(controls.Count == 4, "Presenter Loaded should inject the four header modules.");
            Assert(stack.Children.OfType<FleetContactRateControl>().Count() == 1 &&
                   stack.Children.OfType<FleetNightContactRateControl>().Count() == 1 &&
                   stack.Children.OfType<FleetAntiAirCutInRateControl>().Count() == 1 &&
                   stack.Children.OfType<FleetSmokeRateControl>().Count() == 1,
                "Presenter Loaded did not inject the expected module types.");

            var listBox = presenter.Content as ListBox;
            var button = listBox != null ? FindDescendant<DropDownButton>(listBox) : null;
            var border = button != null ? button.Content as Border : null;
            var buttonStack = border != null ? border.Child as StackPanel : null;
            Assert(buttonStack != null, "Presenter Loaded should expose the total-status drop-down content.");
            Assert(buttonStack.Children.OfType<FleetTpPanel>().Count() == 1,
                "Presenter Loaded should insert the TP panel into the drop-down content.");
        }

        static void BuildsCapabilityTables()
        {
            var singleBorder = CapabilityTableFactory.BuildSingleShipAntiAirCutInTable(new[] { 9, 7 }) as Border;
            Assert(singleBorder != null && singleBorder.Child is Grid, "Single-ship AACI tooltip should be a table.");
            var singleTexts = ((Grid)singleBorder.Child).Children.OfType<TextBlock>().Select(v => v.Text).ToArray();
            Assert(singleTexts.Length == 9, "Single-ship AACI table should have a header and two rows.");
            Assert(singleTexts[0] == "类型" && singleTexts[1] == "固定" && singleTexts[2] == "变动",
                "Single-ship AACI table headers are wrong.");
            Assert(singleTexts[3] == "7种" && singleTexts[4] == "4" && singleTexts[5] == "1.35",
                "First single-ship AACI row is wrong.");
            Assert(singleTexts[6] == "9种" && singleTexts[7] == "3" && singleTexts[8] == "1.3",
                "Second single-ship AACI row is wrong.");

            var fleet = new FleetAntiAirCutInResult();
            fleet.Rows.Add(new FleetAntiAirCutInRow
            {
                ShipName = "A",
                CutInID = 7,
                Fixed = 4,
                Variable = 1.35,
                RatePercent = 44.554455445544555,
            });
            var fleetBorder = CapabilityTableFactory.BuildFleetAntiAirCutInTable(fleet) as Border;
            var fleetTexts = ((Grid)fleetBorder.Child).Children.OfType<TextBlock>().Select(v => v.Text).ToArray();
            Assert(fleetTexts[0] == "发动舰" && fleetTexts[1] == "类别" && fleetTexts[2] == "固定" &&
                   fleetTexts[3] == "变动" && fleetTexts[4] == "发动率",
                "Fleet AACI table headers are wrong.");
            Assert(fleetTexts[5] == "A" && fleetTexts[6] == "7种" && fleetTexts[7] == "4" &&
                   fleetTexts[8] == "1.35" && fleetTexts[9] == "44.6%",
                "Fleet AACI table row is wrong.");

            var smoke = new FleetSmokeResult { HasSmoke = true, TotalRatePercent = 80.0 };
            smoke.LayerRatePercents[0] = 50.4;
            smoke.LayerRatePercents[1] = 29.6;
            smoke.LayerRatePercents[2] = 0;
            var smokeBorder = CapabilityTableFactory.BuildSmokeTable(smoke) as Border;
            var smokeTexts = ((Grid)smokeBorder.Child).Children.OfType<TextBlock>().Select(v => v.Text).ToArray();
            Assert(smokeTexts[0] == "烟幕层" && smokeTexts[1] == "发动率",
                "Smoke table headers are wrong.");
            Assert(smokeTexts[2] == "1层" && smokeTexts[3] == "50.4%" &&
                   smokeTexts[4] == "2层" && smokeTexts[5] == "29.6%" &&
                   smokeTexts[6] == "3层" && smokeTexts[7] == "0.0%",
                "Smoke table rows are wrong.");

            var night = new FleetNightContactResult { HasNightScout = true, RatePercent = 63.5 };
            night.ShipRates.Add(new FleetNightContactShipRate { ShipName = "A", RatePercent = 52.0 });
            night.ShipRates.Add(new FleetNightContactShipRate { ShipName = "B", RatePercent = 24.0 });
            var nightBorder = CapabilityTableFactory.BuildNightScoutTable(night) as Border;
            var nightTexts = ((Grid)nightBorder.Child).Children.OfType<TextBlock>().Select(v => v.Text).ToArray();
            Assert(nightTexts[0] == "舰船" && nightTexts[1] == "夜侦率",
                "Night-scout table headers are wrong.");
            Assert(nightTexts[2] == "A" && nightTexts[3] == "52.0%" &&
                   nightTexts[4] == "B" && nightTexts[5] == "24.0%",
                "Night-scout table rows are wrong.");
        }

        static void InjectsTransportPowerIntoTotalStatusDropdown()
        {
            var presenter = new FleetTotalStatusPresenter();
            var listBox = presenter.Content as ListBox;
            Assert(listBox != null, "FleetTotalStatusPresenter should have a ListBox as its content.");
            listBox.ApplyTemplate();
            Assert(listBox.Template != null, "The ListBox template should be available.");

            var button = FindDescendant<DropDownButton>(listBox);
            Assert(button != null, "The total-status ListBox template should contain a DropDownButton.");

            FleetInfoInjector.ProcessPresenter(presenter);
            var border = button.Content as Border;
            Assert(border != null, "The drop-down content should be a Border.");
            var stack = border.Child as StackPanel;
            Assert(stack != null, "The drop-down content should contain a StackPanel.");

            var tpPanel = stack.Children.OfType<FleetTpPanel>().FirstOrDefault();
            Assert(tpPanel != null, "The TP panel should be inserted into the drop-down content.");
            var tpRows = tpPanel.Children.OfType<Border>().ToArray();
            Assert(tpRows.Length == 2, "The TP panel should have two menu-style rows.");
            var tpTexts = tpRows
                .Select(b => b.Child as Grid)
                .Where(g => g != null)
                .SelectMany(g => g.Children.OfType<TextBlock>())
                .Select(v => v.Text)
                .Where(v => !string.IsNullOrEmpty(v))
                .ToArray();
            Assert(tpTexts.Length == 4, "The TP panel should display two label/value row pairs.");
            Assert(tpTexts[0] == "TP" && tpTexts[2] == "TP(战车)",
                "The TP panel should have both TP and TP(tank) rows.");
            Assert(tpRows[0].Padding == new Thickness(6, 4, 6, 4),
                "TP rows should use the same padding as the total-status ListBox rows.");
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

        sealed class TestInfoDropDown : FleetInfoDropDownControl
        {
            internal TestInfoDropDown()
                : base("test:")
            {
            }

            protected override void RefreshCore()
            {
            }

            internal static Border MakeTestSurface(UIElement content)
            {
                return MakeMenuSurface(content);
            }
        }

        static void AppliesNativeMenuForeground()
        {
            var infoControl = new TestInfoDropDown();
            var surface = TestInfoDropDown.MakeTestSurface(new TextBlock { Text = "x" });
            Assert(infoControl.ReadLocalValue(Control.ForegroundProperty) != DependencyProperty.UnsetValue,
                "Top drop-downs should explicitly use the native active foreground.");
            Assert(surface.ReadLocalValue(TextElement.ForegroundProperty) != DependencyProperty.UnsetValue,
                "Generated menu surfaces should explicitly use the native active foreground.");

            var contact = new FleetContactRateControl();
            var contactSurface = contact.Content as Border;
            Assert(contactSurface != null, "The contact menu surface was not created.");
            Assert(contactSurface.ReadLocalValue(TextElement.ForegroundProperty) != DependencyProperty.UnsetValue,
                "The contact menu surface should explicitly use the native active foreground.");
        }

        static void InjectsFleetHeaderModulesInOrder()
        {
            var stack = new StackPanel();
            var speed = new TextBlock { Text = "高速" };
            stack.Children.Add(speed);

            FleetInfoInjector.EnsureHeader(stack);

            Assert(stack.Children.Count == 5, "The header should contain exactly the four new modules and speed.");
            Assert(stack.Children[0] is FleetContactRateControl, "Contact module should be inserted first.");
            Assert(stack.Children[1] is FleetNightContactRateControl, "Night scout module should follow contact.");
            Assert(ReferenceEquals(stack.Children[2], speed), "Speed must remain after contact and night scout.");
            Assert(stack.Children[3] is FleetAntiAirCutInRateControl, "AACI module should be after speed.");
            Assert(stack.Children[4] is FleetSmokeRateControl, "Smoke module should be after the AACI module.");
            Assert(stack.Children[0] is DropDownButton &&
                   stack.Children[1] is DropDownButton &&
                   stack.Children[3] is DropDownButton &&
                   stack.Children[4] is DropDownButton,
                "All new header modules should be click-to-open drop-downs.");

            var contact = (FleetContactRateControl)stack.Children[0];
            var header = ((HeaderedContentControl)contact).Header as StackPanel;
            var headerTexts = header != null
                ? header.Children.OfType<TextBlock>().Select(v => v.Text).ToArray()
                : new string[0];
            Assert(headerTexts.Length == 2 && headerTexts[0] == "触接:" && headerTexts[1] == "0.0%",
                "The contact header should use the native label/value layout.");

            FleetInfoInjector.EnsureHeader(stack);
            Assert(stack.Children.Count == 5, "A second header pass must not duplicate modules.");
        }

        static void InjectsCapacityColumnBetweenNameAndLevel()
        {
            var grid = new Grid();
            for (var i = 0; i < 8; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition());

            grid.ColumnDefinitions[0].SharedSizeGroup = "ShipName";
            grid.ColumnDefinitions[1].SharedSizeGroup = "ShipLevel";

            var originalChildren = new Border[8];
            for (var i = 0; i < 8; i++)
            {
                originalChildren[i] = new Border();
                Grid.SetColumn(originalChildren[i], i);
                grid.Children.Add(originalChildren[i]);
            }

            ShipCapabilityArea area;
            Assert(FleetCapabilityController.InjectRow(grid, out area), "Injection failed.");
            Assert(grid.ColumnDefinitions.Count == 9, "A column should have been inserted.");
            Assert(Math.Abs(grid.ColumnDefinitions[1].Width.Value -
                            (ShipCapabilityArea.AreaWidth + 2 * ShipCapabilityArea.HorizontalSpacing)) < 0.001,
                "The inserted column should reserve the icon width plus the side spacing.");
            Assert(area != null, "The capability area was not created.");
            Assert(Math.Abs(area.Margin.Left - ShipCapabilityArea.HorizontalSpacing) < 0.001 &&
                   Math.Abs(area.Margin.Right - ShipCapabilityArea.HorizontalSpacing) < 0.001,
                "The capability area should have side spacing on both sides.");
            Assert(Grid.GetColumn(area) == 1 && Grid.GetRowSpan(area) == 2,
                "The capability area should span both rows in the inserted column.");

            for (var i = 0; i < 8; i++)
            {
                var expectedColumn = i == 0 ? 0 : i + 1;
                Assert(Grid.GetColumn(originalChildren[i]) == expectedColumn,
                    "Existing column " + i + " was not shifted correctly.");
            }

            Assert(Math.Abs(area.Height / area.Width - 2) < 0.000001,
                "The reserved area must have a 2:1 height:width ratio.");

            ShipCapabilityArea existing;
            Assert(!FleetCapabilityController.InjectRow(grid, out existing),
                "Injecting twice must not add another area.");
            Assert(grid.ColumnDefinitions.Count == 9 && grid.Children.Count == 9,
                "Duplicate injection changed the grid.");
        }
    }
}
