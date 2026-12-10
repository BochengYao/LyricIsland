using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LyricHover.App
{
    internal static class SettingsGlassBackdrop
    {
        internal static Color Tint(bool dark) => dark ? Color.FromRgb(33, 33, 36) : Color.FromRgb(247, 247, 251);

        internal static bool TryGetOrigin(FrameworkElement owner, Point from, out Point origin, Visual backdrop = null)
        {
            backdrop = backdrop ?? SettingsGlass.GetBackdrop(owner);
            var source = PresentationSource.FromVisual(owner);
            if (backdrop != null && source != null && source == PresentationSource.FromVisual(backdrop))
            {
                origin = owner.TransformToVisual(backdrop).Transform(from);
                return true;
            }
            origin = new Point();
            return false;
        }

        internal static void DrawVisual(DrawingContext drawing, Visual visual, Rect bounds, Point origin,
            double opacity = 1, Size? sourceSize = null)
        {
            var brush = new VisualBrush(visual)
            {
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(origin, sourceSize ?? bounds.Size),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = bounds,
                Stretch = Stretch.Fill,
                Opacity = opacity
            };
            drawing.DrawRectangle(brush, null, bounds);
        }

        internal sealed class FrostedSample
        {
            private readonly DrawingVisual scene;
            private readonly double radius;

            internal ContainerVisual Visual { get; } = new ContainerVisual();

            internal FrostedSample(double radius)
            {
                this.radius = radius;
                scene = new DrawingVisual();
                if (radius > 0)
                {
                    var blur = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian };
                    blur.Freeze();
                    scene.Effect = blur;
                }
                Visual.Children.Add(scene);
            }

            internal void Update(Rect sample, Visual source, Point? origin, Action<DrawingContext> drawForeground = null)
            {
                // Pad the input before blurring so the sample does not fade along its edges.
                Visual.Clip = new RectangleGeometry(sample);
                var bounds = sample;
                bounds.Inflate(radius, radius);
                using (var drawing = scene.RenderOpen())
                {
                    if (source != null && origin.HasValue)
                    {
                        DrawVisual(drawing, source, bounds, origin.Value - new Vector(radius, radius));
                    }
                    drawForeground?.Invoke(drawing);
                }
            }
        }
    }
}
