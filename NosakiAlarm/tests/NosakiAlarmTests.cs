using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Plugin.NosakiAlarm;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NosakiAlarmTests
{
    internal static class Program
    {
        [STAThread]
        static int Main()
        {
            try
            {
                Run();
                Console.WriteLine("NosakiAlarm tests passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 1;
            }
        }

        static void Run()
        {
            TestEligibility();
            TestClock();
            TestTimerElement();
            TestRowInjection();
            TestMef();
        }

        static NosakiHarborShip Ship(
            string name,
            int hpCurrent,
            int hpMaximum,
            int condition,
            int fuelCurrent,
            int fuelMaximum,
            int ammoCurrent,
            int ammoMaximum,
            bool inRepairDock)
        {
            return new NosakiHarborShip
            {
                Name = name,
                HpCurrent = hpCurrent,
                HpMaximum = hpMaximum,
                Condition = condition,
                FuelCurrent = fuelCurrent,
                FuelMaximum = fuelMaximum,
                AmmoCurrent = ammoCurrent,
                AmmoMaximum = ammoMaximum,
                InRepairDock = inRepairDock,
            };
        }

        static NosakiHarborShip Flagship(string name)
        {
            return Ship(name, 10, 10, 30, 10, 10, 10, 10, false);
        }

        static NosakiHarborShip Escort(int condition)
        {
            return Ship("吹雪", 10, 10, condition, 10, 10, 10, 10, false);
        }

        static NosakiHarborFleet Fleet(params NosakiHarborShip[] ships)
        {
            var fleet = new NosakiHarborFleet { DeckID = 2 };
            for (var i = 0; i < ships.Length; i++)
                fleet.Ships.Add(ships[i]);
            return fleet;
        }

        static void TestEligibility()
        {
            True((int)EquipmentIconType.CombatProvisions == 34, "icon type 34 is CombatProvisions");
            True(NosakiHarborEligibility.IsNosakiFlagshipName("野埼"), "Nosaki name");
            True(NosakiHarborEligibility.IsNosakiFlagshipName("野埼改"), "Nosaki Kai name");
            True(!NosakiHarborEligibility.IsNosakiFlagshipName("野埼改二"), "unknown Nosaki variant");

            var baseFleet = Fleet(Flagship("野埼"), Escort(53));
            True(NosakiHarborEligibility.IsEligible(baseFleet, 100), "base fleet eligible");

            var kai = Fleet(Flagship("野埼改"), Escort(0));
            True(NosakiHarborEligibility.IsEligible(kai, 100), "Kai fleet eligible");

            var wrongFlag = Fleet(Flagship("明石改"), Escort(0));
            True(!NosakiHarborEligibility.IsEligible(wrongFlag, 100), "wrong flagship");

            var lowHp = Fleet(Flagship("野埼"), Escort(0));
            lowHp.Ships[0].HpCurrent = 7;
            True(!NosakiHarborEligibility.IsEligible(lowHp, 100), "flagship at 70% is ineligible");

            var highHp = Fleet(Flagship("野埼"), Escort(0));
            highHp.Ships[0].HpCurrent = 8;
            True(NosakiHarborEligibility.IsEligible(highHp, 100), "flagship at 80% is eligible");

            var lowCond = Fleet(Flagship("野埼"), Escort(0));
            lowCond.Ships[0].Condition = 29;
            True(!NosakiHarborEligibility.IsEligible(lowCond, 100), "flagship condition below 30");

            var shortFuel = Fleet(Flagship("野埼"), Escort(0));
            shortFuel.Ships[0].FuelCurrent = 9;
            True(!NosakiHarborEligibility.IsEligible(shortFuel, 100), "short flagship fuel");

            var shortAmmo = Fleet(Flagship("野埼"), Escort(0));
            shortAmmo.Ships[0].AmmoCurrent = 9;
            True(!NosakiHarborEligibility.IsEligible(shortAmmo, 100), "short flagship ammo");

            var zeroMaximum = Fleet(Flagship("野埼"), Escort(0));
            zeroMaximum.Ships[0].FuelMaximum = 0;
            zeroMaximum.Ships[0].FuelCurrent = 0;
            True(!NosakiHarborEligibility.IsEligible(zeroMaximum, 100), "zero fuel maximum");

            var dockedFlagship = Fleet(Flagship("野埼"), Escort(0));
            dockedFlagship.Ships[0].InRepairDock = true;
            True(!NosakiHarborEligibility.IsEligible(dockedFlagship, 100), "docked flagship");

            var dockedEscort = Fleet(Flagship("野埼"), Escort(10));
            dockedEscort.Ships[1].InRepairDock = true;
            True(!NosakiHarborEligibility.IsEligible(dockedEscort, 100), "docked escort excluded");
            dockedEscort.Ships.Add(Escort(20));
            True(NosakiHarborEligibility.IsEligible(dockedEscort, 100), "second undocked escort counts");

            var cond54 = Fleet(Flagship("野埼"), Escort(54));
            True(!NosakiHarborEligibility.IsEligible(cond54, 100), "escort at 54 not a recipient");

            var away = Fleet(Flagship("野埼"), Escort(0));
            away.IsAway = true;
            True(!NosakiHarborEligibility.IsEligible(away, 100), "away fleet");

            var noFuel = Fleet(Flagship("野埼"), Escort(0));
            True(!NosakiHarborEligibility.IsEligible(noFuel, 0), "no fuel material");

            var noEscort = Fleet(Flagship("野埼"));
            True(!NosakiHarborEligibility.IsEligible(noEscort, 100), "needs an escort recipient");

            var oneRound = Fleet(Flagship("野埼改"), Escort(51), Escort(53));
            True(NosakiHarborEligibility.GetMaxRecipientRounds(oneRound) == 1,
                "51+ recipients need only one round");
            var twoRounds = Fleet(Flagship("野埼改"), Escort(53), Escort(50));
            True(NosakiHarborEligibility.GetMaxRecipientRounds(twoRounds) == 2,
                "condition 50 needs two rounds");
            var highFlagshipLowEscort = Fleet(Flagship("野埼改"), Escort(51));
            highFlagshipLowEscort.Ships[0].Condition = 30;
            True(NosakiHarborEligibility.GetMaxRecipientRounds(highFlagshipLowEscort) == 1,
                "flagship condition is not a recipient round");
            var dockedLow = Fleet(Flagship("野埼改"), Escort(51), Escort(40));
            dockedLow.Ships[2].InRepairDock = true;
            True(NosakiHarborEligibility.GetMaxRecipientRounds(dockedLow) == 1,
                "docked escort ignored for rounds");
            True(NosakiHarborEligibility.GetMaxRecipientRounds(Fleet(Flagship("野埼改"))) == 0,
                "no recipients means no rounds");
        }

        static void TestClock()
        {
            var baseTime = new DateTimeOffset(2026, 12, 26, 3, 0, 0, TimeSpan.FromHours(8));
            var clock = new NosakiHarborClock();
            TimeSpan first;
            TimeSpan second;

            True(!clock.TryGetRemaining(baseTime, out first, out second), "new clock has no times");
            clock.Observe(false, baseTime);
            True(!clock.StartedAt.HasValue, "ineligible fleet does not start clock");

            clock.Observe(true, baseTime);
            True(clock.StartedAt == baseTime, "eligible observation starts clock");
            True(clock.TryGetRemaining(baseTime.AddMinutes(5), out first, out second), "clock times present");
            True(first == TimeSpan.FromMinutes(10), "first stage 15 min");
            True(second == TimeSpan.FromMinutes(25), "second stage 30 min");

            var original = clock.StartedAt;
            clock.OnPort(baseTime.AddMinutes(10));
            True(clock.StartedAt == original, "early port does not reset");
            clock.OnPort(baseTime.AddMinutes(20));
            True(clock.StartedAt == baseTime.AddMinutes(20),
                "port return between 15 and 30 minutes resets even when no longer eligible");
            clock.Observe(true, baseTime.AddMinutes(25));
            True(clock.StartedAt == baseTime.AddMinutes(20), "observe does not reset an existing round");

            clock.Reset(baseTime.AddMinutes(40));
            True(clock.StartedAt == baseTime.AddMinutes(40), "formation reset");
            clock.Observe(true, baseTime.AddMinutes(30));
            True(clock.StartedAt == baseTime.AddMinutes(30), "clock in the future is corrected");

            True(clock.TryGetRemaining(baseTime.AddMinutes(45), out first, out second), "first expired stage present");
            True(first == TimeSpan.Zero && second == TimeSpan.FromMinutes(15), "first stage expires while second continues");
            True(clock.TryGetRemaining(baseTime.AddMinutes(61), out first, out second), "expired stages present");
            True(first == TimeSpan.Zero && second == TimeSpan.Zero, "expired stages clamp to zero");
        }

        static void TestTimerElement()
        {
            NosakiTimerElement.IconFactory = delegate { return new TextBlock { Text = "icon" }; };

            var element = new NosakiTimerElement();
            True(element.Visibility == Visibility.Collapsed, "timer starts collapsed");
            element.SetRemaining(
                TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59),
                TimeSpan.FromMinutes(29) + TimeSpan.FromSeconds(58),
                true);
            True(element.TimerText.Text == "00:14:59 / 00:29:58", "compact two-stage timer text");
            True(element.TimerText.FontSize == 14, "timer font matches fleet overview text");
            element.SetRemaining(
                TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59),
                TimeSpan.FromMinutes(29) + TimeSpan.FromSeconds(58),
                false);
            True(element.TimerText.Text == "00:14:59", "single stage when 30-minute stage is unnecessary");
            True(NosakiTimerElement.FormatRemaining(TimeSpan.FromSeconds(-1)) == "00:00:00",
                "negative timer clamps");
            True(NosakiTimerElement.FormatRemaining(TimeSpan.FromHours(1)) == "01:00:00",
                "hour format");
        }

        static void TestRowInjection()
        {
            NosakiTimerElement.IconFactory = delegate { return new TextBlock { Text = "icon" }; };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var content = new Control { Name = "Content" };
            Grid.SetColumn(content, 1);
            grid.Children.Add(content);

            var controller = NosakiOverviewController.Instance;
            controller.ApplyRowTimer(content, true, true, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(25));
            var timer = grid.Children.OfType<NosakiTimerElement>().Single();
            True(content.Visibility == Visibility.Collapsed, "row status hidden while timer is shown");
            True(timer.Visibility == Visibility.Visible, "timer row visible");
            True(timer.TimerText.Text == "00:10:00 / 00:25:00", "injected countdown text");

            controller.ApplyRowTimer(content, true, false, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(25));
            True(timer.TimerText.Text == "00:10:00", "injected single-stage countdown text");

            controller.ApplyRowTimer(content, false, false, TimeSpan.Zero, TimeSpan.Zero);
            True(content.Visibility == Visibility.Visible, "row status restored when timer hidden");
            True(timer.Visibility == Visibility.Collapsed, "timer row collapsed");
        }

        static void TestMef()
        {
            var catalog = new AssemblyCatalog(typeof(NosakiAlarmPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var plugin = container.GetExports<IPlugin, IPluginMetadata>().Single();
                True(plugin.Metadata.Name == "NosakiAlarm", "MEF plugin name");
                True(plugin.Metadata.Version == "1.0.2", "MEF plugin version");
                True(plugin.Metadata.Guid == "E1E82929-003B-4B79-87E2-BE3A6534C194", "MEF plugin guid");
                True(!container.GetExports<IToolPane, IPluginMetadata>().Any(),
                    "NosakiAlarm has no tools page");
            }
        }

        static void True(bool condition, string message)
        {
            if (!condition)
                throw new Exception("Assertion failed: " + message);
        }
    }
}
