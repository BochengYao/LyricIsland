using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LyricHover.App
{
    public enum SettingsGlassShape
    {
        Pill,
        CheckBox,
        SwitchTrack,
        SwitchKnob,
        SliderKnob,
        SegmentKnob,
        SegmentTrack,
        ScrollThumb,
        Selection,
        Field,
        Popup,
        Panel,
        SidebarCapsule
    }

    public sealed class SettingsGlassChrome : Border
    {
        private const double SampleMargin = 10;
        private static readonly Pen DiffusePanelRim = CreateDiffusePanelRim();
        private readonly DrawingVisual surface = new DrawingVisual();
        private SettingsGlassEffect shader;
        private Visual popupBackdrop;
        private Visual panelBackdrop;
        private bool panelBackdropIsDiffuse;
        private ContentControl[] segmentOptions;
        private Rect[] segmentLabelBounds;
        private string[] segmentLabelText;
        private Brush[] segmentLabelForeground;
        private DrawingVisual segmentInk;
        private SettingsGlassEffect segmentInkShader;
        private SettingsGlassBackdrop.FrostedSample frostedSample;
        private double sampleBlurRadius;
        private Point? sampleOrigin;
        private bool observingLayout;
        private bool switchHeld;
        private bool switchPointerHeld;
        private double SwitchGlassAmount => Math.Clamp(Lens, 0, 1);

        public static readonly DependencyProperty LensProperty = DependencyProperty.Register(
            nameof(Lens), typeof(double), typeof(SettingsGlassChrome),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TrackFillProperty = DependencyProperty.Register(
            nameof(TrackFill), typeof(Brush), typeof(SettingsGlassChrome),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public SettingsGlassShape Shape { get; set; }
        public Brush TrackFill
        {
            get => (Brush)GetValue(TrackFillProperty);
            set => SetValue(TrackFillProperty, value);
        }

        public double Lens
        {
            get => (double)GetValue(LensProperty);
            set => SetValue(LensProperty, value);
        }

        public SettingsGlassChrome()
        {
            AddVisualChild(surface);
            MouseEnter += HoverChanged;
            MouseLeave += HoverChanged;
            MouseMove += (sender, args) => UpdateGlow(args.GetPosition(this));
            IsVisibleChanged += (sender, args) =>
            {
                if (!IsVisible) ReleaseSurface();
                InvalidateVisual();
            };
            Unloaded += (sender, args) => ReleaseSurface();
        }

        // Draw the glass and its optional refracted ink beneath the chrome's own child content.
        protected override int VisualChildrenCount => base.VisualChildrenCount + (segmentInk == null ? 1 : 2);
        protected override Visual GetVisualChild(int index)
        {
            if (index == 0) return surface;
            if (segmentInk != null && index == 1) return segmentInk;
            return base.GetVisualChild(index - (segmentInk == null ? 1 : 2));
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
        {
            base.OnPropertyChanged(args);
            if (args.Property == BackgroundProperty)
            {
                // The shader copies the brush's color. WPF can update a shared brush without redrawing its border.
                if (shader != null && UseGlass())
                {
                    ApplyMaterial(Shape == SettingsGlassShape.Panel, Shape == SettingsGlassShape.Popup);
                }
                else
                {
                    InvalidateVisual();
                }
            }
            else if (args.Property == SettingsGlass.EnabledProperty || args.Property == SettingsGlass.DarkProperty ||
                args.Property == SettingsGlass.BackdropProperty ||
                args.Property == SettingsGlass.UseSimpleControlChromeProperty ||
                args.Property == SettingsGlass.PressedProperty ||
                (args.Property == RenderTransformProperty && Shape == SettingsGlassShape.SegmentKnob))
            {
                if (args.Property == SettingsGlass.EnabledProperty && !(bool)args.NewValue)
                {
                    if (Shape == SettingsGlassShape.SwitchKnob) SetSwitchPointerHeld(false);
                    ReleaseSurface();
                }
                InvalidateVisual();
            }
        }

        private void HoverChanged(object sender, MouseEventArgs args)
        {
            if (!SettingsGlass.GetEnabled(this))
            {
                return;
            }
            InvalidateVisual();
            if (Shape == SettingsGlassShape.Pill || Shape == SettingsGlassShape.Selection ||
                Shape == SettingsGlassShape.ScrollThumb)
            {
                SettingsGlass.UpdateFeedback(this);
            }
        }

        internal void SetSwitchHeld(bool held)
        {
            held = (held || switchPointerHeld) && SettingsGlass.GetEnabled(this) && SettingsGlassEffect.IsSupported;
            if (switchHeld == held)
            {
                return;
            }
            switchHeld = held;
            var current = Lens;
            BeginAnimation(LensProperty, null);
            Lens = held ? 1 : 0;
            if (SettingsGlass.GetMotion(this))
            {
                BeginAnimation(LensProperty, new DoubleAnimation(held ? Math.Max(0.24, current) : current,
                    Lens, TimeSpan.FromMilliseconds(held ? 115 : 220))
                {
                    FillBehavior = FillBehavior.Stop,
                    EasingFunction = new CubicEase { EasingMode = held ? EasingMode.EaseOut : EasingMode.EaseInOut }
                });
            }
        }

        internal void SetSwitchPointerHeld(bool held)
        {
            switchPointerHeld = held;
            SetSwitchHeld(SettingsGlass.GetPressed(this));
        }

        internal void SetPopupBackdrop(Visual backdrop)
        {
            popupBackdrop = backdrop;
            InvalidateVisual();
        }

        internal void SetPanelBackdrop(Visual backdrop, bool alreadyDiffuse = false)
        {
            panelBackdrop = backdrop;
            panelBackdropIsDiffuse = alreadyDiffuse;
            RemoveFrostedSample();
            InvalidateVisual();
        }

        internal void SetSegmentOptions(ContentControl[] options)
        {
            segmentOptions = options;
            segmentLabelBounds = new Rect[options.Length];
            segmentLabelText = new string[options.Length];
            segmentLabelForeground = new Brush[options.Length];
            InvalidateVisual();
        }

        internal void SetSidebarOptions(ContentControl[] options)
        {
            segmentOptions = options;
            InvalidateVisual();
        }

        internal void AnimatePopupOpening(bool animate, Action completed = null)
        {
            if (!animate || ActualWidth <= 0 || ActualHeight <= 0)
            {
                ClearValue(ClipProperty);
                completed?.Invoke();
                return;
            }

            var full = new Rect(-2, -2, ActualWidth + 4, ActualHeight + 4);
            var height = Math.Min((Clip as RectangleGeometry)?.Rect.Height ?? 0, full.Height);
            var start = new Rect(full.X, full.Y, full.Width, height);
            var reveal = new RectangleGeometry(start, 22, 22);
            Clip = reveal;
            var duration = TimeSpan.FromMilliseconds(completed == null ? 320 : 235);
            var opening = new RectAnimation(full, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            opening.Completed += (sender, args) =>
            {
                if (ReferenceEquals(Clip, reveal)) ClearValue(ClipProperty);
                InvalidateVisual();
                completed?.Invoke();
            };
            reveal.BeginAnimation(RectangleGeometry.RectProperty, opening);
        }

        internal void AnimatePopupClosing(Action completed)
        {
            var full = new Rect(-2, -2, ActualWidth + 4, ActualHeight + 4);
            var start = (Clip as RectangleGeometry)?.Rect ?? full;
            var end = new Rect(full.X, full.Top, full.Width, 0);
            var reveal = new RectangleGeometry(start, 22, 22);
            Clip = reveal;
            var duration = TimeSpan.FromMilliseconds(175);
            var close = new RectAnimation(start, end, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            close.Completed += (sender, args) => completed();
            reveal.BeginAnimation(RectangleGeometry.RectProperty, close);
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if (!UseGlass())
            {
                ReleaseSurface();
                base.OnRender(drawing);
                return;
            }

            var bounds = new Rect(RenderSize);
            if (Shape == SettingsGlassShape.Panel && panelBackdropIsDiffuse)
            {
                DrawDiffusePanel(drawing, bounds);
                return;
            }
            drawing.DrawRectangle(Brushes.Transparent, null, bounds);
            var isThumb = Shape == SettingsGlassShape.SwitchKnob;
            var isPanel = Shape == SettingsGlassShape.Panel;
            var isPopup = Shape == SettingsGlassShape.Popup;
            if (isThumb)
            {
                var lift = SwitchGlassAmount;
                bounds.Inflate(5.5 * lift, 2.5 * lift);
            }

            var radius = isPanel || Shape == SettingsGlassShape.Field ?
                Math.Min(CornerRadius.TopLeft, Math.Min(bounds.Width, bounds.Height) / 2) :
                Shape == SettingsGlassShape.CheckBox ? 5 :
                isPopup ? Math.Min(22, Math.Min(bounds.Height, bounds.Width) / 2) :
                Math.Min(bounds.Width, bounds.Height) / 2;
            var sampleBounds = bounds;
            sampleBounds.Inflate(SampleMargin, SampleMargin);
            if (shader == null)
            {
                shader = new SettingsGlassEffect();
                surface.Effect = shader;
            }
            surface.Offset = (Vector)sampleBounds.Location;
            var isSegment = Shape == SettingsGlassShape.SegmentKnob;
            var halfSize = Math.Min(bounds.Width, bounds.Height) / 2;
            var bevel = Math.Min(isPopup ? 37 : isPanel ? 28 : 12, halfSize);
            if (Shape == SettingsGlassShape.SidebarCapsule)
            {
                DrawSidebarCapsule(sampleBounds, bounds.Size, radius);
                return;
            }
            shader.SetGeometry(sampleBounds.Size, bounds.Size, radius,
                2, isSegment ? 0 : bevel * (isPopup ? 0.58 : isPanel || switchHeld ? 0.45 : 0.32), bevel);
            if (isSegment)
            {
                var vertical = 0.69 - 0.12 * Lens;
                var lateral = 6.5 + 3.0 * Lens;
                var hasLabels = SampleSegmentLabels(sampleBounds, bounds.Size, radius, vertical, lateral);
                // Vertical displacement belongs to the label layer. Applying it to the body pulls the rail's edges inward.
                shader.SetSegmentBodyOptics(lateral, hasLabels);
            }
            else if (isThumb)
            {
                shader.SetSegmentBodyOptics(6.5 * SwitchGlassAmount, false);
            }
            else if (isPopup)
            {
                shader.SetPopupDiffusion(12);
            }
            ApplyMaterial(isPanel, isPopup);
            UpdateGlow(IsMouseOver ? Mouse.GetPosition(this) : new Point());

            sampleOrigin = GetSampleOrigin(sampleBounds.Location);
            var sample = new Rect(sampleBounds.Size);
            UpdateFrostedSample(sample, sampleBounds.Location, isPanel, isPopup);
            using (var input = surface.RenderOpen())
            {
                input.DrawRectangle(Brushes.Transparent, null, sample);
                if (Shape == SettingsGlassShape.SegmentTrack)
                {
                    DrawSegmentTrack(input, new Rect(new Point(-sampleBounds.X, -sampleBounds.Y), bounds.Size));
                }
            }

            if ((sampleOrigin.HasValue || isThumb) && !observingLayout)
            {
                LayoutUpdated += UpdateSamplePosition;
                observingLayout = true;
            }
        }

        private void DrawDiffusePanel(DrawingContext drawing, Rect bounds)
        {
            var radius = Math.Min(CornerRadius.TopLeft, Math.Min(bounds.Width, bounds.Height) / 2);
            drawing.DrawRoundedRectangle(Background, null, bounds, radius, radius);
            if (SettingsGlassBackdrop.TryGetOrigin(this, new Point(), out var origin, panelBackdrop))
            {
                drawing.PushClip(new RectangleGeometry(bounds, radius, radius));
                SettingsGlassBackdrop.DrawVisual(drawing, panelBackdrop, bounds, origin, 0.28);
                drawing.Pop();
            }
            drawing.DrawRoundedRectangle(null, DiffusePanelRim, bounds, radius, radius);
        }

        private static Pen CreateDiffusePanelRim()
        {
            var rim = new Pen(new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), 1);
            rim.Freeze();
            return rim;
        }

        private void ApplyMaterial(bool isPanel, bool isPopup)
        {
            var dark = SettingsGlass.GetDark(this);
            if (isPopup)
            {
                shader.SetFrostedMaterial(dark, SettingsGlassBackdrop.Tint(dark), 0.92, 0.41, 0.71);
                return;
            }

            var background = (Background as SolidColorBrush)?.Color;
            if (isPanel)
            {
                var opacity = panelBackdrop != null ? 0.86 : (background?.A ?? 255) / 255d;
                shader.SetFrostedMaterial(dark, SettingsGlassBackdrop.Tint(dark), opacity, 0.32, 0.43);
                return;
            }

            if (Shape == SettingsGlassShape.SwitchKnob)
            {
                shader.SetCapsuleMaterial(dark, SettingsGlassBackdrop.Tint(dark), background ?? Colors.White, SwitchGlassAmount);
                return;
            }
            if (Shape == SettingsGlassShape.SliderKnob)
            {
                shader.SetFrostedMaterial(dark, background ?? Colors.White, 0.96, 0.12, 0.26);
                return;
            }
            var tint = SettingsGlassBackdrop.Tint(dark);
            if (background.HasValue)
            {
                // Templates can specify a translucent white highlight on a dark control.
                // Resolve its alpha against the material tint before using it as a shader color.
                var overlay = background.Value;
                var alpha = overlay.A / 255d;
                tint = Color.FromRgb(
                    (byte)Math.Round(tint.R + (overlay.R - tint.R) * alpha),
                    (byte)Math.Round(tint.G + (overlay.G - tint.G) * alpha),
                    (byte)Math.Round(tint.B + (overlay.B - tint.B) * alpha));
            }
            var chroma = Math.Max(tint.R, Math.Max(tint.G, tint.B)) - Math.Min(tint.R, Math.Min(tint.G, tint.B));
            var accented = chroma >= 40;
            if (Shape == SettingsGlassShape.SegmentKnob)
            {
                shader.SetCapsuleMaterial(dark, tint);
                return;
            }
            if (Shape == SettingsGlassShape.SegmentTrack)
            {
                shader.SetFrostedMaterial(dark, tint, 0.68, 0.75, 0.85);
                return;
            }
            shader.SetFrostedMaterial(dark, tint, accented ? 0.89 : 0.68,
                accented ? 0.10 : 0.27, accented ? 0.20 : 0.42);
        }

        private void UpdateFrostedSample(Rect sample, Point sampleTopLeft, bool isPanel, bool isPopup)
        {
            var track = Shape == SettingsGlassShape.SwitchKnob && TrackFill != null
                ? VisualTreeHelper.GetParent(this) as FrameworkElement : null;
            if (!sampleOrigin.HasValue && track == null)
            {
                RemoveFrostedSample();
                return;
            }

            var smallRadius = Shape == SettingsGlassShape.SwitchKnob ? 0 : Shape == SettingsGlassShape.SegmentKnob ? 1 : 5;
            var blurRadius = isPanel ? 20 : isPopup ? 6 : smallRadius;
            if (frostedSample == null || sampleBlurRadius != blurRadius)
            {
                RemoveFrostedSample();
                sampleBlurRadius = blurRadius;
                frostedSample = new SettingsGlassBackdrop.FrostedSample(blurRadius);
                surface.Children.Add(frostedSample.Visual);
            }

            var source = isPopup ? popupBackdrop : GetBackdropSource();
            Action<DrawingContext> drawTrack = null;
            if (Shape == SettingsGlassShape.SegmentKnob && source is SettingsGlassChrome segmentTrack && sampleOrigin.HasValue)
            {
                var origin = sampleOrigin.Value;
                var trackBounds = new Rect(new Point(-origin.X, -origin.Y), segmentTrack.RenderSize);
                source = null;
                drawTrack = drawing =>
                {
                    drawing.DrawRectangle(Brushes.Transparent, null, sample);
                    segmentTrack.DrawSegmentTrack(drawing, trackBounds, drawOutline: false);
                };
            }
            else if (track != null)
            {
                var bounds = new Rect((Point)(track.TranslatePoint(new Point(), this) - sampleTopLeft), track.RenderSize);
                drawTrack = drawing => drawing.DrawRoundedRectangle(TrackFill, null, bounds, bounds.Height / 2, bounds.Height / 2);
            }
            frostedSample.Update(sample, source, sampleOrigin, drawTrack);
        }

        private void DrawSegmentTrack(DrawingContext drawing, Rect bounds, bool drawOutline = true)
        {
            var radius = bounds.Height / 2;
            drawing.DrawRoundedRectangle(Background, null, bounds, radius, radius);
            if (drawOutline && BorderBrush != null && bounds.Width > 3 && bounds.Height > 3)
            {
                bounds.Inflate(-1.4, -1.4);
                drawing.DrawRoundedRectangle(null, new Pen(BorderBrush, 1.6), bounds, radius - 1.4, radius - 1.4);
            }
        }

        private bool SampleSegmentLabels(Rect sampleBounds, Size capsuleSize, double radius, double vertical, double lateral)
        {
            if (segmentOptions == null)
            {
                return false;
            }

            var sample = new Rect(sampleBounds.Size);
            EnsureSegmentInk();

            var complete = true;
            using (var ink = segmentInk.RenderOpen())
            {
                ink.PushClip(new RectangleGeometry(sample));
                ink.DrawRectangle(Brushes.Transparent, null, sample);
                for (var index = 0; index < segmentOptions.Length; index++)
                {
                    var option = segmentOptions[index];
                    var label = GetSegmentLabel(option);
                    var bounds = GetSegmentLabelBounds(label, sampleBounds.Location);
                    var content = option.Content as string;
                    segmentLabelBounds[index] = bounds;
                    segmentLabelText[index] = content;
                    segmentLabelForeground[index] = option.Foreground;
                    if (bounds.IsEmpty || content == null)
                    {
                        complete = false;
                        continue;
                    }
                    var typeface = new Typeface(option.FontFamily, option.FontStyle, option.FontWeight, option.FontStretch);
                    var text = new FormattedText(content, CultureInfo.CurrentUICulture, label.FlowDirection, typeface,
                        option.FontSize, option.Foreground, null, TextOptions.GetTextFormattingMode(label),
                        VisualTreeHelper.GetDpi(label).PixelsPerDip);
                    var position = new Point(bounds.X + (bounds.Width - text.WidthIncludingTrailingWhitespace) / 2,
                        bounds.Y + (bounds.Height - text.Height) / 2);
                    ink.DrawText(text, position);
                }
                ink.Pop();
            }
            segmentInk.Offset = (Vector)sampleBounds.Location;
            segmentInkShader.SetGeometry(sampleBounds.Size, capsuleSize, radius, 2, 0);
            segmentInkShader.SetSegmentLabelOptics(vertical, lateral);
            segmentInk.Opacity = complete ? 1 : 0;
            // Draw above the option visuals only when the shader can replace all of their labels.
            Panel.SetZIndex(this, complete ? 2 : 0);
            return complete;
        }

        private void DrawSidebarCapsule(Rect sampleBounds, Size capsuleSize, double radius)
        {
            var dark = SettingsGlass.GetDark(this);
            var tint = (Background as SolidColorBrush)?.Color ?? SettingsGlassBackdrop.Tint(dark);
            var lateral = 6.5 + 3 * Lens;
            shader.SetGeometry(sampleBounds.Size, capsuleSize, radius, 2, 0,
                Math.Min(12, capsuleSize.Height / 2));
            shader.SetCapsuleMaterial(dark, tint);
            shader.SetSegmentBodyOptics(lateral, true);
            var sample = new Rect(sampleBounds.Size);
            using (var input = surface.RenderOpen())
                input.DrawRectangle(TrackFill ?? Background, null, sample);

            EnsureSegmentInk();
            segmentInk.Offset = (Vector)sampleBounds.Location;
            segmentInkShader.SetGeometry(sampleBounds.Size, capsuleSize, radius, 2, 0);
            segmentInkShader.SetSegmentLabelOptics(0.69 - 0.12 * Lens, lateral);
            var presentationSource = PresentationSource.FromVisual(this);
            using (var ink = segmentInk.RenderOpen())
            {
                ink.PushClip(new RectangleGeometry(sample));
                ink.DrawRectangle(Brushes.Transparent, null, sample);
                foreach (var option in segmentOptions ?? Array.Empty<ContentControl>())
                {
                    if (!option.IsVisible || !(option.Content is FrameworkElement content) ||
                        content.ActualWidth <= 0 || content.ActualHeight <= 0 ||
                        presentationSource == null || presentationSource != PresentationSource.FromVisual(content))
                        continue;
                    var bounds = content.TransformToVisual(this).TransformBounds(new Rect(content.RenderSize));
                    bounds.Offset(-sampleBounds.X, -sampleBounds.Y);
                    if (bounds.IntersectsWith(sample))
                        SettingsGlassBackdrop.DrawVisual(ink, content, bounds, new Point(), option.Opacity, content.RenderSize);
                }
                ink.Pop();
            }
        }

        private void EnsureSegmentInk()
        {
            if (segmentInk != null) return;
            segmentInkShader = new SettingsGlassEffect();
            segmentInk = new DrawingVisual { Effect = segmentInkShader };
            AddVisualChild(segmentInk);
        }

        private static FrameworkElement GetSegmentLabel(ContentControl option) =>
            option.Template?.FindName("SegmentLabel", option) as FrameworkElement;

        private Rect GetSegmentLabelBounds(FrameworkElement label, Point origin)
        {
            if (label == null || label.ActualWidth <= 0 || label.ActualHeight <= 0)
            {
                return Rect.Empty;
            }
            var position = label.TranslatePoint(new Point(), this) - origin;
            return new Rect((Point)position, label.RenderSize);
        }

        private void RemoveFrostedSample()
        {
            if (frostedSample != null)
            {
                surface.Children.Remove(frostedSample.Visual);
                frostedSample = null;
            }
        }

        private bool UseGlass()
        {
            if (SettingsGlass.GetUseSimpleControlChrome(this) &&
                (Shape == SettingsGlassShape.Pill || Shape == SettingsGlassShape.Selection ||
                 Shape == SettingsGlassShape.Field || Shape == SettingsGlassShape.CheckBox ||
                 Shape == SettingsGlassShape.ScrollThumb || Shape == SettingsGlassShape.SegmentTrack ||
                 Shape == SettingsGlassShape.SegmentKnob || Shape == SettingsGlassShape.SliderKnob ||
                 (Shape == SettingsGlassShape.SwitchTrack && TemplatedParent is Fullscreen.RefractionSlider)))
                return false;
            if (!IsVisible || !SettingsGlass.GetEnabled(this) || !SettingsGlassEffect.IsSupported ||
                ActualWidth < 2 || ActualHeight < 2)
            {
                return false;
            }
            return (Shape != SettingsGlassShape.Selection && Shape != SettingsGlassShape.SliderKnob) ||
                SettingsGlass.GetPressed(this) ||
                (Background != null && !(Background is SolidColorBrush brush && brush.Color.A == 0));
        }

        private void UpdateGlow(Point pointer)
        {
            shader?.SetGlow(pointer - new Vector(ActualWidth / 2, ActualHeight / 2),
                Math.Max(20, ActualWidth * 0.46), Shape == SettingsGlassShape.Panel ? 0 :
                SettingsGlass.GetPressed(this) ? 0.65 : IsMouseOver ? 0.24 : 0);
        }

        private Point? GetSampleOrigin(Point from)
        {
            if (Shape == SettingsGlassShape.Popup)
            {
                // WPF popups render in a separate HWND, so map through screen coordinates.
                if (popupBackdrop != null && PresentationSource.FromVisual(popupBackdrop) != null &&
                    PresentationSource.FromVisual(this) != null)
                {
                    return popupBackdrop.PointFromScreen(PointToScreen(from));
                }
                return null;
            }

            return SettingsGlassBackdrop.TryGetOrigin(this, from, out var origin, GetBackdropSource()) ? (Point?)origin : null;
        }

        private Visual GetBackdropSource()
        {
            if (Shape == SettingsGlassShape.SegmentKnob && VisualTreeHelper.GetParent(this) is Visual host &&
                VisualTreeHelper.GetParent(host) is SettingsGlassChrome track)
            {
                return track;
            }
            return panelBackdrop ?? SettingsGlass.GetBackdrop(this);
        }

        private void UpdateSamplePosition(object sender, EventArgs args)
        {
            var origin = (Point)surface.Offset;
            if (GetSampleOrigin(origin) != sampleOrigin)
            {
                InvalidateVisual();
                return;
            }
            if (segmentOptions != null)
            {
                for (var index = 0; index < segmentOptions.Length; index++)
                {
                    var option = segmentOptions[index];
                    if (GetSegmentLabelBounds(GetSegmentLabel(option), origin) != segmentLabelBounds[index] ||
                        (option.Content as string) != segmentLabelText[index] ||
                        !ReferenceEquals(option.Foreground, segmentLabelForeground[index]))
                    {
                        InvalidateVisual();
                        break;
                    }
                }
            }
        }

        private void ReleaseSurface()
        {
            if (observingLayout)
            {
                LayoutUpdated -= UpdateSamplePosition;
                observingLayout = false;
            }
            if (shader == null)
            {
                return;
            }
            surface.Effect = null;
            if (segmentInk != null)
            {
                Panel.SetZIndex(this, 0);
                segmentInk.Effect = null;
                segmentInkShader.Release();
                RemoveVisualChild(segmentInk);
                segmentInk = null;
                segmentInkShader = null;
            }
            shader.Release();
            shader = null;
            RemoveFrostedSample();
            using (surface.RenderOpen()) { }
        }
    }
}
