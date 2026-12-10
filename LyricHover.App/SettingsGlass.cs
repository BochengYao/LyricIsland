using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LyricHover.App
{
    public static class SettingsGlass
    {
        public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
            "Enabled", typeof(bool), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty MotionProperty = DependencyProperty.RegisterAttached(
            "Motion", typeof(bool), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, MotionChanged));

        private static readonly DependencyProperty PopupMotionProperty = DependencyProperty.RegisterAttached(
            "PopupMotion", typeof(bool), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty PressedProperty = DependencyProperty.RegisterAttached(
            "Pressed", typeof(bool), typeof(SettingsGlass), new PropertyMetadata(false, PressedChanged));

        public static readonly DependencyProperty DarkProperty = DependencyProperty.RegisterAttached(
            "Dark", typeof(bool), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty BackdropProperty = DependencyProperty.RegisterAttached(
            "Backdrop", typeof(FrameworkElement), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
        internal static readonly DependencyProperty UseSimpleControlChromeProperty = DependencyProperty.RegisterAttached(
            "UseSimpleControlChrome", typeof(bool), typeof(SettingsGlass),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);
        public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);
        public static bool GetMotion(DependencyObject element) => (bool)element.GetValue(MotionProperty);
        public static void SetMotion(DependencyObject element, bool value) => element.SetValue(MotionProperty, value);
        internal static bool GetPopupMotion(DependencyObject element) => (bool)element.GetValue(PopupMotionProperty);
        public static bool GetPressed(DependencyObject element) => (bool)element.GetValue(PressedProperty);
        public static void SetPressed(DependencyObject element, bool value) => element.SetValue(PressedProperty, value);
        public static bool GetDark(DependencyObject element) => (bool)element.GetValue(DarkProperty);
        public static void SetDark(DependencyObject element, bool value) => element.SetValue(DarkProperty, value);
        public static FrameworkElement GetBackdrop(DependencyObject element) => (FrameworkElement)element.GetValue(BackdropProperty);
        public static void SetBackdrop(DependencyObject element, FrameworkElement value) => element.SetValue(BackdropProperty, value);
        internal static bool GetUseSimpleControlChrome(DependencyObject element) => (bool)element.GetValue(UseSimpleControlChromeProperty);
        internal static void SetUseSimpleControlChrome(DependencyObject element, bool value) => element.SetValue(UseSimpleControlChromeProperty, value);
        private static readonly DependencyProperty FeedbackScaleProperty = DependencyProperty.RegisterAttached(
            "FeedbackScale", typeof(ScaleTransform), typeof(SettingsGlass));

        internal static void Configure(DependencyObject element, bool powerSaving, bool reduceMotion = false)
        {
            var enabled = !powerSaving && !SystemParameters.HighContrast;
            SetEnabled(element, enabled);
            SetMotion(element, enabled && !reduceMotion && SystemParameters.ClientAreaAnimation);
            element.SetValue(PopupMotionProperty, enabled && !reduceMotion);
        }

        private static void MotionChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            if ((bool)args.NewValue)
            {
                return;
            }
            if (element.GetValue(FeedbackScaleProperty) is ScaleTransform scale)
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            }
            if (element is SettingsGlassChrome chrome)
            {
                chrome.BeginAnimation(SettingsGlassChrome.LensProperty, null);
            }
        }

        private static void PressedChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            if (element is SettingsGlassChrome chrome && chrome.Shape == SettingsGlassShape.SwitchKnob)
            {
                chrome.SetSwitchHeld((bool)args.NewValue);
            }
            else if (element is FrameworkElement visual)
            {
                UpdateFeedback(visual);
            }
        }

        internal static void UpdateFeedback(FrameworkElement visual)
        {
            if (!visual.IsLoaded || !GetMotion(visual))
            {
                return;
            }

            var scale = (ScaleTransform)visual.GetValue(FeedbackScaleProperty);
            if (scale == null)
            {
                scale = new ScaleTransform();
                visual.SetValue(FeedbackScaleProperty, scale);
                visual.RenderTransformOrigin = new Point(0.5, 0.5);
                visual.RenderTransform = scale;
            }

            var pressed = GetPressed(visual);
            var hoverScale = visual is SettingsGlassChrome chrome &&
                (chrome.Shape == SettingsGlassShape.Pill || chrome.Shape == SettingsGlassShape.Selection) &&
                visual.IsMouseOver ? 1.01 : 1;
            var isScrollThumb = visual.TemplatedParent is Thumb;
            AnimateScale(scale, ScaleTransform.ScaleXProperty, pressed, isScrollThumb ? 1.20 : 0.985, hoverScale);
            AnimateScale(scale, ScaleTransform.ScaleYProperty, pressed, isScrollThumb ? 1 : 0.973, hoverScale);
        }

        private static void AnimateScale(DependencyObject scale, DependencyProperty property, bool pressed,
            double pressedValue, double restingValue)
        {
            var current = (double)scale.GetValue(property);
            var duration = TimeSpan.FromMilliseconds(pressed ? 85 : 175);
            var animation = new DoubleAnimation(current, pressed ? pressedValue : restingValue, duration)
            {
                FillBehavior = restingValue == (double)property.DefaultMetadata.DefaultValue && !pressed
                    ? FillBehavior.Stop : FillBehavior.HoldEnd,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            ((IAnimatable)scale).BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
        }
    }
}
