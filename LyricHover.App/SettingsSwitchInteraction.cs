using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LyricHover.App
{
    internal sealed class SettingsSwitchInteraction
    {
        private readonly Func<CheckBox, bool> canAnimate;

        public SettingsSwitchInteraction(Func<CheckBox, bool> canAnimate) => this.canAnimate = canAnimate;

        public void Attach(IEnumerable<CheckBox> switches)
        {
            foreach (var checkBox in switches)
            {
                if (checkBox == null)
                {
                    continue;
                }

                checkBox.Checked += SwitchKnobAnimationChanged;
                checkBox.Unchecked += SwitchKnobAnimationChanged;
                checkBox.PreviewMouseLeftButtonDown += SwitchPointerDown;
                checkBox.PreviewMouseMove += SwitchPointerMove;
                checkBox.PreviewMouseLeftButtonUp += SwitchPointerUp;
                checkBox.LostMouseCapture += SwitchPointerCaptureLost;
                SyncSwitchVisualState(checkBox, animate: false);
            }
        }

        private void SwitchKnobAnimationChanged(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox)
            {
                SyncSwitchVisualState(checkBox, animate: true);
            }
        }

        private CheckBox pointerSwitch;
        private SettingsGlassChrome pointerSwitchTrack;
        private SettingsGlassChrome pointerSwitchKnob;
        private double pointerSwitchStart;
        private double pointerSwitchStartingPosition;
        private bool pointerSwitchDragged;
        private const double SwitchKnobTravel = 18;

        private static TranslateTransform GetWritableSwitchTranslation(FrameworkElement knob, bool isChecked)
        {
            var current = knob.RenderTransform as TranslateTransform;
            if (current != null && !current.IsFrozen && !current.IsSealed &&
                ReferenceEquals(knob.ReadLocalValue(UIElement.RenderTransformProperty), current))
            {
                return current;
            }

            // A template can supply a frozen transform when its knob is first realized or recreated.
            // Give each knob its own transform and keep the coordinate currently on screen.
            var translation = new TranslateTransform(current?.X ?? (isChecked ? SwitchKnobTravel : 0), current?.Y ?? 0);
            knob.RenderTransform = translation;
            return translation;
        }

        private void SwitchPointerDown(object sender, MouseButtonEventArgs e)
        {
            if (!(sender is CheckBox checkBox) || !SettingsGlass.GetEnabled(checkBox) ||
                !SettingsGlassEffect.IsSupported ||
                !(checkBox.Template?.FindName("SwitchTrack", checkBox) is SettingsGlassChrome track) ||
                !(checkBox.Template.FindName("SwitchKnob", checkBox) is SettingsGlassChrome knob))
            {
                return;
            }

            pointerSwitch = checkBox;
            pointerSwitchTrack = track;
            pointerSwitchKnob = knob;
            pointerSwitchStart = e.GetPosition(track).X;
            pointerSwitchStartingPosition = GetWritableSwitchTranslation(knob, checkBox.IsChecked == true).X;
            pointerSwitchDragged = false;
            knob.SetSwitchPointerHeld(true);
        }

        private void SwitchPointerMove(object sender, MouseEventArgs e)
        {
            if (!ReferenceEquals(sender, pointerSwitch) || pointerSwitch == null ||
                e.LeftButton != MouseButtonState.Pressed || !pointerSwitch.IsMouseCaptured ||
                !SettingsGlass.GetEnabled(pointerSwitch))
            {
                return;
            }

            var delta = e.GetPosition(pointerSwitchTrack).X - pointerSwitchStart;
            if (!pointerSwitchDragged && Math.Abs(delta) < SystemParameters.MinimumHorizontalDragDistance)
            {
                return;
            }

            pointerSwitchDragged = true;
            var translation = GetWritableSwitchTranslation(pointerSwitchKnob, pointerSwitch.IsChecked == true);
            translation.BeginAnimation(TranslateTransform.XProperty, null);
            translation.X = Math.Max(0, Math.Min(SwitchKnobTravel, pointerSwitchStartingPosition + delta));
            pointerSwitchKnob.InvalidateVisual();
            e.Handled = true;
        }

        private void SwitchPointerUp(object sender, MouseButtonEventArgs e)
        {
            if (!ReferenceEquals(sender, pointerSwitch) || pointerSwitch == null)
            {
                return;
            }

            var checkBox = pointerSwitch;
            var dragged = pointerSwitchDragged;
            var newState = (pointerSwitchKnob.RenderTransform as TranslateTransform)?.X >= SwitchKnobTravel / 2;
            ClearSwitchPointer();
            if (dragged && SettingsGlass.GetEnabled(checkBox))
            {
                e.Handled = true;
                checkBox.ReleaseMouseCapture();
                if (checkBox.IsChecked == newState) SyncSwitchVisualState(checkBox, animate: true);
                else checkBox.SetCurrentValue(ToggleButton.IsCheckedProperty, newState);
            }
        }

        private void SwitchPointerCaptureLost(object sender, MouseEventArgs e)
        {
            if (ReferenceEquals(sender, pointerSwitch) && pointerSwitch != null)
            {
                var checkBox = pointerSwitch;
                var dragged = pointerSwitchDragged;
                ClearSwitchPointer();
                if (dragged) SyncSwitchVisualState(checkBox, animate: true);
            }
        }

        private void ClearSwitchPointer()
        {
            pointerSwitchKnob?.SetSwitchPointerHeld(false);
            pointerSwitch = null;
            pointerSwitchTrack = null;
            pointerSwitchKnob = null;
            pointerSwitchDragged = false;
        }

        public void SyncSwitchVisualState(CheckBox checkBox, bool animate)
        {
            if (checkBox == null)
            {
                return;
            }

            if (!checkBox.IsLoaded)
            {
                checkBox.ApplyTemplate();
            }

            var template = checkBox.Template;
            if (template == null)
            {
                return;
            }

            var isChecked = checkBox.IsChecked == true;
            var allowAnimation = animate && checkBox.IsVisible && canAnimate(checkBox);
            var duration = TimeSpan.FromMilliseconds(205);

            var knob = template.FindName("SwitchKnob", checkBox) as FrameworkElement;
            if (knob != null)
            {
                var transform = GetWritableSwitchTranslation(knob, isChecked);

                // Keep the knob anchored on the left and animate only its translation.
                // Initial synchronization applies the final value immediately; user
                // changes animate from the current rendered position without delaying
                // the IsChecked-driven track color.
                knob.HorizontalAlignment = HorizontalAlignment.Left;
                var targetX = isChecked ? SwitchKnobTravel : 0;
                var currentX = transform.X;
                transform.BeginAnimation(TranslateTransform.XProperty, null);
                if (allowAnimation)
                {
                    // Clearing a WPF animation clock restores the base value. Preserve
                    // its currently rendered coordinate first so an off transition starts
                    // on the right instead of jumping straight to the left.
                    transform.X = currentX;
                    transform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(targetX, duration)
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
                }
                else
                {
                    transform.X = targetX;
                }
            }

        }

    }
}
