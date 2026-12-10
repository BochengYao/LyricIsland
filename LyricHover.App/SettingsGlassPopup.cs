using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace LyricHover.App
{
    public sealed class SettingsGlassPopup : Popup
    {
        private int openingVersion;
        private bool deferredClose;

        public static readonly DependencyProperty MenuOpenProperty = DependencyProperty.Register(
            nameof(MenuOpen), typeof(bool), typeof(SettingsGlassPopup),
            new PropertyMetadata(false, (owner, args) => ((SettingsGlassPopup)owner).UpdateMenuOpen((bool)args.NewValue)));

        public static readonly DependencyProperty FontPreviewsReadyProperty = DependencyProperty.RegisterAttached(
            "FontPreviewsReady", typeof(bool), typeof(SettingsGlassPopup),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));

        public bool MenuOpen
        {
            get => (bool)GetValue(MenuOpenProperty);
            set => SetValue(MenuOpenProperty, value);
        }

        public bool DeferredFontPreviews { get; set; }
        public static bool GetFontPreviewsReady(DependencyObject target) => (bool)target.GetValue(FontPreviewsReadyProperty);
        public static void SetFontPreviewsReady(DependencyObject target, bool ready) => target.SetValue(FontPreviewsReadyProperty, ready);

        public SettingsGlassPopup()
        {
            CustomPopupPlacementCallback = PlaceBelowTarget;
            Unloaded += (sender, args) => { if (DeferredFontPreviews) CloseImmediately(); };
        }

        private void UpdateMenuOpen(bool open)
        {
            if (open)
            {
                openingVersion++;
                deferredClose = false;
                if (Child is SettingsGlassChrome glass)
                {
                    FitBelowTarget(glass);
                    glass.IsHitTestVisible = true;
                    if (!IsOpen)
                    {
                        SetFontPreviewsReady(glass, !DeferredFontPreviews);
                        if (SettingsGlass.GetPopupMotion(this))
                        {
                            // Initialize the reveal before WPF can show the popup's first frame.
                            glass.Clip = new RectangleGeometry(new Rect(0, 0, 0, 0));
                        }
                    }
                    else
                    {
                        StartOpening(glass, openingVersion);
                    }
                }
                SetCurrentValue(IsOpenProperty, true);
                return;
            }

            var version = ++openingVersion;
            if (DeferredFontPreviews && IsOpen && SettingsGlass.GetPopupMotion(this) && Child is SettingsGlassChrome face &&
                face.IsVisible && face.ActualHeight > 0)
            {
                deferredClose = true;
                face.IsHitTestVisible = false;
                face.AnimatePopupClosing(() =>
                {
                    if (version == openingVersion && !MenuOpen) CloseImmediately();
                });
            }
            else
            {
                CloseImmediately();
            }
        }

        private void CloseImmediately()
        {
            deferredClose = false;
            if (IsOpen) SetCurrentValue(IsOpenProperty, false);
        }

        private static CustomPopupPlacement[] PlaceBelowTarget(Size popupSize, Size targetSize, Point offset)
        {
            return new[]
            {
                new CustomPopupPlacement(new Point(offset.X, targetSize.Height + offset.Y), PopupPrimaryAxis.Horizontal)
            };
        }

        private void FitBelowTarget(SettingsGlassChrome glass)
        {
            if (!(PlacementTarget is FrameworkElement target) || PresentationSource.FromVisual(target) == null) return;

            var anchor = target.PointToScreen(new Point(target.ActualWidth / 2, target.ActualHeight / 2));
            var screen = Forms.Screen.FromPoint(new System.Drawing.Point((int)anchor.X, (int)anchor.Y));
            var workAreaBottom = target.PointFromScreen(new Point(anchor.X, screen.WorkingArea.Bottom)).Y;
            var availableHeight = Math.Floor(workAreaBottom - target.ActualHeight - VerticalOffset - glass.Margin.Top - glass.Margin.Bottom);
            glass.SetCurrentValue(FrameworkElement.MaxHeightProperty, Math.Max(0, availableHeight));
        }

        protected override void OnOpened(EventArgs e)
        {
            var version = ++openingVersion;
            if (Child is SettingsGlassChrome glass)
            {
                StartOpening(glass, version);
            }
            base.OnOpened(e);
        }

        private void StartOpening(SettingsGlassChrome glass, int version)
        {
            void AttachBackdrop()
            {
                if (version == openingVersion && IsOpen && SettingsGlass.GetEnabled(this) &&
                    SettingsGlassEffect.IsSupported && PlacementTarget is Visual target)
                {
                    glass.SetPopupBackdrop(PresentationSource.FromVisual(target)?.RootVisual);
                }
            }

            if (DeferredFontPreviews) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(AttachBackdrop));
            else AttachBackdrop();

            void Animate()
            {
                if (version != openingVersion || !IsOpen || deferredClose) return;
                Action ready = null;
                if (DeferredFontPreviews)
                {
                    ready = () => Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                    {
                        if (version == openingVersion && IsOpen) SetFontPreviewsReady(glass, true);
                    }));
                }
                glass.AnimatePopupOpening(SettingsGlass.GetPopupMotion(this), ready);
            }

            if (glass.IsMeasureValid && glass.ActualHeight > 0) Animate();
            else Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Animate));
        }

        protected override void OnClosed(EventArgs e)
        {
            openingVersion++;
            deferredClose = false;
            Child?.ClearValue(ClipProperty);
            if (Child is SettingsGlassChrome glass)
            {
                glass.SetPopupBackdrop(null);
            }
            base.OnClosed(e);
        }

    }
}
