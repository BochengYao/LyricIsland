using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Services.Store;
using LyricHover.App.LayoutEditing;
using LyricHover.App.Media;
using LyricHover.App.LyricDock;
using LyricHover.Core;
using LyricHover.Core.Layout;
using LyricHover.Core.Media;

namespace LyricHover.App
{
    public partial class PlacementSettingsWindow : Window
    {
        private readonly IReadOnlyList<OverlayScreenArea> screens;
        private readonly IReadOnlyList<MediaSessionSnapshot> playerSessions;
        private readonly IReadOnlyList<InstalledPlayer> installedPlayers;
        private readonly Func<OverlayPlacementSettings, OverlayPlacementSettings> applySettings;
        private readonly Func<OverlayPlacementSettings, OverlayPlacementSettings> applyIslandShapeSettings;
        private readonly Action<OverlayPlacementSettings> previewIslandShapeSettings;
        private readonly Action<IslandLayoutMode, bool> beginLayoutEditing;
        private readonly Action saveLayoutEditing;
        private readonly Action cancelLayoutEditing;
        private readonly Action<IslandLayoutMode, double> updateLyricsWidth;
        private readonly Action<IslandLayoutMode, double, double> updateDividerSettings;
        private readonly Action<IslandLayoutMode> removeDividers;
        private readonly Action<bool> setModuleDragActive;
        private AppLanguagePreference acceptedLanguagePreference;
        private readonly Func<IslandLayoutMode, IslandLayoutProfile> getLayoutDraftSnapshot;
        private readonly Action startTutorial;
        private readonly Action<string> tutorialSectionChanged;
        private readonly Func<bool> tryExitTutorial;
        private readonly Action refreshCurrentLyrics;
        private int acceptedCacheLimitMegabytes;
        private OverlayPlacementSettings workingSettings;
        private OverlayPlacementSettings acceptedSettings;
        private SettingsDirtyStateTracker<OverlayPlacementSettings> dirtyStateTracker;
        private SettingsThemePreference selectedThemePreference = SettingsThemePreference.System;
        private bool initializingSettings = true;
        private bool updatingIslandAppearancePreview;
        private bool settingsDirty;
        private bool dirtyStateUpdateQueued;
        private bool applyingAutoSave;
        private Func<OverlayPlacementSettings, OverlayPlacementSettings> pendingAutoApplySettingsApplier;
        private bool powerSavingModePending;
        private readonly Dictionary<UIElement, Effect> suppressedVisualEffects = new Dictionary<UIElement, Effect>();
        private readonly Dictionary<ComboBox, FontDropdownWheelBinding> fontDropdownWheelBindings = new Dictionary<ComboBox, FontDropdownWheelBinding>();
        private bool layoutEditingActive;
        private bool suppressLayoutSelectionChanged;
        private IslandLayoutMode selectedLayoutMode = IslandLayoutMode.HorizontalBlocks;
        private bool systemThemeEventsSubscribed;
        private Point? moduleToolboxDragStartPoint;
        private ModuleToolboxItemDescriptor moduleToolboxDragOption;
        private bool moduleToolboxDragInProgress;
        private ModuleDragGhostWindow moduleDragGhost;
        private Point? priorityDragStartPoint;
        private object priorityDragItem;
        private ItemsControl priorityDragOwner;
        private PriorityDragAdorner priorityDragAdorner;
        private PriorityInsertionAdorner priorityInsertionAdorner;
        private AdornerLayer priorityAdornerLayer;
        private bool suppressAutoSelectPlayerToggle;
        private bool autoSelectPlayer;
        private double islandConcaveRadiusDraft = OverlayPlacementSettings.DefaultIslandConcaveRadius;
        private double islandConvexScreenEdgeDistanceDraft;
        private bool islandTopCornersConvexMode;
        private int convexContentEdgeDistanceAnimationVersion;
        private int topCornerRadiusSliderAnimationVersion;
        private bool animatingTopCornerRadiusSlider;
        private DispatcherTimer translationModeToastTimer;
        private DispatcherTimer settingsAutoApplyTimer;
        private Border activeTranslationModeToast;
        private Storyboard layoutModePreviewStoryboard;
        private int themeTransitionVersion;
        private bool systemBackdropApplied;
        private readonly StoreProEntitlementService proEntitlementService;
        private readonly SupporterBadgeIdentityStore supporterBadgeIdentityStore;
        private SupporterBadgeIdentity supporterBadgeIdentity;
        private static ProEntitlementKind? sessionProEntitlementOverride;
        private ProEntitlementKind verifiedProEntitlementKind;
        private ProEntitlementKind proEntitlementKind;
        private DateTimeOffset? proEntitlementAcquiredAt;
        private bool proEntitlementRefreshInProgress;
        private int aboutLogoConsecutiveClickCount;
        private DateTimeOffset? lastAboutLogoClickAtUtc;
        private bool proTestCodeEntryArmed;
        private string proTestCodeBuffer = string.Empty;
        private SupporterBadgePreviewWindow supporterBadgePreviewWindow;
        private string targetScreenName;

        private const string MicrosoftStoreProductId = "9NRXZP5HMXK2";
        private const string MicrosoftStoreProductUrl = "https://apps.microsoft.com/detail/9nrxzp5hmxk2";
        internal const string MicrosoftStoreProProductId = "lyric_island_pro";
        private const string ChineseWebsiteUrl = "https://lyric-island.top/";
        private const string ChineseFeedbackUrl = "https://lyric-island.top/incentives/";
        private const string EnglishWebsiteUrl = "https://lyric-island.top/en/";
        private const string EnglishFeedbackUrl = "https://lyric-island.top/en/incentives/";
        private const string TraditionalChineseWebsiteUrl = "https://lyric-island.top/zh-hant/";
        private const string TraditionalChineseFeedbackUrl = "https://lyric-island.top/zh-hant/incentives/";
        private const string JapaneseWebsiteUrl = "https://lyric-island.top/ja/";
        private const string JapaneseFeedbackUrl = "https://lyric-island.top/ja/incentives/";
        private const string SupporterBadgeButtonText = "查看我的支持者徽章";
        private const string ProFeatureToolTip = "此功能仅面向 Pro 支持计划用户开放。";
        private const string ProTestCode = "dachengzi";
        private const int ProTestLogoClickCount = 10;
        private const string PurchaseIconGeometry = "M4,7 L16,7 L17,18 L3,18 Z M7,7 L7,5 A3,3 0 0 1 13,5 L13,7";
        private const string BadgeIconGeometry = "M7.21,15 L2.66,7.14 A2,2 0 0 1 2.79,4.94 L4.4,2.8 A2,2 0 0 1 6,2 H18 A2,2 0 0 1 19.6,2.8 L21.2,4.94 A2,2 0 0 1 21.34,7.14 L16.79,15 M11,12 L5.12,2.2 M13,12 L18.88,2.2 M8,7 H16 M12,12 A5,5 0 1 1 12,22 A5,5 0 1 1 12,12 M12,18 V16 H11.5";
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMWA_MICA_EFFECT = 1029;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_COLOR_NONE = unchecked((int)0xFFFFFFFE);
        private const int DWMSBT_TRANSIENTWINDOW = 3;
        private const int DWMSBT_NONE = 1;
        private const int DWMWCP_ROUND = 2;
        private const int WCA_ACCENT_POLICY = 19;
        private const int ACCENT_DISABLED = 0;
        private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ACCENT_POLICY
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWCOMPOSITIONATTRIBDATA
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            ref int pvAttribute,
            int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowCompositionAttribute(
            IntPtr hwnd,
            ref WINDOWCOMPOSITIONATTRIBDATA data);

        [ComImport]
        [Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithWindow
        {
            void Initialize(IntPtr hwnd);
        }

        public PlacementSettingsWindow(
            IReadOnlyList<OverlayScreenArea> screens,
            OverlayPlacementSettings currentSettings,
            Func<OverlayPlacementSettings, OverlayPlacementSettings> applySettings,
            IReadOnlyList<MediaSessionSnapshot> playerSessions = null,
            IReadOnlyList<InstalledPlayer> installedPlayers = null,
            Action<IslandLayoutMode, bool> beginLayoutEditing = null,
            Action saveLayoutEditing = null,
            Action cancelLayoutEditing = null,
            Action<IslandLayoutMode, double> updateLyricsWidth = null,
            Action<IslandLayoutMode, double, double> updateDividerSettings = null,
            Action<IslandLayoutMode> removeDividers = null,
            Action<bool> setModuleDragActive = null,
            Func<IslandLayoutMode, IslandLayoutProfile> getLayoutDraftSnapshot = null,
            Action startTutorial = null,
            Action<string> tutorialSectionChanged = null,
            Func<bool> tryExitTutorial = null,
            Action refreshCurrentLyrics = null,
            Func<OverlayPlacementSettings, OverlayPlacementSettings> applyIslandShapeSettings = null,
            Action<OverlayPlacementSettings> previewIslandShapeSettings = null)
        {
            InitializeComponent();
            settingsAutoApplyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            settingsAutoApplyTimer.Tick += (sender, args) =>
            {
                settingsAutoApplyTimer.Stop();
                if (dirtyStateTracker != null && dirtyStateTracker.IsDirty(CaptureSettings()))
                {
                    applyingAutoSave = true;
                    try
                    {
                        var settingsApplier = pendingAutoApplySettingsApplier;
                        pendingAutoApplySettingsApplier = null;
                        ApplyCurrentSettings(
                            includePendingPowerSavingMode: false,
                            settingsApplier: settingsApplier);
                    }
                    finally { applyingAutoSave = false; }
                }
                else
                {
                    pendingAutoApplySettingsApplier = null;
                }
            };
            var localApplicationDataRoot = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            var productDataRoot = ProductDataDirectory.Prepare(localApplicationDataRoot);
            proEntitlementService = new StoreProEntitlementService(localApplicationDataRoot);
            supporterBadgeIdentityStore = new SupporterBadgeIdentityStore(
                System.IO.Path.Combine(productDataRoot, "supporter-badge-identity.json"));
            supporterBadgeIdentity = supporterBadgeIdentityStore.Load();
            UpdateSupporterIdentityControls();
            this.screens = screens ?? new List<OverlayScreenArea>().AsReadOnly();
            this.playerSessions = playerSessions ?? new List<MediaSessionSnapshot>().AsReadOnly();
            this.installedPlayers = installedPlayers ?? new List<InstalledPlayer>().AsReadOnly();
            this.applySettings = applySettings ?? throw new ArgumentNullException(nameof(applySettings));
            this.applyIslandShapeSettings = applyIslandShapeSettings ?? this.applySettings;
            this.previewIslandShapeSettings = previewIslandShapeSettings;
            this.beginLayoutEditing = beginLayoutEditing;
            this.saveLayoutEditing = saveLayoutEditing;
            this.cancelLayoutEditing = cancelLayoutEditing;
            this.updateLyricsWidth = updateLyricsWidth;
            this.updateDividerSettings = updateDividerSettings;
            this.removeDividers = removeDividers;
            this.setModuleDragActive = setModuleDragActive;
            this.getLayoutDraftSnapshot = getLayoutDraftSnapshot;
            this.startTutorial = startTutorial;
            this.tutorialSectionChanged = tutorialSectionChanged;
            this.tryExitTutorial = tryExitTutorial;
            this.refreshCurrentLyrics = refreshCurrentLyrics;
            PreviewKeyDown += PlacementSettingsWindow_PreviewKeyDown;
            PreviewKeyUp += PlacementSettingsWindow_PreviewKeyUp;
            SourceInitialized += PlacementSettingsWindow_SourceInitialized;

            var settings = (currentSettings ?? new OverlayPlacementSettings()).DeepClone();
            settings.Normalize();
            targetScreenName = settings.ScreenName;
            workingSettings = settings;
            workingSettings.Normalize();
            acceptedSettings = settings.DeepClone();
            acceptedLanguagePreference = settings.Language;
            UiLanguageService.SetPreference(settings.Language);
            InitializeLanguageSelector(settings.Language);
            InitializeScreenSelection(settings.ScreenName);
            InitializeLyricsSourcePriority(settings);
            acceptedCacheLimitMegabytes = settings.CacheLimitMegabytes;
            InitializeIslandAppearanceControls(settings);
            PowerSavingModeCheckBox.IsChecked = settings.EnablePowerSavingMode;
            selectedThemePreference = settings.SettingsTheme;
            SetThemeRadioButton(selectedThemePreference);
            ApplySettingsTheme();
            SingleLineRadioButton.IsChecked = !settings.UseMultiLineDisplay;
            MultiLineRadioButton.IsChecked = settings.UseMultiLineDisplay;
            ShowTranslationCheckBox.IsChecked = settings.ShowTranslation;
            TraditionalChineseLyricsCheckBox.IsChecked = settings.ShouldUseTraditionalChineseLyrics();
            IslandWordTrackingCheckBox.IsChecked = settings.IslandWordTrackingEnabled;
            IslandEnabledSwitch.IsChecked = settings.IslandEnabled;
            HideIslandInFullscreenCheckBox.IsChecked = settings.HideIslandInFullscreen;
            LyricDockEnabledCheckBox.IsChecked = settings.LyricDockEnabled;
            DockAlignmentCenterRadioButton.IsChecked = settings.LyricDockAlignment != LyricDockAlignment.Left;
            DockAlignmentLeftRadioButton.IsChecked = settings.LyricDockAlignment == LyricDockAlignment.Left;
            DockSingleLineRadioButton.IsChecked = !settings.LyricDockUseMultiLineDisplay;
            DockMultiLineRadioButton.IsChecked = settings.LyricDockUseMultiLineDisplay;
            DockShowTranslationCheckBox.IsChecked = settings.LyricDockShowTranslation;
            DockWordTrackingCheckBox.IsChecked = settings.LyricDockWordTrackingEnabled;
            ScreenComboBox.SelectedValue = string.IsNullOrWhiteSpace(settings.ScreenName)
                ? this.screens.FirstOrDefault()?.Name
                : settings.ScreenName;
            OffsetSlider.Value = Math.Max(0, Math.Min(100, settings.OffsetRatio * 100));
            NoPlaybackAutoRetractSlider.Value = settings.NoPlaybackAutoRetractSeconds;
            ExpandedAutoCollapseSlider.Value = settings.ExpandedAutoCollapseSeconds;
            CacheLimitTextBox.Text = settings.CacheLimitMegabytes.ToString(CultureInfo.InvariantCulture);
            HoverAuraSizeSlider.Value = settings.HoverAuraSize;
            HoverDetectionRangeSlider.Value = settings.HoverDetectionRange;
            HoverAuraAspectRatioSlider.Value = settings.HoverAuraAspectRatio;
            PassThroughOnHoverCheckBox.IsChecked = settings.PassThroughOnHover;
            SoftAuraAvoidanceRadioButton.IsChecked = settings.HoverAvoidanceMode != HoverAvoidanceMode.EdgeRetreat;
            EdgeRetreatAvoidanceRadioButton.IsChecked = settings.HoverAvoidanceMode == HoverAvoidanceMode.EdgeRetreat;
            HoverAvoidanceModeSelectionTransform.X = settings.HoverAvoidanceMode == HoverAvoidanceMode.EdgeRetreat ? 112 : 0;
            EarlierHotkeyTextBox.Text = settings.LyricOffsetHotkeys.Earlier;
            LaterHotkeyTextBox.Text = settings.LyricOffsetHotkeys.Later;
            ResetHotkeyTextBox.Text = settings.LyricOffsetHotkeys.Reset;
            FullscreenLyricsHotkeyTextBox.Text = settings.LyricOffsetHotkeys.FullscreenLyrics;
            TemporaryInteractionHotkeyTextBox.Text = settings.LyricOffsetHotkeys.TemporaryInteraction;
            UpdateTemporaryInteractionHints();
            SetHoverSpectrumControls(settings.HoverSpectrumStops);
            InitializeLayoutEditingControls(settings);
            InitializeLayoutModePreviewAnimation();
            InitializePlayerSelection(settings);
            UpdateTranslationLineModeLock();
            UpdateDockTranslationLineModeLock();
            UpdateSettingValueLabels();
            ApplyProEntitlementState(verifiedProEntitlementKind);
            InitializeSidebarNavigation();
            LyricsSectionButton.IsChecked = true;
            ShowSection("Lyrics");
            dirtyStateTracker = new SettingsDirtyStateTracker<OverlayPlacementSettings>(
                CaptureSettings(),
                CreateSettingsFingerprint);
            InitializeActionButtonBrushes();
            AttachSettingsChangeHandlers();
            initializingSettings = false;
            RefreshActionButtonVisuals(false);
            Loaded += (sender, args) =>
            {
                SubscribeToSystemThemeChanges();
                ApplySettingsTheme();
                UpdateSidebarSelectionCapsule(false);
                UiLanguageService.ApplyTo(this);
                ScheduleLocalizedVisualRefresh();
                InitializeSwitchKnobAnimations();
                InitializeSegmentDragging();
                SynchronizeInitialIslandEnabledState();
                Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
                {
                    foreach (var checkBox in GetAnimatedSwitches())
                    {
                        switchInteraction?.SyncSwitchVisualState(checkBox, animate: false);
                    }
                }));
                UpdateSegmentSelectionPositions(false);
                CenterOnDesktop();
                UpdateLayoutModePreviewAnimation();
                _ = RefreshProEntitlementAsync();
            };
            Closing += (sender, args) =>
            {
                settingsAutoApplyTimer.Stop();
                if (dirtyStateTracker != null && dirtyStateTracker.IsDirty(CaptureSettings()))
                {
                    if (!ApplyCurrentSettings())
                    {
                        args.Cancel = true;
                        return;
                    }
                }
                translationModeToastTimer?.Stop();
                supporterBadgePreviewWindow?.Close();
                supporterBadgePreviewWindow = null;
                TranslationModeToast.BeginAnimation(OpacityProperty, null);
                TranslationModeToast.Visibility = Visibility.Collapsed;
                moduleDragGhost?.Close();
                moduleDragGhost = null;
                StopLayoutModePreviewAnimation();
                UiLanguageService.SetPreference(acceptedLanguagePreference);
                if (layoutEditingActive)
                {
                    CancelLayoutEditing();
                }
            };
            Closed += (sender, args) =>
            {
                sessionProEntitlementOverride = null;
                proTestCodeEntryArmed = false;
                proTestCodeBuffer = string.Empty;
                UnsubscribeFromSystemThemeChanges();
            };
        }

        private void PlacementSettingsWindow_SourceInitialized(object sender, EventArgs e)
        {
            ApplySettingsTheme();
            CenterOnTargetScreen();
            Dispatcher.BeginInvoke(
                new Action(CenterOnTargetScreen),
                DispatcherPriority.Loaded);
        }

        public void MoveToScreen(string screenName)
        {
            targetScreenName = screenName ?? string.Empty;
            CenterOnTargetScreen();
            Dispatcher.BeginInvoke(
                new Action(CenterOnTargetScreen),
                DispatcherPriority.Loaded);
        }

        private void CenterOnTargetScreen()
        {
            var source = PresentationSource.FromVisual(this) as HwndSource;
            if (source == null || source.Handle == IntPtr.Zero)
            {
                return;
            }

            NativeWindowPlacement.CenterOnScreen(source.Handle, targetScreenName);
        }

