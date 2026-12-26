using Sakuno.KanColle.Amatsukaze.Plugin.TabLayout;
using Sakuno.UserInterface.Controls;
using Sakuno.UserInterface.Controls.Docking;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Sakuno.KanColle.Amatsukaze.Views
{
    // Full-name stand-in for the source view ancestor used by the dock
    // controller's selection logic.
    sealed class GameInformation : System.Windows.Controls.UserControl
    {
    }
}

namespace Sakuno.KanColle.Amatsukaze.ViewModels
{
    sealed class MockGameInformationViewModel
    {
        public System.Collections.IList TabItems { get; set; }
        public object Sortie { get; set; }
        public MockToolsViewModel Tools { get; set; }
    }

    sealed class MockToolsViewModel
    {
        public System.Collections.IList ToolPanes { get; set; }
    }
}

namespace TabLayoutTests
{
    static class Program
    {
        static readonly List<string> Failures = new List<string>();

        [STAThread]
        static int Main()
        {
            Run("ForcesBattleBranchForBothModes", ForcesBattleBranchForBothModes);
            Run("ForcesBaseBattleBranchForBothModes", ForcesBaseBattleBranchForBothModes);
            Run("ForcesInformationBranchForBothModes", ForcesInformationBranchForBothModes);
            Run("SwitchesBattleTemplateWhenInitializedChanges", SwitchesBattleTemplateWhenInitializedChanges);
            Run("DocksSortieTabToRightWithSavedWidth", DocksSortieTabToRightWithSavedWidth);
            Run("FindsMainGameInformationTabControl", FindsMainGameInformationTabControl);
            Run("SerializesSideToolDockState", SerializesSideToolDockState);
            Run("DocksToolItemsToRightWithSavedWidth", DocksToolItemsToRightWithSavedWidth);
            Run("UsesChineseToolNames", UsesChineseToolNames);

            Console.WriteLine("failures=" + Failures.Count);
            foreach (var failure in Failures)
                Console.WriteLine("FAILURE: " + failure);

            return Failures.Count == 0 ? 0 : 1;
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
                Failures.Add(name + ": " + exception);
                Console.WriteLine("FAIL " + name + ": " + exception.Message);
            }
        }

