using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;

namespace Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix
{
    /// <summary>
    /// Converts a small SVG subset into the XAML fragment format used by ING's
    /// EquipmentIcon control. The control loads these fragments from the
    /// "equipment_icon" DataStore item, keyed by the game's icon type id.
    ///
    /// Supported: path, polygon, polyline, rect, circle, ellipse, line, g, a,
    /// basic CSS class/id/tag rules, inline style, fill/stroke/opacity, and
    /// translate/scale/rotate/skew/matrix transforms.
    /// Not supported: gradients, patterns, <use>, masks, filters, text, images.
    /// </summary>
    public static class SvgIconConverter
    {
        public static SvgConversionResult Convert(string svgText)
        {
            var warnings = new List<string>();
            var errors = new List<string>();

            try
            {
                if (string.IsNullOrEmpty(svgText))
                    return SvgConversionResult.Fail("SVG is empty.", warnings);

                XDocument document;
                try
                {
                    document = XDocument.Parse(svgText);
                }
                catch (Exception exception)
                {
                    return SvgConversionResult.Fail("Invalid XML: " + exception.Message, warnings);
                }

                var root = document.Root;
                if (root == null || !NameEquals(root, "svg"))
                    return SvgConversionResult.Fail("Root element is not <svg>.", warnings);

                double minX, minY, viewBoxWidth, viewBoxHeight;
                if (!TryGetViewBox(root, out minX, out minY, out viewBoxWidth, out viewBoxHeight))
                    return SvgConversionResult.Fail(
                        "SVG needs a valid viewBox (or numeric width and height).", warnings);

                var cssRules = LoadCssRules(root);
                bool rootHidden;
                var rootState = ApplyElementStyle(RenderState.CreateDefault(), root, cssRules, warnings,
                    out rootHidden);
                if (rootHidden)
                    return SvgConversionResult.Fail("The root <svg> has display:none.", warnings);

                var rootMatrix = Matrix2D.Translate(-minX, -minY);
                var rootTransform = ParseTransform(GetAttribute(root, "transform"), warnings);
                rootMatrix = Matrix2D.Multiply(rootMatrix, rootTransform);

                var paths = new List<PathSpec>();
                foreach (var child in root.Elements())
                    VisitElement(child, rootState, rootMatrix, cssRules, paths, warnings, errors, 0);

                if (errors.Count > 0)
                    return SvgConversionResult.Fail(errors[0], warnings);

                if (paths.Count == 0)
                    return SvgConversionResult.Fail("No drawable shapes were found.", warnings);

                double renderWidth, renderHeight;
                if (!TryNormalizePaths(paths, out renderWidth, out renderHeight, warnings))
                {
                    renderWidth = viewBoxWidth;
                    renderHeight = viewBoxHeight;
                }

                var template = BuildTemplate(renderWidth, renderHeight, paths);
                return SvgConversionResult.Ok(template, paths.Count, warnings);
            }
            catch (Exception exception)
            {
                return SvgConversionResult.Fail("Conversion failed: " + exception, warnings);
            }
        }