        private bool TryApplySettingsBackdrop(bool dark, bool reduceEffects)
        {
            var source = PresentationSource.FromVisual(this) as HwndSource;
            if (source == null || source.Handle == IntPtr.Zero)
            {
                return false;
            }

            if (AllowsTransparency)
            {
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
                return false;
            }

            try
            {
                var cornerPreference = DWMWCP_ROUND;
                DwmSetWindowAttribute(
                    source.Handle,
                    DWMWA_WINDOW_CORNER_PREFERENCE,
                    ref cornerPreference,
                    sizeof(int));

                // The XAML root has no stroke. Suppress the independent DWM
                // non-client outline as well so the native outer turn and the
                // RadiusLarge cards read as one borderless 8px geometry system.
                var borderColor = DWMWA_COLOR_NONE;
                DwmSetWindowAttribute(
                    source.Handle,
                    DWMWA_BORDER_COLOR,
                    ref borderColor,
                    sizeof(int));

                if (SystemParameters.HighContrast || reduceEffects)
                {
                    ApplyAcrylicBlurBehind(source.Handle, ACCENT_DISABLED, 0);
                    var noBackdrop = DWMSBT_NONE;
                    DwmSetWindowAttribute(
                        source.Handle,
                        DWMWA_SYSTEMBACKDROP_TYPE,
                        ref noBackdrop,
                        sizeof(int));
                    var micaDisabled = 0;
                    DwmSetWindowAttribute(
                        source.Handle,
                        DWMWA_MICA_EFFECT,
                        ref micaDisabled,
                        sizeof(int));
                    return false;
                }

                // WPF owns the client area of this borderless HWND. Extend the
                // compositor frame before enabling an acrylic backdrop; otherwise
                // WPF's transparent root resolves to the HWND's black fallback
                // surface instead of the blurred desktop behind the window.
                var margins = new MARGINS
                {
                    cxLeftWidth = -1,
                    cxRightWidth = -1,
                    cyTopHeight = -1,
                    cyBottomHeight = -1
                };
                if (DwmExtendFrameIntoClientArea(source.Handle, ref margins) != 0)
                {
                    return false;
                }

                source.CompositionTarget.BackgroundColor = Colors.Transparent;

                var acrylicBlurApplied = false;
                try
                {
                    acrylicBlurApplied = ApplyAcrylicBlurBehind(
                        source.Handle,
                        ACCENT_ENABLE_ACRYLICBLURBEHIND,
                        dark ? unchecked((int)0x60181312) : unchecked((int)0x60FAF3F4));
                }
                catch (EntryPointNotFoundException)
                {
                    // Older Windows versions can still use the DWM fallback below.
                }

                if (acrylicBlurApplied)
                {
                    return true;
                }

                var backdropType = DWMSBT_TRANSIENTWINDOW;
                var result = DwmSetWindowAttribute(
                    source.Handle,
                    DWMWA_SYSTEMBACKDROP_TYPE,
                    ref backdropType,
                    sizeof(int));

                if (result != 0)
                {
                    var micaEnabled = 1;
                    result = DwmSetWindowAttribute(
                        source.Handle,
                        DWMWA_MICA_EFFECT,
                        ref micaEnabled,
                        sizeof(int));
                }

                if (result != 0)
                {
                    return false;
                }
                return true;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }

        private static bool ApplyAcrylicBlurBehind(IntPtr hwnd, int accentState, int gradientColor)
        {
            var accentPolicy = new ACCENT_POLICY
            {
                AccentState = accentState,
                GradientColor = gradientColor
            };
            var policySize = Marshal.SizeOf(typeof(ACCENT_POLICY));
            var policyPointer = Marshal.AllocHGlobal(policySize);

            try
            {
                Marshal.StructureToPtr(accentPolicy, policyPointer, false);
                var data = new WINDOWCOMPOSITIONATTRIBDATA
                {
                    Attribute = WCA_ACCENT_POLICY,
                    Data = policyPointer,
                    SizeOfData = policySize
                };
                return SetWindowCompositionAttribute(hwnd, ref data) != 0;
            }
            finally
            {
                Marshal.FreeHGlobal(policyPointer);
            }
        }

        public void NotifyExternalSettingsChanged()
        {
            QueueDirtyStateUpdate();
        }

        public void NotifyTaskbarLyricsDisabled()
        {
            if (LyricDockEnabledCheckBox.IsChecked != true)
            {
                return;
            }

            LyricDockEnabledCheckBox.IsChecked = false;
            if (workingSettings != null)
            {
                workingSettings.LyricDockEnabled = false;
            }

            if (acceptedSettings != null)
            {
                acceptedSettings.LyricDockEnabled = false;
                dirtyStateTracker?.Accept(acceptedSettings);
            }

            QueueDirtyStateUpdate();
        }

        public void NotifyLyricDockUnavailable()
        {
            LyricDockRuntimeStatusText.Text = UiLanguageService.Translate(
                "歌词坞已开启，但当前环境暂不可用；下次启动或再次应用设置时会重试。");
            LyricDockRuntimeStatusText.Visibility = Visibility.Visible;
        }

        public void ClearLyricDockRuntimeStatus()
        {
            LyricDockRuntimeStatusText.Visibility = Visibility.Collapsed;
        }

        private void WidgetsHelpLink_Click(object sender, RoutedEventArgs e)
        {
            var showing = WidgetsHelpPanel.Visibility == Visibility.Visible;
            if (!CanAnimateSettingsVisuals)
            {
                WidgetsHelpPanel.BeginAnimation(OpacityProperty, null);
                WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
                WidgetsHelpPanel.Visibility = showing ? Visibility.Collapsed : Visibility.Visible;
                WidgetsHelpPanel.Opacity = showing ? 0 : 1;
                WidgetsHelpPanel.MaxHeight = showing ? 0 : 88;
                e.Handled = true;
                return;
            }

            // Preserve the rendered values before removing the previous clocks.  Clearing a
            // WPF animation otherwise restores MaxHeight to its XAML value (zero), making a
            // collapse snap closed before its easing animation can be seen.
            var currentHeight = Math.Max(WidgetsHelpPanel.ActualHeight, WidgetsHelpPanel.MaxHeight);
            var currentOpacity = WidgetsHelpPanel.Opacity;
            WidgetsHelpPanel.BeginAnimation(OpacityProperty, null);
            WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
            if (!showing)
            {
                WidgetsHelpPanel.Visibility = Visibility.Visible;
                WidgetsHelpPanel.Opacity = 0;
                WidgetsHelpPanel.MaxHeight = 0;
                var expand = new QuarticEase { EasingMode = EasingMode.EaseOut };
                var heightAnimation = new DoubleAnimation(0, 88, TimeSpan.FromMilliseconds(260))
                {
                    EasingFunction = expand
                };
                heightAnimation.Completed += (completedSender, completedArgs) =>
                {
                    WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
                    WidgetsHelpPanel.MaxHeight = 88;
                };
                WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, heightAnimation);
                WidgetsHelpPanel.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190)) { EasingFunction = expand });
            }
            else
            {
                WidgetsHelpPanel.MaxHeight = currentHeight;
                WidgetsHelpPanel.Opacity = currentOpacity;
                var collapse = new CubicEase { EasingMode = EasingMode.EaseIn };
                var heightAnimation = new DoubleAnimation(currentHeight, 0, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = collapse
                };
                heightAnimation.Completed += (completedSender, completedArgs) =>
                {
                    WidgetsHelpPanel.BeginAnimation(OpacityProperty, null);
                    WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
                    WidgetsHelpPanel.Visibility = Visibility.Collapsed;
                    WidgetsHelpPanel.MaxHeight = 0;
                    WidgetsHelpPanel.Opacity = 0;
                };
                WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, heightAnimation);
                WidgetsHelpPanel.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(currentOpacity, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = collapse });
            }
            e.Handled = true;
        }

        public void ApplyPendingChangesForTutorial()
        {
            ApplyCurrentSettings();
        }

        public void FocusTaskbarLyricsSettings()
        {
            ShowSection("LyricsAppearance");
            LyricsAppearanceSectionButton.IsChecked = true;
            LyricDockEnabledCheckBox.Focus();
        }

        // The dock controls live in a panel that is collapsed by default; their segmented
        // RadioButtons can lose group selection across visibility changes.  Re-assert the
        // committed state whenever the section becomes visible so auto-save never captures
        // a selection-less group.
        private void EnsureLyricDockControlStates()
        {
            if (workingSettings == null ||
                DockAlignmentCenterRadioButton == null ||
                DockAlignmentLeftRadioButton == null)
            {
                return;
            }

            if (DockAlignmentCenterRadioButton.IsChecked != true && DockAlignmentLeftRadioButton.IsChecked != true)
            {
                DockAlignmentLeftRadioButton.IsChecked = workingSettings.LyricDockAlignment == LyricDockAlignment.Left;
                DockAlignmentCenterRadioButton.IsChecked = workingSettings.LyricDockAlignment != LyricDockAlignment.Left;
            }

            if (DockSingleLineRadioButton.IsChecked != true && DockMultiLineRadioButton.IsChecked != true)
            {
                DockMultiLineRadioButton.IsChecked = workingSettings.LyricDockUseMultiLineDisplay;
                DockSingleLineRadioButton.IsChecked = !workingSettings.LyricDockUseMultiLineDisplay;
            }

            UpdateDockAlignmentSelection(false);
            UpdateDockLineModeSelection(false);
        }

        private void ReflectForcedDockState(OverlayPlacementSettings settings)
        {
            // applySettings can force-disable the taskbar dock when enablement fails; mirror
            // the enforced state back onto the switch so a later auto-save cannot resurrect it.
            if (LyricDockEnabledCheckBox.IsChecked == true && !settings.LyricDockEnabled)
            {
                LyricDockEnabledCheckBox.IsChecked = false;
            }
        }

        private void PlacementSettingsWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && sidebarDragging)
            {
                CompleteSidebarDrag(false);
                e.Handled = true;
                return;
            }
            if (IsProTestCodeCaptureActive())
            {
                var key = e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
                if (key >= Key.A && key <= Key.Z)
                {
                    proTestCodeBuffer += (char)('a' + (int)key - (int)Key.A);
                    if (proTestCodeBuffer.Length > 32)
                    {
                        proTestCodeBuffer = proTestCodeBuffer.Substring(proTestCodeBuffer.Length - 32);
                    }
                    e.Handled = true;
                    return;
                }

                if (key == Key.Back)
                {
                    if (proTestCodeBuffer.Length > 0)
                    {
                        proTestCodeBuffer = proTestCodeBuffer.Substring(0, proTestCodeBuffer.Length - 1);
                    }
                    e.Handled = true;
                    return;
                }

                if (IsEnterKey(e))
                {
                    e.Handled = true;
                    return;
                }
            }

            if (e.Key == Key.Escape && tryExitTutorial?.Invoke() == true)
            {
                e.Handled = true;
            }
        }

        private void PlacementSettingsWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (!IsProTestCodeCaptureActive() || !IsEnterKey(e))
            {
                return;
            }

            e.Handled = true;
            SubmitProTestCode();
        }

        private bool IsProTestCodeCaptureActive()
        {
            return proTestCodeEntryArmed &&
                SupportSettingsPanel != null &&
                SupportSettingsPanel.Visibility == Visibility.Visible;
        }

        private static bool IsEnterKey(KeyEventArgs e)
        {
            return e.Key == Key.Enter ||
                e.Key == Key.Return ||
                (e.Key == Key.ImeProcessed &&
                 (e.ImeProcessedKey == Key.Enter || e.ImeProcessedKey == Key.Return));
        }

        private void AttachSettingsChangeHandlers()
        {
            foreach (var selector in new Selector[]
            {
                ScreenComboBox,
                IslandChineseFontComboBox,
                IslandEnglishFontComboBox,
                DockChineseFontComboBox,
                DockEnglishFontComboBox
            })
            {
                selector.SelectionChanged += SettingsSelector_SelectionChanged;
            }

            foreach (var range in new RangeBase[]
            {
                OffsetSlider,
                NoPlaybackAutoRetractSlider,
                ExpandedAutoCollapseSlider,
                HoverAuraSizeSlider,
                HoverDetectionRangeSlider,
                HoverAuraAspectRatioSlider,
                SpectrumMidPositionSlider,
                SpectrumCenterTransparencySlider,
                SpectrumMidTransparencySlider,
                SpectrumEdgeTransparencySlider,
                LyricsWidthSlider,
                DividerOpacitySlider,
                DividerSpacingSlider,
                IslandFontScaleSlider,
                IslandConcaveRadiusSlider,
                IslandConvexRadiusSlider,
                IslandConvexContentEdgeDistanceSlider,
                DockFontSizeSlider
            })
            {
                range.ValueChanged += SettingsRange_ValueChanged;
            }

            foreach (var textBox in new[]
            {
                CacheLimitTextBox,
                EarlierHotkeyTextBox,
                LaterHotkeyTextBox,
                ResetHotkeyTextBox,
                FullscreenLyricsHotkeyTextBox,
                TemporaryInteractionHotkeyTextBox,
                IslandFontScaleTextBox,
                IslandConcaveRadiusTextBox,
                IslandConvexRadiusTextBox,
                IslandConvexContentEdgeDistanceTextBox,
                DockFontSizeTextBox
            })
            {
                textBox.TextChanged += SettingsTextBox_TextChanged;
            }
            IslandFontScaleTextBox.LostKeyboardFocus += NormalizeAppearanceNumberOnBlur;
            IslandConcaveRadiusTextBox.LostKeyboardFocus += NormalizeAppearanceNumberOnBlur;
            IslandConvexRadiusTextBox.LostKeyboardFocus += NormalizeAppearanceNumberOnBlur;
            IslandConvexContentEdgeDistanceTextBox.LostKeyboardFocus += NormalizeAppearanceNumberOnBlur;
            DockFontSizeTextBox.LostKeyboardFocus += NormalizeAppearanceNumberOnBlur;

            foreach (var toggle in new ToggleButton[]
            {
                IslandEnabledSwitch,
                HideIslandInFullscreenCheckBox,
                SingleLineRadioButton,
                MultiLineRadioButton,
                ShowTranslationCheckBox,
                TraditionalChineseLyricsCheckBox,
                LyricDockEnabledCheckBox,
                DockAlignmentCenterRadioButton,
                DockAlignmentLeftRadioButton,
                DockSingleLineRadioButton,
                DockMultiLineRadioButton,
                DockShowTranslationCheckBox,
                PassThroughOnHoverCheckBox,
                PowerSavingModeCheckBox,
                LightThemeRadioButton,
                DarkThemeRadioButton,
                SystemThemeRadioButton
            })
            {
                toggle.Checked += SettingsToggle_Changed;
                toggle.Unchecked += SettingsToggle_Changed;
            }
        }

        private void SettingsSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateIslandAppearancePreview();
            if (!initializingSettings &&
                (ReferenceEquals(sender, IslandChineseFontComboBox) ||
                 ReferenceEquals(sender, IslandEnglishFontComboBox) ||
                 ReferenceEquals(sender, DockChineseFontComboBox) ||
                 ReferenceEquals(sender, DockEnglishFontComboBox)))
            {
                settingsAutoApplyTimer.Stop();
                ApplyCurrentSettings();
                return;
            }
            QueueDirtyStateUpdate();
        }

        private void TopCornerModeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (initializingSettings || ConvexTopCornersRadioButton == null || !IsLoaded) return;
            if (!animatingTopCornerRadiusSlider)
            {
                if (islandTopCornersConvexMode) islandConvexScreenEdgeDistanceDraft = IslandConcaveRadiusSlider.Value;
                else islandConcaveRadiusDraft = IslandConcaveRadiusSlider.Value;
            }
            islandTopCornersConvexMode = ConvexTopCornersRadioButton.IsChecked == true;
            workingSettings.IslandTopCornersConvex = islandTopCornersConvexMode;
            var targetRadius = islandTopCornersConvexMode
                ? islandConvexScreenEdgeDistanceDraft
                : islandConcaveRadiusDraft;
            IslandConcaveRadiusLabel.Text = UiLanguageService.Translate(
                islandTopCornersConvexMode ? "屏幕边缘距离" : "凹角半径");
            UpdateConvexContentEdgeDistanceVisibility();
            AnimateSegmentSelection(
                TopCornerModeSelectionTransform,
                islandTopCornersConvexMode ? 92 : 0,
                true);
            AnimateTopCornerRadiusSlider(targetRadius);
            UpdateIslandAppearancePreview(false);
            settingsAutoApplyTimer.Stop();
            if (previewIslandShapeSettings == null)
            {
                ApplyCurrentSettings(settingsApplier: applyIslandShapeSettings);
                return;
            }

            previewIslandShapeSettings(CaptureSettings(includePendingPowerSavingMode: false));
            pendingAutoApplySettingsApplier = applyIslandShapeSettings;
            QueueDirtyStateUpdate();
        }

        private void AnimateTopCornerRadiusSlider(double target)
        {
            target = Math.Max(IslandConcaveRadiusSlider.Minimum, Math.Min(IslandConcaveRadiusSlider.Maximum, target));
            var current = IslandConcaveRadiusSlider.Value;
            var animationVersion = ++topCornerRadiusSliderAnimationVersion;
            animatingTopCornerRadiusSlider = true;
            IslandConcaveRadiusSlider.BeginAnimation(RangeBase.ValueProperty, null);
            IslandConcaveRadiusSlider.Value = target;
            if (!CanAnimateSettingsVisuals || !IsLoaded || Math.Abs(current - target) < 0.05)
            {
                animatingTopCornerRadiusSlider = false;
                SyncIslandAppearanceNumericText(IslandConcaveRadiusSlider);
                return;
            }

            var animation = new DoubleAnimation(current, target, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            animation.Completed += (sender, args) =>
            {
                if (animationVersion != topCornerRadiusSliderAnimationVersion)
                {
                    return;
                }

                IslandConcaveRadiusSlider.BeginAnimation(RangeBase.ValueProperty, null);
                animatingTopCornerRadiusSlider = false;
                SyncIslandAppearanceNumericText(IslandConcaveRadiusSlider);
                UpdateIslandAppearancePreview(false);
            };
            IslandConcaveRadiusSlider.BeginAnimation(
                RangeBase.ValueProperty,
                animation,
                HandoffBehavior.SnapshotAndReplace);
        }

        private void FontSelector_DropDownOpened(object sender, EventArgs e)
        {
            var selector = sender as ComboBox;
            if (selector == null) return;
            Dispatcher.BeginInvoke(new Action(() => AttachFontDropdownWheelHandler(selector)), DispatcherPriority.Loaded);
        }

        private void FontSelector_DropDownClosed(object sender, EventArgs e)
        {
            var selector = sender as ComboBox;
            FontDropdownWheelBinding binding;
            if (selector == null || !fontDropdownWheelBindings.TryGetValue(selector, out binding)) return;
            binding.Root.RemoveHandler(Mouse.PreviewMouseWheelEvent, binding.Handler);
            fontDropdownWheelBindings.Remove(selector);
        }

        private void AttachFontDropdownWheelHandler(ComboBox selector)
        {
            if (selector == null || !selector.IsDropDownOpen) return;
            FontDropdownWheelBinding previous;
            if (fontDropdownWheelBindings.TryGetValue(selector, out previous))
            {
                previous.Root.RemoveHandler(Mouse.PreviewMouseWheelEvent, previous.Handler);
                fontDropdownWheelBindings.Remove(selector);
            }

            var popup = selector.Template.FindName("PART_Popup", selector) as Popup;
            var root = popup?.Child as UIElement;
            var scrollViewer = FindDescendantScrollViewer(root);
            if (root == null || scrollViewer == null) return;

            MouseWheelEventHandler handler = (wheelSender, wheelArgs) =>
            {
                var notches = Math.Abs(wheelArgs.Delta) / 120.0;
                var amountPerNotch = scrollViewer.CanContentScroll ? 3.0 : 42.0;
                var offset = scrollViewer.VerticalOffset - Math.Sign(wheelArgs.Delta) * amountPerNotch * notches;
                scrollViewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(scrollViewer.ScrollableHeight, offset)));
                wheelArgs.Handled = true;
            };
            root.AddHandler(Mouse.PreviewMouseWheelEvent, handler, true);
            fontDropdownWheelBindings[selector] = new FontDropdownWheelBinding(root, handler);
        }

        private static ScrollViewer FindDescendantScrollViewer(DependencyObject root)
        {
            if (root is ScrollViewer scrollViewer) return scrollViewer;
            var visual = root as Visual;
            if (visual == null) return null;
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
            {
                var result = FindDescendantScrollViewer(VisualTreeHelper.GetChild(visual, index));
                if (result != null) return result;
            }
            return null;
        }

        private sealed class FontDropdownWheelBinding
        {
            public FontDropdownWheelBinding(UIElement root, MouseWheelEventHandler handler)
            {
                Root = root;
                Handler = handler;
            }

            public UIElement Root { get; }
            public MouseWheelEventHandler Handler { get; }
        }

        private void InitializeLanguageSelector(AppLanguagePreference preference)
        {
            LanguageComboBox.ItemsSource = UiLanguageService.CreateOptions();
            LanguageComboBox.SelectedValue = preference;
        }

        private void InitializeScreenSelection(string selectedScreenName)
        {
            ScreenComboBox.ItemsSource = screens
                .Select((screen, index) => new ScreenOption(
                    screen.Name,
                    UiLanguageService.Translate("显示器") + " " + (index + 1) +
                    " (" + (int)screen.WorkWidth + " x " + (int)screen.WorkHeight + ")"))
                .ToList();
            ScreenComboBox.SelectedValue = string.IsNullOrWhiteSpace(selectedScreenName)
                ? screens.FirstOrDefault()?.Name
                : selectedScreenName;
        }

        private void InitializeLyricsSourcePriority(OverlayPlacementSettings settings)
        {
            LyricsSourcePriorityList.ItemsSource = new ObservableCollection<LyricsSourceOption>(
                settings.LyricsSourcePriority.Select(source => new LyricsSourceOption(source, GetLyricsSourceDisplayName(source))));
        }

        private void RefreshLocalizedSettingsContent()
        {
            InitializeScreenSelection(ScreenComboBox.SelectedValue as string);
            InitializeLyricsSourcePriority(workingSettings);
            InitializePlayerSelection(workingSettings);
            ApplyProEntitlementState(verifiedProEntitlementKind);
            UpdateSettingValueLabels();
            UpdateTemporaryInteractionHints();
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initializingSettings || !(LanguageComboBox.SelectedValue is AppLanguagePreference preference))
            {
                return;
            }

            if (workingSettings != null &&
                workingSettings.Language == preference &&
                UiLanguageService.Preference == preference)
            {
                return;
            }

            workingSettings.Language = preference;
            UiLanguageService.SetPreference(preference);
            InitializeLanguageSelector(preference);
            RefreshLocalizedSettingsContent();
            UiLanguageService.ApplyTo(this);
            ScheduleLocalizedVisualRefresh();
            QueueDirtyStateUpdate();
        }

        private void SettingsRange_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (updatingIslandAppearancePreview) return;
            if (animatingTopCornerRadiusSlider && ReferenceEquals(sender, IslandConcaveRadiusSlider))
            {
                SyncIslandAppearanceNumericText(IslandConcaveRadiusSlider);
                return;
            }
            if (ReferenceEquals(sender, IslandConcaveRadiusSlider))
            {
                if (islandTopCornersConvexMode) islandConvexScreenEdgeDistanceDraft = IslandConcaveRadiusSlider.Value;
                else islandConcaveRadiusDraft = IslandConcaveRadiusSlider.Value;
            }
            SyncIslandAppearanceNumericText(sender as RangeBase);
            UpdateIslandAppearancePreview(ReferenceEquals(sender, IslandFontScaleSlider));
            QueueDirtyStateUpdate();
        }

        private void SettingsTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ReferenceEquals(sender, IslandFontScaleTextBox) && !SyncAppearanceSlider(IslandFontScaleTextBox, IslandFontScaleSlider)) return;
            if (ReferenceEquals(sender, IslandConcaveRadiusTextBox) && !SyncAppearanceSlider(IslandConcaveRadiusTextBox, IslandConcaveRadiusSlider)) return;
            if (ReferenceEquals(sender, IslandConvexRadiusTextBox) && !SyncAppearanceSlider(IslandConvexRadiusTextBox, IslandConvexRadiusSlider)) return;
            if (ReferenceEquals(sender, IslandConvexContentEdgeDistanceTextBox) && !SyncAppearanceSlider(IslandConvexContentEdgeDistanceTextBox, IslandConvexContentEdgeDistanceSlider)) return;
            if (ReferenceEquals(sender, DockFontSizeTextBox) && !SyncAppearanceSlider(DockFontSizeTextBox, DockFontSizeSlider)) return;
            if (ReferenceEquals(sender, TemporaryInteractionHotkeyTextBox))
            {
                UpdateTemporaryInteractionHints();
            }
            UpdateIslandAppearancePreview(ReferenceEquals(sender, IslandFontScaleTextBox));
            QueueDirtyStateUpdate();
        }

        private void InitializeIslandAppearanceControls(OverlayPlacementSettings settings)
        {
            var families = ChineseFontFamilyCatalog.GetInstalledFamilies(false, false).ToList();
            var chineseFamilies = ChineseFontFamilyCatalog.GetInstalledFamilies(true, true).ToList();
            AddSelectedFontIfMissing(chineseFamilies, settings.IslandChineseFontFamily);
            AddSelectedFontIfMissing(chineseFamilies, settings.LyricDockChineseFontFamily);
            AddSelectedFontIfMissing(families, settings.IslandEnglishFontFamily);
            AddSelectedFontIfMissing(families, settings.LyricDockEnglishFontFamily);
            IslandChineseFontComboBox.ItemsSource = chineseFamilies;
            IslandEnglishFontComboBox.ItemsSource = families;
            DockChineseFontComboBox.ItemsSource = chineseFamilies;
            DockEnglishFontComboBox.ItemsSource = families;
            IslandChineseFontComboBox.SelectedValue = settings.IslandChineseFontFamily;
            IslandEnglishFontComboBox.SelectedValue = settings.IslandEnglishFontFamily;
            DockChineseFontComboBox.SelectedValue = settings.LyricDockChineseFontFamily;
            DockEnglishFontComboBox.SelectedValue = settings.LyricDockEnglishFontFamily;
            DockFontSizeSlider.Value = settings.LyricDockLyricsFontSize;
            DockFontSizeTextBox.Text = settings.LyricDockLyricsFontSize.ToString("0.#", CultureInfo.InvariantCulture);
            islandConcaveRadiusDraft = settings.IslandConcaveRadius;
            islandConvexScreenEdgeDistanceDraft = settings.IslandConvexScreenEdgeDistance;
            islandTopCornersConvexMode = settings.IslandTopCornersConvex;
            IslandFontScaleSlider.Value = settings.IslandFontScale;
            IslandFontScaleTextBox.Text = settings.IslandFontScale.ToString("0.##", CultureInfo.InvariantCulture);
            IslandConcaveRadiusSlider.Value = islandTopCornersConvexMode
                ? islandConvexScreenEdgeDistanceDraft
                : islandConcaveRadiusDraft;
            IslandConcaveRadiusTextBox.Text = IslandConcaveRadiusSlider.Value.ToString("0.#", CultureInfo.InvariantCulture);
            IslandConvexRadiusSlider.Value = settings.IslandConvexRadius;
            IslandConvexRadiusTextBox.Text = settings.IslandConvexRadius.ToString("0.#", CultureInfo.InvariantCulture);
            IslandConvexContentEdgeDistanceSlider.Value = settings.IslandConvexContentEdgeDistance;
            IslandConvexContentEdgeDistanceTextBox.Text = settings.IslandConvexContentEdgeDistance.ToString("0.#", CultureInfo.InvariantCulture);
            ConcaveTopCornersRadioButton.IsChecked = !settings.IslandTopCornersConvex;
            ConvexTopCornersRadioButton.IsChecked = settings.IslandTopCornersConvex;
            TopCornerModeSelectionTransform.X = settings.IslandTopCornersConvex ? 92 : 0;
            IslandConcaveRadiusLabel.Text = UiLanguageService.Translate(
                islandTopCornersConvexMode ? "屏幕边缘距离" : "凹角半径");
            UpdateConvexContentEdgeDistanceVisibility();
            UpdateIslandAppearancePreview();
        }

        private static void AddSelectedFontIfMissing(List<FontFamilyOption> families, string selectedFamily)
        {
            if (!string.IsNullOrWhiteSpace(selectedFamily) &&
                !families.Any(option => string.Equals(
                    option.SourceName,
                    selectedFamily,
                    StringComparison.OrdinalIgnoreCase)))
            {
                families.Add(new FontFamilyOption(selectedFamily, selectedFamily));
                families.Sort((left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(
                    left.DisplayName,
                    right.DisplayName));
            }
        }

        private void SyncIslandAppearanceNumericText(RangeBase range)
        {
            if (ReferenceEquals(range, IslandFontScaleSlider)) IslandFontScaleTextBox.Text = range.Value.ToString("0.##", CultureInfo.InvariantCulture);
            else if (ReferenceEquals(range, IslandConcaveRadiusSlider)) IslandConcaveRadiusTextBox.Text = range.Value.ToString("0.#", CultureInfo.InvariantCulture);
            else if (ReferenceEquals(range, IslandConvexRadiusSlider)) IslandConvexRadiusTextBox.Text = range.Value.ToString("0.#", CultureInfo.InvariantCulture);
            else if (ReferenceEquals(range, IslandConvexContentEdgeDistanceSlider)) IslandConvexContentEdgeDistanceTextBox.Text = range.Value.ToString("0.#", CultureInfo.InvariantCulture);
            else if (ReferenceEquals(range, DockFontSizeSlider)) DockFontSizeTextBox.Text = range.Value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static bool SyncAppearanceSlider(TextBox input, Slider slider)
        {
            double value;
            if (!double.TryParse(input.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || double.IsNaN(value) || double.IsInfinity(value) || value < slider.Minimum || value > slider.Maximum)
                return false;
            slider.Value = value;
            return true;
        }

        private void NormalizeAppearanceNumberOnBlur(object sender, KeyboardFocusChangedEventArgs e)
        {
            var input = sender as TextBox;
            var slider = ReferenceEquals(input, IslandFontScaleTextBox) ? IslandFontScaleSlider :
                ReferenceEquals(input, IslandConcaveRadiusTextBox) ? IslandConcaveRadiusSlider :
                ReferenceEquals(input, IslandConvexRadiusTextBox) ? IslandConvexRadiusSlider :
                ReferenceEquals(input, IslandConvexContentEdgeDistanceTextBox) ? IslandConvexContentEdgeDistanceSlider : DockFontSizeSlider;
            double value;
            if (!double.TryParse(input?.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || double.IsNaN(value) || double.IsInfinity(value))
                value = slider.Value;
            slider.Value = Math.Max(slider.Minimum, Math.Min(slider.Maximum, value));
            SyncIslandAppearanceNumericText(slider);
            QueueDirtyStateUpdate();
        }

        private void IslandAppearancePreview_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged && !updatingIslandAppearancePreview)
                UpdateIslandAppearancePreview(false);
        }

        private void UpdateIslandAppearancePreview(bool updateTypography = true)
        {
            if (IslandAppearancePreviewShape == null || IslandFontScaleSlider == null) return;
            updatingIslandAppearancePreview = true;
            try
            {
                var isConvex = islandTopCornersConvexMode;
                var scale = IslandFontScaleSlider.Value;
                var size = OverlayPlacementSettings.DefaultIslandLyricsFontSize * scale;
                var previewGrid = IslandAppearancePreviewShape.Parent as FrameworkElement;
                var previewWidth = previewGrid != null && previewGrid.ActualWidth > 0 ? previewGrid.ActualWidth : 380;
                var previewHeight = Math.Max(
                    68,
                    Math.Ceiling(size * 2.06 + (isConvex
                        ? IslandConvexContentEdgeDistanceSlider.Value * 2
                        : IslandAppearanceRendering.DefaultTotalContentSafetyPadding)));
                var convexMaximum = IslandAppearanceRendering.GetMaximumConvexRadius(previewWidth, previewHeight, isConvex);
                IslandConvexRadiusSlider.Maximum = convexMaximum;
                if (IslandConvexRadiusSlider.Value > convexMaximum)
                    IslandConvexRadiusTextBox.Text = IslandConvexRadiusSlider.Value.ToString("0.#", CultureInfo.InvariantCulture);

                var concaveMaximum = isConvex
                    ? 120
                    : IslandAppearanceRendering.GetMaximumConcaveRadius(previewWidth, previewHeight, IslandConvexRadiusSlider.Maximum);
                IslandConcaveRadiusSlider.Maximum = concaveMaximum;
                if (!animatingTopCornerRadiusSlider)
                {
                    IslandConcaveRadiusSlider.Value = Math.Min(
                        isConvex ? islandConvexScreenEdgeDistanceDraft : islandConcaveRadiusDraft,
                        concaveMaximum);
                    if (isConvex) islandConvexScreenEdgeDistanceDraft = IslandConcaveRadiusSlider.Value;
                    else islandConcaveRadiusDraft = IslandConcaveRadiusSlider.Value;
                    SyncIslandAppearanceNumericText(IslandConcaveRadiusSlider);
                }

                var preview = new OverlayPlacementSettings
                {
                    IslandConcaveRadius = islandConcaveRadiusDraft,
                    IslandConvexRadius = IslandConvexRadiusSlider.Value,
                    IslandConvexScreenEdgeDistance = islandConvexScreenEdgeDistanceDraft,
                    IslandConvexContentEdgeDistance = IslandConvexContentEdgeDistanceSlider.Value,
                    IslandTopCornersConvex = isConvex
                };
                if (previewGrid != null) previewGrid.Height = previewHeight;
                IslandAppearancePreviewContent.Height = previewHeight;
                IslandAppearancePreviewShape.RenderTransform = Transform.Identity;
                IslandAppearancePreviewContent.RenderTransform = Transform.Identity;
                IslandAppearancePreviewShape.Data = IslandAppearanceRendering.CreateGeometry(previewWidth, previewHeight, preview);
                if (updateTypography)
                {
                    var chinese = IslandAppearanceRendering.ResolveFont(IslandChineseFontComboBox.SelectedValue as string, "Microsoft YaHei UI");
                    var english = IslandAppearanceRendering.ResolveFont(IslandEnglishFontComboBox.SelectedValue as string, "Segoe UI");
                    IslandAppearancePreviewPrimary.FontSize = size;
                    IslandAppearancePreviewPrimary.FontFamily = english;
                    IslandAppearanceRendering.SetMixedText(IslandAppearancePreviewPrimary, "Dreaming of home, dear old home", chinese, english);
                    IslandAppearancePreviewSecondary.FontSize = OverlayPlacementSettings.DefaultIslandLyricsFontSize * 0.75 * scale;
                    IslandAppearancePreviewSecondary.FontFamily = english;
                    IslandAppearanceRendering.SetMixedText(IslandAppearancePreviewSecondary, "梦回故乡，亲爱的故乡", chinese, english);
                }
            }
            finally
            {
                updatingIslandAppearancePreview = false;
            }
        }

        private void ResetIslandRadiiButton_Click(object sender, RoutedEventArgs e)
        {
            islandConcaveRadiusDraft = OverlayPlacementSettings.DefaultIslandConcaveRadius;
            islandConvexScreenEdgeDistanceDraft = 0;
            IslandConcaveRadiusSlider.Value = islandTopCornersConvexMode
                ? 0
                : OverlayPlacementSettings.DefaultIslandConcaveRadius;
            IslandConvexRadiusSlider.Value = OverlayPlacementSettings.DefaultIslandConvexRadius;
            UpdateIslandAppearancePreview(false);
            QueueDirtyStateUpdate();
        }

        private void UpdateConvexContentEdgeDistanceVisibility()
        {
            if (IslandConvexContentEdgeDistanceRow == null)
            {
                return;
            }

            const double expandedHeight = 52;
            var row = IslandConvexContentEdgeDistanceRow;
            var expand = islandTopCornersConvexMode;
            var animationVersion = ++convexContentEdgeDistanceAnimationVersion;
            var animate = IsLoaded && !initializingSettings && CanAnimateSettingsVisuals;
            var currentHeight = row.Visibility == Visibility.Visible ? row.ActualHeight : 0;
            var currentOpacity = row.Visibility == Visibility.Visible ? row.Opacity : 0;

            row.BeginAnimation(FrameworkElement.HeightProperty, null);
            row.BeginAnimation(UIElement.OpacityProperty, null);
            if (!animate)
            {
                row.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
                row.Height = expand ? double.NaN : 0;
                row.Opacity = expand ? 1 : 0;
                return;
            }

            row.Visibility = Visibility.Visible;
            row.Height = currentHeight;
            row.Opacity = currentOpacity;
            var targetHeight = expand ? expandedHeight : 0;
            var targetOpacity = expand ? 1 : 0;
            var duration = TimeSpan.FromMilliseconds(expand ? 220 : 180);
            var easing = new QuinticEase { EasingMode = EasingMode.EaseInOut };
            var heightAnimation = new DoubleAnimation(currentHeight, targetHeight, duration)
            {
                EasingFunction = easing,
                FillBehavior = FillBehavior.HoldEnd
            };
            var opacityAnimation = new DoubleAnimation(currentOpacity, targetOpacity, duration)
            {
                EasingFunction = easing,
                FillBehavior = FillBehavior.HoldEnd
            };
            heightAnimation.Completed += (sender, args) =>
            {
                if (animationVersion != convexContentEdgeDistanceAnimationVersion)
                {
                    return;
                }

                row.BeginAnimation(FrameworkElement.HeightProperty, null);
                row.BeginAnimation(UIElement.OpacityProperty, null);
                row.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
                row.Height = expand ? double.NaN : 0;
                row.Opacity = expand ? 1 : 0;
            };
            row.BeginAnimation(FrameworkElement.HeightProperty, heightAnimation, HandoffBehavior.SnapshotAndReplace);
            row.BeginAnimation(UIElement.OpacityProperty, opacityAnimation, HandoffBehavior.SnapshotAndReplace);
        }

        private void UpdateTemporaryInteractionHints()
        {
            if (TemporaryInteractionHotkeyTextBox == null)
            {
                return;
            }

            var gesture = string.IsNullOrWhiteSpace(TemporaryInteractionHotkeyTextBox.Text)
                ? "Ctrl"
                : TemporaryInteractionHotkeyTextBox.Text.Trim();
            if (ExpandablePreviewDescriptionText != null)
            {
                ExpandablePreviewDescriptionText.Text = UiLanguageService.Translate("平时保持紧凑，按住 ") + gesture +
                    UiLanguageService.Translate(" 即展开，松开后自动折叠。");
            }
            if (HoverShortcutHintText != null)
            {
                HoverShortcutHintText.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    UiLanguageService.Translate("按下{0}以在鼠标靠近时弹出歌词岛"),
                    gesture);
            }
        }

        private void SynchronizeInitialIslandEnabledState()
        {
            if (IslandEnabledSwitch == null || workingSettings == null)
            {
                return;
            }

            IslandEnabledSwitch.IsChecked = workingSettings.IslandEnabled;
            switchInteraction?.SyncSwitchVisualState(IslandEnabledSwitch, animate: false);
        }

        private void SettingsToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(sender, TraditionalChineseLyricsCheckBox) && !initializingSettings)
            {
                workingSettings.TraditionalChineseLyricsOverride = TraditionalChineseLyricsCheckBox.IsChecked == true;
            }
            EnsureAtLeastOneLyricSurfaceEnabled(sender as ToggleButton);
            if (ReferenceEquals(sender, PowerSavingModeCheckBox))
            {
                powerSavingModePending = acceptedSettings == null ||
                    PowerSavingModeCheckBox.IsChecked != acceptedSettings.EnablePowerSavingMode;
                ApplySettingsTheme();
                QueueDirtyStateUpdate(applyImmediately: false);
                return;
            }

            QueueDirtyStateUpdate();
        }

        private void EnsureAtLeastOneLyricSurfaceEnabled(ToggleButton changedToggle)
        {
            if (IslandEnabledSwitch?.IsChecked == true || LyricDockEnabledCheckBox?.IsChecked == true)
            {
                return;
            }

            if (ReferenceEquals(changedToggle, IslandEnabledSwitch))
            {
                LyricDockEnabledCheckBox.IsChecked = true;
                return;
            }

            IslandEnabledSwitch.IsChecked = true;
        }

        private void ComboBoxItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var item = sender as ComboBoxItem;
            var comboBox = item == null
                ? null
                : ItemsControl.ItemsControlFromItemContainer(item) as ComboBox;
            if (comboBox == null)
            {
                return;
            }

            var selected = comboBox.ItemContainerGenerator.ItemFromContainer(item);
            if (selected != DependencyProperty.UnsetValue)
            {
                comboBox.SelectedItem = selected;
            }
            comboBox.IsDropDownOpen = false;
            comboBox.Focus();
            e.Handled = true;
        }

        private void QueueDirtyStateUpdate(bool applyImmediately = true)
        {
            if (initializingSettings || dirtyStateTracker == null || dirtyStateUpdateQueued || applyingAutoSave)
            {
                return;
            }

            dirtyStateUpdateQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                dirtyStateUpdateQueued = false;
                if (applyingAutoSave)
                {
                    return;
                }

                var dirty = dirtyStateTracker.IsDirty(CaptureSettings());
                if (dirty != settingsDirty)
                {
                    settingsDirty = dirty;
                    RefreshActionButtonVisuals(true);
                }

                if (!dirty)
                {
                    settingsAutoApplyTimer.Stop();
                    return;
                }

                if (!applyImmediately)
                {
                    settingsAutoApplyTimer.Stop();
                    return;
                }

                // Coalesce rapid changes, then apply the complete draft to the runtime
                // coordinator. Closing the window flushes this pending snapshot first.
                settingsAutoApplyTimer.Stop();
                settingsAutoApplyTimer.Start();
            }));
        }

        private void InitializeActionButtonBrushes()
        {
            var background = GetThemeColor("SettingsControlBackgroundBrush", Colors.Transparent);
            var border = GetThemeColor("SettingsControlBorderBrush", Colors.Gray);
            var foreground = GetThemeColor("SettingsControlForegroundBrush", Colors.White);
            ApplyButton.Background = new SolidColorBrush(background);
            ApplyButton.BorderBrush = new SolidColorBrush(border);
            ApplyButton.Foreground = new SolidColorBrush(foreground);
            SaveButton.Background = new SolidColorBrush(background);
            SaveButton.BorderBrush = new SolidColorBrush(border);
            SaveButton.Foreground = new SolidColorBrush(foreground);
        }

        private void RefreshActionButtonVisuals(bool animate)
        {
            if (ApplyButton == null || SaveButton == null)
            {
                return;
            }

            EnsureMutableActionButtonBrushes();
            var neutralBackground = GetThemeColor("SettingsControlBackgroundBrush", Colors.Transparent);
            var neutralBorder = GetThemeColor("SettingsControlBorderBrush", Colors.Gray);
            var neutralForeground = GetThemeColor("SettingsControlForegroundBrush", Colors.White);
            var accent = Color.FromRgb(10, 132, 255);

            AnimateBrush((SolidColorBrush)ApplyButton.Background, neutralBackground, animate);
            AnimateBrush((SolidColorBrush)ApplyButton.BorderBrush, settingsDirty ? accent : neutralBorder, animate);
            AnimateBrush((SolidColorBrush)ApplyButton.Foreground, neutralForeground, animate);
            AnimateBrush((SolidColorBrush)SaveButton.Background, accent, animate);
            AnimateBrush((SolidColorBrush)SaveButton.BorderBrush, accent, animate);
            AnimateBrush((SolidColorBrush)SaveButton.Foreground, Colors.White, animate);
        }

        private void EnsureMutableActionButtonBrushes()
        {
            EnsureMutableBrush(ApplyButton, Control.BackgroundProperty);
            EnsureMutableBrush(ApplyButton, Control.BorderBrushProperty);
            EnsureMutableBrush(ApplyButton, Control.ForegroundProperty);
            EnsureMutableBrush(SaveButton, Control.BackgroundProperty);
            EnsureMutableBrush(SaveButton, Control.BorderBrushProperty);
            EnsureMutableBrush(SaveButton, Control.ForegroundProperty);
        }

        private static void EnsureMutableBrush(Control control, DependencyProperty property)
        {
            var brush = control.GetValue(property) as SolidColorBrush;
            if (brush == null || brush.IsFrozen)
            {
                control.SetValue(property, new SolidColorBrush(brush?.Color ?? Colors.Transparent));
            }
        }

        private Color GetThemeColor(string resourceKey, Color fallback)
        {
            return (TryFindResource(resourceKey) as SolidColorBrush)?.Color ?? fallback;
        }

        private void AnimateBrush(SolidColorBrush brush, Color target, bool animate)
        {
            var current = brush.Color;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
            brush.Color = current;
            if (!animate || !CanAnimateSettingsVisuals)
            {
                brush.Color = target;
                return;
            }

            brush.BeginAnimation(
                SolidColorBrush.ColorProperty,
                new ColorAnimation(current, target, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.HoldEnd
                },
                HandoffBehavior.SnapshotAndReplace);
        }

        private void SubscribeToSystemThemeChanges()
        {
            if (systemThemeEventsSubscribed)
            {
                return;
            }

            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            systemThemeEventsSubscribed = true;
        }

        private void UnsubscribeFromSystemThemeChanges()
        {
            if (!systemThemeEventsSubscribed)
            {
                return;
            }

            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
            systemThemeEventsSubscribed = false;
        }

        private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            var refreshTheme = selectedThemePreference == SettingsThemePreference.System;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var previousSystemBackdropApplied = systemBackdropApplied;
                var dark = ResolveDarkSettingsTheme(selectedThemePreference);
                systemBackdropApplied = TryApplySettingsBackdrop(dark, IsPowerSavingVisualPreviewActive);
                if (refreshTheme || SystemParameters.HighContrast || previousSystemBackdropApplied != systemBackdropApplied)
                {
                    ApplySettingsTheme();
                }
            }));
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (settingsDirty && !ApplyCurrentSettings())
            {
                return;
            }

            Close();
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (settingsDirty)
            {
                ApplyCurrentSettings();
            }
        }

        private void CenterIslandButton_Click(object sender, RoutedEventArgs e)
        {
            OffsetSlider.Value = 50;
        }

        private void ResetHoverDefaultsButton_Click(object sender, RoutedEventArgs e)
        {
            SoftAuraAvoidanceRadioButton.IsChecked = true;
            HoverAuraSizeSlider.Value = OverlayPlacementSettings.DefaultHoverAuraSize;
            HoverDetectionRangeSlider.Value = OverlayPlacementSettings.DefaultHoverDetectionRange;
            HoverAuraAspectRatioSlider.Value = OverlayPlacementSettings.DefaultHoverAuraAspectRatio;
            SetHoverSpectrumControls(OverlayPlacementSettings.CreateDefaultHoverSpectrumStops());
            PassThroughOnHoverCheckBox.IsChecked = OverlayPlacementSettings.DefaultPassThroughOnHover;
            UpdateSettingValueLabels();
            QueueDirtyStateUpdate();
        }

        private void HoverAvoidanceModeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (initializingSettings || HoverAvoidanceModeSelectionTransform == null)
            {
                return;
            }

            var edgeRetreat = EdgeRetreatAvoidanceRadioButton.IsChecked == true;
            AnimateSegmentSelection(HoverAvoidanceModeSelectionTransform, edgeRetreat ? 112 : 0, true);
            QueueDirtyStateUpdate();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CacheDetailsToggle_Click(object sender, RoutedEventArgs e)
        {
            var expanded = CacheDetailsPanel.Visibility == Visibility.Visible;
            CacheDetailsPanel.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
            CacheDetailsToggleButton.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            CacheDetailsCollapseButton.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        }

        private void PowerSavingDetailsToggle_Click(object sender, RoutedEventArgs e)
        {
            var expanded = PowerSavingDetailsPanel.Visibility == Visibility.Visible;
            PowerSavingDetailsPanel.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
            PowerSavingDetailsToggleButton.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            PowerSavingDetailsCollapseButton.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        }

        private bool ApplyCurrentSettings(
            bool includePendingPowerSavingMode = true,
            Func<OverlayPlacementSettings, OverlayPlacementSettings> settingsApplier = null)
        {
            settingsAutoApplyTimer.Stop();
            pendingAutoApplySettingsApplier = null;
            var settings = CaptureSettings(includePendingPowerSavingMode);
            if (!TryValidateGlobalHotkeys(settings.LyricOffsetHotkeys))
            {
                return false;
            }
            OverlayPlacementSettings committedSettings;
            try
            {
                committedSettings = (settingsApplier ?? applySettings)(settings) ?? settings;
            }
            catch (System.IO.IOException)
            {
                ShowSettingsSaveError();
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                ShowSettingsSaveError();
                return false;
            }

            SettingsSaveErrorText.Visibility = Visibility.Collapsed;
            SaveLayoutEditingIfActive();
            IslandEnabledSwitch.IsChecked = committedSettings.IslandEnabled;
            HideIslandInFullscreenCheckBox.IsChecked = committedSettings.HideIslandInFullscreen;
            LyricDockEnabledCheckBox.IsChecked = committedSettings.LyricDockEnabled;
            ReflectForcedDockState(committedSettings);
            workingSettings = committedSettings.DeepClone();
            acceptedSettings = committedSettings.DeepClone();
            acceptedLanguagePreference = committedSettings.Language;
            acceptedCacheLimitMegabytes = committedSettings.CacheLimitMegabytes;
            dirtyStateTracker.Accept(committedSettings);
            if (includePendingPowerSavingMode)
            {
                powerSavingModePending = false;
            }

            settingsDirty = dirtyStateTracker.IsDirty(CaptureSettings());
            RefreshActionButtonVisuals(true);

            if (LayoutSettingsPanel.Visibility == Visibility.Visible && beginLayoutEditing != null)
            {
                layoutEditingActive = true;
                beginLayoutEditing(ReadEditedLayoutMode(), false);
            }

            return true;
        }

        private void ShowSettingsSaveError()
        {
            SettingsSaveErrorText.Text = UiLanguageService.Translate("设置暂时无法保存，请检查设置文件是否被占用后重试。");
            SettingsSaveErrorText.Visibility = Visibility.Visible;
        }

        private bool TryValidateGlobalHotkeys(HotkeySettings hotkeys)
        {
            var gestures = new[]
            {
                hotkeys.Earlier,
                hotkeys.Later,
                hotkeys.Reset,
                hotkeys.FullscreenLyrics
            };
            if (gestures.Any(gesture => !HotkeyGestureParser.TryParseGlobal(gesture, out _, out _)))
            {
                SettingsSaveErrorText.Text = UiLanguageService.Translate("全局快捷键必须包含一个非修饰键。");
                SettingsSaveErrorText.Visibility = Visibility.Visible;
                return false;
            }

            if (gestures.Distinct(StringComparer.OrdinalIgnoreCase).Count() != gestures.Length)
            {
                SettingsSaveErrorText.Text = UiLanguageService.Translate("全局快捷键不能重复。");
                SettingsSaveErrorText.Visibility = Visibility.Visible;
                return false;
            }

            return true;
        }

        private OverlayPlacementSettings CaptureSettings(bool includePendingPowerSavingMode = true)
        {
            var settings = workingSettings?.DeepClone() ?? new OverlayPlacementSettings();
            settings.IslandLayouts = settings.IslandLayouts ?? IslandLayoutDefaults.Create();
            settings.ScreenName = ScreenComboBox.SelectedValue as string ?? screens.FirstOrDefault()?.Name ?? string.Empty;
            settings.Edge = OverlayDockEdge.Top;
            settings.OffsetRatio = OffsetSlider.Value / 100.0;
            settings.CacheLimitMegabytes = ReadCacheLimitMegabytes();
            settings.NoPlaybackAutoRetractSeconds = (int)Math.Round(NoPlaybackAutoRetractSlider.Value);
            settings.ExpandedAutoCollapseSeconds = (int)Math.Round(ExpandedAutoCollapseSlider.Value);
            settings.HoverAuraSize = (int)Math.Round(HoverAuraSizeSlider.Value);
            settings.HoverDetectionRange = (int)Math.Round(HoverDetectionRangeSlider.Value);
            settings.HoverAuraAspectRatio = HoverAuraAspectRatioSlider.Value;
            settings.HoverTransparencyPercent = (int)Math.Round(SpectrumCenterTransparencySlider.Value);
            settings.HoverSpectrumStops = ReadHoverSpectrumStops();
            settings.PassThroughOnHover = PassThroughOnHoverCheckBox.IsChecked == true;
            settings.HoverAvoidanceMode = EdgeRetreatAvoidanceRadioButton.IsChecked == true
                ? HoverAvoidanceMode.EdgeRetreat
                : HoverAvoidanceMode.SoftAura;
            settings.SettingsTheme = selectedThemePreference;
            settings.Language = LanguageComboBox.SelectedValue is AppLanguagePreference language
                ? language
                : AppLanguagePreference.System;
            settings.LyricsSourcePriority = LyricsSourcePriorityList.Items.Cast<LyricsSourceOption>()
                .Select(option => option.Value).ToList();
            settings.LyricsSource = settings.LyricsSourcePriority.FirstOrDefault();
            settings.PlayerPriority = PlayerPriorityList.Items.Cast<PlayerSelectionOption>()
                .Select(option => option.Value).ToList();
            settings.AutoSelectPlayer = autoSelectPlayer;
            settings.LockedSourceAppUserModelId = autoSelectPlayer || settings.PlayerPriority.Count == 0
                ? string.Empty
                : settings.PlayerPriority[0];
            settings.UseMultiLineDisplay = ReadUseMultiLineDisplay();
            settings.IslandChineseFontFamily = IslandChineseFontComboBox.SelectedValue as string ?? OverlayPlacementSettings.DefaultChineseFontFamily;
            settings.IslandEnglishFontFamily = IslandEnglishFontComboBox.SelectedValue as string ?? OverlayPlacementSettings.DefaultEnglishFontFamily;
            settings.IslandFontScale = IslandFontScaleSlider.Value;
            settings.IslandLyricsFontSize = Math.Max(
                10,
                Math.Min(
                    48,
                    OverlayPlacementSettings.DefaultIslandLyricsFontSize * settings.IslandFontScale));
            settings.IslandConcaveRadius = islandConcaveRadiusDraft;
            settings.IslandConvexRadius = IslandConvexRadiusSlider.Value;
            settings.IslandConvexScreenEdgeDistance = islandConvexScreenEdgeDistanceDraft;
            settings.IslandConvexContentEdgeDistance = IslandConvexContentEdgeDistanceSlider.Value;
            settings.IslandTopCornersConvex = islandTopCornersConvexMode;
            settings.ShowTranslation = ShowTranslationCheckBox.IsChecked == true;
            settings.IslandWordTrackingEnabled = IslandWordTrackingCheckBox.IsChecked == true;
            settings.IslandEnabled = IslandEnabledSwitch.IsChecked == true;
            settings.HideIslandInFullscreen = HideIslandInFullscreenCheckBox.IsChecked == true;
            settings.LyricDockEnabled = LyricDockEnabledCheckBox.IsChecked == true;
            settings.LyricDockAlignment = ReadDockAlignment();
            settings.LyricDockUseMultiLineDisplay = ReadDockUseMultiLineDisplay();
            settings.LyricDockShowTranslation = DockShowTranslationCheckBox.IsChecked == true;
            settings.LyricDockWordTrackingEnabled = DockWordTrackingCheckBox.IsChecked == true;
            settings.LyricDockChineseFontFamily = DockChineseFontComboBox.SelectedValue as string ?? OverlayPlacementSettings.DefaultChineseFontFamily;
            settings.LyricDockEnglishFontFamily = DockEnglishFontComboBox.SelectedValue as string ?? OverlayPlacementSettings.DefaultEnglishFontFamily;
            settings.LyricDockLyricsFontSize = DockFontSizeSlider.Value;
            settings.EnablePowerSavingMode = includePendingPowerSavingMode || !powerSavingModePending
                ? PowerSavingModeCheckBox.IsChecked == true
                : acceptedSettings?.EnablePowerSavingMode ?? false;
            settings.LyricOffsetHotkeys = new HotkeySettings
            {
                Earlier = EarlierHotkeyTextBox.Text,
                Later = LaterHotkeyTextBox.Text,
                Reset = ResetHotkeyTextBox.Text,
                FullscreenLyrics = FullscreenLyricsHotkeyTextBox.Text,
                TemporaryInteraction = TemporaryInteractionHotkeyTextBox.Text
            };
            settings.IslandLayouts.Mode = ReadEditedLayoutMode();
            ApplyLyricsWidth(settings, LyricsWidthSlider.Value);
            ApplyDividerSettings(settings, ReadEditedLayoutMode(), DividerOpacitySlider.Value, DividerSpacingSlider.Value);
            if (layoutEditingActive && getLayoutDraftSnapshot != null)
            {
                var draft = getLayoutDraftSnapshot(ReadEditedLayoutMode());
                if (draft != null)
                {
                    SetLayoutProfile(settings, ReadEditedLayoutMode(), draft);
                }
            }

            settings.Normalize();
            return settings;
        }

        private static string CreateSettingsFingerprint(OverlayPlacementSettings settings)
        {
            return JsonSerializer.Serialize(settings ?? new OverlayPlacementSettings());
        }

        private static void SetLayoutProfile(
            OverlayPlacementSettings settings,
            IslandLayoutMode mode,
            IslandLayoutProfile profile)
        {
            if (settings?.IslandLayouts == null || profile == null)
            {
                return;
            }

            if (mode == IslandLayoutMode.HorizontalBlocks)
            {
                settings.IslandLayouts.Horizontal = profile;
            }
            else
            {
                settings.IslandLayouts.CompactExpanded = profile;
            }
        }

        private void InitializeLayoutEditingControls(OverlayPlacementSettings settings)
        {
            ModuleToolbox.ItemsSource = ModuleToolboxCatalog.All;
            suppressLayoutSelectionChanged = true;
            selectedLayoutMode = settings.IslandLayouts.Mode;
            LyricsWidthSlider.Value = GetLyricsWidth(settings);
            LoadDividerControls(settings.IslandLayouts.Mode);
            suppressLayoutSelectionChanged = false;
            UpdateLayoutModePreviewSelection();
        }

        private void InitializePlayerSelection(OverlayPlacementSettings settings)
        {
            var playerOptions = new Dictionary<string, PlayerSelectionOption>(StringComparer.OrdinalIgnoreCase);

            foreach (var installed in installedPlayers.OrderBy(player => player.DisplayName))
            {
                playerOptions[installed.SelectionKey] = new PlayerSelectionOption(
                    installed.SelectionKey,
                    UiLanguageService.Translate(installed.DisplayName),
                    true);
            }

            foreach (var session in playerSessions
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.SourceAppUserModelId)))
            {
                var profile = PlayerProfileCatalog.Resolve(session.SourceAppUserModelId);
                var selectionKey = profile.Kind == PlayerKind.Generic
                    ? session.SourceAppUserModelId
                    : PlayerProfileCatalog.GetSelectionKey(profile.Kind);
                var displayName = string.IsNullOrWhiteSpace(session.PlayerDisplayName)
                    ? profile.DisplayName
                    : session.PlayerDisplayName;
                playerOptions[selectionKey] = new PlayerSelectionOption(selectionKey, UiLanguageService.Translate(displayName), true);
            }

            var legacySelectedValue = NormalizePlayerSelection(settings.LockedSourceAppUserModelId);
            if (!playerOptions.ContainsKey(legacySelectedValue) && !string.IsNullOrWhiteSpace(legacySelectedValue))
            {
                PlayerProfile selectedProfile;
                var displayName = PlayerProfileCatalog.TryResolveSelectionKey(legacySelectedValue, out selectedProfile)
                    ? selectedProfile.DisplayName
                    : legacySelectedValue;
                playerOptions[legacySelectedValue] = new PlayerSelectionOption(legacySelectedValue, UiLanguageService.Translate(displayName), false);
            }

            var priority = settings.PlayerPriority ?? new List<string>();
            var options = playerOptions.Values
                .OrderBy(option => GetPriorityIndex(priority, option.Value))
                .ThenByDescending(option => option.IsDetected)
                .ThenBy(option => option.DisplayName)
                .ToList();
            PlayerPriorityList.ItemsSource = new ObservableCollection<PlayerSelectionOption>(options);
            autoSelectPlayer = settings.AutoSelectPlayer;
            UpdateAutoSelectPlayerToggleState();
            UpdatePlayerSelectionHint();
        }

        private void RefreshCurrentLyricsButton_Click(object sender, RoutedEventArgs e)
        {
            refreshCurrentLyrics?.Invoke();
        }

        private void AutoSelectPlayerToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (suppressAutoSelectPlayerToggle)
            {
                return;
            }

            autoSelectPlayer = AutoSelectPlayerToggle.IsChecked == true;
            QueueDirtyStateUpdate();
            UpdatePlayerSelectionHint();
        }

        private void UpdatePlayerSelectionHint()
        {
            if (PlayerSelectionHintText == null || PlayerPriorityList == null)
            {
                return;
            }

            PlayerSelectionHintText.Text = UiLanguageService.Translate(
                "注：网易云音乐由于接口限制无法实时同步歌曲进度（播放器内拖动进度条无法同步）");
        }

        private void UpdateAutoSelectPlayerToggleState()
        {
            if (AutoSelectPlayerToggle == null) return;
            suppressAutoSelectPlayerToggle = true;
            AutoSelectPlayerToggle.IsChecked = autoSelectPlayer;
            suppressAutoSelectPlayerToggle = false;
        }

        private void PriorityList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            priorityDragStartPoint = e.GetPosition((IInputElement)sender);
            priorityDragOwner = sender as ItemsControl;
            priorityDragItem = FindPriorityItem(e.OriginalSource as DependencyObject);
            e.Handled = true;
        }

        private void PriorityList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (priorityDragItem == null || priorityDragOwner == null || priorityDragStartPoint == null || e.LeftButton != MouseButtonState.Pressed) return;
            var point = e.GetPosition((IInputElement)sender);
            if (Math.Abs(point.X - priorityDragStartPoint.Value.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(point.Y - priorityDragStartPoint.Value.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            BeginPriorityDrag(priorityDragOwner, priorityDragItem);
        }

        private void PriorityList_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent("LyricHover.SettingsPriorityItem") ? DragDropEffects.Move : DragDropEffects.None;
            if (e.Effects == DragDropEffects.Move)
            {
                UpdatePriorityInsertion(sender as ItemsControl, e.GetPosition(sender as IInputElement));
            }
            e.Handled = true;
        }

        private void PriorityList_Drop(object sender, DragEventArgs e)
        {
            var list = sender as ItemsControl;
            var item = e.Data.GetData("LyricHover.SettingsPriorityItem");
            var items = list?.ItemsSource as IList;
            if (list == null || item == null || items == null || !items.Contains(item)) return;
            var target = FindPriorityItem(e.OriginalSource as DependencyObject);
            var oldIndex = items.IndexOf(item);
            var newIndex = GetPriorityInsertionIndex(list, e.GetPosition(list), target);
            if (oldIndex >= 0 && newIndex >= 0 && oldIndex != newIndex)
            {
                var before = CapturePriorityRowOffsets(list);
                items.Remove(item);
                if (newIndex > oldIndex) newIndex--;
                items.Insert(newIndex, item);
                AnimatePriorityReflow(list, before);
                if (ReferenceEquals(list, PlayerPriorityList))
                {
                    autoSelectPlayer = false;
                    UpdateAutoSelectPlayerToggleState();
                }
                QueueDirtyStateUpdate();
                UpdatePlayerSelectionHint();
            }
            ClearPriorityAdorners();
            e.Handled = true;
        }

        private void PriorityList_GiveFeedback(object sender, GiveFeedbackEventArgs e)
        {
            if (priorityDragAdorner != null)
            {
                priorityDragAdorner.UpdatePosition(Mouse.GetPosition(this));
            }
            e.UseDefaultCursors = true;
            e.Handled = true;
        }

        private static int GetPriorityIndex(IReadOnlyList<string> priority, string value)
        {
            for (var index = 0; index < priority.Count; index++)
            {
                if (string.Equals(priority[index], value, StringComparison.OrdinalIgnoreCase)) return index;
            }
            return int.MaxValue;
        }

        private void BeginPriorityDrag(ItemsControl owner, object item)
        {
            priorityAdornerLayer = AdornerLayer.GetAdornerLayer(owner);
            var sourceRow = FindVisualParent<Border>(Mouse.DirectlyOver as DependencyObject);
            if (priorityAdornerLayer != null && sourceRow != null)
            {
                priorityDragAdorner = new PriorityDragAdorner(owner, sourceRow, !IsPowerSavingVisualPreviewActive);
                priorityAdornerLayer.Add(priorityDragAdorner);
                priorityDragAdorner.UpdatePosition(Mouse.GetPosition(this));
            }

            try
            {
                DragDrop.DoDragDrop(owner, new DataObject("LyricHover.SettingsPriorityItem", item), DragDropEffects.Move);
            }
            finally
            {
                ClearPriorityAdorners();
                priorityDragItem = null;
                priorityDragOwner = null;
                priorityDragStartPoint = null;
            }
        }

        private void UpdatePriorityInsertion(ItemsControl list, Point point)
        {
            if (list == null) return;
            var index = GetPriorityInsertionIndex(list, point, FindPriorityItem(list.InputHitTest(point) as DependencyObject));
            var y = GetPriorityInsertionY(list, index);
            if (priorityAdornerLayer == null) priorityAdornerLayer = AdornerLayer.GetAdornerLayer(list);
            if (priorityAdornerLayer == null) return;
            if (priorityInsertionAdorner == null)
            {
                priorityInsertionAdorner = new PriorityInsertionAdorner(list);
                priorityAdornerLayer.Add(priorityInsertionAdorner);
            }
            priorityInsertionAdorner.Update(y);
        }

        private static int GetPriorityInsertionIndex(ItemsControl list, Point point, object target)
        {
            if (target == null) return list.Items.Count;
            var index = list.Items.IndexOf(target);
            var container = list.ItemContainerGenerator.ContainerFromItem(target) as FrameworkElement;
            if (container != null && point.Y > container.TranslatePoint(new Point(0, 0), list).Y + container.ActualHeight / 2)
            {
                index++;
            }
            return Math.Max(0, Math.Min(list.Items.Count, index));
        }

        private static double GetPriorityInsertionY(ItemsControl list, int index)
        {
            if (index >= list.Items.Count)
            {
                var last = list.ItemContainerGenerator.ContainerFromIndex(list.Items.Count - 1) as FrameworkElement;
                return last == null ? 4 : last.TranslatePoint(new Point(0, last.ActualHeight), list).Y;
            }
            var container = list.ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement;
            return container == null ? 4 : container.TranslatePoint(new Point(0, 0), list).Y;
        }

        private static object FindPriorityItem(DependencyObject source)
        {
            while (source != null)
            {
                var element = source as FrameworkElement;
                if (element?.DataContext is LyricsSourceOption || element?.DataContext is PlayerSelectionOption)
                {
                    return element.DataContext;
                }
                source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
            }
            return null;
        }

        private static Dictionary<object, double> CapturePriorityRowOffsets(ItemsControl list)
        {
            return list.Items.Cast<object>()
                .Select(item => new { item, container = list.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement })
                .Where(value => value.container != null)
                .ToDictionary(value => value.item, value => value.container.TranslatePoint(new Point(0, 0), list).Y);
        }

        private void AnimatePriorityReflow(ItemsControl list, IDictionary<object, double> before)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (var item in list.Items.Cast<object>())
                {
                    var row = list.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                    if (row == null || !before.TryGetValue(item, out var previousY)) continue;
                    var offset = previousY - row.TranslatePoint(new Point(0, 0), list).Y;
                    if (Math.Abs(offset) < 0.5) continue;
                    var transform = row.RenderTransform as TranslateTransform;
                    if (transform == null)
                    {
                        transform = new TranslateTransform();
                        row.RenderTransform = transform;
                    }
                    transform.Y = offset;
                    if (!CanAnimateSettingsVisuals)
                    {
                        transform.Y = 0;
                        continue;
                    }

                    transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
                    });
                }
            }), DispatcherPriority.Render);
        }

        private void ClearPriorityAdorners()
        {
            if (priorityAdornerLayer != null && priorityDragAdorner != null) priorityAdornerLayer.Remove(priorityDragAdorner);
            if (priorityAdornerLayer != null && priorityInsertionAdorner != null) priorityAdornerLayer.Remove(priorityInsertionAdorner);
            priorityDragAdorner = null;
            priorityInsertionAdorner = null;
            priorityAdornerLayer = null;
        }

        private static T FindVisualParent<T>(DependencyObject source) where T : DependencyObject
        {
            while (source != null)
            {
                var match = source as T;
                if (match != null) return match;
                source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
            }
            return null;
        }

        private CheckBox[] GetAnimatedSwitches()
        {
            return new[]
            {
                PowerSavingModeCheckBox,
                IslandEnabledSwitch,
                HideIslandInFullscreenCheckBox,
                ShowTranslationCheckBox,
                TraditionalChineseLyricsCheckBox,
                IslandWordTrackingCheckBox,
                LyricDockEnabledCheckBox,
                DockShowTranslationCheckBox,
                DockWordTrackingCheckBox,
                PassThroughOnHoverCheckBox,
                AutoSelectPlayerToggle
            };
        }

        private SettingsSwitchInteraction switchInteraction;

        private void InitializeSwitchKnobAnimations()
        {
            switchInteraction = new SettingsSwitchInteraction(checkBox => CanAnimateSettingControls);
            switchInteraction.Attach(GetAnimatedSwitches());
        }

        private static string NormalizePlayerSelection(string value)
        {
            value = value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(value) || value.StartsWith("player:", StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }

            var profile = PlayerProfileCatalog.Resolve(value);
            return profile.Kind == PlayerKind.Generic
                ? value
                : PlayerProfileCatalog.GetSelectionKey(profile.Kind);
        }

        private IslandLayoutMode ReadEditedLayoutMode()
        {
            return selectedLayoutMode;
        }

        private static double GetLyricsWidth(OverlayPlacementSettings settings)
        {
            var profile = settings?.IslandLayouts?.Horizontal;
            var lyrics = profile?.Modules?.FirstOrDefault(module => module.Type == IslandModuleType.Lyrics);
            return IslandModuleInstance.NormalizeLyricsWidth(lyrics?.LyricsWidth ?? IslandModuleInstance.DefaultLyricsWidth);
        }

        private static void ApplyLyricsWidth(OverlayPlacementSettings settings, double width)
        {
            if (settings?.IslandLayouts == null)
            {
                return;
            }

            var normalized = IslandModuleInstance.NormalizeLyricsWidth(width);
            ApplyLyricsWidth(settings.IslandLayouts.Horizontal, normalized);
            ApplyLyricsWidth(settings.IslandLayouts.CompactCollapsed, normalized);
            ApplyLyricsWidth(settings.IslandLayouts.CompactExpanded, normalized);
        }

        private static void ApplyLyricsWidth(IslandLayoutProfile profile, double width)
        {
            if (profile?.Modules == null)
            {
                return;
            }

            foreach (var module in profile.Modules.Where(module => module.Type == IslandModuleType.Lyrics))
            {
                module.LyricsWidth = width;
            }
        }

        private static IslandLayoutProfile GetLayoutProfile(OverlayPlacementSettings settings, IslandLayoutMode mode)
        {
            if (settings?.IslandLayouts == null)
            {
                return null;
            }

            return mode == IslandLayoutMode.HorizontalBlocks
                ? settings.IslandLayouts.Horizontal
                : settings.IslandLayouts.CompactExpanded;
        }

        private static void GetDividerSettings(OverlayPlacementSettings settings, IslandLayoutMode mode, out double opacity, out double spacing)
        {
            var divider = GetLayoutProfile(settings, mode)?.Modules?
                .FirstOrDefault(module => module.Type == IslandModuleType.Divider);
            opacity = divider?.DividerOpacity ?? 0.22;
            spacing = divider == null ? 4 : (divider.MarginBefore + divider.MarginAfter) / 2.0;
        }

        private static void ApplyDividerSettings(OverlayPlacementSettings settings, IslandLayoutMode mode, double opacity, double spacing)
        {
            var profile = GetLayoutProfile(settings, mode);
            if (profile?.Modules == null)
            {
                return;
            }

            var normalizedOpacity = Math.Max(0, Math.Min(1, opacity));
            var normalizedSpacing = Math.Max(0, Math.Min(64, spacing));
            foreach (var divider in profile.Modules.Where(module => module.Type == IslandModuleType.Divider))
            {
                divider.DividerOpacity = normalizedOpacity;
                divider.MarginBefore = normalizedSpacing;
                divider.MarginAfter = normalizedSpacing;
            }
        }

        private static void RemoveDividers(OverlayPlacementSettings settings, IslandLayoutMode mode)
        {
            var modules = GetLayoutProfile(settings, mode)?.Modules;
            modules?.RemoveAll(module => module.Type == IslandModuleType.Divider);
        }

        private void LoadDividerControls(IslandLayoutMode mode)
        {
            double opacity;
            double spacing;
            GetDividerSettings(workingSettings, mode, out opacity, out spacing);
            DividerOpacitySlider.Value = opacity;
            DividerSpacingSlider.Value = spacing;
        }

        private void HorizontalLayoutPreviewButton_Click(object sender, RoutedEventArgs e)
        {
            SelectLayoutMode(IslandLayoutMode.HorizontalBlocks);
        }

        private void ExpandableLayoutPreviewButton_Click(object sender, RoutedEventArgs e)
        {
            SelectLayoutMode(IslandLayoutMode.Expandable);
        }

        private void SelectLayoutMode(IslandLayoutMode mode)
        {
            var changed = selectedLayoutMode != mode;
            selectedLayoutMode = mode;
            if (workingSettings?.IslandLayouts != null)
            {
                workingSettings.IslandLayouts.Mode = mode;
            }

            UpdateLayoutModePreviewSelection();
            if (!changed)
            {
                return;
            }

            if (suppressLayoutSelectionChanged || beginLayoutEditing == null)
            {
                QueueDirtyStateUpdate();
                return;
            }

            suppressLayoutSelectionChanged = true;
            LyricsWidthSlider.Value = GetLyricsWidth(workingSettings);
            LoadDividerControls(mode);
            suppressLayoutSelectionChanged = false;
            layoutEditingActive = true;
            beginLayoutEditing(mode, false);
            QueueDirtyStateUpdate();
        }

        private void ResetLayoutButton_Click(object sender, RoutedEventArgs e)
        {
            workingSettings.IslandLayouts = IslandLayoutDefaults.Create();
            workingSettings.IslandLayouts.Mode = ReadEditedLayoutMode();
            LyricsWidthSlider.Value = GetLyricsWidth(workingSettings);
            LoadDividerControls(ReadEditedLayoutMode());
            beginLayoutEditing?.Invoke(ReadEditedLayoutMode(), true);
            layoutEditingActive = beginLayoutEditing != null;
            QueueDirtyStateUpdate();
        }

        private void SaveLayoutButton_Click(object sender, RoutedEventArgs e)
        {
            SaveLayoutEditingIfActive();
        }

        private void CancelLayoutButton_Click(object sender, RoutedEventArgs e)
        {
            CancelLayoutEditing();
        }

        private void RemoveSelectedModule_Click(object sender, RoutedEventArgs e)
        {
            var mode = ReadEditedLayoutMode();
            RemoveDividers(workingSettings, mode);
            removeDividers?.Invoke(mode);
            QueueDirtyStateUpdate();
        }

        private void ModuleToolbox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (moduleToolboxDragInProgress)
            {
                e.Handled = true;
                return;
            }

            moduleToolboxDragStartPoint = e.GetPosition(ModuleToolbox);
            moduleToolboxDragOption = FindModuleToolboxOption(e.OriginalSource as DependencyObject);
            ModuleToolbox.CaptureMouse();
            e.Handled = true;
        }

        private void ModuleToolbox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (moduleToolboxDragInProgress)
            {
                e.Handled = true;
                return;
            }

            moduleToolboxDragStartPoint = null;
            moduleToolboxDragOption = null;
            if (Mouse.Captured == ModuleToolbox)
            {
                ModuleToolbox.ReleaseMouseCapture();
            }
        }

        private void ModuleToolbox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (moduleToolboxDragInProgress)
            {
                e.Handled = true;
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                moduleToolboxDragStartPoint = null;
                moduleToolboxDragOption = null;
                if (Mouse.Captured == ModuleToolbox)
                {
                    ModuleToolbox.ReleaseMouseCapture();
                }
                return;
            }

            if (!moduleToolboxDragStartPoint.HasValue)
            {
                return;
            }

            var currentPoint = e.GetPosition(ModuleToolbox);
            if (Math.Abs(currentPoint.X - moduleToolboxDragStartPoint.Value.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(currentPoint.Y - moduleToolboxDragStartPoint.Value.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            var option = moduleToolboxDragOption ?? FindModuleToolboxOption(e.OriginalSource as DependencyObject);
            if (option != null)
            {
                var payload = new IslandLayoutDragPayload { NewType = option.Value };
                moduleToolboxDragInProgress = true;
                moduleToolboxDragStartPoint = null;
                moduleToolboxDragOption = null;
                if (Mouse.Captured == ModuleToolbox)
                {
                    ModuleToolbox.ReleaseMouseCapture();
                }
                setModuleDragActive?.Invoke(true);
                ShowModuleDragGhost(option);
                try
                {
                    DragDrop.DoDragDrop(ModuleToolbox, IslandLayoutDragPayload.CreateDataObject(payload), DragDropEffects.Copy);
                }
                finally
                {
                    moduleDragGhost?.Close();
                    moduleDragGhost = null;
                    setModuleDragActive?.Invoke(false);
                    moduleToolboxDragInProgress = false;
                }
                e.Handled = true;
                return;
            }

        }

        private void ModuleDrag_GiveFeedback(object sender, GiveFeedbackEventArgs e)
        {
            UpdateModuleDragGhostPosition();
            Mouse.SetCursor(LayoutDragCursors.ClosedHand);
            e.UseDefaultCursors = false;
            e.Handled = true;
        }

        private void ShowModuleDragGhost(ModuleToolboxItemDescriptor option)
        {
            moduleDragGhost?.Close();
            moduleDragGhost = new ModuleDragGhostWindow(option, Resources);
            moduleDragGhost.Show();
            UpdateModuleDragGhostPosition();
        }

        private void UpdateModuleDragGhostPosition()
        {
            moduleDragGhost?.UpdatePosition();
        }

        private ModuleToolboxItemDescriptor FindModuleToolboxOption(DependencyObject source)
        {
            var container = ItemsControl.ContainerFromElement(ModuleToolbox, source) as FrameworkElement;
            var option = container?.DataContext as ModuleToolboxItemDescriptor;
            while (option == null && source != null)
            {
                var element = source as FrameworkElement;
                option = element?.DataContext as ModuleToolboxItemDescriptor;
                source = VisualTreeHelper.GetParent(source);
            }

            return option;
        }

        private void SaveLayoutEditingIfActive()
        {
            if (!layoutEditingActive)
            {
                return;
            }

            saveLayoutEditing?.Invoke();
            layoutEditingActive = false;
        }

        private void CancelLayoutEditing()
        {
            cancelLayoutEditing?.Invoke();
            layoutEditingActive = false;
        }

        private int ReadCacheLimitMegabytes()
        {
            int value;
            if (!int.TryParse(CacheLimitTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                value = acceptedCacheLimitMegabytes;
            }

            return Math.Max(OverlayPlacementSettings.MinCacheLimitMegabytes, Math.Min(OverlayPlacementSettings.MaxCacheLimitMegabytes, value));
        }

        private void SettingSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ReferenceEquals(sender, LyricsWidthSlider))
            {
                ApplyLyricsWidth(workingSettings, LyricsWidthSlider.Value);
                updateLyricsWidth?.Invoke(ReadEditedLayoutMode(), LyricsWidthSlider.Value);
            }
            else if (!suppressLayoutSelectionChanged &&
                     (ReferenceEquals(sender, DividerOpacitySlider) || ReferenceEquals(sender, DividerSpacingSlider)))
            {
                var mode = ReadEditedLayoutMode();
                ApplyDividerSettings(workingSettings, mode, DividerOpacitySlider.Value, DividerSpacingSlider.Value);
                updateDividerSettings?.Invoke(mode, DividerOpacitySlider.Value, DividerSpacingSlider.Value);
            }
            UpdateSettingValueLabels();
        }

        private void ShowTranslationCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UpdateTranslationLineModeLock();
            if (!initializingSettings && ShowTranslationCheckBox.IsChecked == true)
            {
                ShowTranslationModeToast(TranslationModeToast);
            }
            QueueDirtyStateUpdate();
        }

        private void DockShowTranslationCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UpdateDockTranslationLineModeLock();
            if (!initializingSettings && DockShowTranslationCheckBox.IsChecked == true)
            {
                ShowTranslationModeToast(DockTranslationModeToast);
            }
            QueueDirtyStateUpdate();
        }

        private void SingleLineRadioButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ShowTranslationCheckBox.IsChecked != true)
            {
                return;
            }

            ShowTranslationCheckBox.IsChecked = false;
        }

        private void DockSingleLineRadioButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DockShowTranslationCheckBox.IsChecked != true)
            {
                return;
            }

            DockShowTranslationCheckBox.IsChecked = false;
        }

        private void LineModeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (!initializingSettings && ReferenceEquals(sender, SingleLineRadioButton))
            {
                ShowTranslationCheckBox.IsChecked = false;
            }
            UpdateLineModeSelection(!initializingSettings);
        }

        private void DockLineModeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (!initializingSettings && ReferenceEquals(sender, DockSingleLineRadioButton))
            {
                DockShowTranslationCheckBox.IsChecked = false;
            }
            UpdateDockLineModeSelection(!initializingSettings);
        }

        private void DockAlignmentRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            UpdateDockAlignmentSelection(!initializingSettings);
        }

        private void UpdateSegmentSelectionPositions(bool animated)
        {
            UpdateLineModeSelection(animated);
            UpdateDockLineModeSelection(animated);
            UpdateDockAlignmentSelection(animated);
            UpdateThemeSelection(animated);
        }

        private void InitializeSegmentDragging()
        {
            EnableSegmentDragging(ThemeToggleRoot, ThemeSelectionThumb, ThemeSelectionTransform, 188d / 3,
                LightThemeRadioButton, DarkThemeRadioButton, SystemThemeRadioButton);
            EnableSegmentDragging(LineModeSegmentRoot, LineModeSelectionThumb, LineModeSelectionTransform, 92,
                SingleLineRadioButton, MultiLineRadioButton);
            EnableSegmentDragging(TopCornerModeSegmentRoot, TopCornerModeSelectionThumb, TopCornerModeSelectionTransform, 92,
                ConcaveTopCornersRadioButton, ConvexTopCornersRadioButton);
            EnableSegmentDragging(DockAlignmentSegmentRoot, DockAlignmentSelectionThumb, DockAlignmentSelectionTransform, 92,
                DockAlignmentCenterRadioButton, DockAlignmentLeftRadioButton);
            EnableSegmentDragging(DockLineModeSegmentRoot, DockLineModeSelectionThumb, DockLineModeSelectionTransform, 92,
                DockSingleLineRadioButton, DockMultiLineRadioButton);
            EnableSegmentDragging(HoverAvoidanceModeSegmentRoot, HoverAvoidanceModeSelectionThumb, HoverAvoidanceModeSelectionTransform, 112,
                SoftAuraAvoidanceRadioButton, EdgeRetreatAvoidanceRadioButton);
        }

        private void EnableSegmentDragging(Border group, SettingsGlassChrome capsule, TranslateTransform thumb,
            double step, params RadioButton[] options)
        {
            capsule.SetSegmentOptions(options);
            RadioButton initialOption = null;
            double pointerStart = 0;
            double thumbStart = 0;

            group.PreviewMouseLeftButtonDown += (sender, args) =>
            {
                initialOption = options.FirstOrDefault(option => option.IsChecked == true && option.IsMouseOver);
                capsule.Lens = initialOption != null ? 1 : 0;
                pointerStart = args.GetPosition(group).X;
                thumbStart = thumb.X;
            };
            group.PreviewMouseMove += (sender, args) =>
            {
                if (initialOption == null || args.LeftButton != MouseButtonState.Pressed) return;

                var distance = args.GetPosition(group).X - pointerStart;
                if (!group.IsMouseCaptured)
                {
                    if (Math.Abs(distance) < SystemParameters.MinimumHorizontalDragDistance || !group.CaptureMouse()) return;
                    thumb.BeginAnimation(TranslateTransform.XProperty, null);
                }

                thumb.X = Math.Max(0, Math.Min((options.Length - 1) * step, thumbStart + distance));
                args.Handled = true;
            };
            group.PreviewMouseLeftButtonUp += (sender, args) =>
            {
                var original = initialOption;
                initialOption = null;
                capsule.Lens = 0;
                if (original == null || !group.IsMouseCaptured) return;

                var index = (int)Math.Round(thumb.X / step, MidpointRounding.AwayFromZero);
                var target = options[index];
                group.ReleaseMouseCapture();
                args.Handled = true;

                if (target == SingleLineRadioButton && ShowTranslationCheckBox.IsChecked == true)
                {
                    ShowTranslationModeToast(TranslationModeToast);
                    target = original;
                }
                if (target == DockSingleLineRadioButton && DockShowTranslationCheckBox.IsChecked == true)
                {
                    ShowTranslationModeToast(DockTranslationModeToast);
                    target = original;
                }

                if (target.IsEnabled && target != original) target.IsChecked = true;
                else AnimateSegmentSelection(thumb, Array.IndexOf(options, original) * step, true);
            };
            group.LostMouseCapture += (sender, args) =>
            {
                if (!ReferenceEquals(args.OriginalSource, group) || initialOption == null) return;
                var original = initialOption;
                initialOption = null;
                capsule.Lens = 0;
                AnimateSegmentSelection(thumb, Array.IndexOf(options, original) * step, true);
            };
        }

        private void UpdateLineModeSelection(bool animated)
        {
            if (LineModeSelectionTransform == null || MultiLineRadioButton == null)
            {
                return;
            }

            AnimateSegmentSelection(
                LineModeSelectionTransform,
                MultiLineRadioButton.IsChecked == true ? 92 : 0,
                animated);
        }

        private void UpdateDockLineModeSelection(bool animated)
        {
            if (DockLineModeSelectionTransform == null || DockMultiLineRadioButton == null)
            {
                return;
            }

            AnimateSegmentSelection(
                DockLineModeSelectionTransform,
                DockMultiLineRadioButton.IsChecked == true ? 92 : 0,
                animated);
        }

        private void UpdateDockAlignmentSelection(bool animated)
        {
            if (DockAlignmentSelectionTransform == null || DockAlignmentLeftRadioButton == null)
            {
                return;
            }

            AnimateSegmentSelection(
                DockAlignmentSelectionTransform,
                DockAlignmentLeftRadioButton.IsChecked == true ? 92 : 0,
                animated);
        }

        private void UpdateThemeSelection(bool animated)
        {
            if (ThemeSelectionTransform == null || DarkThemeRadioButton == null || SystemThemeRadioButton == null)
            {
                return;
            }

            const double themeSegmentWidth = 62.6666666667;
            var target = DarkThemeRadioButton.IsChecked == true
                ? themeSegmentWidth
                : SystemThemeRadioButton.IsChecked == true
                    ? themeSegmentWidth * 2
                    : 0;
            AnimateSegmentSelection(ThemeSelectionTransform, target, animated);
        }

        private void AnimateSegmentSelection(TranslateTransform transform, double target, bool animated)
        {
            var current = transform.X;
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            if (!animated || !CanAnimateSettingControls || !IsLoaded || Math.Abs(current - target) < 0.5)
            {
                transform.X = target;
                return;
            }

            transform.X = current;
            transform.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(current, target, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
        }

        private void ShowTranslationModeToast(Border toast)
        {
            activeTranslationModeToast = toast;
            toast.BeginAnimation(OpacityProperty, null);
            toast.Visibility = Visibility.Visible;
            if (!CanAnimateSettingsVisuals)
            {
                toast.Opacity = 1;
                return;
            }

            toast.Opacity = 0;
            toast.BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
            if (translationModeToastTimer == null)
            {
                translationModeToastTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(2100)
                };
                translationModeToastTimer.Tick += (sender, args) =>
                {
                    translationModeToastTimer.Stop();
                    FadeOutTranslationModeToast();
                };
            }

            translationModeToastTimer.Stop();
            translationModeToastTimer.Start();
        }

        private void FadeOutTranslationModeToast()
        {
            var toast = activeTranslationModeToast;
            if (toast == null)
            {
                return;
            }

            if (!CanAnimateSettingsVisuals)
            {
                toast.BeginAnimation(OpacityProperty, null);
                toast.Opacity = 0;
                toast.Visibility = Visibility.Collapsed;
                return;
            }

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320))
            {
                FillBehavior = FillBehavior.Stop
            };
            fadeOut.Completed += (sender, args) =>
            {
                toast.BeginAnimation(OpacityProperty, null);
                toast.Opacity = 0;
                toast.Visibility = Visibility.Collapsed;
            };
            toast.BeginAnimation(OpacityProperty, fadeOut);
        }

        private void HotkeyTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            (sender as TextBox)?.SelectAll();
        }

        private void HotkeyTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            var modifiers = Keyboard.Modifiers;
            if (key == Key.LeftCtrl || key == Key.RightCtrl)
            {
                modifiers |= ModifierKeys.Control;
            }
            else if (key == Key.LeftAlt || key == Key.RightAlt)
            {
                modifiers |= ModifierKeys.Alt;
            }
            else if (key == Key.LeftShift || key == Key.RightShift)
            {
                modifiers |= ModifierKeys.Shift;
            }
            else if (key == Key.LWin || key == Key.RWin)
            {
                modifiers |= ModifierKeys.Windows;
            }

            var parts = new List<string>();
            if ((modifiers & ModifierKeys.Control) != 0) parts.Add("Ctrl");
            if ((modifiers & ModifierKeys.Alt) != 0) parts.Add("Alt");
            if ((modifiers & ModifierKeys.Shift) != 0) parts.Add("Shift");
            if ((modifiers & ModifierKeys.Windows) != 0) parts.Add("Win");
            if (!IsModifierKey(key))
            {
                parts.Add(FormatHotkeyKey(key));
            }

            if (parts.Count > 0)
            {
                textBox.Text = string.Join("+", parts);
                textBox.CaretIndex = textBox.Text.Length;
            }

            e.Handled = true;
        }

        private static bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin;
        }

        private static string FormatHotkeyKey(Key key)
        {
            if (key >= Key.D0 && key <= Key.D9)
            {
                return ((int)key - (int)Key.D0).ToString(CultureInfo.InvariantCulture);
            }

            return key.ToString();
        }

        private void SectionButton_Checked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            var section = button?.Tag as string ?? "Lyrics";
            sidebarSelectedButton = button;
            UpdateSidebarSelectionCapsule(true);
            ShowSection(section);
            tutorialSectionChanged?.Invoke(section);
        }

        private RadioButton sidebarSelectedButton;
        private RadioButton[] sidebarDragItems;
        private RadioButton sidebarPointerButton;
        private bool sidebarDragging;
        private double sidebarPointerStart;
        private double sidebarCapsuleStart;
        private int sidebarMotionVersion;

        private void InitializeSidebarNavigation()
        {
            sidebarDragItems = SidebarSectionItems.Children.OfType<RadioButton>().ToArray();
            SidebarSelectionCapsule.SetSidebarOptions(sidebarDragItems.Cast<ContentControl>().Append(SupportSectionButton).ToArray());
            SidebarSelectionTranslation.Changed += (sender, args) => SidebarSelectionCapsule.InvalidateVisual();
            SidebarSelectionScale.Changed += (sender, args) => SidebarSelectionCapsule.InvalidateVisual();
        }

        private void SidebarNavigation_PointerDown(object sender, MouseButtonEventArgs e)
        {
            sidebarPointerButton = null;
            for (var source = e.OriginalSource as DependencyObject; source != null && source != SidebarNavigationHost;
                source = GetVisualOrLogicalParent(source))
            {
                if (source is RadioButton button && sidebarDragItems.Contains(button))
                {
                    sidebarPointerButton = button;
                    sidebarPointerStart = e.GetPosition(SidebarNavigationHost).Y;
                    break;
                }
            }
        }

        private void SidebarNavigation_PointerMove(object sender, MouseEventArgs e)
        {
            if (sidebarPointerButton == null || e.LeftButton != MouseButtonState.Pressed) return;
            var delta = e.GetPosition(SidebarNavigationHost).Y - sidebarPointerStart;
            if (!sidebarDragging)
            {
                if (Math.Abs(delta) < SystemParameters.MinimumVerticalDragDistance || !SidebarNavigationHost.CaptureMouse()) return;
                BeginSidebarDrag(sidebarPointerButton);
            }
            MoveSidebarDrag(delta);
            e.Handled = true;
        }

        private void BeginSidebarDrag(RadioButton button)
        {
            sidebarDragging = true;
            var origin = button.TranslatePoint(new Point(), SidebarNavigationHost);
            sidebarCapsuleStart = origin.Y;
            ResetSidebarCapsuleMotion(origin.Y);
            SidebarSelectionCapsule.Width = button.ActualWidth;
            SidebarSelectionCapsule.Height = button.ActualHeight;
            Canvas.SetLeft(SidebarSelectionCapsule, origin.X);
            SidebarSelectionCapsule.Visibility = Visibility.Visible;
            SidebarSelectionCapsule.Lens = 1;
        }

        private void MoveSidebarDrag(double delta)
        {
            var first = sidebarDragItems[0].TranslatePoint(new Point(), SidebarNavigationHost).Y;
            var last = sidebarDragItems[sidebarDragItems.Length - 1].TranslatePoint(new Point(), SidebarNavigationHost).Y;
            SidebarSelectionTranslation.Y = Math.Clamp(sidebarCapsuleStart + delta, first, last);
        }

        private void SidebarNavigation_PointerUp(object sender, MouseButtonEventArgs e)
        {
            if (!sidebarDragging)
            {
                sidebarPointerButton = null;
                return;
            }
            e.Handled = true;
            CompleteSidebarDrag(true);
        }

        private void SidebarNavigation_CaptureLost(object sender, MouseEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, SidebarNavigationHost) && sidebarDragging)
                CompleteSidebarDrag(false);
        }

        private void CompleteSidebarDrag(bool select)
        {
            var nearest = select ? FindSidebarDragTarget() : null;
            sidebarDragging = false;
            sidebarPointerButton = null;
            SidebarSelectionCapsule.Lens = 0;
            if (SidebarNavigationHost.IsMouseCaptured) SidebarNavigationHost.ReleaseMouseCapture();

            if (nearest != null && nearest.IsChecked != true)
                nearest.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
            else
                UpdateSidebarSelectionCapsule(true);
            nearest?.Focus();
        }

        private RadioButton FindSidebarDragTarget()
        {
            var center = SidebarSelectionTranslation.Y + SidebarSelectionCapsule.Height / 2;
            return sidebarDragItems.OrderBy(button => Math.Abs(
                button.TranslatePoint(new Point(0, button.ActualHeight / 2), SidebarNavigationHost).Y - center)).First();
        }

        private void SidebarNavigationHost_SizeChanged(object sender, SizeChangedEventArgs e) =>
            UpdateSidebarSelectionCapsule(false);

        private void UpdateSidebarSelectionCapsule(bool animate)
        {
            if (sidebarDragging || SidebarSelectionCapsule == null || SidebarSelectionTranslation == null || SidebarSelectionScale == null ||
                SidebarArrivalHighlight == null)
            {
                return;
            }

            var button = sidebarSelectedButton;
            Panel.SetZIndex(SidebarCapsuleLayer, SettingsGlass.GetEnabled(RootChrome) && SettingsGlassEffect.IsSupported ? 2 : 0);
            if (!SettingsGlass.GetEnabled(RootChrome) || button == null || button.ActualWidth <= 0 ||
                button.ActualHeight <= 0 || SidebarNavigationHost == null)
            {
                ResetSidebarCapsuleMotion(SidebarSelectionTranslation.Y);
                SidebarSelectionCapsule.Visibility = Visibility.Collapsed;
                return;
            }

            var position = button.TranslatePoint(new Point(), SidebarNavigationHost);
            var alreadyVisible = SidebarSelectionCapsule.Visibility == Visibility.Visible;
            var canAnimate = alreadyVisible && SettingsGlass.GetMotion(RootChrome);
            if (!animate && canAnimate &&
                (double)SidebarSelectionTranslation.GetAnimationBaseValue(TranslateTransform.YProperty) == position.Y &&
                Canvas.GetLeft(SidebarSelectionCapsule) == position.X && SidebarSelectionCapsule.Width == button.ActualWidth &&
                SidebarSelectionCapsule.Height == button.ActualHeight)
            {
                return;
            }

            var previousY = SidebarSelectionTranslation.Y;
            var previousScaleX = SidebarSelectionScale.ScaleX;
            var previousScaleY = SidebarSelectionScale.ScaleY;
            var previousOpacity = SidebarSelectionCapsule.Opacity;
            SidebarSelectionCapsule.Width = button.ActualWidth;
            SidebarSelectionCapsule.Height = button.ActualHeight;
            Canvas.SetLeft(SidebarSelectionCapsule, position.X);
            SidebarSelectionCapsule.Visibility = Visibility.Visible;
            ResetSidebarCapsuleMotion(position.Y);
            if (!animate || !canAnimate || Math.Abs(previousY - position.Y) <= 0.25)
            {
                return;
            }

            var supportY = SupportSectionButton.TranslatePoint(new Point(), SidebarNavigationHost).Y;
            var wasAtSupport = Math.Abs(previousY - supportY) <= 0.25;
            var version = sidebarMotionVersion;
            if (wasAtSupport != ReferenceEquals(button, SupportSectionButton))
            {
                var switchPositionAt = TimeSpan.FromMilliseconds(120);
                var settleAt = TimeSpan.FromMilliseconds(300);
                HoldSidebarHoverUntilArrival(button, position, 155, settleAt);
                var jump = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                jump.KeyFrames.Add(new DiscreteDoubleKeyFrame(previousY, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                jump.KeyFrames.Add(new DiscreteDoubleKeyFrame(position.Y, KeyTime.FromTimeSpan(switchPositionAt)));
                SidebarSelectionTranslation.BeginAnimation(TranslateTransform.YProperty, jump);
                SidebarSelectionScale.BeginAnimation(ScaleTransform.ScaleXProperty,
                    CreateSidebarCapsuleReveal(previousScaleX, 0.28, switchPositionAt, settleAt));
                SidebarSelectionScale.BeginAnimation(ScaleTransform.ScaleYProperty,
                    CreateSidebarCapsuleReveal(previousScaleY, 0.64, switchPositionAt, settleAt));
                var fade = CreateSidebarCapsuleReveal(previousOpacity, 0, switchPositionAt, settleAt);
                fade.Completed += (sender, args) => FinishSidebarCapsuleMotion(version, position.Y);
                SidebarSelectionCapsule.BeginAnimation(OpacityProperty, fade);
                return;
            }

            var slideDuration = TimeSpan.FromMilliseconds(245);
            HoldSidebarHoverUntilArrival(button, position, 105, slideDuration);
            var slide = new DoubleAnimation(previousY, position.Y, slideDuration)
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            slide.Completed += (sender, args) => FinishSidebarCapsuleMotion(version, position.Y);
            SidebarSelectionTranslation.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        private void FinishSidebarCapsuleMotion(int version, double position)
        {
            if (version == sidebarMotionVersion)
            {
                ResetSidebarCapsuleMotion(position);
            }
        }

        private void ResetSidebarCapsuleMotion(double position)
        {
            sidebarMotionVersion++;
            SidebarSelectionTranslation.BeginAnimation(TranslateTransform.YProperty, null);
            SidebarSelectionScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            SidebarSelectionScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            SidebarSelectionCapsule.BeginAnimation(OpacityProperty, null);
            SidebarArrivalHighlight.BeginAnimation(OpacityProperty, null);
            SidebarArrivalHighlight.Visibility = Visibility.Collapsed;
            SidebarSelectionTranslation.Y = position;
            SidebarSelectionScale.ScaleX = 1;
            SidebarSelectionScale.ScaleY = 1;
            SidebarSelectionCapsule.Opacity = 1;
        }

        private void HoldSidebarHoverUntilArrival(RadioButton button, Point position, double fadeStart,
            TimeSpan settleAt)
        {
            if (!button.IsMouseOver)
            {
                return;
            }

            SidebarArrivalHighlight.Width = button.ActualWidth;
            SidebarArrivalHighlight.Height = button.ActualHeight;
            Canvas.SetLeft(SidebarArrivalHighlight, position.X);
            Canvas.SetTop(SidebarArrivalHighlight, position.Y);
            SidebarArrivalHighlight.Visibility = Visibility.Visible;
            var fade = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.78, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.78, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(fadeStart))));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(settleAt),
                new CubicEase { EasingMode = EasingMode.EaseOut }));
            SidebarArrivalHighlight.BeginAnimation(OpacityProperty, fade);
        }

        private static DoubleAnimationUsingKeyFrames CreateSidebarCapsuleReveal(double start, double collapsed,
            TimeSpan switchPositionAt, TimeSpan settleAt)
        {
            var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            animation.KeyFrames.Add(new EasingDoubleKeyFrame(collapsed, KeyTime.FromTimeSpan(switchPositionAt),
                new QuadraticEase { EasingMode = EasingMode.EaseIn }));
            animation.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(settleAt),
                new CubicEase { EasingMode = EasingMode.EaseOut }));
            return animation;
        }

        private void SupportStoreReviewButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "ms-windows-store://review/?ProductId=" + MicrosoftStoreProductId,
                    UseShellExecute = true
                });
                SetSupportStatus("已打开 Microsoft Store，可在同一页面评分并撰写评价。", false);
            }
            catch (Exception)
            {
                SetSupportStatus("暂时无法打开 Microsoft Store，请稍后重试。", true);
            }
        }

        private void SupportShareButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText("LyricHover LYRIC HOVER · Windows 桌面歌词伴侣\n" + MicrosoftStoreProductUrl);
                SetSupportStatus("Microsoft Store 应用链接已复制，可以分享给朋友了。", false);
            }
            catch (Exception)
            {
                SetSupportStatus("暂时无法写入剪贴板，请稍后重试。", true);
            }
        }

        private void SupportFeedbackButton_Click(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() => OpenExternalUrl(GetLocalizedFeedbackUrl())));
        }

        private async void SupportProPurchaseButton_Click(object sender, RoutedEventArgs e)
        {
            if (proEntitlementKind != ProEntitlementKind.None)
            {
                if (supporterBadgeIdentity == null)
                {
                    FocusSupporterIdentityInput();
                    return;
                }

                OpenSupporterBadgePreview();
                return;
            }

            SupportProPurchaseButton.IsEnabled = false;
            SetSupportStatus("正在连接 Microsoft Store…", false);

            try
            {
                var storeContext = StoreContext.GetDefault();
                var initializeWithWindow = (IInitializeWithWindow)(object)storeContext;
                initializeWithWindow.Initialize(new WindowInteropHelper(this).Handle);

                var products = await storeContext.GetAssociatedStoreProductsAsync(new[] { "Durable" });
                if (products.ExtendedError != null)
                {
                    SetSupportStatus("暂时无法读取 Pro 商品，请确认应用已从 Microsoft Store 安装。", true);
                    return;
                }

                var proProduct = products.Products.Values.FirstOrDefault(product =>
                    string.Equals(product.InAppOfferToken, MicrosoftStoreProProductId, StringComparison.OrdinalIgnoreCase));
                if (proProduct == null)
                {
                    SetSupportStatus("Pro 商品尚未在 Microsoft Store 中可用，请稍后重试。", true);
                    return;
                }

                if (proProduct.IsInUserCollection)
                {
                    await RefreshProEntitlementAsync();
                    if (proEntitlementKind == ProEntitlementKind.StorePro)
                    {
                        SetSupportStatus("当前 Microsoft 账号已经拥有 LYRIC HOVER Pro。", false);
                    }
                    else
                    {
                        SetSupportStatus("Microsoft Store 已返回购买记录，但暂时无法验证 Pro 权益。", true);
                    }
                    return;
                }

                var purchase = await proProduct.RequestPurchaseAsync();
                switch (purchase.Status)
                {
                    case StorePurchaseStatus.Succeeded:
                        await RefreshProEntitlementAsync();
                        if (proEntitlementKind == ProEntitlementKind.StorePro)
                        {
                            SetSupportStatus("购买成功，感谢您支持 LYRIC HOVER！", false);
                        }
                        else
                        {
                            SetSupportStatus("购买已完成，但暂时无法验证 Pro 权益，请稍后重新打开此页面。", true);
                        }
                        break;
                    case StorePurchaseStatus.AlreadyPurchased:
                        await RefreshProEntitlementAsync();
                        if (proEntitlementKind == ProEntitlementKind.StorePro)
                        {
                            SetSupportStatus("当前 Microsoft 账号已经拥有 LYRIC HOVER Pro。", false);
                        }
                        else
                        {
                            SetSupportStatus("Microsoft Store 已返回购买记录，但暂时无法验证 Pro 权益。", true);
                        }
                        break;
                    case StorePurchaseStatus.NotPurchased:
                        SetSupportStatus("购买已取消。", false);
                        break;
                    case StorePurchaseStatus.NetworkError:
                        SetSupportStatus("网络连接异常，暂时无法完成购买。", true);
                        break;
                    case StorePurchaseStatus.ServerError:
                    default:
                        SetSupportStatus("Microsoft Store 暂时无法完成购买，请稍后重试。", true);
                        break;
                }
            }
            catch (Exception)
            {
                SetSupportStatus("暂时无法打开 Pro 购买窗口，请使用 Microsoft Store 安装版重试。", true);
            }
            finally
            {
                SupportProPurchaseButton.IsEnabled = !proEntitlementRefreshInProgress;
            }
        }

        private async Task RefreshProEntitlementAsync()
        {
            if (proEntitlementRefreshInProgress)
            {
                return;
            }

            proEntitlementRefreshInProgress = true;
            SupportProPurchaseButton.IsEnabled = false;
            SetSupportStatus("正在验证 Pro 状态…", false);
            try
            {
                var result = await proEntitlementService.RefreshAsync();
                proEntitlementAcquiredAt = result.AcquiredAtUtc;
                ApplyProEntitlementState(
                    result.Kind,
                    result.Kind == ProEntitlementKind.None &&
                    (result.StoreQuerySucceeded || result.UsedCache));
                if (HasSessionProEntitlementOverride)
                {
                    SetSupportStatus(
                        proEntitlementKind == ProEntitlementKind.None
                            ? "测试模式：已切换为无 Pro。"
                            : "测试模式：已切换为有 Pro。",
                        false);
                }
                else if (!result.StoreQuerySucceeded && !result.UsedCache)
                {
                    SetSupportStatus("暂时无法验证 Pro 状态，请检查网络和 Microsoft Store 登录状态。", true);
                }
                else if (result.UsedCache)
                {
                    SetSupportStatus("当前为上次成功验证的 Pro 状态，将在联网后自动更新。", false);
                }
                else
                {
                    ClearSupportStatus();
                }
            }
            finally
            {
                proEntitlementRefreshInProgress = false;
                SupportProPurchaseButton.IsEnabled = true;
            }
        }

        internal static bool HasSessionProEntitlementOverride => sessionProEntitlementOverride.HasValue;

        internal static ProEntitlementKind ResolveSessionProEntitlement(ProEntitlementKind verifiedKind)
        {
            return sessionProEntitlementOverride ?? verifiedKind;
        }

        private void ApplyProEntitlementState(
            ProEntitlementKind verifiedKind,
            bool restoreFreeTypography = false)
        {
            verifiedProEntitlementKind = verifiedKind;
            proEntitlementKind = ResolveSessionProEntitlement(verifiedKind);
            var presentation = ProEntitlementPresentation.For(proEntitlementKind);
            SupportProTitleText.Text = UiLanguageService.Translate(presentation.Title);
            SupportProDescriptionText.Text = UiLanguageService.Translate(presentation.Description);
            SupportProButtonText.Text = UiLanguageService.Translate(presentation.ButtonText);
            RefreshSupportProBenefitText();
            SupportProButtonIcon.Data = Geometry.Parse(
                presentation.UseBadgeIcon ? BadgeIconGeometry : PurchaseIconGeometry);
            UpdateSupporterIdentityControls();
            UpdateProCustomizationAccess();
            if (restoreFreeTypography && proEntitlementKind == ProEntitlementKind.None)
            {
                RestoreDefaultProCustomizationForFreeUser();
            }
        }

        private void UpdateProCustomizationAccess()
        {
            var hasAccess = proEntitlementKind != ProEntitlementKind.None;
            var toolTip = hasAccess ? null : UiLanguageService.Translate(ProFeatureToolTip);
            var controls = new FrameworkElement[]
            {
                IslandChineseFontComboBox,
                IslandEnglishFontComboBox,
                IslandFontScaleSlider,
                IslandFontScaleTextBox,
                TopCornerModeSegmentRoot,
                IslandConvexContentEdgeDistanceSlider,
                IslandConvexContentEdgeDistanceTextBox,
                DockChineseFontComboBox,
                DockEnglishFontComboBox,
                DockFontSizeSlider,
                DockFontSizeTextBox
            };

            foreach (var control in controls)
            {
                if (control == null)
                {
                    continue;
                }

                control.IsEnabled = hasAccess;
                control.Opacity = hasAccess ? 1 : 0.48;
                control.ToolTip = toolTip;
                ToolTipService.SetShowOnDisabled(control, !hasAccess);
            }
        }

        private void RestoreDefaultProCustomizationForFreeUser()
        {
            var settings = CaptureSettings(includePendingPowerSavingMode: false);
            if (!settings.ResetProCustomizationToDefaults())
            {
                return;
            }

            IslandChineseFontComboBox.SelectedValue = settings.IslandChineseFontFamily;
            IslandEnglishFontComboBox.SelectedValue = settings.IslandEnglishFontFamily;
            IslandFontScaleSlider.Value = settings.IslandFontScale;
            IslandFontScaleTextBox.Text = settings.IslandFontScale.ToString("0.##", CultureInfo.InvariantCulture);
            DockChineseFontComboBox.SelectedValue = settings.LyricDockChineseFontFamily;
            DockEnglishFontComboBox.SelectedValue = settings.LyricDockEnglishFontFamily;
            DockFontSizeSlider.Value = settings.LyricDockLyricsFontSize;
            DockFontSizeTextBox.Text = settings.LyricDockLyricsFontSize.ToString("0.#", CultureInfo.InvariantCulture);
            var wasInitializingSettings = initializingSettings;
            initializingSettings = true;
            try
            {
                islandTopCornersConvexMode = false;
                workingSettings.IslandTopCornersConvex = false;
                ConcaveTopCornersRadioButton.IsChecked = true;
                ConvexTopCornersRadioButton.IsChecked = false;
                TopCornerModeSelectionTransform.X = 0;
                IslandConcaveRadiusSlider.Value = islandConcaveRadiusDraft;
                IslandConcaveRadiusLabel.Text = UiLanguageService.Translate("凹角半径");
                UpdateConvexContentEdgeDistanceVisibility();
            }
            finally
            {
                initializingSettings = wasInitializingSettings;
            }
            UpdateIslandAppearancePreview();
            ApplyCurrentSettings(includePendingPowerSavingMode: false);
        }

        private void OpenSupporterBadgePreview()
        {
            if (!TryCommitSupporterBadgeIdentity())
            {
                return;
            }

            OpenSupporterBadgePreview(supporterBadgeIdentity);
        }

        private void OpenSupporterBadgePreview(SupporterBadgeIdentity identity)
        {
            supporterBadgePreviewWindow = new SupporterBadgePreviewWindow(
                new SupporterBadgeOptions
                {
                    Identity = identity,
                    AutoRotate = true,
                    InitialSide = SupporterBadgeInitialSide.Front,
                    Size = SupporterBadgeSize.Large
                })
            {
                Owner = this
            };

            try
            {
                supporterBadgePreviewWindow.ShowDialog();
            }
            finally
            {
                supporterBadgePreviewWindow = null;
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Input,
                    new Action(() => SupportProPurchaseButton.Focus()));
            }
        }

        private bool TryCommitSupporterBadgeIdentity()
        {
            if (supporterBadgeIdentity != null)
            {
                return true;
            }

            if (proEntitlementKind == ProEntitlementKind.None ||
                !proEntitlementAcquiredAt.HasValue)
            {
                SetSupportStatus("请先完成 Microsoft Store Pro 权益验证，再提交徽章署名。", true);
                return false;
            }

            var displayName = SupporterNicknameTextBox.Text;
            try
            {
                displayName = SupporterBadgeIdentityStore.SanitizeDisplayName(displayName);
                if (displayName.Length < SupporterBadgeIdentityStore.MinimumDisplayNameLength)
                {
                    SetSupportStatus("徽章署名至少需要 2 个字符。", true);
                    return false;
                }

                var confirmation = new SupporterBadgeImprintConfirmationWindow(this);
                if (confirmation.ShowDialog() != true)
                {
                    return false;
                }

                supporterBadgeIdentity = supporterBadgeIdentityStore.Commit(
                    displayName,
                    proEntitlementAcquiredAt.Value);
                UpdateSupporterIdentityControls();
                SetSupportStatus("徽章署名已永久刻印。", false);
                return true;
            }
            catch (InvalidOperationException)
            {
                supporterBadgeIdentity = supporterBadgeIdentityStore.Load();
                UpdateSupporterIdentityControls();
                return supporterBadgeIdentity != null;
            }
            catch (ArgumentException)
            {
                SetSupportStatus("署名只支持中英文、数字、空格、连字符和下划线，长度为 2–18 个字符。", true);
                return false;
            }
            catch (System.IO.IOException)
            {
                SetSupportStatus("暂时无法保存徽章署名，请稍后重试。", true);
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                SetSupportStatus("暂时无法保存徽章署名，请稍后重试。", true);
                return false;
            }
        }

        private void UpdateSupporterIdentityControls()
        {
            if (SupporterNicknameTextBox == null ||
                SupporterIdentityInputHost == null ||
                SupportProPurchaseButton == null)
            {
                return;
            }

            var committed = supporterBadgeIdentity != null;
            var testOverrideActive = HasSessionProEntitlementOverride;
            var needsIdentity = !committed &&
                proEntitlementKind != ProEntitlementKind.None &&
                !testOverrideActive;
            SupporterNicknameTextBox.Text = committed
                ? supporterBadgeIdentity.DisplayName
                : SupporterNicknameTextBox.Text;
            SupporterNicknameTextBox.IsReadOnly = committed;
            SupporterIdentityInputHost.Visibility = needsIdentity
                ? Visibility.Visible
                : Visibility.Collapsed;
            SupportProPurchaseButton.Visibility = needsIdentity || testOverrideActive
                ? Visibility.Collapsed
                : Visibility.Visible;
            UpdateSupporterIdentityPlaceholder();

            if (needsIdentity)
            {
                FocusSupporterIdentityInput();
            }
        }

        private void FocusSupporterIdentityInput()
        {
            if (SupporterNicknameTextBox == null ||
                SupporterNicknameTextBox.Visibility != Visibility.Visible)
            {
                return;
            }

            Dispatcher.BeginInvoke(
                DispatcherPriority.Input,
                new Action(() =>
                {
                    SupporterNicknameTextBox.Focus();
                    SupporterNicknameTextBox.SelectAll();
                }));
        }

        private void SupporterNicknameTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            e.Handled = true;
            TryCommitSupporterBadgeIdentity();
        }

        private void SupporterNicknameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSupporterIdentityPlaceholder();
        }

        private void AboutAppLogo_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var now = DateTimeOffset.UtcNow;
            if (!lastAboutLogoClickAtUtc.HasValue ||
                now - lastAboutLogoClickAtUtc.Value > TimeSpan.FromSeconds(2))
            {
                aboutLogoConsecutiveClickCount = 0;
            }

            lastAboutLogoClickAtUtc = now;
            aboutLogoConsecutiveClickCount++;
            if (aboutLogoConsecutiveClickCount < ProTestLogoClickCount)
            {
                return;
            }

            aboutLogoConsecutiveClickCount = 0;
            proTestCodeEntryArmed = true;
            proTestCodeBuffer = string.Empty;
            e.Handled = true;
        }

        private void SubmitProTestCode()
        {
            var code = proTestCodeBuffer;
            proTestCodeBuffer = string.Empty;
            if (!string.Equals(code, ProTestCode, StringComparison.OrdinalIgnoreCase))
            {
                SetSupportStatus("测试码不正确。", true);
                return;
            }

            sessionProEntitlementOverride = proEntitlementKind == ProEntitlementKind.None
                ? ProEntitlementKind.StorePro
                : ProEntitlementKind.None;
            ApplyProEntitlementState(
                verifiedProEntitlementKind,
                sessionProEntitlementOverride == ProEntitlementKind.None);
            SetSupportStatus(
                proEntitlementKind == ProEntitlementKind.None
                    ? "测试模式：已切换为无 Pro。"
                    : "测试模式：已切换为有 Pro。",
                false);
        }

        private void UpdateSupporterIdentityPlaceholder()
        {
            if (SupporterNicknamePlaceholderText == null ||
                SupporterNicknameTextBox == null)
            {
                return;
            }

            SupporterNicknamePlaceholderText.Visibility = string.IsNullOrWhiteSpace(SupporterNicknameTextBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void ClearSupportStatus()
        {
            SupportStatusText.BeginAnimation(OpacityProperty, null);
            SupportStatusText.Text = string.Empty;
            SupportStatusText.Opacity = 1;
        }

        private void SetSupportStatus(string message, bool isError)
        {
            if (SupportStatusText == null)
            {
                return;
            }

            SupportStatusText.BeginAnimation(OpacityProperty, null);
            SupportStatusText.Opacity = 1;
            SupportStatusText.Text = UiLanguageService.Translate(message);
            SupportStatusText.Foreground = isError
                ? new SolidColorBrush(Color.FromRgb(190, 58, 58))
                : (Brush)FindResource("SettingsControlMutedForegroundBrush");

            if (!CanAnimateSettingsVisuals)
            {
                return;
            }

            var fadeAnimation = new DoubleAnimation
            {
                BeginTime = TimeSpan.FromSeconds(3),
                From = 1,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(280),
                FillBehavior = FillBehavior.HoldEnd
            };
            SupportStatusText.BeginAnimation(OpacityProperty, fadeAnimation);
        }

        private void ThemeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            if (button == null || button.Tag == null)
            {
                return;
            }

            SettingsThemePreference preference;
            if (Enum.TryParse(button.Tag.ToString(), out preference))
            {
                selectedThemePreference = preference;
                ApplySettingsTheme();
                UpdateThemeSelection(!initializingSettings);
            }
        }

        private void SetThemeRadioButton(SettingsThemePreference preference)
        {
            if (LightThemeRadioButton == null)
            {
                return;
            }

            LightThemeRadioButton.IsChecked = preference == SettingsThemePreference.Light;
            DarkThemeRadioButton.IsChecked = preference == SettingsThemePreference.Dark;
            SystemThemeRadioButton.IsChecked = preference == SettingsThemePreference.System;
        }

        private void ApplySettingsTheme()
        {
            if (RootChrome == null)
            {
                return;
            }

            var dark = ResolveDarkSettingsTheme(selectedThemePreference);
            SettingsGlass.SetDark(RootChrome, dark);
            SettingsGlass.Configure(RootChrome, IsPowerSavingVisualPreviewActive);
            UpdateSidebarSelectionCapsule(false);
            systemBackdropApplied = TryApplySettingsBackdrop(dark, IsPowerSavingVisualPreviewActive);
            UpdateThemeResources(dark);
            RootChrome.BorderBrush = Brushes.Transparent;
            RootChrome.BorderThickness = new Thickness(0);
            SidebarCard.BorderBrush = Brushes.Transparent;
            ContentCard.Background = Brushes.Transparent;
            ContentCard.BorderBrush = Brushes.Transparent;
            UpdateSettingsPerformanceVisuals();
            if (dirtyStateTracker != null)
            {
                RefreshActionButtonVisuals(false);
            }
        }

        private void UpdateThemeResources(bool dark)
        {
            var animate = IsLoaded && !initializingSettings && CanAnimateSettingsVisuals;
            var transitionVersion = ++themeTransitionVersion;
            var glass = SettingsGlass.GetEnabled(RootChrome) && SettingsGlassEffect.IsSupported;
            RootChrome.CornerRadius = glass ? new CornerRadius(12) : (CornerRadius)FindResource("RadiusLarge");
            var rootBackgroundHex = systemBackdropApplied
                ? (glass ? (dark ? "#8F212124" : "#9EF7F7FB") : (dark ? "#261C1C1E" : "#14F5F5F7"))
                : (dark ? "#1C1C1E" : "#F5F5F7");
            SetBrushResource("SettingsRootBackgroundBrush", rootBackgroundHex, animate, transitionVersion);
            SetBrushResource(
                "SettingsSidebarBackgroundBrush",
                glass ? (dark ? "#182F2F33" : "#18FFFFFF") : systemBackdropApplied
                    ? (dark ? "#3C2C2C2E" : "#3CF2F2F7")
                    : (dark ? "#242426" : "#F2F2F7"),
                animate,
                transitionVersion);
            SetBrushResource("SettingsThemeToggleBackgroundBrush", dark ? "#2C2C2E" : "#E9E9EB", animate, transitionVersion);
            SetBrushResource("SettingsControlBackgroundBrush", dark ? "#2C2C2E" : "#FFFFFF", animate, transitionVersion);
            SetBrushResource("SettingsControlForegroundBrush", dark ? "#F5F5F7" : "#1D1D1F", animate, transitionVersion);
            SetBrushResource("SettingsControlMutedForegroundBrush", dark ? "#98989D" : "#6E6E73", animate, transitionVersion);
            SetBrushResource("SettingsControlBorderBrush", dark ? "#22FFFFFF" : "#1F000000", animate, transitionVersion);
            SetBrushResource("SettingsControlHoverBackgroundBrush", dark ? "#3A3A3C" : "#F5F5F7", animate, transitionVersion);
            SetBrushResource("SettingsControlPressedBackgroundBrush", dark ? "#48484A" : "#E8E8ED", animate, transitionVersion);
            SetBrushResource("HotkeyCaptureBackgroundBrush", dark ? "#416388" : "#C9E0FF", animate, transitionVersion);
            SetBrushResource("SettingsSelectedBackgroundBrush", dark ? "#3A3A3C" : "#FFFFFF", animate, transitionVersion);
            SetBrushResource("SettingsSegmentTrackEdgeBrush", dark ? "#4FBBBBBF" : "#4F000000", animate, transitionVersion);
            SetBrushResource("SettingsSelectedForegroundBrush", dark ? "#F5F5F7" : "#1D1D1F", animate, transitionVersion);
            SetBrushResource("SettingsSidebarHoverBackgroundBrush", dark ? "#1FFFFFFF" : "#0F000000", animate, transitionVersion);
            SetBrushResource("SettingsSidebarSelectedBackgroundBrush", dark ? "#1AFFFFFF" : "#0D000000", animate, transitionVersion);
            SetBrushResource("SettingsSidebarSelectedForegroundBrush", dark ? "#F5F5F7" : "#1D1D1F", animate, transitionVersion);
            SetBrushResource("SettingsTrackBackgroundBrush", dark ? "#3A3A3C" : "#E5E5EA", animate, transitionVersion);
            SetBrushResource(
                "SettingsCardBackgroundBrush",
                glass ? (dark ? "#40353539" : "#55FFFFFF") : systemBackdropApplied
                    ? (glass ? (dark ? "#652C2C2E" : "#93FFFFFF") : (dark ? "#802C2C2E" : "#B3FFFFFF"))
                    : (dark ? "#FF2C2C2E" : "#FFFFFFFF"),
                animate,
                transitionVersion);
            SetBrushResource("SettingsSecondaryForegroundBrush", dark ? "#636366" : "#86868B", animate, transitionVersion);
            SetBrushResource("SettingsToastBackgroundBrush", dark ? "#F02C2C2E" : "#FFFFFFFF", animate, transitionVersion);
            SetBrushResource("SettingsToastBorderBrush", dark ? "#660A84FF" : "#C9D7EC", animate, transitionVersion);
            SetBrushResource("SettingsToastForegroundBrush", dark ? "#FFFFFFFF" : "#243044", animate, transitionVersion);
            SetBrushResource("SettingsDragGhostBackgroundBrush", dark ? "#F02C2C2E" : "#F2FFFFFF", animate, transitionVersion);
            SetBrushResource("SettingsDragGhostBorderBrush", dark ? "#880A84FF" : "#7A8E9CAF", animate, transitionVersion);
            SetBrushResource("SettingsDragGhostForegroundBrush", dark ? "#FFF5F5F7" : "#FF1D1D1F", animate, transitionVersion);
            UpdateSupportProBadge(dark);
            if (IsLoaded)
            {
                foreach (var checkBox in GetAnimatedSwitches())
                {
                    switchInteraction?.SyncSwitchVisualState(checkBox, animate: false);
                }
            }
        }

        private void UpdateSupportProBadge(bool dark)
        {
            if (SupportProEmblem == null)
            {
                return;
            }

            var asset = dark
                ? "Assets/pro-support-badge-dark.png"
                : "Assets/pro-support-badge.png";
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri($"pack://application:,,,/LyricHover.App;component/{asset}", UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            SupportProEmblem.Source = image;
        }

        private void SetBrushResource(string key, string hex, bool animate, int transitionVersion)
        {
            var target = (Color)ColorConverter.ConvertFromString(hex);
            var brush = Resources[key] as SolidColorBrush;
            if (brush == null || brush.IsFrozen)
            {
                Resources[key] = new SolidColorBrush(target);
                return;
            }

            var current = brush.Color;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
            brush.Color = current;
            if (!animate || current == target)
            {
                brush.Color = target;
                return;
            }

            var animation = new ColorAnimation
            {
                To = target,
                Duration = TimeSpan.FromMilliseconds(180),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            animation.Completed += (sender, args) =>
            {
                if (transitionVersion != themeTransitionVersion)
                {
                    return;
                }

                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.Color = target;
            };
            brush.BeginAnimation(SolidColorBrush.ColorProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }

        private static bool ResolveDarkSettingsTheme(SettingsThemePreference preference)
        {
            if (preference == SettingsThemePreference.Dark)
            {
                return true;
            }

            if (preference == SettingsThemePreference.Light)
            {
                return false;
            }

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key?.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private void ApplyTextTheme(DependencyObject root, Brush primary, Brush muted)
        {
            foreach (var textBlock in FindVisualChildren<TextBlock>(root))
            {
                if (IsDescendantOf(HoverPreviewScene, textBlock) ||
                    IsDescendantOf(TranslationModeToast, textBlock))
                {
                    continue;
                }

                textBlock.Foreground = textBlock.FontSize <= 12.5 ? muted : primary;
            }

        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root)
            where T : DependencyObject
        {
            if (root == null)
            {
                yield break;
            }

            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
            {
                var child = VisualTreeHelper.GetChild(root, index);
                if (child is T)
                {
                    yield return (T)child;
                }

                foreach (var descendant in FindVisualChildren<T>(child))
                {
                    yield return descendant;
                }
            }
        }

        private static bool IsDescendantOf(DependencyObject ancestor, DependencyObject child)
        {
            if (ancestor == null || child == null)
            {
                return false;
            }

            var current = child;
            while (current != null)
            {
                if (ReferenceEquals(current, ancestor))
                {
                    return true;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return false;
        }

        private void ShowSection(string section)
        {
            if (LyricsSettingsPanel == null ||
                LyricsAppearanceSettingsPanel == null ||
                PositionSettingsPanel == null ||
                HoverSettingsPanel == null ||
                HotkeySettingsPanel == null ||
                LayoutSettingsPanel == null ||
                SupportSettingsPanel == null ||
                AboutSettingsPanel == null)
            {
                return;
            }

            LyricsSettingsPanel.Visibility = section == "Lyrics" ? Visibility.Visible : Visibility.Collapsed;
            LyricsAppearanceSettingsPanel.Visibility = section == "LyricsAppearance" ? Visibility.Visible : Visibility.Collapsed;
            PositionSettingsPanel.Visibility = section == "Position" ? Visibility.Visible : Visibility.Collapsed;
            HoverSettingsPanel.Visibility = section == "Hover" ? Visibility.Visible : Visibility.Collapsed;
            HotkeySettingsPanel.Visibility = section == "Hotkeys" ? Visibility.Visible : Visibility.Collapsed;
            LayoutSettingsPanel.Visibility = section == "Layout" ? Visibility.Visible : Visibility.Collapsed;
            SupportSettingsPanel.Visibility = section == "Support" ? Visibility.Visible : Visibility.Collapsed;
            AboutSettingsPanel.Visibility = section == "About" ? Visibility.Visible : Visibility.Collapsed;
            if (section == "LyricsAppearance")
            {
                EnsureLyricDockControlStates();
            }
            UiLanguageService.ApplyTo(this);
            UpdateTemporaryInteractionHints();
            ScheduleLocalizedVisualRefresh();
            if (section == "Support")
            {
                proTestCodeBuffer = string.Empty;
                _ = RefreshProEntitlementAsync();
            }
            UpdateLayoutModePreviewAnimation();
            UpdateSettingsPerformanceVisuals();
            if (section == "Layout" && beginLayoutEditing != null && !layoutEditingActive)
            {
                layoutEditingActive = true;
                beginLayoutEditing(ReadEditedLayoutMode(), false);
            }
            AnimateSectionEntrance(GetSectionEntranceTarget(section));
        }

        private UIElement GetSectionEntranceTarget(string section)
        {
            FrameworkElement panel;
            switch (section)
            {
                case "Lyrics": panel = LyricsSettingsPanel; break;
                case "LyricsAppearance": panel = LyricsAppearanceSettingsPanel; break;
                case "Position": panel = PositionSettingsPanel; break;
                case "Hover": panel = HoverSettingsPanel; break;
                case "Hotkeys": panel = HotkeySettingsPanel; break;
                case "Layout": panel = LayoutSettingsPanel; break;
                case "Support": panel = SupportSettingsPanel; break;
                case "About": panel = AboutSettingsPanel; break;
                default: return null;
            }

            if (panel == null)
            {
                return null;
            }

            return (panel.Parent as Border) ?? (UIElement)panel;
        }

        private void AnimateSectionEntrance(UIElement target)
        {
            if (target == null)
            {
                return;
            }

            if (!CanAnimateSettingsVisuals)
            {
                target.BeginAnimation(OpacityProperty, null);
                target.Opacity = 1.0;
                target.RenderTransform = null;
                return;
            }

            var transform = new TranslateTransform(0, 8);
            target.RenderTransform = transform;
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
            var duration = TimeSpan.FromMilliseconds(180);
            var fade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = easing };
            fade.Completed += (sender, args) =>
            {
                target.BeginAnimation(OpacityProperty, null);
                target.Opacity = 1.0;
                target.RenderTransform = null;
            };
            target.BeginAnimation(OpacityProperty, fade);
            transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8.0, 0.0, duration) { EasingFunction = easing });
        }

        private void ScheduleLocalizedVisualRefresh()
        {
            Dispatcher.BeginInvoke(
                DispatcherPriority.ContextIdle,
                new Action(() =>
                {
                    if (!IsLoaded)
                    {
                        return;
                    }

                    UiLanguageService.ApplyTo(this);
                    RefreshSupportProBenefitText();
                    foreach (var card in FindVisualChildren<ModuleToolboxCard>(this))
                    {
                        card.RefreshLanguage();
                    }
                }));
        }

        private void RefreshSupportProBenefitText()
        {
            if (SupportProEarlyAccessTitleText == null)
            {
                return;
            }

            SupportProEarlyAccessTitleText.Text = UiLanguageService.Translate("抢先体验");
            SupportProEarlyAccessDescriptionText.Text = UiLanguageService.Translate("优先体验新功能。");
            SupportProBadgeTitleText.Text = UiLanguageService.Translate("支持者徽章");
            SupportProBadgeDescriptionText.Text = UiLanguageService.Translate("永久展示支持者身份。");
            SupportProLifetimeTitleText.Text = UiLanguageService.Translate("永久有效");
            SupportProLifetimeDescriptionText.Text = UiLanguageService.Translate("一次购买，权益长期有效。");
        }

        public void PulseLayoutEditSettingsHighlight()
        {
            if (LayoutEditTutorialHighlight == null)
            {
                return;
            }

            if (!CanAnimateSettingsVisuals)
            {
                LayoutEditTutorialHighlight.BeginAnimation(OpacityProperty, null);
                LayoutEditTutorialHighlight.Opacity = 0;
                return;
            }

            LayoutEditTutorialHighlight.BeginAnimation(OpacityProperty, null);
            LayoutEditTutorialHighlight.Opacity = 0;
            var animation = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(920),
                FillBehavior = FillBehavior.Stop
            };
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(
                0.72,
                KeyTime.FromPercent(0.28),
                new KeySpline(0.16, 1, 0.3, 1)));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(0.72, KeyTime.FromPercent(0.48)));
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(
                0,
                KeyTime.FromPercent(1),
                new KeySpline(0.4, 0, 0.2, 1)));
            animation.Completed += (sender, args) => LayoutEditTutorialHighlight.Opacity = 0;
            LayoutEditTutorialHighlight.BeginAnimation(OpacityProperty, animation);
        }

        private void OpenGitHubAboutRow_Click(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(OpenGitHub));
        }

        private void OpenWebsiteAboutRow_Click(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() => OpenExternalUrl(GetLocalizedWebsiteUrl())));
        }

        private static string GetLocalizedWebsiteUrl()
        {
            switch (UiLanguageService.EffectiveLanguage)
            {
                case AppLanguagePreference.SimplifiedChinese:
                    return ChineseWebsiteUrl;
                case AppLanguagePreference.TraditionalChinese:
                    return TraditionalChineseWebsiteUrl;
                case AppLanguagePreference.Japanese:
                    return JapaneseWebsiteUrl;
                default:
                    return EnglishWebsiteUrl;
            }
        }

        private static string GetLocalizedFeedbackUrl()
        {
            switch (UiLanguageService.EffectiveLanguage)
            {
                case AppLanguagePreference.SimplifiedChinese:
                    return ChineseFeedbackUrl;
                case AppLanguagePreference.TraditionalChinese:
                    return TraditionalChineseFeedbackUrl;
                case AppLanguagePreference.Japanese:
                    return JapaneseFeedbackUrl;
                default:
                    return EnglishFeedbackUrl;
            }
        }

        private static void OpenGitHub()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/BochengYao/LyricIsland",
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
                // External navigation is best-effort; keep the settings window uninterrupted.
            }
        }

        private static void OpenExternalUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
                // External navigation is best-effort; keep the settings window uninterrupted.
            }
        }

        private void RestartTutorialAboutRow_Click(object sender, RoutedEventArgs e)
        {
            var callback = startTutorial;
            Close();
            Dispatcher.BeginInvoke(new Action(() => callback?.Invoke()));
        }

        private void InitializeLayoutModePreviewAnimation()
        {
            layoutModePreviewStoryboard = new Storyboard
            {
                Duration = TimeSpan.FromSeconds(3.2),
                RepeatBehavior = RepeatBehavior.Forever
            };

            AddPreviewAnimation(
                "ExpandablePreviewIsland",
                FrameworkElement.WidthProperty,
                0, 116,
                0.65, 116,
                1.08, 250,
                2.3, 250,
                2.78, 116,
                3.2, 116);
            AddPreviewAnimation(
                "ExpandablePreviewExtraModules",
                UIElement.OpacityProperty,
                0, 0,
                0.88, 0,
                1.18, 1,
                2.3, 1,
                2.62, 0,
                3.2, 0);
            UpdateLayoutModePreviewSelection();
        }

        private void AddPreviewAnimation(
            string targetName,
            DependencyProperty property,
            params double[] timeAndValuePairs)
        {
            var animation = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(3.2)
            };
            for (var index = 0; index + 1 < timeAndValuePairs.Length; index += 2)
            {
                animation.KeyFrames.Add(new LinearDoubleKeyFrame(
                    timeAndValuePairs[index + 1],
                    KeyTime.FromTimeSpan(TimeSpan.FromSeconds(timeAndValuePairs[index]))));
            }

            Storyboard.SetTargetName(animation, targetName);
            Storyboard.SetTargetProperty(animation, new PropertyPath(property));
            layoutModePreviewStoryboard.Children.Add(animation);
        }

        private void UpdateLayoutModePreviewAnimation()
        {
            if (layoutModePreviewStoryboard == null || !IsLoaded || LayoutSettingsPanel == null)
            {
                return;
            }

            if (LayoutSettingsPanel.Visibility == Visibility.Visible && CanAnimateSettingsVisuals)
            {
                layoutModePreviewStoryboard.Begin(this, true);
            }
            else
            {
                StopLayoutModePreviewAnimation();
            }
        }

        private void StopLayoutModePreviewAnimation()
        {
            if (layoutModePreviewStoryboard != null && IsLoaded)
            {
                layoutModePreviewStoryboard.Stop(this);
            }
        }

        private void UpdateLayoutModePreviewSelection()
        {
            if (HorizontalLayoutPreviewCard == null || ExpandableLayoutPreviewCard == null)
            {
                return;
            }

            var horizontalSelected = ReadEditedLayoutMode() == IslandLayoutMode.HorizontalBlocks;
            SetLayoutPreviewCardSelection(HorizontalLayoutPreviewCard, horizontalSelected);
            SetLayoutPreviewCardSelection(ExpandableLayoutPreviewCard, !horizontalSelected);
        }

        private void SetLayoutPreviewCardSelection(Border card, bool selected)
        {
            card.BorderThickness = new Thickness(selected ? 1.5 : 1);
            if (selected)
            {
                card.BorderBrush = new SolidColorBrush(Color.FromRgb(10, 132, 255));
            }
            else
            {
                card.SetResourceReference(Border.BorderBrushProperty, "SettingsControlBorderBrush");
            }
        }

        private static string GetLyricsSourceDisplayName(LyricsSourcePreference source)
        {
            switch (source)
            {
                case LyricsSourcePreference.LrcLib: return "LRCLIB";
                case LyricsSourcePreference.QQMusic: return "QQ 音乐";
                case LyricsSourcePreference.NetEase: return "网易云";
                default: return string.Empty;
            }
        }

        private bool IsPowerSavingVisualPreviewActive => PowerSavingModeCheckBox?.IsChecked == true;

        private bool CanAnimateSettingsVisuals =>
            !IsPowerSavingVisualPreviewActive && SystemParameters.ClientAreaAnimation;

        private bool CanAnimateSettingControls =>
            !IsPowerSavingVisualPreviewActive && !SystemParameters.HighContrast;

        private void UpdateSettingsPerformanceVisuals()
        {
            if (!IsLoaded)
            {
                return;
            }

            if (!IsPowerSavingVisualPreviewActive)
            {
                foreach (var entry in suppressedVisualEffects.ToArray())
                {
                    entry.Key.Effect = entry.Value;
                }

                suppressedVisualEffects.Clear();
                return;
            }

            StopLayoutModePreviewAnimation();
            if (WidgetsHelpPanel != null)
            {
                var showing = WidgetsHelpPanel.Visibility == Visibility.Visible;
                WidgetsHelpPanel.BeginAnimation(OpacityProperty, null);
                WidgetsHelpPanel.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
                WidgetsHelpPanel.Opacity = showing ? 1 : 0;
                WidgetsHelpPanel.MaxHeight = showing ? 88 : 0;
            }

            var elements = new List<UIElement> { this };
            elements.AddRange(FindVisualChildren<UIElement>(this));
            foreach (var element in elements)
            {
                if (element.Effect == null || suppressedVisualEffects.ContainsKey(element))
                {
                    continue;
                }

                suppressedVisualEffects.Add(element, element.Effect);
                element.Effect = null;
            }
        }

        private bool ReadUseMultiLineDisplay()
        {
            if (ShowTranslationCheckBox.IsChecked == true)
            {
                return true;
            }

            return MultiLineRadioButton.IsChecked == true;
        }

        private bool ReadDockUseMultiLineDisplay()
        {
            if (DockShowTranslationCheckBox.IsChecked == true)
            {
                return true;
            }

            if (DockMultiLineRadioButton.IsChecked == true)
            {
                return true;
            }

            // A selection-less segmented group must keep the committed value instead of
            // silently falling back to single line.
            return DockSingleLineRadioButton.IsChecked != true &&
                (workingSettings?.LyricDockUseMultiLineDisplay ?? true);
        }

        private LyricDockAlignment ReadDockAlignment()
        {
            if (DockAlignmentLeftRadioButton.IsChecked == true)
            {
                return LyricDockAlignment.Left;
            }

            if (DockAlignmentCenterRadioButton.IsChecked == true)
            {
                return LyricDockAlignment.Center;
            }

            // A selection-less segmented group must keep the committed value instead of
            // silently falling back to Center.
            return workingSettings?.LyricDockAlignment ?? LyricDockAlignment.Center;
        }

        private void UpdateTranslationLineModeLock()
        {
            if (SingleLineRadioButton == null || MultiLineRadioButton == null || ShowTranslationCheckBox == null)
            {
                return;
            }

            if (ShowTranslationCheckBox.IsChecked == true)
            {
                MultiLineRadioButton.IsChecked = true;
            }

            SingleLineRadioButton.IsEnabled = true;
            MultiLineRadioButton.IsEnabled = true;
        }

        private void UpdateDockTranslationLineModeLock()
        {
            if (DockSingleLineRadioButton == null || DockMultiLineRadioButton == null || DockShowTranslationCheckBox == null)
            {
                return;
            }

            if (DockShowTranslationCheckBox.IsChecked == true)
            {
                DockMultiLineRadioButton.IsChecked = true;
            }

            DockSingleLineRadioButton.IsEnabled = true;
            DockMultiLineRadioButton.IsEnabled = true;
        }

        private void UpdateSettingValueLabels()
        {
            if (HoverAuraSizeValueText == null || SpectrumEdgeTransparencyValueText == null || LyricsWidthValueText == null ||
                DividerOpacityValueText == null || DividerSpacingValueText == null ||
                NoPlaybackAutoRetractValueText == null || ExpandedAutoCollapseValueText == null)
            {
                return;
            }

            HoverAuraSizeValueText.Text = ((int)Math.Round(HoverAuraSizeSlider.Value)).ToString(CultureInfo.InvariantCulture) + " px";
            HoverDetectionRangeValueText.Text = ((int)Math.Round(HoverDetectionRangeSlider.Value)).ToString(CultureInfo.InvariantCulture) + " px";
            HoverAuraAspectRatioValueText.Text = HoverAuraAspectRatioSlider.Value.ToString("0.00", CultureInfo.InvariantCulture) + ":1";
            SpectrumMidPositionValueText.Text = ((int)Math.Round(SpectrumMidPositionSlider.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            SpectrumMidPositionSliderValueText.Text = ((int)Math.Round(SpectrumMidPositionSlider.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            SpectrumCenterTransparencyValueText.Text = ((int)Math.Round(SpectrumCenterTransparencySlider.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            SpectrumMidTransparencyValueText.Text = ((int)Math.Round(SpectrumMidTransparencySlider.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            SpectrumEdgeTransparencyValueText.Text = ((int)Math.Round(SpectrumEdgeTransparencySlider.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            LyricsWidthValueText.Text = ((int)Math.Round(LyricsWidthSlider.Value)).ToString(CultureInfo.InvariantCulture) + " px";
            DividerOpacityValueText.Text = ((int)Math.Round(DividerOpacitySlider.Value * 100)).ToString(CultureInfo.InvariantCulture) + "%";
            DividerSpacingValueText.Text = ((int)Math.Round(DividerSpacingSlider.Value)).ToString(CultureInfo.InvariantCulture) + " px";
            var noPlaybackSeconds = (int)Math.Round(NoPlaybackAutoRetractSlider.Value);
            NoPlaybackAutoRetractValueText.Text = noPlaybackSeconds == 0
                ? UiLanguageService.Translate("永不")
                : noPlaybackSeconds.ToString(CultureInfo.InvariantCulture) + " " + UiLanguageService.Translate("秒");
            ExpandedAutoCollapseValueText.Text = ((int)Math.Round(ExpandedAutoCollapseSlider.Value)).ToString(CultureInfo.InvariantCulture) + " " + UiLanguageService.Translate("秒");
            UpdateSpectrumPreview();
            UpdateHoverShapePreview();
        }

        private void SetHoverSpectrumControls(IReadOnlyList<HoverSpectrumStop> stops)
        {
            var normalized = (stops == null || stops.Count < 3)
                ? OverlayPlacementSettings.CreateDefaultHoverSpectrumStops()
                : stops.OrderBy(stop => stop.PositionPercent).Take(3).ToList();

            SpectrumCenterTransparencySlider.Value = normalized[0].TransparencyPercent;
            SpectrumMidPositionSlider.Value = normalized[1].PositionPercent;
            SpectrumMidTransparencySlider.Value = normalized[1].TransparencyPercent;
            SpectrumEdgeTransparencySlider.Value = normalized[2].TransparencyPercent;
        }

        private List<HoverSpectrumStop> ReadHoverSpectrumStops()
        {
            return new List<HoverSpectrumStop>
            {
                new HoverSpectrumStop
                {
                    PositionPercent = 0,
                    TransparencyPercent = (int)Math.Round(SpectrumCenterTransparencySlider.Value)
                },
                new HoverSpectrumStop
                {
                    PositionPercent = (int)Math.Round(SpectrumMidPositionSlider.Value),
                    TransparencyPercent = (int)Math.Round(SpectrumMidTransparencySlider.Value)
                },
                new HoverSpectrumStop
                {
                    PositionPercent = 100,
                    TransparencyPercent = (int)Math.Round(SpectrumEdgeTransparencySlider.Value)
                }
            };
        }

        private void UpdateSpectrumPreview()
        {
            if (SpectrumCenterPreviewStop == null)
            {
                return;
            }

            SpectrumCenterPreviewStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumCenterTransparencySlider.Value), 22, 119, 255);
            SpectrumMidPreviewStop.Offset = Math.Max(0.05, Math.Min(0.95, SpectrumMidPositionSlider.Value / 100.0));
            SpectrumMidPreviewStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumMidTransparencySlider.Value), 22, 119, 255);
            SpectrumEdgePreviewStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumEdgeTransparencySlider.Value), 22, 119, 255);
            if (HoverPreviewCenterStop != null)
            {
                HoverPreviewCenterStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumCenterTransparencySlider.Value), 255, 255, 255);
                HoverPreviewMidStop.Offset = Math.Max(0.05, Math.Min(0.95, SpectrumMidPositionSlider.Value / 100.0));
                HoverPreviewMidStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumMidTransparencySlider.Value), 255, 255, 255);
                HoverPreviewEdgeStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumEdgeTransparencySlider.Value), 255, 255, 255);
            }
        }

        private void UpdateHoverShapePreview()
        {
            if (HoverShapePreviewEllipse == null || HoverAuraAspectRatioSlider == null)
            {
                return;
            }

            var ratio = Math.Max(OverlayPlacementSettings.MinHoverAuraAspectRatio, Math.Min(OverlayPlacementSettings.MaxHoverAuraAspectRatio, HoverAuraAspectRatioSlider.Value));
            var sizeScale = Math.Max(0.7, Math.Min(1.55, HoverAuraSizeSlider.Value / 96.0));
            const double maxWidth = 188;
            const double maxHeight = 68;
            if (ratio >= maxWidth / maxHeight)
            {
                HoverShapePreviewEllipse.Width = maxWidth;
                HoverShapePreviewEllipse.Height = maxWidth / ratio;
            }
            else
            {
                HoverShapePreviewEllipse.Height = maxHeight;
                HoverShapePreviewEllipse.Width = maxHeight * ratio;
            }

            HoverShapePreviewEllipse.Width *= sizeScale;
            HoverShapePreviewEllipse.Height *= sizeScale;

            if (HoverPreviewAura != null)
            {
                HoverPreviewAura.RadiusX = HoverShapePreviewEllipse.Width / 2;
                HoverPreviewAura.RadiusY = HoverShapePreviewEllipse.Height / 2;
            }
        }

        private static byte GetPreviewAlpha(double transparencyPercent)
        {
            var normalized = Math.Max(0, Math.Min(100, transparencyPercent));
            return (byte)Math.Round(255 * (100 - normalized) / 100.0);
        }

        private void CenterOnDesktop()
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - ActualWidth) / 2;
            Top = workArea.Top + (workArea.Height - ActualHeight) / 2;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            if (!IsHotkeyTextBoxSource(source) && !IsInteractiveControlSource(source))
            {
                Keyboard.ClearFocus();
            }

            if (e.ButtonState == MouseButtonState.Pressed && CanStartWindowDrag(source))
            {
                DragMove();
            }
        }

        private bool IsHotkeyTextBoxSource(DependencyObject source)
        {
            while (source != null)
            {
                var textBox = source as TextBox;
                if (ReferenceEquals(textBox, EarlierHotkeyTextBox) ||
                    ReferenceEquals(textBox, LaterHotkeyTextBox) ||
                    ReferenceEquals(textBox, ResetHotkeyTextBox) ||
                    ReferenceEquals(textBox, FullscreenLyricsHotkeyTextBox) ||
                    ReferenceEquals(textBox, TemporaryInteractionHotkeyTextBox))
                {
                    return true;
                }

                source = GetVisualOrLogicalParent(source);
            }

            return false;
        }

        private bool CanStartWindowDrag(DependencyObject source)
        {
            if (IsInteractiveControlSource(source))
            {
                return false;
            }

            while (source != null)
            {
                if (ReferenceEquals(source, ModuleToolbox))
                {
                    return false;
                }

                source = GetVisualOrLogicalParent(source);
            }

            return true;
        }

        private static bool IsInteractiveControlSource(DependencyObject source)
        {
            while (source != null)
            {
                if (source is ButtonBase || source is Hyperlink || source is Selector || source is ItemsControl || source is ComboBoxItem ||
                    source is RangeBase || source is TextBoxBase ||
                    source is FrameworkElement element && Equals(element.Tag, "TextLink"))
                {
                    return true;
                }

                source = GetVisualOrLogicalParent(source);
            }

            return false;
        }

        private static DependencyObject GetVisualOrLogicalParent(DependencyObject source)
        {
            return source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        private sealed class ScreenOption
        {
            public ScreenOption(string name, string displayName)
            {
                Name = name;
                DisplayName = displayName;
            }

            public string Name { get; }

            public string DisplayName { get; }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private sealed class PriorityDragAdorner : Adorner
        {
            private readonly VisualBrush brush;
            private Point position;

            public PriorityDragAdorner(UIElement adornedElement, FrameworkElement source, bool showShadow) : base(adornedElement)
            {
                IsHitTestVisible = false;
                brush = new VisualBrush(source) { Opacity = 0.94, Stretch = Stretch.None };
                Width = source.ActualWidth;
                Height = source.ActualHeight;
                if (showShadow)
                {
                    Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 6, Opacity = 0.28 };
                }
            }

            public void UpdatePosition(Point next)
            {
                position = next;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext drawingContext)
            {
                drawingContext.PushTransform(new TranslateTransform(position.X - Width / 2, position.Y - Height / 2));
                drawingContext.PushTransform(new ScaleTransform(1.02, 1.02, Width / 2, Height / 2));
                drawingContext.DrawRectangle(brush, null, new Rect(0, 0, Width, Height));
                drawingContext.Pop();
                drawingContext.Pop();
            }
        }

        private sealed class PriorityInsertionAdorner : Adorner
        {
            private double y;

            public PriorityInsertionAdorner(UIElement adornedElement) : base(adornedElement)
            {
                IsHitTestVisible = false;
            }

            public void Update(double nextY)
            {
                y = nextY;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext drawingContext)
            {
                var pen = new Pen(new SolidColorBrush(Color.FromRgb(10, 132, 255)), 2);
                drawingContext.DrawLine(pen, new Point(8, y), new Point(ActualWidth - 8, y));
            }
        }

        private sealed class LyricsSourceOption
        {
            public LyricsSourceOption(LyricsSourcePreference value, string displayName)
            {
                Value = value;
                DisplayName = displayName;
            }

            public LyricsSourcePreference Value { get; }

            public string DisplayName { get; }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private sealed class PlayerSelectionOption
        {
            public PlayerSelectionOption(string value, string displayName, bool isDetected)
            {
                Value = value ?? string.Empty;
                DisplayName = displayName ?? string.Empty;
                IsDetected = isDetected;
            }

            public string Value { get; }

            public string DisplayName { get; }

            public bool IsDetected { get; }

            public override string ToString()
            {
                return DisplayName;
            }
        }

    }
}


