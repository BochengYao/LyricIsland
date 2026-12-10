using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LyricHover.App.Fullscreen
{
    public sealed class RefractionSlider : Slider
    {
        private const double ThumbWidth = 20;
        private const double ThumbHeight = 16;
        private const double SampleWidth = 45;
        private const double SampleHeight = 40;
        private static readonly Brush BlueTrackAccent = FrozenBrush(Color.FromRgb(10, 132, 255));

        private static readonly DependencyProperty LiftProperty = DependencyProperty.Register(
            "Lift", typeof(double), typeof(RefractionSlider), new PropertyMetadata(0d, LiftChanged));

        public static readonly DependencyProperty CanRefractProperty = DependencyProperty.Register(
            nameof(CanRefract), typeof(bool), typeof(RefractionSlider), new PropertyMetadata(false));
        public static readonly DependencyProperty TrackBackgroundProperty = DependencyProperty.Register(
            nameof(TrackBackground), typeof(Brush), typeof(RefractionSlider),
            new PropertyMetadata(FrozenBrush(Color.FromArgb(85, 255, 255, 255))));
        public static readonly DependencyProperty TrackAccentProperty = DependencyProperty.Register(
            nameof(TrackAccent), typeof(Brush), typeof(RefractionSlider), new PropertyMetadata(BlueTrackAccent));

        private Thumb thumb;
        private Track track;
        private Border thumbFace;
        private Border lens;
        private Border trackFill;
        private SettingsGlassEffect shader;
        private SettingsGlassBackdrop.FrostedSample frostedSample;
        private bool dragging;
        private bool trackPointerHeld;
        private bool followingLayout;

        public bool CanRefract => (bool)GetValue(CanRefractProperty);
        public bool AllowTrackDrag { get; set; } = true;

        public Brush TrackAccent
        {
            get => (Brush)GetValue(TrackAccentProperty);
            set => SetValue(TrackAccentProperty, value);
        }
        public Brush TrackBackground
        {
            get => (Brush)GetValue(TrackBackgroundProperty);
            set => SetValue(TrackBackgroundProperty, value);
        }

        public RefractionSlider()
        {
            Loaded += (sender, args) =>
            {
                RenderCapability.TierChanged += OnRenderingTierChanged;
                RefreshAvailability();
            };
            Unloaded += (sender, args) =>
            {
                RenderCapability.TierChanged -= OnRenderingTierChanged;
                StopLift();
            };
            IsVisibleChanged += (sender, args) =>
            {
                if (!IsVisible) StopLift();
            };
        }

        public override void OnApplyTemplate()
        {
            StopLift();
            if (thumb != null)
            {
                thumb.DragStarted -= StartDrag;
                thumb.DragDelta -= MoveDrag;
                thumb.DragCompleted -= EndDrag;
            }
            base.OnApplyTemplate();
            trackFill = GetTemplateChild("RefractionTrackFill") as Border;
            track = GetTemplateChild("PART_Track") as Track;
            thumb = track?.Thumb;
            thumbFace = null;
            lens = null;
            if (thumb != null)
            {
                thumb.ApplyTemplate();
                thumbFace = thumb.Template?.FindName("RefractionThumbFace", thumb) as Border;
                lens = thumb.Template?.FindName("RefractionLens", thumb) as Border;
                if (lens != null)
                {
                    thumb.DragStarted += StartDrag;
                    thumb.DragDelta += MoveDrag;
                    thumb.DragCompleted += EndDrag;
                }
            }
            UpdateTrack();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateTrack();
        }

        protected override void OnValueChanged(double oldValue, double newValue)
        {
            base.OnValueChanged(oldValue, newValue);
            UpdateTrack();
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (AllowTrackDrag && lens != null && IsEnabled && thumb?.IsMouseOver == false &&
                SettingsGlass.GetEnabled(this) && CaptureMouse())
            {
                Focus();
                trackPointerHeld = true;
                UpdateValueFromPointer(e);
                LiftThumb();
                e.Handled = true;
                return;
            }
            base.OnPreviewMouseLeftButtonDown(e);
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            if (trackPointerHeld && e.LeftButton == MouseButtonState.Pressed)
            {
                UpdateValueFromPointer(e);
            }
            base.OnPreviewMouseMove(e);
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (trackPointerHeld)
            {
                UpdateValueFromPointer(e);
                EndTrackPress();
                ReleaseMouseCapture();
                e.Handled = true;
                return;
            }
            base.OnPreviewMouseLeftButtonUp(e);
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            if (trackPointerHeld && !IsMouseCaptured)
            {
                EndTrackPress();
            }
            base.OnLostMouseCapture(e);
        }

        private void UpdateValueFromPointer(MouseEventArgs args)
        {
            var value = track.ValueFromPoint(args.GetPosition(track));
            if (!double.IsNaN(value))
            {
                SetCurrentValue(ValueProperty, Math.Max(Minimum, Math.Min(Maximum, value)));
                UpdateLens();
            }
        }

        private void EndTrackPress()
        {
            trackPointerHeld = false;
            EndDrag(this, null);
        }

        private void OnRenderingTierChanged(object sender, EventArgs args) => RefreshAvailability();

        private void RefreshAvailability()
        {
            SetValue(CanRefractProperty, SettingsGlassEffect.IsSupported);
        }

        private void UpdateTrack()
        {
            if (trackFill != null)
            {
                trackFill.Width = Math.Max(0, TrackCenter());
            }
        }

        private double TrackCenter()
        {
            var width = thumb?.ActualWidth > 0 ? thumb.ActualWidth : ThumbWidth;
            return ActualWidth <= width ? ActualWidth / 2 :
                width / 2 + (ActualWidth - width) * (Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0);
        }

        private void StartDrag(object sender, DragStartedEventArgs args) => LiftThumb();

        private void LiftThumb()
        {
            if (lens == null || thumbFace == null || !CanRefract || !SettingsGlass.GetEnabled(this))
            {
                return;
            }
            dragging = true;
            if (shader != null)
            {
                AnimateLift(1);
                return;
            }
            sampledCenter = double.NaN;
            shader = new SettingsGlassEffect();
            var dark = SettingsGlass.GetDark(this);
            shader.SetCapsuleMaterial(dark, SettingsGlassBackdrop.Tint(dark));
            shader.SetSegmentBodyOptics(6.5, false);
            frostedSample = new SettingsGlassBackdrop.FrostedSample(0);
            lens.Background = new VisualBrush(frostedSample.Visual)
            {
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, SampleWidth, SampleHeight),
                Stretch = Stretch.Fill
            };
            lens.Effect = shader;
            lens.Visibility = Visibility.Visible;
            if (!followingLayout)
            {
                LayoutUpdated += UpdateSamplePosition;
                followingLayout = true;
            }
            AnimateLift(1);
        }

        private void MoveDrag(object sender, DragDeltaEventArgs args) => UpdateLens();

        private void EndDrag(object sender, DragCompletedEventArgs args)
        {
            if (dragging)
            {
                dragging = false;
                AnimateLift(0);
            }
        }

        private void AnimateLift(double target)
        {
            if (!SettingsGlass.GetMotion(this))
            {
                SetValue(LiftProperty, target);
                UpdateLens();
                if (target == 0) StopLift();
                return;
            }

            var duration = TimeSpan.FromMilliseconds(target == 1 ? 125 : 190);
            var current = (double)GetValue(LiftProperty);
            var animation = new DoubleAnimation(target == 1 ? Math.Max(0.24, current) : current, target, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            if (target == 0) animation.Completed += (sender, args) => { if (!dragging) StopLift(); };
            BeginAnimation(LiftProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }

        private void StopLift()
        {
            dragging = false;
            var releaseCapture = trackPointerHeld && IsMouseCaptured;
            trackPointerHeld = false;
            if (releaseCapture) ReleaseMouseCapture();
            LayoutUpdated -= UpdateSamplePosition;
            followingLayout = false;
            if (lens != null)
            {
                lens.Visibility = Visibility.Collapsed;
                lens.Effect = null;
                lens.Background = null;
            }
            if (thumbFace != null) thumbFace.Opacity = 1;
            shader?.Release();
            shader = null;
            frostedSample = null;
            BeginAnimation(LiftProperty, null);
            SetValue(LiftProperty, 0d);
        }

        private static void LiftChanged(DependencyObject element, DependencyPropertyChangedEventArgs args) =>
            ((RefractionSlider)element).UpdateLens();

        private double sampledCenter = double.NaN;
        private Point? sampledAmbient;

        private void UpdateSamplePosition(object sender, EventArgs args) => UpdateLens();

        private void UpdateLens()
        {
            if (shader == null || lens == null || ActualWidth < ThumbWidth)
            {
                return;
            }

            var progress = (double)GetValue(LiftProperty);
            var opacity = Math.Max(0, Math.Min(1, progress));
            var growth = SettingsGlass.GetMotion(this) ? progress : 0;
            var height = ThumbHeight + 4 * growth;
            Canvas.SetLeft(lens, (thumb.ActualWidth - SampleWidth) / 2);
            Canvas.SetTop(lens, (thumb.ActualHeight - SampleHeight) / 2);
            lens.Opacity = opacity;
            thumbFace.Opacity = 1 - opacity;
            shader.SetGeometry(new Size(SampleWidth, SampleHeight), new Size(ThumbWidth + 5 * growth, height),
                height / 2, 2, 4, height / 2);

            var center = TrackCenter();
            var sampleTopLeft = new Point(center - SampleWidth / 2, ActualHeight / 2 - SampleHeight / 2);
            var ambient = SettingsGlass.GetBackdrop(this);
            var ambientOrigin = SettingsGlassBackdrop.TryGetOrigin(this, sampleTopLeft, out var origin, ambient)
                ? (Point?)origin : null;
            if (center == sampledCenter && ambientOrigin == sampledAmbient)
            {
                return;
            }

            sampledCenter = center;
            sampledAmbient = ambientOrigin;
            var sampleBounds = new Rect(0, 0, SampleWidth, SampleHeight);
            frostedSample.Update(sampleBounds, ambient, ambientOrigin, draw =>
            {
                var trackStart = SampleWidth / 2 - center;
                var trackY = SampleHeight / 2 - 3;
                draw.DrawRoundedRectangle(TrackBackground, null, new Rect(trackStart, trackY, ActualWidth, 6), 3, 3);
                draw.DrawRoundedRectangle(TrackAccent, null, new Rect(trackStart, trackY, center, 6), 3, 3);
            });
        }

        private static Brush FrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

    }
}