        static void VisitElement(
            XElement element,
            RenderState parentState,
            Matrix2D parentMatrix,
            List<CssRule> cssRules,
            List<PathSpec> paths,
            List<string> warnings,
            List<string> errors,
            int depth)
        {
            if (depth > 64)
            {
                warnings.Add("Element nesting is too deep; a subtree was ignored.");
                return;
            }

            var name = element.Name.LocalName.ToLowerInvariant();

            // Definitions and metadata never draw directly.
            if (name == "defs" || name == "metadata" || name == "title" || name == "desc" ||
                name == "style" || name == "script" || name == "lineargradient" ||
                name == "radialgradient" || name == "stop" || name == "clippath" ||
                name == "mask" || name == "pattern" || name == "marker" || name == "symbol" ||
                name == "filter" || name.StartsWith("fe", StringComparison.Ordinal))
                return;

            if (name == "use")
            {
                errors.Add("<use> is not supported; expand it to real shapes first.");
                return;
            }

            if (name == "text" || name == "tspan" || name == "textpath" ||
                name == "image" || name == "foreignobject")
            {
                errors.Add("<" + name + "> is not supported; convert text/images to paths first.");
                return;
            }

            bool displayNone;
            var state = ApplyElementStyle(parentState, element, cssRules, warnings, out displayNone);
            if (displayNone)
                return;

            var matrix = Matrix2D.Multiply(parentMatrix,
                ParseTransform(GetAttribute(element, "transform"), warnings));

            if (GetAttribute(element, "clip-path") != null ||
                GetAttribute(element, "mask") != null ||
                GetAttribute(element, "filter") != null)
                warnings.Add("<" + name + "> uses clip-path/mask/filter; those effects are ignored.");

            if (name == "g" || name == "a" || name == "switch" || name == "svg")
            {
                if (name == "svg")
                    warnings.Add("Nested <svg> is treated as a plain group; its viewBox is ignored.");

                foreach (var child in element.Elements())
                    VisitElement(child, state, matrix, cssRules, paths, warnings, errors, depth + 1);
                return;
            }

            if (!IsShape(name))
            {
                warnings.Add("Unsupported element <" + name + "> was ignored.");
                return;
            }

            if (string.Equals(state.Visibility, "hidden", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(state.Visibility, "collapse", StringComparison.OrdinalIgnoreCase))
                return;

            var data = BuildGeometry(name, element, warnings);
            if (string.IsNullOrEmpty(data))
                return;

            var fill = ResolvePaint(state.Fill, state.Color, state.FillOpacity, "fill", warnings);
            var stroke = ResolvePaint(state.Stroke, state.Color, state.StrokeOpacity, "stroke", warnings);

            if (stroke != null && state.StrokeWidth <= 0)
                stroke = null;

            if (fill == null && stroke == null)
                return;

            if (state.Opacity <= 0)
                return;

            var path = new PathSpec
            {
                Data = data,
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = state.StrokeWidth,
                FillRule = state.FillRule,
                Opacity = state.Opacity,
                StrokeLineCap = state.StrokeLineCap,
                StrokeLineJoin = state.StrokeLineJoin,
                Transform = matrix
            };
            paths.Add(path);
        }

        static bool IsShape(string name)
        {
            return name == "path" || name == "polygon" || name == "polyline" ||
                   name == "rect" || name == "circle" || name == "ellipse" || name == "line";
        }

        static string BuildGeometry(string name, XElement element, List<string> warnings)
        {
            switch (name)
            {
                case "path":
                    return TrimOrNull(GetAttribute(element, "d"));

                case "polygon":
                case "polyline":
                    {
                        var points = ParseNumberList(GetAttribute(element, "points"));
                        if (points.Count < 4 || points.Count % 2 != 0)
                        {
                            warnings.Add("<" + name + "> has invalid points.");
                            return null;
                        }

                        var builder = new StringBuilder();
                        builder.Append("M ").Append(Format(points[0])).Append(",").Append(Format(points[1]));
                        for (var i = 2; i < points.Count; i += 2)
                            builder.Append(" L ").Append(Format(points[i])).Append(",").Append(Format(points[i + 1]));
                        if (name == "polygon")
                            builder.Append(" Z");
                        return builder.ToString();
                    }

                case "rect":
                    {
                        double x = NumberAttribute(element, "x", 0);
                        double y = NumberAttribute(element, "y", 0);
                        double width = NumberAttribute(element, "width", 0);
                        double height = NumberAttribute(element, "height", 0);
                        if (width <= 0 || height <= 0)
                            return null;

                        double rx = NumberAttribute(element, "rx", 0);
                        double ry = NumberAttribute(element, "ry", 0);
                        if (rx <= 0 && ry > 0)
                            rx = ry;
                        if (ry <= 0 && rx > 0)
                            ry = rx;
                        rx = Math.Min(rx, width / 2);
                        ry = Math.Min(ry, height / 2);

                        if (rx <= 0 || ry <= 0)
                            return string.Format(CultureInfo.InvariantCulture,
                                "M {0},{1} H {2} V {3} H {0} Z",
                                Format(x), Format(y), Format(x + width), Format(y + height));

                        return string.Format(CultureInfo.InvariantCulture,
                            "M {0},{1} H {2} A {3},{4} 0 0 1 {5},{6} V {7} A {3},{4} 0 0 1 {2},{8} H {0} A {3},{4} 0 0 1 {9},{7} V {6} A {3},{4} 0 0 1 {0},{1} Z",
                            Format(x + rx), Format(y), Format(x + width - rx),
                            Format(rx), Format(ry), Format(x + width), Format(y + ry),
                            Format(y + height - ry), Format(y + height), Format(x));
                    }

                case "circle":
                case "ellipse":
                    {
                        double cx = NumberAttribute(element, "cx", 0);
                        double cy = NumberAttribute(element, "cy", 0);
                        double rx, ry;
                        if (name == "circle")
                        {
                            rx = ry = NumberAttribute(element, "r", 0);
                        }
                        else
                        {
                            rx = NumberAttribute(element, "rx", 0);
                            ry = NumberAttribute(element, "ry", 0);
                        }

                        if (rx <= 0 || ry <= 0)
                            return null;

                        return string.Format(CultureInfo.InvariantCulture,
                            "M {0},{1} A {2},{3} 0 1 0 {4},{1} A {2},{3} 0 1 0 {0},{1} Z",
                            Format(cx - rx), Format(cy), Format(rx), Format(ry), Format(cx + rx));
                    }

                case "line":
                    return string.Format(CultureInfo.InvariantCulture,
                        "M {0},{1} L {2},{3}",
                        Format(NumberAttribute(element, "x1", 0)),
                        Format(NumberAttribute(element, "y1", 0)),
                        Format(NumberAttribute(element, "x2", 0)),
                        Format(NumberAttribute(element, "y2", 0)));

                default:
                    return null;
            }
        }

        static string ResolvePaint(
            string rawPaint,
            string currentColor,
            double opacity,
            string paintName,
            List<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(rawPaint))
                return null;

            var trimmed = rawPaint.Trim();
            if (string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase))
                return null;

