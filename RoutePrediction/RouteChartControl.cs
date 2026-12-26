using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RouteChartControl : FrameworkElement
    {
        static readonly SolidColorBrush BackgroundBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1C)));
        static readonly SolidColorBrush GridBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x2D, 0x2D, 0x30)));
        static readonly SolidColorBrush InkBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x10)));
        static readonly SolidColorBrush ActiveBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x4F, 0xC3, 0xF7)));
        static readonly SolidColorBrush GoldBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xF2, 0xC9, 0x4C)));
        static readonly SolidColorBrush UnknownBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xB3, 0x9D, 0xDB)));
        static readonly SolidColorBrush InactiveBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x5A, 0x5A, 0x5A)));
        static readonly SolidColorBrush IDBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0x66)));
        static readonly Typeface BoldTypeface = new Typeface(
            new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        RouteChartLayout _layout;
        double _layoutWidth;
        Prediction _prediction;
        string _selected = string.Empty;

        internal event Action<string> NodeSelected;

        internal Prediction Prediction
        {
            get { return _prediction; }
            set
            {
                _prediction = value;
                _layout = null;
                InvalidateVisual();
            }
        }

        internal string Selected
        {
            get { return _selected; }
            set
            {
                _selected = value ?? string.Empty;
                InvalidateVisual();
            }
        }

        internal RouteChartControl()
        {
            SnapsToDevicePixels = true;
            IsHitTestVisible = true;
            ClipToBounds = true;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = availableSize.Width;
            if (double.IsInfinity(width) || double.IsNaN(width) || width <= 0)
                width = 800;
            return new Size(width, width * 0.6);
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            return new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_layout == null)
                return;

            var position = e.GetPosition(this);
            var id = RouteChartLayoutBuilder.NearestNode(_layout.Nodes, position.X, position.Y);
            if (!string.IsNullOrEmpty(id))
            {
                var handler = NodeSelected;
                if (handler != null)
                    handler(id);
                e.Handled = true;
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var width = ActualWidth;
            var height = ActualHeight;
            if (width <= 0 || height <= 0)
                return;

            var chartHeight = width * 0.6;
            dc.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, width, chartHeight));
            var gridPen = new Pen(GridBrush, 1);
            gridPen.Freeze();
            for (double x = 0; x < width; x += 26)
                dc.DrawLine(gridPen, new Point(x, 0), new Point(x, chartHeight));
            for (double y = 0; y < chartHeight; y += 26)
                dc.DrawLine(gridPen, new Point(0, y), new Point(width, y));

            if (Math.Abs(_layoutWidth - width) > 0.1 || _layout == null)
            {
                _layoutWidth = width;
                _layout = RouteChartLayoutBuilder.Layout(
                    _prediction ?? new Prediction(),
                    width);
            }

            for (var i = 0; i < _layout.Lines.Count; i++)
            {
                var line = _layout.Lines[i];
                if (line.Probability.HasValue && line.Probability.Value == 0)
                    DrawArrow(dc, line);
            }
            for (var i = 0; i < _layout.Lines.Count; i++)
            {
                var line = _layout.Lines[i];
                if (!line.Probability.HasValue || line.Probability.Value != 0)
                    DrawArrow(dc, line);
            }

            for (var i = 0; i < _layout.Labels.Count; i++)
                DrawLabel(dc, _layout.Labels[i]);

            var hasRoute = _prediction != null && _prediction.Paths.Count > 0;
            for (var i = 0; i < _layout.Nodes.Count; i++)
                DrawMarker(dc, _layout.Nodes[i], hasRoute);

            var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            for (var i = 0; i < _layout.Nodes.Count; i++)
            {
                var node = _layout.Nodes[i];
                var color = _selected == node.ID ? Brushes.White : IDBrush;
                var typeface = BoldTypeface;
                var fontSize = node.ID.Length > 1 ? 11.0 : 13.0;
                var text = new FormattedText(
                    node.ID,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    fontSize,
                    color,
                    pixelsPerDip);
                var shadow = new FormattedText(
                    node.ID,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    fontSize,
                    InkBrush,
                    pixelsPerDip);
                var origin = new Point(node.IDX - text.Width / 2, node.IDY - text.Height / 2);
                dc.DrawText(shadow, new Point(origin.X + 1.2, origin.Y + 1.2));
                dc.DrawText(text, origin);
            }
        }

        void DrawArrow(DrawingContext dc, RouteChartLine line)
        {
            var dx = line.To.X - line.From.X;
            var dy = line.To.Y - line.From.Y;
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0.001)
                return;

            var ux = dx / length;
            var uy = dy / length;
            var endX = line.To.X - ux * (line.To.Radius + 1);
            var endY = line.To.Y - uy * (line.To.Radius + 1);
            var active = !line.Probability.HasValue || line.Probability.Value != 0;
            var head = Math.Min(active ? 7 : 4, Math.Max(0, length - line.From.Radius - line.To.Radius - 1));
            Brush color;
            double thickness;
            Pen linePen;
            if (!active)
            {
                color = InactiveBrush;
                thickness = 1;
                linePen = new Pen(color, thickness) { DashStyle = new DashStyle(new double[] { 3, 4 }, 0) };
            }
            else if (!line.Probability.HasValue)
            {
                color = UnknownBrush;
                thickness = 2.7;
                linePen = new Pen(color, thickness) { DashStyle = new DashStyle(new double[] { 5, 3 }, 0) };
            }
            else if (line.Probability.Value >= 0.999999)
            {
                color = ActiveBrush;
                thickness = 2.7;
                linePen = new Pen(color, thickness);
            }
            else
            {
                color = GoldBrush;
                thickness = 2.7;
                linePen = new Pen(color, thickness);
            }
            linePen.Freeze();

            var startX = line.From.X + ux * line.From.Radius;
            var startY = line.From.Y + uy * line.From.Radius;
            dc.DrawLine(linePen, new Point(startX, startY),
                new Point(endX - ux * head * 0.7, endY - uy * head * 0.7));

            var arrowBrush = color as SolidColorBrush;
            var arrowPen = new Pen(color, 1);
            arrowPen.Freeze();
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(endX, endY), true, true);
                context.LineTo(new Point(
                    endX - head * (ux - uy / 2),
                    endY - head * (uy + ux / 2)), true, false);
                context.LineTo(new Point(
                    endX - head * (ux + uy / 2),
                    endY - head * (uy - ux / 2)), true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(arrowBrush ?? Brushes.White, arrowPen, geometry);
        }

        void DrawLabel(DrawingContext dc, RouteChartLabel label)
        {
            var color = label.Unknown ? UnknownBrush : GoldBrush;
            var pen = new Pen(color, 1);
            pen.Freeze();
            dc.DrawLine(pen, new Point(label.AnchorX, label.AnchorY), new Point(label.X, label.Y));
            dc.DrawRectangle(InkBrush, pen,
                new Rect(label.X - label.Width / 2, label.Y - 8, label.Width, 16));

            var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var text = new FormattedText(
                label.Text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                BoldTypeface,
                10,
                color,
                pixelsPerDip);
            dc.DrawText(text, new Point(label.X - text.Width / 2, label.Y - text.Height / 2));
        }

        void DrawMarker(DrawingContext dc, RouteChartNode node, bool hasRoute)
        {
            var selected = _selected == node.ID;
            var manual = node.Model.Type == 91;
            if (manual)
            {
                var r = node.Radius + 1;
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(new Point(node.X, node.Y - r), true, true);
                    context.LineTo(new Point(node.X + r, node.Y), true, false);
                    context.LineTo(new Point(node.X, node.Y + r), true, false);
                    context.LineTo(new Point(node.X - r, node.Y), true, false);
                }
                geometry.Freeze();
                var diamondPen = new Pen(GoldBrush, 1.8);
                diamondPen.Freeze();
                dc.DrawGeometry(InkBrush, diamondPen, geometry);
            }

            var icon = RouteNodeIconCache.Get(node.Icon);
            if (icon != null)
            {
                var size = manual ? node.Radius * 1.25 : (node.Radius - 1) * 2;
                var aspect = icon.Width / icon.Height;
                if (double.IsNaN(aspect) || aspect <= 0)
                    aspect = 1;
                var w = size * Math.Min(1, aspect);
                var h = size / Math.Max(1, aspect);
                var dim = hasRoute && node.Model.Probability.HasValue &&
                    node.Model.Probability.Value == 0 && !selected;
                if (dim)
                    dc.PushOpacity(0.55);
                dc.DrawImage(icon, new Rect(node.X - w / 2, node.Y - h / 2, w, h));
                if (dim)
                    dc.Pop();
            }
            else
            {
                var fill = manual ? GoldBrush : InactiveBrush;
                dc.DrawEllipse(InkBrush, new Pen(fill, 1.5), new Point(node.X, node.Y), node.Radius - 1, node.Radius - 1);
            }

            if (selected)
            {
                var selectedPen = new Pen(Brushes.White, 2);
                selectedPen.Freeze();
                dc.DrawEllipse(null, selectedPen, new Point(node.X, node.Y), node.Radius + 3, node.Radius + 3);
            }
        }

        static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }
    }
}
