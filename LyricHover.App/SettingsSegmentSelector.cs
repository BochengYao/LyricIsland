using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LyricHover.App
{
    public sealed class SettingsSegmentSelector : ListBox
    {
        private FrameworkElement segmentArea;
        private SettingsGlassChrome capsule;
        private TranslateTransform translation;
        private double segmentWidth;
        private double pointerStart;
        private double capsuleStart;
        private bool trackingPointer;
        private bool dragging;

        public SettingsSegmentSelector()
        {
            ItemContainerGenerator.StatusChanged += (sender, args) =>
            {
                if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated) SetCapsuleOptions();
            };
        }

        public override void OnApplyTemplate()
        {
            if (segmentArea != null) segmentArea.SizeChanged -= SegmentArea_SizeChanged;
            base.OnApplyTemplate();
            segmentArea = GetTemplateChild("PART_SegmentArea") as FrameworkElement;
            capsule = GetTemplateChild("PART_Capsule") as SettingsGlassChrome;
            translation = capsule == null ? null : new TranslateTransform();
            if (capsule != null) capsule.RenderTransform = translation;
            if (segmentArea != null) segmentArea.SizeChanged += SegmentArea_SizeChanged;
            SetCapsuleOptions();
            UpdateCapsule(false);
        }

        private void SetCapsuleOptions()
        {
            if (capsule == null) return;
            var options = Enumerable.Range(0, Items.Count)
                .Select(index => ItemContainerGenerator.ContainerFromIndex(index) as ContentControl).ToArray();
            if (options.Length > 0 && options.All(option => option != null)) capsule.SetSegmentOptions(options);
        }

        private void SegmentArea_SizeChanged(object sender, SizeChangedEventArgs args) => UpdateCapsule(false);

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            EnableInteractiveGlass();
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            EnableInteractiveGlass();
        }

        private void EnableInteractiveGlass()
        {
            if (SettingsGlass.GetUseSimpleControlChrome(this))
                SettingsGlass.SetUseSimpleControlChrome(this, false);
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            UpdateCapsule(true);
        }

        private void UpdateCapsule(bool animate)
        {
            if (capsule == null || segmentArea == null || Items.Count == 0) return;
            segmentWidth = segmentArea.ActualWidth / Items.Count;
            capsule.Width = segmentWidth;
            capsule.Visibility = SelectedIndex < 0 ? Visibility.Collapsed : Visibility.Visible;
            var from = translation.X;
            var target = Math.Max(0, SelectedIndex) * segmentWidth;
            translation.BeginAnimation(TranslateTransform.XProperty, null);
            translation.X = target;
            if (animate && IsLoaded && SettingsGlass.GetMotion(this) && Math.Abs(target - from) >= 0.5)
            {
                translation.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(220))
                {
                    FillBehavior = FillBehavior.Stop,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
            }
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            if (segmentWidth <= 0 || !(e.OriginalSource is DependencyObject source) ||
                !(ContainerFromElement(this, source) is ListBoxItem item) || !item.IsSelected || !CaptureMouse()) return;
            item.Focus();
            trackingPointer = true;
            pointerStart = e.GetPosition(segmentArea).X;
            capsuleStart = translation.X;
            capsule.Lens = 1;
            e.Handled = true;
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (!trackingPointer || !IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
            var delta = e.GetPosition(segmentArea).X - pointerStart;
            if (!dragging)
            {
                if (Math.Abs(delta) < SystemParameters.MinimumHorizontalDragDistance) return;
                dragging = true;
                translation.BeginAnimation(TranslateTransform.XProperty, null);
            }
            translation.X = Math.Max(0, Math.Min((Items.Count - 1) * segmentWidth, capsuleStart + delta));
            e.Handled = true;
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            if (!trackingPointer) return;
            var wasDragging = dragging;
            trackingPointer = false;
            capsule.Lens = 0;
            dragging = false;
            e.Handled = true;
            ReleaseMouseCapture();
            if (!wasDragging || segmentWidth <= 0) return;
            var index = (int)Math.Round(translation.X / segmentWidth, MidpointRounding.AwayFromZero);
            if (index == SelectedIndex)
            {
                UpdateCapsule(true);
            }
            else
            {
                SetCurrentValue(SelectedIndexProperty, index);
                (ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem)?.Focus();
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (!ReferenceEquals(e.OriginalSource, this) || IsMouseCaptured || !trackingPointer) return;
            dragging = false;
            trackingPointer = false;
            capsule.Lens = 0;
            UpdateCapsule(true);
        }
    }
}