            Color32 color;
            bool none;
            string error;
            if (!TryParseColor(trimmed, currentColor, out color, out none, out error))
            {
                warnings.Add(paintName + " paint '" + trimmed + "' was skipped: " + error);
                return null;
            }

            if (none)
                return null;

            var alpha = (int)Math.Round(color.A * Clamp(opacity));
            if (alpha <= 0)
                return null;

            return "#" + alpha.ToString("X2", CultureInfo.InvariantCulture) +
                   color.R.ToString("X2", CultureInfo.InvariantCulture) +
                   color.G.ToString("X2", CultureInfo.InvariantCulture) +
                   color.B.ToString("X2", CultureInfo.InvariantCulture);
        }

        static bool TryParseColor(
            string raw,
            string currentColor,
            out Color32 color,
            out bool none,
            out string error)
        {
            color = default(Color32);
            none = false;
            error = null;

            if (string.IsNullOrWhiteSpace(raw))
            {
                none = true;
                return true;
            }

            var value = raw.Trim();
            var lower = value.ToLowerInvariant();

            if (lower == "none")
            {
                none = true;
                return true;
            }

            if (lower == "currentcolor")
            {
                if (string.IsNullOrWhiteSpace(currentColor) ||
                    string.Equals(currentColor.Trim(), "currentColor", StringComparison.OrdinalIgnoreCase))
                {
                    error = "currentColor has no usable color value.";
                    return false;
                }
                return TryParseColor(currentColor, null, out color, out none, out error);
            }

            if (lower.StartsWith("url(", StringComparison.OrdinalIgnoreCase))
            {
                error = "gradients/patterns (url(...)) are not supported.";
                return false;
            }

            if (lower == "transparent")
            {
                color = new Color32(0, 0, 0, 0);
                return true;
            }

            if (lower.StartsWith("#", StringComparison.Ordinal))
                return TryParseHexColor(lower, out color, out error);

            if (lower.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) ||
                lower.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase))
                return TryParseRgbColor(value, out color, out error);

            string named;
            if (NamedColors.TryGetValue(lower, out named))
                return TryParseHexColor(named, out color, out error);

            error = "named color '" + value + "' is not supported; use #RRGGBB instead.";
            return false;
        }

        static bool TryParseHexColor(string value, out Color32 color, out string error)
        {
            color = default(Color32);
            error = null;

            var hex = value.Substring(1);
            if (hex.Length == 3 || hex.Length == 4)
            {
                var expanded = new StringBuilder();
                foreach (var c in hex)
                {
                    expanded.Append(c).Append(c);
                }
                hex = expanded.ToString();
            }

            if (hex.Length != 6 && hex.Length != 8)
            {
                error = "hex color must be #RGB, #RGBA, #RRGGBB or #RRGGBBAA.";
                return false;
            }

            int valueInt;
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out valueInt))
            {
                error = "invalid hex color.";
                return false;
            }

            if (hex.Length == 6)
            {
                color = new Color32(
                    255,
                    (byte)((valueInt >> 16) & 0xFF),
                    (byte)((valueInt >> 8) & 0xFF),
                    (byte)(valueInt & 0xFF));
            }
            else
            {
                color = new Color32(
                    (byte)((valueInt >> 24) & 0xFF),
                    (byte)((valueInt >> 16) & 0xFF),
                    (byte)((valueInt >> 8) & 0xFF),
                    (byte)(valueInt & 0xFF));
            }

            return true;
        }

        static bool TryParseRgbColor(string value, out Color32 color, out string error)
        {
            color = default(Color32);
            error = null;

            var open = value.IndexOf('(');
            var close = value.LastIndexOf(')');
            if (open < 0 || close <= open)
            {
                error = "invalid rgb()/rgba() color.";
                return false;
            }

            var parts = value.Substring(open + 1, close - open - 1).Split(',');
            if (parts.Length != 3 && parts.Length != 4)
            {
                error = "rgb()/rgba() needs 3 or 4 comma-separated components.";
                return false;
            }

            byte r, g, b;
            if (!TryParseChannel(parts[0], out r) ||
                !TryParseChannel(parts[1], out g) ||
                !TryParseChannel(parts[2], out b))
            {
                error = "invalid rgb() channel.";
                return false;
            }

            byte a = 255;
            if (parts.Length == 4)
            {
                var part = parts[3].Trim();
                if (part.EndsWith("%", StringComparison.Ordinal))
                {
                    double percentage;
                    if (!double.TryParse(part.Substring(0, part.Length - 1), NumberStyles.Float,
                            CultureInfo.InvariantCulture, out percentage))
                    {
                        error = "invalid rgba() alpha.";
                        return false;
                    }
                    a = (byte)Math.Round(Clamp(percentage / 100.0) * 255.0);
                }
                else
                {
                    double alpha;
                    if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out alpha))
                    {
                        error = "invalid rgba() alpha.";
                        return false;
                    }
                    a = (byte)Math.Round(Clamp(alpha) * 255.0);
                }
            }

            color = new Color32(a, r, g, b);
            return true;
        }

        static bool TryParseChannel(string value, out byte channel)
        {
            channel = 0;
            var part = value.Trim();
            double number;
            if (part.EndsWith("%", StringComparison.Ordinal))
            {
                if (!double.TryParse(part.Substring(0, part.Length - 1), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out number))
                    return false;
                number = number * 255.0 / 100.0;
            }
            else if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }

            channel = (byte)Math.Round(Clamp(number / 255.0) * 255.0);
            return true;
        }

        static readonly Dictionary<string, string> NamedColors =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "black", "#000000" },
                { "white", "#ffffff" },
                { "red", "#ff0000" },
                { "lime", "#00ff00" },
                { "green", "#008000" },
                { "blue", "#0000ff" },
                { "yellow", "#ffff00" },
                { "cyan", "#00ffff" },
                { "aqua", "#00ffff" },
                { "magenta", "#ff00ff" },
                { "fuchsia", "#ff00ff" },
                { "gray", "#808080" },
                { "grey", "#808080" },
                { "silver", "#c0c0c0" },
                { "maroon", "#800000" },
                { "olive", "#808000" },
                { "teal", "#008080" },
                { "navy", "#000080" },
                { "purple", "#800080" },
                { "orange", "#ffa500" },
                { "brown", "#a52a2a" },
                { "pink", "#ffc0cb" },
                { "gold", "#ffd700" },
                { "indigo", "#4b0082" },
                { "violet", "#ee82ee" },
                { "aliceblue", "#f0f8ff" },
                { "dodgerblue", "#1e90ff" },
                { "lightgray", "#d3d3d3" },
                { "lightgrey", "#d3d3d3" },
                { "darkgray", "#a9a9a9" },
                { "darkgrey", "#a9a9a9" }
            };

        static RenderState ApplyElementStyle(
            RenderState parent,
            XElement element,
            List<CssRule> cssRules,
            List<string> warnings,
            out bool displayNone)
        {
            var locals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var presentationAttributes = new[]
            {
                "fill", "stroke", "stroke-width", "fill-rule", "stroke-linecap",
                "stroke-linejoin", "opacity", "fill-opacity", "stroke-opacity",
                "visibility", "display", "color"
            };
            foreach (var attribute in presentationAttributes)
            {
                var value = GetAttribute(element, attribute);
                if (value != null)
                    locals[attribute] = value;
            }

            // Presentation attributes have the lowest CSS priority. STYLE rules
            // override them, and the inline style attribute overrides both.
            if (cssRules != null && cssRules.Count > 0)
            {
                foreach (var rule in cssRules)
                {
                    if (!rule.Selector.Matches(element))
                        continue;
                    foreach (var pair in rule.Properties)
                        locals[pair.Key] = pair.Value;
                }
            }

            var inlineStyle = GetAttribute(element, "style");
            if (!string.IsNullOrEmpty(inlineStyle))
            {
                foreach (var pair in ParseDeclarations(inlineStyle))
                    locals[pair.Key] = pair.Value;
            }

            var state = parent.Clone();
            displayNone = false;

            string value2;
            if (locals.TryGetValue("display", out value2) &&
                string.Equals(value2.Trim(), "none", StringComparison.OrdinalIgnoreCase))
                displayNone = true;

            if (locals.TryGetValue("visibility", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.Visibility = value2.Trim().ToLowerInvariant();

            if (locals.TryGetValue("color", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.Color = value2.Trim();

            if (locals.TryGetValue("fill", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.Fill = value2.Trim();

            if (locals.TryGetValue("stroke", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.Stroke = value2.Trim();

            if (locals.TryGetValue("fill-rule", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
            {
                var fillRule = value2.Trim().ToLowerInvariant();
                if (fillRule == "evenodd" || fillRule == "nonzero")
                    state.FillRule = fillRule;
                else
                    warnings.Add("Unsupported fill-rule '" + value2 + "' was ignored.");
            }

            if (locals.TryGetValue("stroke-linecap", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.StrokeLineCap = value2.Trim().ToLowerInvariant();

            if (locals.TryGetValue("stroke-linejoin", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
                state.StrokeLineJoin = value2.Trim().ToLowerInvariant();

            double opacity;
            if (locals.TryGetValue("opacity", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
            {
                if (TryParseNumber(value2, out opacity))
                    state.Opacity = parent.Opacity * Clamp(opacity);
                else
                    warnings.Add("Invalid opacity '" + value2 + "' was ignored.");
            }

            double fillOpacity;
            if (locals.TryGetValue("fill-opacity", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
            {
                if (TryParseNumber(value2, out fillOpacity))
                    state.FillOpacity = Clamp(fillOpacity);
                else
                    warnings.Add("Invalid fill-opacity '" + value2 + "' was ignored.");
            }

            double strokeOpacity;
            if (locals.TryGetValue("stroke-opacity", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
            {
                if (TryParseNumber(value2, out strokeOpacity))
                    state.StrokeOpacity = Clamp(strokeOpacity);
                else
                    warnings.Add("Invalid stroke-opacity '" + value2 + "' was ignored.");
            }

            double strokeWidth;
            if (locals.TryGetValue("stroke-width", out value2) &&
                !string.Equals(value2.Trim(), "inherit", StringComparison.OrdinalIgnoreCase))
            {
                if (TryParseNumber(value2, out strokeWidth))
                    state.StrokeWidth = Math.Max(0, strokeWidth);
                else
                    warnings.Add("Invalid stroke-width '" + value2 + "' was ignored.");
            }

            return state;
        }

        static List<CssRule> LoadCssRules(XElement root)
        {
            var rules = new List<CssRule>();
            var order = 0;

            foreach (var style in root.DescendantsAndSelf().Where(e => NameEquals(e, "style")))
            {
                var text = style.Value;
                if (string.IsNullOrEmpty(text))
                    continue;

                text = Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
                foreach (Match match in Regex.Matches(text, @"([^{}]+)\{([^{}]*)\}"))
                {
                    var selectorText = match.Groups[1].Value.Trim();
                    if (selectorText.Length == 0 || selectorText.StartsWith("@", StringComparison.Ordinal))
                        continue;

                    var properties = ParseDeclarations(match.Groups[2].Value);
                    if (properties.Count == 0)
                        continue;

                    foreach (var selectorPart in selectorText.Split(','))
                    {
                        var selector = CssSelector.TryParse(selectorPart.Trim());
                        if (selector == null)
                            continue;

                        rules.Add(new CssRule
                        {
                            Selector = selector,
                            Properties = properties,
                            Specificity = selector.Specificity,
                            Order = order++
                        });
                    }
                }
            }

            return rules.OrderBy(r => r.Specificity).ThenBy(r => r.Order).ToList();
        }

        static Dictionary<string, string> ParseDeclarations(string text)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(text))
                return result;

            foreach (var part in text.Split(';'))
            {
                var colon = part.IndexOf(':');
                if (colon <= 0)
                    continue;

                var name = part.Substring(0, colon).Trim().ToLowerInvariant();
                var value = part.Substring(colon + 1).Trim();
                var important = value.IndexOf("!important", StringComparison.OrdinalIgnoreCase);
                if (important >= 0)
                    value = value.Substring(0, important).Trim();

                if (name.Length > 0 && value.Length > 0)
                    result[name] = value;
            }

            return result;
        }

        static bool TryGetViewBox(XElement root, out double minX, out double minY,
            out double width, out double height)
        {
            minX = minY = 0;
            width = height = 0;

            var viewBox = GetAttribute(root, "viewBox");
            if (!string.IsNullOrEmpty(viewBox))
            {
                var numbers = ParseNumberList(viewBox);
                if (numbers.Count == 4 && numbers[2] > 0 && numbers[3] > 0)
                {
                    minX = numbers[0];
                    minY = numbers[1];
                    width = numbers[2];
                    height = numbers[3];
                    return true;
                }
            }

            double w, h;
            if (TryParseNumber(GetAttribute(root, "width"), out w) &&
                TryParseNumber(GetAttribute(root, "height"), out h) &&
                w > 0 && h > 0)
            {
                width = w;
                height = h;
                return true;
            }

            return false;
        }

        static bool TryNormalizePaths(
            List<PathSpec> paths,
            out double width,
            out double height,
            List<string> warnings)
        {
            width = 0;
            height = 0;

            var bounds = Rect.Empty;
            foreach (var path in paths)
            {
                try
                {
                    var geometry = Geometry.Parse(path.Data);
                    var pathBounds = geometry.Bounds;
                    if (pathBounds.IsEmpty)
                        continue;

                    var matrix = new Matrix(
                        path.Transform.A, path.Transform.B,
                        path.Transform.C, path.Transform.D,
                        path.Transform.E, path.Transform.F);
                    pathBounds.Transform(matrix);

                    if (path.Stroke != null && path.StrokeThickness > 0)
                    {
                        var halfStroke = path.StrokeThickness / 2;
                        pathBounds.Inflate(halfStroke, halfStroke);
                    }

                    bounds.Union(pathBounds);
                }
                catch (Exception exception)
                {
                    warnings.Add("Could not measure a path; keeping the original viewBox: " + exception.Message);
                    return false;
                }
            }

            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
                return false;

            // Original ING icons generally put their artwork right up to the
            // square boundary. Crop away the empty artboard so SVG icons get
            // the same visual size. A small margin keeps strokes/AA inside the
            // clipped Canvas.
            var margin = Math.Max(bounds.Width, bounds.Height) * 0.005;
            width = bounds.Width + margin * 2;
            height = bounds.Height + margin * 2;

            var translation = Matrix2D.Translate(margin - bounds.X, margin - bounds.Y);
            foreach (var path in paths)
                path.Transform = Matrix2D.Multiply(translation, path.Transform);

            return true;
        }

        static string BuildTemplate(double width, double height, List<PathSpec> paths)
        {
            var builder = new StringBuilder();
            builder.Append("<Viewbox Stretch=\"Uniform\"><Canvas Width=\"")
                .Append(Format(width))
                .Append("\" Height=\"")
                .Append(Format(height))
                .Append("\" ClipToBounds=\"True\">");

            foreach (var path in paths)
            {
                builder.Append("<Path Data=\"")
                    .Append(EscapeAttribute(
                        (string.Equals(path.FillRule, "evenodd", StringComparison.OrdinalIgnoreCase) ? "F0 " : "F1 ") +
                        path.Data.Trim()))
                    .Append("\"");

                if (path.Fill != null)
                    builder.Append(" Fill=\"").Append(EscapeAttribute(path.Fill)).Append("\"");

                if (path.Stroke != null)
                {
                    builder.Append(" Stroke=\"").Append(EscapeAttribute(path.Stroke)).Append("\"");
                    builder.Append(" StrokeThickness=\"").Append(Format(path.StrokeThickness)).Append("\"");

                    var cap = MapLineCap(path.StrokeLineCap);
                    if (cap != null)
                    {
                        builder.Append(" StrokeStartLineCap=\"").Append(cap).Append("\"");
                        builder.Append(" StrokeEndLineCap=\"").Append(cap).Append("\"");
                    }

                    var join = MapLineJoin(path.StrokeLineJoin);
                    if (join != null)
                        builder.Append(" StrokeLineJoin=\"").Append(join).Append("\"");
                }

                if (path.Opacity < 0.9999)
                    builder.Append(" Opacity=\"").Append(Format(Clamp(path.Opacity))).Append("\"");

                if (!path.Transform.IsIdentity)
                {
                    builder.Append("><Path.RenderTransform><MatrixTransform Matrix=\"")
                        .Append(path.Transform.ToWpfString())
                        .Append("\" /></Path.RenderTransform></Path>");
                }
                else
                {
                    builder.Append(" />");
                }
            }

            builder.Append("</Canvas></Viewbox>");
            return builder.ToString();
        }

        static string MapLineCap(string value)
        {
            if (string.Equals(value, "round", StringComparison.OrdinalIgnoreCase))
                return "Round";
            if (string.Equals(value, "square", StringComparison.OrdinalIgnoreCase))
                return "Square";
            return null;
        }

        static string MapLineJoin(string value)
        {
            if (string.Equals(value, "round", StringComparison.OrdinalIgnoreCase))
                return "Round";
            if (string.Equals(value, "bevel", StringComparison.OrdinalIgnoreCase))
                return "Bevel";
            return null;
        }

        static Matrix2D ParseTransform(string text, List<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Matrix2D.Identity;

            var result = Matrix2D.Identity;
            foreach (Match match in Regex.Matches(text,
                         @"([a-zA-Z]+)\s*\(([^)]*)\)", RegexOptions.None))
            {
                var function = match.Groups[1].Value.ToLowerInvariant();
                var values = ParseNumberList(match.Groups[2].Value);
                Matrix2D next;

                if (function == "matrix" && values.Count == 6)
                {
                    next = new Matrix2D(values[0], values[1], values[2], values[3], values[4], values[5]);
                }
                else if (function == "translate" && (values.Count == 1 || values.Count == 2))
                {
                    next = Matrix2D.Translate(values[0], values.Count == 2 ? values[1] : 0);
                }
                else if (function == "scale" && (values.Count == 1 || values.Count == 2))
                {
                    next = Matrix2D.Scale(values[0], values.Count == 2 ? values[1] : values[0]);
                }
                else if (function == "rotate" && (values.Count == 1 || values.Count == 3))
                {
                    var angle = values[0] * Math.PI / 180.0;
                    if (values.Count == 3)
                    {
                        next = Matrix2D.Multiply(
                            Matrix2D.Multiply(
                                Matrix2D.Translate(values[1], values[2]),
                                Matrix2D.Rotate(angle)),
                            Matrix2D.Translate(-values[1], -values[2]));
                    }
                    else
                    {
                        next = Matrix2D.Rotate(angle);
                    }
                }
                else if (function == "skewx" && values.Count == 1)
                {
                    next = new Matrix2D(1, 0, Math.Tan(values[0] * Math.PI / 180.0), 1, 0, 0);
                }
                else if (function == "skewy" && values.Count == 1)
                {
                    next = new Matrix2D(1, Math.Tan(values[0] * Math.PI / 180.0), 0, 1, 0, 0);
                }
                else
                {
                    warnings.Add("Unsupported transform '" + match.Value + "' was ignored.");
                    continue;
                }

                result = Matrix2D.Multiply(result, next);
            }

            return result;
        }

        static double NumberAttribute(XElement element, string name, double fallback)
        {
            var value = GetAttribute(element, name);
            double number;
            return TryParseNumber(value, out number) ? number : fallback;
        }

        static bool TryParseNumber(string value, out double number)
        {
            number = 0;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var text = value.Trim();
            if (text.EndsWith("px", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(0, text.Length - 2).Trim();

            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        static List<double> ParseNumberList(string value)
        {
            var result = new List<double>();
            if (string.IsNullOrEmpty(value))
                return result;

            foreach (Match match in Regex.Matches(value,
                         @"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?", RegexOptions.None))
            {
                double number;
                if (double.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    result.Add(number);
            }

            return result;
        }

        static string GetAttribute(XElement element, string name)
        {
            foreach (var attribute in element.Attributes())
            {
                if (string.Equals(attribute.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))
                    return attribute.Value;
            }

            return null;
        }

        static bool NameEquals(XElement element, string name)
        {
            return string.Equals(element.Name.LocalName, name, StringComparison.OrdinalIgnoreCase);
        }

        static string Format(double value)
        {
            return value.ToString("0.#####", CultureInfo.InvariantCulture);
        }

        static string TrimOrNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        static double Clamp(double value)
        {
            if (value < 0) return 0;
            if (value > 1) return 1;
            return value;
        }

        static string EscapeAttribute(string value)
        {
            return value.Replace("&", "&amp;")
                        .Replace("<", "&lt;")
                        .Replace(">", "&gt;")
                        .Replace("\"", "&quot;");
        }

        sealed class CssRule
        {
            public CssSelector Selector;
            public Dictionary<string, string> Properties;
            public int Specificity;
            public int Order;
        }

        sealed class CssSelector
        {
            public string Tag;
            public string Id;
            public List<string> Classes;
            public int Specificity;

            public static CssSelector TryParse(string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                var value = text.Trim();
                if (value[0] == '@' || value.IndexOfAny(new[] { ' ', '>', '+', '~', '[', ']', ':', '(', ')' }) >= 0)
                    return null;

                var selector = new CssSelector();
                var index = 0;

                if (value[index] == '*')
                {
                    selector.Tag = "*";
                    index++;
                }
                else if (IsIdentStart(value[index]))
                {
                    var start = index;
                    index++;
                    while (index < value.Length && IsIdentChar(value[index]))
                        index++;
                    selector.Tag = value.Substring(start, index - start);
                }

                while (index < value.Length)
                {
                    var kind = value[index];
                    if (kind != '.' && kind != '#')
                        return null;

                    index++;
                    var start = index;
                    while (index < value.Length && IsIdentChar(value[index]))
                        index++;
                    if (index == start)
                        return null;

                    var name = value.Substring(start, index - start);
                    if (kind == '.')
                    {
                        if (selector.Classes == null)
                            selector.Classes = new List<string>();
                        selector.Classes.Add(name);
                    }
                    else
                    {
                        if (selector.Id != null)
                            return null;
                        selector.Id = name;
                    }
                }

                if (selector.Tag == null && selector.Id == null && selector.Classes == null)
                    return null;

                selector.Specificity = (selector.Id == null ? 0 : 100) +
                                       (selector.Classes == null ? 0 : selector.Classes.Count * 10) +
                                       (selector.Tag == null || selector.Tag == "*" ? 0 : 1);
                return selector;
            }

            public bool Matches(XElement element)
            {
                if (Tag != null && Tag != "*" &&
                    !string.Equals(element.Name.LocalName, Tag, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (Id != null)
                {
                    var id = GetAttribute(element, "id");
                    if (!string.Equals(id, Id, StringComparison.Ordinal))
                        return false;
                }

                if (Classes != null && Classes.Count > 0)
                {
                    var classText = GetAttribute(element, "class");
                    if (string.IsNullOrWhiteSpace(classText))
                        return false;
                    var actual = classText.Split(new[] { ' ', '\t', '\r', '\n' },
                        StringSplitOptions.RemoveEmptyEntries);
                    foreach (var required in Classes)
                    {
                        var found = false;
                        foreach (var actualClass in actual)
                        {
                            if (string.Equals(actualClass, required, StringComparison.Ordinal))
                            {
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                            return false;
                    }
                }

                return true;
            }

            static bool IsIdentStart(char value)
            {
                return char.IsLetter(value) || value == '_';
            }

            static bool IsIdentChar(char value)
            {
                return char.IsLetterOrDigit(value) || value == '_' || value == '-';
            }
        }

        struct Color32
        {
            public byte A;
            public byte R;
            public byte G;
            public byte B;

            public Color32(byte a, byte r, byte g, byte b)
            {
                A = a;
                R = r;
                G = g;
                B = b;
            }
        }

        sealed class RenderState
        {
            public string Fill;
            public string Stroke;
            public double StrokeWidth;
            public string FillRule;
            public double Opacity;
            public double FillOpacity;
            public double StrokeOpacity;
            public string Color;
            public string StrokeLineCap;
            public string StrokeLineJoin;
            public string Visibility;

            public static RenderState CreateDefault()
            {
                return new RenderState
                {
                    Fill = "#000000",
                    Stroke = null,
                    StrokeWidth = 1,
                    FillRule = "nonzero",
                    Opacity = 1,
                    FillOpacity = 1,
                    StrokeOpacity = 1,
                    Color = "#000000",
                    StrokeLineCap = "butt",
                    StrokeLineJoin = "miter",
                    Visibility = "visible"
                };
            }

            public RenderState Clone()
            {
                return (RenderState)MemberwiseClone();
            }
        }

        sealed class PathSpec
        {
            public string Data;
            public string Fill;
            public string Stroke;
            public double StrokeThickness;
            public string FillRule;
            public double Opacity;
            public string StrokeLineCap;
            public string StrokeLineJoin;
            public Matrix2D Transform;
        }

        struct Matrix2D
        {
            public double A;
            public double B;
            public double C;
            public double D;
            public double E;
            public double F;

            public static readonly Matrix2D Identity = new Matrix2D(1, 0, 0, 1, 0, 0);

            public Matrix2D(double a, double b, double c, double d, double e, double f)
            {
                A = a;
                B = b;
                C = c;
                D = d;
                E = e;
                F = f;
            }

            public bool IsIdentity
            {
                get
                {
                    return Math.Abs(A - 1) < 1e-9 && Math.Abs(B) < 1e-9 &&
                           Math.Abs(C) < 1e-9 && Math.Abs(D - 1) < 1e-9 &&
                           Math.Abs(E) < 1e-9 && Math.Abs(F) < 1e-9;
                }
            }

            public static Matrix2D Translate(double x, double y)
            {
                return new Matrix2D(1, 0, 0, 1, x, y);
            }

            public static Matrix2D Scale(double x, double y)
            {
                return new Matrix2D(x, 0, 0, y, 0, 0);
            }

            public static Matrix2D Rotate(double radians)
            {
                var cosine = Math.Cos(radians);
                var sine = Math.Sin(radians);
                return new Matrix2D(cosine, sine, -sine, cosine, 0, 0);
            }

            public static Matrix2D Multiply(Matrix2D left, Matrix2D right)
            {
                return new Matrix2D(
                    left.A * right.A + left.C * right.B,
                    left.B * right.A + left.D * right.B,
                    left.A * right.C + left.C * right.D,
                    left.B * right.C + left.D * right.D,
                    left.A * right.E + left.C * right.F + left.E,
                    left.B * right.E + left.D * right.F + left.F);
            }

            public string ToWpfString()
            {
                return string.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5}",
                    Format(A), Format(B), Format(C), Format(D), Format(E), Format(F));
            }
        }
    }

    public sealed class SvgConversionResult
    {
        public bool Success { get; private set; }
        public string Template { get; private set; }
        public string Error { get; private set; }
        public int PathCount { get; private set; }
        public IList<string> Warnings { get; private set; }

        public static SvgConversionResult Ok(string template, int pathCount, List<string> warnings)
        {
            return new SvgConversionResult
            {
                Success = true,
                Template = template,
                PathCount = pathCount,
                Warnings = warnings,
                Error = null
            };
        }

        public static SvgConversionResult Fail(string error, List<string> warnings)
        {
            return new SvgConversionResult
            {
                Success = false,
                Template = null,
                PathCount = 0,
                Warnings = warnings,
                Error = error
            };
        }
    }
}