        static void ForcesBattleBranchForBothModes()
        {
            MockBattleContext context;
            Window window;
            var view = CreateBattleView(true, "Horizontal", true, out context, out window);

            try
            {
                Assert(HasMarker(view, "MarkerB"), "The initialized Battle view should start in ING's Horizontal branch.");

                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Horizontal);
                Assert(HasMarker(view, "MarkerA"), "Mode A (user horizontal) did not force ING's Vertical branch.");

                var firstBinding = System.Windows.Data.BindingOperations.GetBinding(view, Control.TemplateProperty);
                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Horizontal);
                var secondBinding = System.Windows.Data.BindingOperations.GetBinding(view, Control.TemplateProperty);
                Assert(firstBinding != null && ReferenceEquals(firstBinding, secondBinding), "The Battle Template binding was replaced on an unchanged tick.");

                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Vertical);
                Assert(HasMarker(view, "MarkerB"), "Mode B (user vertical) did not force ING's Horizontal branch.");
            }
            finally
            {
                window.Close();
            }
        }

        static void ForcesBaseBattleBranchForBothModes()
        {
            MockBattleContext context;
            Window window;
            var view = CreateBattleView(false, "Vertical", true, out context, out window);

            try
            {
                var nativeGrid = FindNamed<FrameworkElement>(view, "Grid");
                var nativeRaid = FindNamed<FrameworkElement>(view, "EnemyAerialRaid");
                var nativeEnemies = FindNamed<FrameworkElement>(view, "EnemyEncounters");
                Assert(DockPanel.GetDock(nativeGrid) == Dock.Left, "The base template should start in ING's Vertical branch.");
                Assert(nativeEnemies.Margin == new Thickness(8, 0, 0, 0), "The base enemy margin should start in ING's Vertical branch.");
                Assert(nativeRaid.Visibility == Visibility.Collapsed, "The base enemy air raid should start collapsed.");

                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Vertical);
                view.UpdateLayout();

                var verticalGrid = FindNamed<FrameworkElement>(view, "Grid");
                var verticalRaid = FindNamed<FrameworkElement>(view, "EnemyAerialRaid");
                var verticalEnemies = FindNamed<FrameworkElement>(view, "EnemyEncounters");
                Assert(DockPanel.GetDock(verticalGrid) == Dock.Top, "Mode B did not dock the base Grid at the top.");
                Assert(verticalEnemies.Margin == new Thickness(0, 8, 0, 0), "Mode B did not restore the base enemy margin.");
                Assert(verticalRaid.Visibility == Visibility.Visible, "Mode B did not restore the enemy air raid's Visibility binding.");
                Assert(System.Windows.Data.BindingOperations.GetBinding(verticalRaid, UIElement.VisibilityProperty) != null, "Mode B did not install a local Visibility binding.");

                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Horizontal);
                view.UpdateLayout();

                var horizontalGrid = FindNamed<FrameworkElement>(view, "Grid");
                var horizontalRaid = FindNamed<FrameworkElement>(view, "EnemyAerialRaid");
                var horizontalEnemies = FindNamed<FrameworkElement>(view, "EnemyEncounters");
                Assert(DockPanel.GetDock(horizontalGrid) == Dock.Left, "Mode A did not dock the base Grid on the left.");
                Assert(horizontalEnemies.Margin == new Thickness(8, 0, 0, 0), "Mode A did not set the base enemy margin.");
                Assert(horizontalRaid.Visibility == Visibility.Collapsed, "Mode A did not hide the base enemy air raid.");
            }
            finally
            {
                window.Close();
            }
        }

        static void DocksSortieTabToRightWithSavedWidth()
        {
            var items = new ObservableCollection<object> { "Overview", "Sortie", "Quests" };
            var source = new AdvancedTabControl
            {
                ItemsSource = items,
            };
            var oldContent = new DockGroup
            {
                Orientation = Orientation.Horizontal,
            };
            var zone = new DockableZone
            {
                DockingController = new TestDockingController(),
                Content = oldContent,
            };
            var sortie = items[1];

            Assert(
                SortieTabDockController.TryDockSortieToRight(zone, oldContent, source, sortie, 400),
                "TryDockSortieToRight returned false.");

            var group = zone.Content as DockGroup;
            Assert(group != null, "A DockGroup was not created.");
            Assert(ReferenceEquals(group.FirstItem, oldContent), "The old content was not preserved on the left.");
            Assert(group.Orientation == Orientation.Horizontal, "The dock group must be horizontal.");
            Assert(group.SecondItemLength.Value == 400 && group.SecondItemLength.IsAbsolute, "The saved pixel width was not applied.");

            var host = group.SecondItem as AdvancedTabControl;
            Assert(host != null, "The new right-side tab host was not placed in the dock group.");
            Assert(!items.Contains(sortie), "The Sortie item remained in the source tab collection.");
            Assert(host.Items.Contains(sortie), "The Sortie item was not added to the new host.");
            Assert(ReferenceEquals(host.SelectedItem, sortie), "The Sortie tab was not selected in the new host.");
            Assert(source.Items.Count == 2, "The source tab control should keep the other tabs.");
        }

        static void FindsMainGameInformationTabControl()
        {
            if (Application.Current == null)
                new Application();

            var items = new ObservableCollection<object> { "Overview", "Sortie", "Quests" };
            var toolPanes = new List<object> { new TestTool { Name = "远征检查" }, new TestTool { Name = "道具一览" } };
            var viewModel = new Sakuno.KanColle.Amatsukaze.ViewModels.MockGameInformationViewModel
            {
                TabItems = items,
                Sortie = items[1],
                Tools = new Sakuno.KanColle.Amatsukaze.ViewModels.MockToolsViewModel { ToolPanes = toolPanes },
            };

            var source = new AdvancedTabControl
            {
                ItemsSource = items,
                DataContext = viewModel,
            };
            var movedHost = new AdvancedTabControl
            {
                DataContext = viewModel,
            };

            var sortie = items[1];
            items.RemoveAt(1);
            movedHost.Items.Add(sortie);

            var gameInformation = new Sakuno.KanColle.Amatsukaze.Views.GameInformation
            {
                Content = source,
                DataContext = viewModel,
            };
            var root = new Grid();
            root.Children.Add(gameInformation);
            root.Children.Add(movedHost);

            var window = new Window
            {
                Content = root,
                Width = 200,
                Height = 150,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Left = -10000,
                Top = -10000,
            };
            window.Show();
            window.UpdateLayout();

            try
            {
                SortieTabDockController.GameInformationContext context;
                Assert(SortieTabDockController.TryFindGameInformationContext(out context), "No GameInformation context was found.");
                Assert(ReferenceEquals(context.SourceControl, source), "The main GameInformation tab control was not selected.");
                Assert(!ReferenceEquals(context.SourceControl, movedHost), "The detached Sortie host was selected as the source.");
                Assert(ReferenceEquals(context.SortieItem, sortie), "The Sortie item was not read from the view model.");
                Assert(ReferenceEquals(context.ToolPanes, toolPanes), "The tool panes were not read from ToolsViewModel.");
            }
            finally
            {
                window.Close();
            }
        }

        static void SerializesSideToolDockState()
        {
            var names = new List<string> { "远征检查", "道具一览", "a|b" };
            var text = SortieTabDockController.SerializeToolDockState(names, 352.5);
            double width;
            List<string> parsed;
            Assert(SortieTabDockController.TryParseToolDockState(text, out width, out parsed),
                "The serialized side tool state could not be parsed.");
            Assert(Math.Abs(width - 352.5) < 0.01, "The saved tool width changed.");
            Assert(parsed.Count == 3, "The saved tool count changed.");
            Assert(parsed[0] == "远征检查" && parsed[1] == "道具一览" && parsed[2] == "a|b",
                "The saved tool names changed.");

            Assert(!SortieTabDockController.TryParseToolDockState("", out width, out parsed),
                "An empty tool state should be invalid.");
            Assert(!SortieTabDockController.TryParseToolDockState("right|0|远征检查", out width, out parsed),
                "A zero tool width should be invalid.");
            Assert(!SortieTabDockController.TryParseToolDockState("left|300|远征检查", out width, out parsed),
                "A non-right tool dock should be invalid.");
        }

        static void DocksToolItemsToRightWithSavedWidth()
        {
            var source = new AdvancedTabControl();
            var oldContent = new DockGroup
            {
                Orientation = Orientation.Horizontal,
            };
            var zone = new DockableZone
            {
                DockingController = new TestDockingController(),
                Content = oldContent,
            };
            var tools = new object[]
            {
                new TestTool { Name = "远征检查" },
                new TestTool { Name = "道具一览" },
            };

            Assert(
                SortieTabDockController.TryDockToolItemsToRight(zone, oldContent, source, tools, 333),
                "TryDockToolItemsToRight returned false.");

            var group = zone.Content as DockGroup;
            Assert(group != null, "A tool DockGroup was not created.");
            Assert(ReferenceEquals(group.FirstItem, oldContent), "The old tool content was not preserved on the left.");
            Assert(group.SecondItemLength.Value == 333 &&
                group.SecondItemLength.IsAbsolute, "The saved tool width was not applied.");

            var host = group.SecondItem as AdvancedTabControl;
            Assert(host != null, "The new tool host was not placed in the dock group.");
            Assert(host != null && host.Items.Count == 2, "The saved tools were not added to the host.");
            Assert(host != null && host.Items.Contains(tools[0]) && host.Items.Contains(tools[1]),
                "The host does not contain the expected tools.");
            Assert(host != null && ReferenceEquals(host.SelectedItem, tools[0]),
                "The first restored tool was not selected.");
            Assert(source.Items.Count == 0, "Tool restore should not modify the source control.");
        }

        static void UsesChineseToolNames()
        {
            var plugin = new TabLayoutPlugin();
            Assert(plugin.Name == "布局记忆", "Unexpected TabLayout tool button name: " + plugin.Name);
        }

        static void SwitchesBattleTemplateWhenInitializedChanges()
        {
            MockBattleContext context;
            Window window;
            var view = CreateBattleView(false, "Vertical", true, out context, out window);

            try
            {
                SortieTabLayoutController.ApplyBattleLayout(view, SortieTabLayoutMode.Vertical);

                context.Battle.IsInitialized = true;
                view.UpdateLayout();

                Assert(HasMarker(view, "MarkerB"), "Battle.IsInitialized did not switch the Template immediately.");
            }
            finally
            {
                window.Close();
            }
        }

        static void ForcesInformationBranchForBothModes()
        {
            Window window;
            var view = CreateInformationView("Vertical", out window);

            try
            {
                Assert(HasMarker(view, "MarkerA"), "The Information view should start in ING's Vertical branch.");

                SortieTabLayoutController.ApplyInformationLayout(view, SortieTabLayoutMode.Vertical);
                Assert(HasMarker(view, "MarkerB"), "Mode B (user vertical) did not force ING's default (Horizontal) branch.");

                SortieTabLayoutController.ApplyInformationLayout(view, SortieTabLayoutMode.Horizontal);
                Assert(HasMarker(view, "MarkerA"), "Mode A (user horizontal) did not force ING's Vertical branch.");
            }
            finally
            {
                window.Close();
            }
        }

        static UserControl CreateBattleView(
            bool initialized,
            string orientation,
            bool hasAerialRaid,
            out MockBattleContext context,
            out Window window)
        {
            var style = (Style)XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='{x:Type UserControl}'>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='{x:Type UserControl}'>
        <ControlTemplate.Resources>
          <BooleanToVisibilityConverter x:Key='BoolToVisibility'/>
        </ControlTemplate.Resources>
        <DockPanel>
          <Grid x:Name='Grid' DockPanel.Dock='Top' Height='10'/>
          <Border x:Name='EnemyAerialRaid' Visibility='{Binding HasAerialRaid, Converter={StaticResource BoolToVisibility}}'/>
          <Border x:Name='EnemyEncounters' Margin='0,8,0,0'/>
        </DockPanel>
        <ControlTemplate.Triggers>
          <DataTrigger Binding='{Binding Orientation}' Value='Vertical'>
            <Setter TargetName='Grid' Property='DockPanel.Dock' Value='Left'/>
            <Setter TargetName='EnemyAerialRaid' Property='Visibility' Value='Collapsed'/>
            <Setter TargetName='EnemyEncounters' Property='Margin' Value='8,0,0,0'/>
          </DataTrigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
  <Style.Triggers>
    <MultiDataTrigger>
      <MultiDataTrigger.Conditions>
        <Condition Binding='{Binding Battle.IsInitialized}' Value='True'/>
        <Condition Binding='{Binding Orientation}' Value='Vertical'/>
      </MultiDataTrigger.Conditions>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='{x:Type UserControl}'>
            <TextBlock x:Name='MarkerA' Text='USER_HORIZONTAL'/>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </MultiDataTrigger>
    <MultiDataTrigger>
      <MultiDataTrigger.Conditions>
        <Condition Binding='{Binding Battle.IsInitialized}' Value='True'/>
        <Condition Binding='{Binding Orientation}' Value='Horizontal'/>
      </MultiDataTrigger.Conditions>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='{x:Type UserControl}'>
            <TextBlock x:Name='MarkerB' Text='USER_VERTICAL'/>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </MultiDataTrigger>
  </Style.Triggers>
</Style>");

            context = new MockBattleContext
            {
                Battle = new MockBattle { IsInitialized = initialized },
                Orientation = orientation,
                HasAerialRaid = hasAerialRaid,
            };

            var view = new UserControl
            {
                Style = style,
                DataContext = context,
            };

            window = new Window
            {
                Content = view,
                Width = 200,
                Height = 150,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Left = -10000,
                Top = -10000,
            };
            window.Show();

            return view;
        }

        static UserControl CreateInformationView(string orientation, out Window window)
        {
            var style = (Style)XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='{x:Type UserControl}'>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='{x:Type UserControl}'>
        <TextBlock x:Name='MarkerB' Text='DEFAULT_USER_VERTICAL'/>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
  <Style.Triggers>
    <DataTrigger Binding='{Binding Orientation}' Value='Vertical'>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='{x:Type UserControl}'>
            <TextBlock x:Name='MarkerA' Text='TRIGGER_USER_HORIZONTAL'/>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </DataTrigger>
  </Style.Triggers>
</Style>");

            var view = new UserControl
            {
                Style = style,
                DataContext = new MockBattleContext { Orientation = orientation },
            };

            window = new Window
            {
                Content = view,
                Width = 100,
                Height = 100,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Left = -10000,
                Top = -10000,
            };
            window.Show();

            return view;
        }

        static bool HasMarker(Control view, string markerName)
        {
            view.ApplyTemplate();
            return view.Template != null && view.Template.FindName(markerName, view) != null;
        }

        static T FindNamed<T>(Control view, string name) where T : class
        {
            view.ApplyTemplate();
            return view.Template.FindName(name, view) as T;
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        sealed class TestDockingController : ITabDockingController
        {
            public AdvancedTabControl CreateHost(AdvancedTabControl source, string partition)
            {
                return new AdvancedTabControl
                {
                    DataContext = source.DataContext,
                    ItemTemplate = source.ItemTemplate,
                    ContentTemplateSelector = source.ContentTemplateSelector,
                };
            }
        }

        sealed class MockBattle : INotifyPropertyChanged
        {
            bool _isInitialized;

            public bool IsInitialized
            {
                get { return _isInitialized; }
                set
                {
                    _isInitialized = value;

                    var handler = PropertyChanged;
                    if (handler != null)
                        handler(this, new PropertyChangedEventArgs("IsInitialized"));
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
        }

        sealed class MockBattleContext
        {
            public MockBattle Battle { get; set; }
            public string Orientation { get; set; }
            public bool HasAerialRaid { get; set; }
        }
    }

    internal sealed class TestTool
    {
        public string Name { get; set; }
    }
}
