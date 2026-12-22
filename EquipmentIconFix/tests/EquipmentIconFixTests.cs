using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EquipmentIconFixTests
{
    internal class Program
    {
        static int _failures;

        [ImportMany]
        public IEnumerable<Lazy<IPlugin, IPluginMetadata>> Plugins { get; set; }

        [ImportMany]
        public IEnumerable<Lazy<IToolPane, IPluginMetadata>> ToolPanes { get; set; }

        static void Check(string name, bool condition, string detail = "")
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ") + name +
                              (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            if (!condition)
                _failures++;
        }

        static bool CanParseXaml(string template)
        {
            try
            {
                var xaml = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
                           template + "</ControlTemplate>";
                var parsed = XamlReader.Parse(xaml);
                return parsed is ControlTemplate;
            }
            catch (Exception exception)
            {
                Console.WriteLine("  XAML parse error: " + exception.Message);
                return false;
            }
        }

        static int RenderTemplateCenter(string template, object dataContext)
        {
            var wrapper = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
                          template + "</ControlTemplate>";
            var controlTemplate = (ControlTemplate)XamlReader.Parse(wrapper);

            var root = new Grid { Width = 24, Height = 24, Background = Brushes.Transparent };
            var control = new Control
            {
                Width = 24,
                Height = 24,
                Template = controlTemplate,
                DataContext = dataContext
            };
            root.Children.Add(control);
            root.Measure(new Size(24, 24));
            root.Arrange(new Rect(new Point(0, 0), new Size(24, 24)));
            root.UpdateLayout();

            var bitmap = new RenderTargetBitmap(24, 24, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var pixels = new byte[24 * 24 * 4];
            bitmap.CopyPixels(pixels, 24 * 4, 0);
            var index = (12 * 24 + 12) * 4;
            return (pixels[index + 2] << 16) | (pixels[index + 1] << 8) | pixels[index];
        }

        static string Svg(string body)
        {
            return "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\">" +
                   body + "</svg>";
        }

        [STAThread]
        static int Main()
        {
            try
            {
                var simple = SvgIconConverter.Convert(
                    Svg("<path d=\"M2 2h20v20H2z\" fill=\"#ff0000\"/>"));
                Check("simple SVG succeeds", simple.Success, simple.Error);
                Check("simple SVG path", simple.Template.Contains("Data=\"F1 M2 2h20v20H2z\""));
                Check("simple SVG fill", simple.Template.Contains("Fill=\"#FFFF0000\""));
                Check("empty artboard is cropped to the content",
                    simple.Template.Contains("Canvas Width=\"20.2\" Height=\"20.2\""));
                Check("simple SVG is valid XAML", simple.Success && CanParseXaml(simple.Template));

                var group = SvgIconConverter.Convert(
                    "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 48 48\">" +
                    "<g transform=\"translate(4,4) scale(0.5)\" fill=\"#00ff00\" stroke=\"#000000\" stroke-width=\"2\">" +
                    "<circle cx=\"20\" cy=\"20\" r=\"10\"/></g></svg>");
                Check("group transform succeeds", group.Success, group.Error);
                Check("transform translated and scaled",
                    group.Template.Contains("MatrixTransform Matrix=\"0.5,0,0,0.5,"));
                Check("group content is cropped",
                    group.Template.Contains("Canvas Width=\"12.12\" Height=\"12.12\""));
                Check("circle converted to path",
                    group.Template.Contains("A 10,10 0 1 0"));
                Check("group fill/stroke inherited",
                    group.Template.Contains("Fill=\"#FF00FF00\"") &&
                    group.Template.Contains("Stroke=\"#FF000000\"") &&
                    group.Template.Contains("StrokeThickness=\"2\""));
                Check("transformed SVG is valid XAML", group.Success && CanParseXaml(group.Template));

                var css = SvgIconConverter.Convert(
                    Svg("<style>.a{fill:#123456;fill-rule:evenodd}.b{stroke:#000;stroke-width:1}</style>" +
                        "<rect class=\"a b\" x=\"1\" y=\"1\" width=\"8\" height=\"8\"/>"));
                Check("CSS class rules succeed", css.Success, css.Error);
                Check("CSS evenodd becomes F0", css.Template.Contains("Data=\"F0 "));
                Check("CSS fill and stroke applied",
                    css.Template.Contains("Fill=\"#FF123456\"") &&
                    css.Template.Contains("Stroke=\"#FF000000\""));
                Check("CSS SVG is valid XAML", css.Success && CanParseXaml(css.Template));

                var strokeOnly = SvgIconConverter.Convert(
                    Svg("<path d=\"M2 2 L20 20\" fill=\"none\" stroke=\"#abc\" stroke-width=\"2\"/>"));
                Check("stroke-only succeeds", strokeOnly.Success, strokeOnly.Error);
                Check("stroke-only has no Fill attribute", !strokeOnly.Template.Contains(" Fill=\""));
                Check("short hex stroke expanded", strokeOnly.Template.Contains("Stroke=\"#FFAABBCC\""));

                var offset = SvgIconConverter.Convert(
                    "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"10 20 30 40\">" +
                    "<path d=\"M 10 20 L 30 20\" stroke=\"#000000\"/></svg>");
                Check("non-zero viewBox succeeds", offset.Success, offset.Error);
                Check("non-zero viewBox adds translation",
                    offset.Template.Contains("MatrixTransform Matrix=\"1,0,0,1,"));
                Check("non-zero viewBox content is cropped",
                    offset.Template.Contains("Canvas Width=\"21.21\" Height=\"1.21\""));
                Check("non-zero viewBox is valid XAML", offset.Success && CanParseXaml(offset.Template));

                var mixedGradient = SvgIconConverter.Convert(
                    Svg("<defs><linearGradient id=\"g\"><stop offset=\"0\" stop-color=\"#000\"/></linearGradient></defs>" +
                        "<path d=\"M0 0h10v10H0z\" fill=\"#000000\"/>" +
                        "<path d=\"M2 2h4v4H2z\" fill=\"url(#g)\"/>"));
                Check("gradient shape is skipped, not fatal",
                    mixedGradient.Success && mixedGradient.PathCount == 1 &&
                    mixedGradient.Warnings.Any(w => w.IndexOf("gradient", StringComparison.OrdinalIgnoreCase) >= 0),
                    mixedGradient.Error);

                var gradientOnly = SvgIconConverter.Convert(
                    Svg("<defs><linearGradient id=\"g\"><stop offset=\"0\" stop-color=\"#000\"/></linearGradient></defs>" +
                        "<path d=\"M0 0h10v10H0z\" fill=\"url(#g)\"/>"));
                Check("gradient-only SVG is rejected", !gradientOnly.Success, gradientOnly.Error);

                var use = SvgIconConverter.Convert(Svg("<use href=\"#x\"/>"));
                Check("use element is rejected", !use.Success &&
                    use.Error.IndexOf("use", StringComparison.OrdinalIgnoreCase) >= 0, use.Error);

                var malformed = SvgIconConverter.Convert("<svg><path></svg>");
                Check("malformed XML is rejected", !malformed.Success);

                var current = JObject.Parse(
                    "{\"type\":{\"1\":\"old1\"},\"shared\":{\"S\":\"oldS\"},\"keep\":123}");
                var basePack = JObject.Parse(
                    "{\"type\":{\"1\":\"base1\",\"2\":\"base2\",\"3\":\"base3\"},\"shared\":{\"S\":\"baseS\",\"T\":\"baseT\"}}");
                var extraPack = JObject.Parse(
                    "{\"type\":{\"2\":\"extra2\"},\"shared\":{\"S\":\"extraS\"}}");
                var svgTemplates = new Dictionary<int, string> { { 2, "svg2" }, { 48, "svg48" } };
                var messages = new List<string>();
                var merged = IconPackMerger.Merge(current, basePack, extraPack, svgTemplates, messages);

                Check("merge preserves existing type", (string)merged["type"]["1"] == "old1");
                Check("merge adds missing base type", (string)merged["type"]["3"] == "base3");
                Check("merge adds shared resource from base", (string)merged["shared"]["T"] == "baseT");
                Check("merge keeps extra top-level key", (int)merged["keep"] == 123);
                Check("merge precedence extra > base", (string)merged["shared"]["S"] == "extraS");
                Check("merge precedence SVG > extra", (string)merged["type"]["2"] == "svg2");
                Check("merge adds SVG type", (string)merged["type"]["48"] == "svg48");
                Check("merge reports counts", messages.Count == 1, string.Join("; ", messages));

                var pluginAssembly = typeof(EquipmentIconFixPlugin).Assembly;
                var resourceNames = pluginAssembly.GetManifestResourceNames();
                var baseResource = resourceNames.FirstOrDefault(r =>
                    r.EndsWith("equipment_icon_base.json", StringComparison.OrdinalIgnoreCase));
                Check("base pack is embedded", baseResource != null);
                if (baseResource != null)
                {
                    using (var stream = pluginAssembly.GetManifestResourceStream(baseResource))
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        var embedded = JObject.Parse(reader.ReadToEnd());
                        var types = (JObject)embedded["type"];
                        Check("base pack has 52 icons", types.Count == 52, types.Count.ToString());
                        Check("base pack has official icons 49/50/55",
                            types["49"] != null && types["50"] != null && types["55"] != null);
                        Check("base pack lacks new icons 48/51/56/57/58/59/60",
                            types["48"] == null && types["51"] == null && types["56"] == null &&
                            types["57"] == null && types["58"] == null && types["59"] == null &&
                            types["60"] == null);
                    }
                }

                var references = pluginAssembly.GetReferencedAssemblies()
                    .Select(r => r.Name).ToArray();
                Check("plugin references ING Base/Extensibility and Newtonsoft",
                    references.Contains("HeavenlyWind.Base") &&
                    references.Contains("HeavenlyWind.Extensibility") &&
                    references.Contains("Newtonsoft.Json"));

                try
                {
                    var catalog = new AssemblyCatalog(pluginAssembly);
                    using (var container = new CompositionContainer(catalog))
                    {
                        var host = new Program();
                        container.ComposeParts(host);
                        var plugin = host.Plugins.FirstOrDefault();
                        Check("MEF exports IPlugin", plugin != null);
                        if (plugin != null)
                        {
                            Check("MEF metadata is correct",
                                plugin.Metadata.Name == "EquipmentIconFix" &&
                                plugin.Metadata.Version == "1.2.0" &&
                                plugin.Metadata.Guid == "E1F70F80-D777-4A79-AF8B-8A82005F3BD7",
                                plugin.Metadata.Name + " " + plugin.Metadata.Version + " " + plugin.Metadata.Guid);
                        }

                        var toolPane = host.ToolPanes.FirstOrDefault();
                        Check("MEF exports IToolPane", toolPane != null);
                        if (toolPane != null)
                        {
                            Check("tool pane metadata is correct",
                                toolPane.Metadata.Name == "EquipmentIconFix" &&
                                toolPane.Metadata.Version == "1.2.0" &&
                                toolPane.Metadata.Guid == "E1F70F80-D777-4A79-AF8B-8A82005F3BD7",
                                toolPane.Metadata.Name + " " + toolPane.Metadata.Version + " " + toolPane.Metadata.Guid);
                            Check("tool pane name is set", toolPane.Value.Name == "装备图标对比",
                                toolPane.Value.Name);
                        }

                        if (plugin != null && toolPane != null)
                        {
                            try
                            {
                                plugin.Value.Initialize();
                                var view = toolPane.Value.View.Value;
                                Check("comparison view is created by the plugin",
                                    view is IconComparePane,
                                    view == null ? "null" : view.GetType().FullName);
                            }
                            catch (Exception exception)
                            {
                                Check("comparison view is created by the plugin", false, exception.Message);
                            }
                        }
                    }
                }
                catch (Exception exception)
                {
                    Check("MEF export discovery", false, exception.Message);
                }

                try
                {
                    var original = new JObject();
                    var originalTypes = new JObject();
                    originalTypes["1"] = "<Path Data=\"F1 M0 0L10 0 10 10 0 10z\" Fill=\"#FFFF0000\" />";
                    original["type"] = originalTypes;
                    original["shared"] = new JObject();

                    var comparison = new JObject();
                    var comparisonTypes = new JObject();
                    comparisonTypes["1"] = "<Path Data=\"F1 M0 0L10 0 10 10 0 10z\" Fill=\"#FF00FF00\" />";
                    comparisonTypes["2"] = "<Path Data=\"F1 M0 0L10 0 10 10 0 10z\" Fill=\"#FF0000FF\" />";
                    comparison["type"] = comparisonTypes;
                    comparison["shared"] = new JObject();

                    var pane = new IconComparePane(original, comparison);
                    pane.Measure(new Size(800, 500));
                    pane.Arrange(new Rect(new Point(0, 0), new Size(800, 500)));
                    Check("comparison pane builds", pane.Content != null);
                }
                catch (Exception exception)
                {
                    Check("comparison pane builds", false, exception.Message);
                }

                const string defaultVisual = "<Border Background=\"#FFFF0000\" Width=\"24\" Height=\"24\" />";
                const string variantVisual = "<Border Background=\"#FF00FF00\" Width=\"24\" Height=\"24\" />";
                const int red = 0xFF0000;
                const int green = 0x00FF00;

                var waterBomber = EquipmentIconVariantTemplateBuilder.BuildWaterBomber(defaultVisual, variantVisual);
                Check("variant template parses", CanParseXaml(waterBomber));
                Check("variant template has default markers",
                    EquipmentIconVariantTemplateBuilder.ExtractDefaultTemplate(waterBomber) == defaultVisual);
                Check("variant template defaults without equipment context",
                    RenderTemplateCenter(waterBomber, null) == red);

                var waterTypeContexts = new[]
                {
                    new object[] { "Type", new MockEquipmentInfo { Type = MockEquipmentType.SeaplaneBomber, ID = 26 } },
                    new object[] { "Info.Type", new MockInfoHolder { Info = new MockEquipmentInfo { Type = MockEquipmentType.SeaplaneBomber, ID = 26 } } },
                    new object[] { "Equipment.Info.Type", new MockSlot { Equipment = new MockEquipment { Info = new MockEquipmentInfo { Type = MockEquipmentType.SeaplaneBomber, ID = 26 } } } },
                    new object[] { "Equipment.Type", new MockRecord { Equipment = new MockEquipmentInfo { Type = MockEquipmentType.SeaplaneBomber, ID = 26 } } },
                    new object[] { "Plane.Info.Type", new MockAirbasePlane { Plane = new MockEquipment { Info = new MockEquipmentInfo { Type = MockEquipmentType.SeaplaneBomber, ID = 26 } } } }
                };
                foreach (var context in waterTypeContexts)
                {
                    Check("water bomber type path " + context[0],
                        RenderTemplateCenter(waterBomber, context[1]) == green);
                }

                Check("water scout keeps default icon",
                    RenderTemplateCenter(waterBomber, new MockEquipmentInfo { Type = MockEquipmentType.Seaplane, ID = 25 }) == red);

                var depthCharge = EquipmentIconVariantTemplateBuilder.BuildDepthCharge(
                    defaultVisual, variantVisual, new[] { 226, 227, 378, 439, 488 });
                Check("depth charge variant template parses", CanParseXaml(depthCharge));

                var depthChargeIdContexts = new[]
                {
                    new object[] { "ID", new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 226 } },
                    new object[] { "Info.ID", new MockInfoHolder { Info = new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 227 } } },
                    new object[] { "Equipment.Info.ID", new MockSlot { Equipment = new MockEquipment { Info = new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 378 } } } },
                    new object[] { "Equipment.ID", new MockRecord { Equipment = new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 439 } } },
                    new object[] { "Plane.Info.ID", new MockAirbasePlane { Plane = new MockEquipment { Info = new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 488 } } } }
                };
                foreach (var context in depthChargeIdContexts)
                {
                    Check("depth charge id path " + context[0],
                        RenderTemplateCenter(depthCharge, context[1]) == green);
                }

                Check("depth charge projector keeps default icon",
                    RenderTemplateCenter(depthCharge, new MockEquipmentInfo { Type = MockEquipmentType.DepthCharge, ID = 44 }) == red);

                Console.WriteLine("failures=" + _failures);
                return _failures == 0 ? 0 : 1;
            }
            catch (Exception exception)
            {
                Console.WriteLine("EXCEPTION: " + exception);
                return 2;
            }
        }
    }

    public enum MockEquipmentType
    {
        Seaplane = 10,
        SeaplaneBomber = 11,
        DepthCharge = 15
    }

    public sealed class MockEquipmentInfo
    {
        public MockEquipmentType Type { get; set; }
        public int ID { get; set; }
    }

    public sealed class MockEquipment
    {
        public MockEquipmentInfo Info { get; set; }
    }

    public sealed class MockInfoHolder
    {
        public MockEquipmentInfo Info { get; set; }
    }

    public sealed class MockSlot
    {
        public MockEquipment Equipment { get; set; }
    }

    public sealed class MockRecord
    {
        public MockEquipmentInfo Equipment { get; set; }
    }

    public sealed class MockAirbasePlane
    {
        public MockEquipment Plane { get; set; }
    }
}
