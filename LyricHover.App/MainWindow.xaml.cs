using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using System.Windows.Interop;
using System.Windows.Threading;
using LyricHover.App.LayoutEditing;
using LyricHover.App.Modules;
using LyricHover.App.LyricDock;
using LyricHover.App.Fullscreen;
using LyricHover.Core;
using LyricHover.App.Media;
using LyricHover.Core.Layout;
using LyricHover.Core.Media;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace LyricHover.App
{
    public partial class MainWindow : Window
    {
        private const int HoverRetreatDurationMilliseconds = 240;
        private const int HoverRetreatRestoreDurationMilliseconds = 280;
        private readonly DispatcherTimer timer;
        private readonly DispatcherTimer hoverProximityTimer;
        private readonly DispatcherTimer fullscreenMonitorTimer;
        private DispatcherTimer lyricLineBoundaryTimer;
        private readonly IMediaSessionService mediaSessions;
        private readonly TimelineCoordinator timelineCoordinator;
        private readonly PlaybackIntentCoordinator playbackIntents = new PlaybackIntentCoordinator();
        private readonly SemaphoreSlim playbackCommandGate = new SemaphoreSlim(1, 1);
        private readonly IslandInteractionController interactionController = new IslandInteractionController();
        private readonly HoverRetreatController hoverRetreatController = new HoverRetreatController();
        private readonly DateTimeOffset interactionClockOriginUtc = DateTimeOffset.UtcNow;
        private MediaSessionSnapshot currentSession;
        private string timelineSessionId = string.Empty;
        private GlobalHotkeyService hotkeyService;
        private DateTimeOffset? pausedSinceUtc;
        private DateTimeOffset? noPlaybackSinceUtc;
        private int lyricLoadGeneration;
        private bool lyricDockRuntimeFallbackToIsland;
        private readonly LyricsCache cache;
        private readonly OverlaySettingsStore settingsStore;
        private readonly SettingsRuntimeStateCoordinator settingsStateCoordinator;
        private readonly StoreProEntitlementService proEntitlementService;
        private readonly WindowsLyricDockEnvironment lyricDockEnvironment;
        private readonly LyricDockController LyricDockController;
        private readonly ScreenCatalog screenCatalog = new ScreenCatalog();
        private ILyricsClient lyricsClient;
        private TimedLyrics currentLyrics = new TimedLyrics(new LyricLine[0]);
        private TimedLyrics convertedLyricsSource;
        private TimedLyrics convertedLyrics;
        private ChineseLyricsScript convertedLyricsScript;
        private bool convertedLyricsIncludesVogueIntro;
        private TrackIdentity currentTrack;
        private OverlayPlacementSettings placementSettings => settingsStateCoordinator.Current;
        private LyricsSourcePreference selectedLyricsSource = LyricsSourcePreference.Automatic;
        private LayoutEditSession layoutEditSession;
        private IslandLayoutMode layoutEditingMode = IslandLayoutMode.HorizontalBlocks;
        private bool layoutEditing;
        private bool refreshingState;
        private bool lyricsSearchFinished;
        private bool islandVisible;
        private bool islandVisibilityRequested;
        private bool islandFullscreenSuppressed;
        private TimeSpan lyricOffset = TimeSpan.Zero;
        private TimeSpan currentEffectivePosition;
        private TimeSpan? pendingSeekPosition;
        private DateTimeOffset pendingSeekRequestedUtc;
        private string pendingSeekSessionId = string.Empty;
        private bool pendingSeekShouldAdvance;
        private TimelineReliability currentTimelineReliability;
        private string currentPrimaryText = string.Empty;
        private string currentSecondaryText = string.Empty;
        private TimeSpan currentLineDuration = TimeSpan.FromSeconds(4);
        private double currentWordTrackingProgress = -1;
        private LyricLine currentWordTrackingLine;
        private TimeSpan currentWordTrackingPosition;
        private string dockLyricPrimaryText = string.Empty;
        private string dockLyricSecondaryText = string.Empty;
        private bool dockLyricOverrideActive;
        private DispatcherTimer startupHintTimer;
        private DispatcherTimer repeatedLaunchRevealTimer;
        private Forms.NotifyIcon trayIcon;
        private Forms.ContextMenuStrip trayMenu;
        private int positionAnimationVersion;
        private readonly AnimationTargetTracker positionAnimationTargets = new AnimationTargetTracker();
        private EventHandler positionAnimationFrameHandler;
        private bool horizontalDragActive;
        private bool horizontalDragPending;
        private Point horizontalDragStartScreenPoint;
        private string horizontalDragStartScreenName = string.Empty;
        private RadialGradientBrush backgroundHoverOpacityMask;
        private RadialGradientBrush lyricsHoverOpacityMask;
        private HoverSpectrumStop[] activeHoverSpectrumStops;
        private readonly HoverSampleTracker hoverSamples = new HoverSampleTracker();
        private int hoverFadeAnimationVersion;
        private bool hoverFadeOutActive;
        private IslandInteractionState appliedInteractionState = IslandInteractionState.Collapsed;
        private PlacementSettingsWindow settingsWindow;
        private FullscreenLyricsWindow fullscreenLyricsWindow;
        private int islandSizeAnimationVersion;
        private EventHandler islandSizeAnimationFrameHandler;
        private bool islandSizeAnimationActive;
        private double islandSizeAnimationTargetWidth = double.NaN;
        private double islandSizeAnimationTargetHeight = double.NaN;
        private double islandVisualWidth;
        private double islandVisualHeight;
        private bool moduleDragActive;
        private bool settingsWindowHoverSuppressed;
        private readonly TutorialFlowController tutorialFlow = new TutorialFlowController();
        private bool shouldStartFirstRunTutorial;
        private CancellationTokenSource tutorialCancellation;
        private TutorialMaskWindow tutorialMaskWindow;
        private TutorialActionWindow tutorialExitWindow;
        private TutorialActionWindow tutorialNextWindow;
        private IslandLayoutProfile tutorialLayoutOverride;
        private string tutorialPrimaryText = string.Empty;
        private string tutorialSecondaryText = string.Empty;
        private string tutorialAccentText = string.Empty;
        private bool tutorialHoverSuppressed;
        private TaskCompletionSource<bool> tutorialHoverEnteredCompletion;
        private readonly string tutorialLyricsModuleId = "tutorial-lyrics";
        private readonly string tutorialDividerModuleId = "tutorial-divider";
        private readonly string tutorialControlsModuleId = "tutorial-controls";
        private readonly SemaphoreSlim tutorialStartGate = new SemaphoreSlim(1, 1);
        private Task tutorialStopTask = Task.CompletedTask;
        private bool tutorialStopping;
        private double moduleDragPreviewWidth;
        private readonly LayoutDropCommitGuard committedModuleDrops = new LayoutDropCommitGuard();
        private bool moduleDragPreviewQueued;
        private readonly DispatcherTimer moduleDragLeaveTimer;
        private bool moduleContentSizeUpdateQueued;
        private bool shutdownWaitingForDockRestore;
        private bool shutdownFinalizing;
        private IslandLayoutDragPayload queuedModuleDragPayload;
        private double queuedModuleDragPointerX;
        private int trackChangeGeneration;
        private bool runtimeStopped;
        private const double DragStartThreshold = 4.0;
        private const double HoverMaskContentRadiusScale = 1.0;
        private const int RepeatedLaunchRevealSeconds = 30;
        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;
        private const int VK_RBUTTON = 0x02;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int TutorialEscapeHotkeyId = 99;
        private const uint VkEscape = 0x1B;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private static readonly TimeSpan NormalTimerInterval = TimeSpan.FromMilliseconds(250);
        // The original SMTC presentation path used an 800 ms lead. Keep that player/audio
        // pipeline calibration separate from the user's per-track hotkey adjustment so
        // reset still means zero user offset and nothing is remembered per song.
        private static readonly TimeSpan LyricSynchronizationLead = TimeSpan.FromMilliseconds(800);
        private static readonly TimeSpan PowerSavingTimerInterval = TimeSpan.FromMilliseconds(1000);
        private static readonly TimeSpan PowerSavingIdleTimerInterval = TimeSpan.FromSeconds(4);
        private static readonly TimeSpan FullscreenMonitorInterval = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan PowerSavingFullscreenMonitorInterval = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan MinimumLyricBoundaryDelay = TimeSpan.FromMilliseconds(16);
        private static readonly TimeSpan NormalHoverTimerInterval = TimeSpan.FromMilliseconds(40);
        private static readonly TimeSpan PowerSavingHoverTimerInterval = TimeSpan.FromMilliseconds(500);
        private bool powerSavingActive;
        private bool widgetsSettingsConfirmationShowing;
        private DateTimeOffset lastIslandTopmostReassertionUtc = DateTimeOffset.MinValue;
        private static readonly TimeSpan IslandTopmostReassertionInterval = TimeSpan.FromSeconds(1);

        public MainWindow()
        {
            InitializeComponent();
            moduleDragLeaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(90)
            };
            moduleDragLeaveTimer.Tick += (sender, args) =>
            {
                moduleDragLeaveTimer.Stop();
                queuedModuleDragPayload = null;
                ModuleHost.ClearInsertionPreview();
                ClearModuleDragSizePreview(true);
            };
            ModuleHost.PreviousRequested += async (sender, args) => await PreviousRequested();
            ModuleHost.PlayPauseRequested += async (sender, args) => await PlayPauseRequested();
            ModuleHost.NextRequested += async (sender, args) => await NextRequested();
            ModuleHost.ContentSizeChanged += (sender, args) => QueueModuleContentSizeUpdate();
            ModuleHost.ModuleDragStarted += (sender, args) => SetModuleDragActive(true);
            ModuleHost.ModuleDragCompleted += (sender, args) =>
            {
                if (args.DroppedOutside && committedModuleDrops.TryCommit(args.OperationId))
                {
                    RemoveModuleAfterOutsideDrop(args.InstanceId);
                }
                if (!args.AcceptedByIsland)
                {
                    ModuleHost.ClearInsertionPreview();
                    ClearModuleDragSizePreview(true);
                }
                SetModuleDragActive(false);
            };

            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var productDataRoot = ProductDataDirectory.Prepare(appData);
            var cacheRoot = System.IO.Path.Combine(productDataRoot, "lyrics");
            var settingsPath = System.IO.Path.Combine(productDataRoot, "settings.json");
            var settingsFileExisted = System.IO.File.Exists(settingsPath);

            mediaSessions = new SmTcMediaSessionService();
            timelineCoordinator = new TimelineCoordinator(new StopwatchClock());
            mediaSessions.SessionsChanged += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(async () => await RefreshAsync()));
            settingsStore = new OverlaySettingsStore(settingsPath);
            settingsStateCoordinator = new SettingsRuntimeStateCoordinator(settingsStore, settingsStore.Load());
            proEntitlementService = new StoreProEntitlementService(appData);
            UiLanguageService.SetPreference(placementSettings.Language);
            lyricDockEnvironment = new WindowsLyricDockEnvironment();
            var taskbarLease = new WidgetVisibilityLease(
                lyricDockEnvironment,
                System.IO.Path.Combine(productDataRoot, "taskbar-widgets-lease.txt"));
            var lyricDockWindow = new LyricDockWindow(IsTemporaryInteractionHeld);
            LyricDockController = new LyricDockController(
                lyricDockEnvironment,
                taskbarLease,
                lyricDockWindow);
            LyricDockController.SettingsRequested += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(() => OpenPlacementSettingsWindow(true)));
            LyricDockController.RefreshRequested += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(() => RefreshCurrentTrackLyrics(true)));
            LyricDockController.FeatureDisabled += (sender, reason) =>
                Dispatcher.BeginInvoke(new Action(() => DisableTaskbarLyrics(reason)));
            LyricDockController.RuntimeRecovered += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    lyricDockRuntimeFallbackToIsland = false;
                    settingsWindow?.ClearLyricDockRuntimeStatus();
                }));
            LyricDockController.WidgetsHidden += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(() => LyricDockController.RefreshPlacement()));
            LyricDockController.WidgetsHidingNeedsSettingsConfirmation += (sender, args) =>
                Dispatcher.BeginInvoke(new Action(ShowWidgetsSettingsConfirmation));
            LyricDockController.ApplyTypography(
                placementSettings.LyricDockChineseFontFamily,
                placementSettings.LyricDockEnglishFontFamily,
                placementSettings.LyricDockLyricsFontSize);
            LyricDockController.Start(placementSettings.LyricDockEnabled, placementSettings.ScreenName, placementSettings.LyricDockAlignment);
            shouldStartFirstRunTutorial = !settingsFileExisted;
            if (settingsFileExisted && !placementSettings.HasSeenTutorial)
            {
                // Existing installations predate the tutorial flag and must not be mistaken for a first launch.
                settingsStateCoordinator.CommitRuntimeMutation(settings => settings.HasSeenTutorial = true);
            }
            selectedLyricsSource = placementSettings.LyricsSource;
            lyricOffset = TimeSpan.Zero;
            interactionController.ExpandedDuration = TimeSpan.FromSeconds(placementSettings.ExpandedAutoCollapseSeconds);
            cache = new LyricsCache(cacheRoot, GetCacheLimitBytes(placementSettings));
            ModuleHost.ApplyAppearance(placementSettings);
            UpdateIslandShape();
            lyricsClient = CreateLyricsClient(placementSettings.LyricsSourcePriority, IsWordTrackingRequested(placementSettings));
            InitializeTrayIcon();

            powerSavingActive = placementSettings.EnablePowerSavingMode;
            ModuleHost.SetAnimationsEnabled(!powerSavingActive);

            timer = new DispatcherTimer
            {
                Interval = GetRefreshTimerInterval()
            };
            timer.Tick += async (sender, args) => await RefreshAsync();
            timer.Start();

            hoverProximityTimer = new DispatcherTimer
            {
                Interval = powerSavingActive ? PowerSavingHoverTimerInterval : NormalHoverTimerInterval
            };
            hoverProximityTimer.Tick += (sender, args) => UpdateHoverProximity();

            fullscreenMonitorTimer = new DispatcherTimer
            {
                Interval = powerSavingActive
                    ? PowerSavingFullscreenMonitorInterval
                    : FullscreenMonitorInterval
            };
            fullscreenMonitorTimer.Tick += (sender, args) => UpdateFullscreenSuppression();
            ConfigureFullscreenMonitor();

            Loaded += async (sender, args) =>
            {
                UpdateIslandTextPixelAlignment();
                HideIsland(false);
                Focus();
                ShowWaitingForPlaybackHint();
                _ = RestoreFreeProCustomizationDefaultsAsync();
                try
                {
                    await mediaSessions.InitializeAsync();
                    await RefreshAsync();
                }
                catch (Exception ex)
                {
                    SetIslandText("读取播放状态失败", ex.Message);
                    ShowIsland();
                }

                if (shouldStartFirstRunTutorial)
                {
                    shouldStartFirstRunTutorial = false;
                    settingsStateCoordinator.CommitRuntimeMutation(settings => settings.HasSeenTutorial = true);
                    await StartTutorialAsync();
                }
            };
            SourceInitialized += (sender, args) =>
            {
                InstallWindowMessageHook();
                RegisterGlobalHotkeys();
                UpdateFullscreenSuppression();
            };
            DpiChanged += (sender, args) => Dispatcher.BeginInvoke(
                new Action(UpdateIslandTextPixelAlignment),
                DispatcherPriority.Loaded);
            Closing += MainWindow_Closing;
            Closed += (sender, args) =>
            {
                fullscreenLyricsWindow?.Close();
                hotkeyService?.Dispose();
                LyricDockController?.Dispose();
                lyricDockEnvironment?.Dispose();
                fullscreenMonitorTimer.Stop();
                mediaSessions.Dispose();
                DisposeTrayIcon();
            };
        }

        private void UpdateIslandTextPixelAlignment()
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            if (ModuleHost.RenderTransform is TranslateTransform transform)
            {
                var verticalOffset = IslandAppearanceRendering.GetContentVerticalOffset(placementSettings);
                transform.Y = IslandAppearanceRendering.SnapToDevicePixel(verticalOffset, dpi.DpiScaleY);
            }
        }

        private void InitializeTrayIcon()
        {
            trayMenu = TrayContextMenuFactory.Create(
                () => Dispatcher.BeginInvoke(new Action(OpenFullscreenLyrics)),
                () => Dispatcher.BeginInvoke(new Action(() => OpenPlacementSettingsWindow())),
                () => Dispatcher.BeginInvoke(new Action(RequestApplicationShutdown)));
            trayMenu.Opening += (sender, args) => ApplyTrayMenuTheme();
            ApplyTrayMenuTheme();

            trayIcon = new Forms.NotifyIcon
            {
                Text = "LyricHover | LYRIC HOVER",
                Icon = LoadTrayIcon(),
                ContextMenuStrip = trayMenu
            };
            trayIcon.DoubleClick += (sender, args) => Dispatcher.BeginInvoke(new Action(() => OpenPlacementSettingsWindow()));
            trayIcon.Visible = true;
        }

        private void ApplyTrayMenuTheme(SettingsThemePreference? preference = null)
        {
            TrayContextMenuTheme.Apply(trayMenu, preference ?? placementSettings.SettingsTheme);
        }

        private static Drawing.Icon LoadTrayIcon()
        {
            var iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(iconPath))
            {
                return new Drawing.Icon(iconPath);
            }

            return Drawing.SystemIcons.Application;
        }

        private void DisposeTrayIcon()
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.ContextMenuStrip = null;
                trayIcon.Dispose();
                trayIcon = null;
            }

            trayMenu?.Dispose();
            trayMenu = null;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);

        private void InstallWindowMessageHook()
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source?.AddHook(WindowMessageHook);
        }

        private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (hotkeyService != null && hotkeyService.HandleMessage(msg, wParam))
            {
                handled = true;
                return IntPtr.Zero;
            }

            if (msg == WM_NCHITTEST)
            {
                handled = false;
            }

            return IntPtr.Zero;
        }

        private void RegisterGlobalHotkeys()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            hotkeyService?.Dispose();
            hotkeyService = new GlobalHotkeyService(hwnd);
            var configured = placementSettings?.LyricOffsetHotkeys ?? HotkeySettings.CreateDefault();
            RegisterConfiguredHotkey(1, configured.Earlier, () => AdjustLyricOffset(-500, false));
            RegisterConfiguredHotkey(2, configured.Later, () => AdjustLyricOffset(500, false));
            RegisterConfiguredHotkey(3, configured.Reset, () => AdjustLyricOffset(0, true));
            RegisterConfiguredHotkey(4, configured.FullscreenLyrics, ToggleFullscreenLyrics);
            if (tutorialFlow.IsActive)
            {
                RegisterTutorialEscapeHotkey();
            }
        }

        private void RegisterTutorialEscapeHotkey()
        {
            hotkeyService?.Unregister(TutorialEscapeHotkeyId);
            hotkeyService?.Register(TutorialEscapeHotkeyId, 0, VkEscape, () => TryExitTutorial());
        }

        private void RegisterConfiguredHotkey(int id, string gesture, Action action)
        {
            uint modifiers;
            uint virtualKey;
            if (HotkeyGestureParser.TryParseGlobal(gesture, out modifiers, out virtualKey))
            {
                hotkeyService.Register(id, modifiers, virtualKey, action);
            }
        }

        private void AdjustLyricOffset(int deltaMilliseconds, bool reset)
        {
            var milliseconds = reset
                ? 0
                : (int)lyricOffset.TotalMilliseconds + deltaMilliseconds;
            milliseconds = Math.Max(-10000, Math.Min(10000, milliseconds));
            lyricOffset = TimeSpan.FromMilliseconds(milliseconds);
            ModuleHost.ShowTransientMessage(
                "歌词偏移 " + (milliseconds / 1000.0).ToString("+0.0;-0.0;0.0") + "s",
                TimeSpan.FromSeconds(2.4));
        }

        private bool ShouldPassThroughMouseHit()
        {
            if (placementSettings == null ||
                !placementSettings.PassThroughOnHover ||
                placementSettings.HoverAvoidanceMode != HoverAvoidanceMode.SoftAura ||
                layoutEditing ||
                !islandVisible ||
                !IsVisible ||
                IsRightMouseButtonDown())
            {
                return false;
            }

            var cursor = Forms.Cursor.Position;
            var localPoint = PointFromScreen(new Point(cursor.X, cursor.Y));
            return localPoint.X >= 0 &&
                localPoint.X <= Width &&
                localPoint.Y >= 0 &&
                localPoint.Y <= Height;
        }

        private static bool IsRightMouseButtonDown()
        {
            return (GetAsyncKeyState(VK_RBUTTON) & unchecked((short)0x8000)) != 0;
        }

        public void ShowWaitingForPlaybackHint()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();

            if (currentTrack != null)
            {
                ShowIsland();
                return;
            }

            startupHintTimer?.Stop();
            var autoRetractSeconds = placementSettings.NoPlaybackAutoRetractSeconds;
            SetIslandText(
                "暂无播放内容",
                autoRetractSeconds == 0
                    ? "未播放内容时，LyricHover将保持显示"
                    : "LyricHover将在 " + autoRetractSeconds + " 秒后自动收起");
            ShowIsland();
            if (startupHintTimer == null)
            {
                startupHintTimer = new DispatcherTimer();
                startupHintTimer.Tick += (sender, args) =>
                {
                    startupHintTimer.Stop();
                    if (currentTrack == null)
                    {
                        noPlaybackSinceUtc = DateTimeOffset.UtcNow - TimeSpan.FromSeconds(placementSettings.NoPlaybackAutoRetractSeconds);
                        HideIsland(true);
                    }
                };
            }
            startupHintTimer.Interval = TimeSpan.FromSeconds(Math.Max(1, autoRetractSeconds));
            if (autoRetractSeconds > 0)
            {
                startupHintTimer.Start();
            }
        }

        public void RevealRetractedIslandForRepeatedLaunch()
        {
            if (!placementSettings.IslandEnabled || islandVisible)
            {
                return;
            }

            Show();
            WindowState = WindowState.Normal;
            Activate();
            if (currentTrack == null)
            {
                SetIslandText(
                    "暂无播放内容",
                    "LyricHover将在 " + RepeatedLaunchRevealSeconds + " 秒后自动收起");
            }

            if (repeatedLaunchRevealTimer == null)
            {
                repeatedLaunchRevealTimer = new DispatcherTimer();
                repeatedLaunchRevealTimer.Tick += (sender, args) =>
                {
                    repeatedLaunchRevealTimer.Stop();
                    if (currentSession == null || currentSession.PlaybackStatus != MediaPlaybackStatus.Playing)
                    {
                        noPlaybackSinceUtc = DateTimeOffset.UtcNow -
                            TimeSpan.FromSeconds(placementSettings.NoPlaybackAutoRetractSeconds);
                        HideIsland(true);
                    }
                };
            }

            repeatedLaunchRevealTimer.Stop();
            repeatedLaunchRevealTimer.Interval = TimeSpan.FromSeconds(RepeatedLaunchRevealSeconds);
            repeatedLaunchRevealTimer.Start();
            ShowIsland();
        }

        private async Task RefreshAsync()
        {
            await Task.CompletedTask;
            if (runtimeStopped || refreshingState)
            {
                return;
            }

            refreshingState = true;
            try
            {
                UpdateFullscreenSuppression();
                var selected = SessionSelectionPolicy.Select(
                    mediaSessions.Sessions,
                    placementSettings.LockedSourceAppUserModelId,
                    mediaSessions.WindowsCurrentSessionId);
                currentSession = selected;

                if (!placementSettings.IslandEnabled && !lyricDockRuntimeFallbackToIsland)
                {
                    HideIsland(true);
                }

                if (selected == null)
                {
                    lyricLineBoundaryTimer?.Stop();
                    playbackIntents.CancelUnless(string.Empty);
                    timelineSessionId = string.Empty;
                    ClearPendingSeek();
                    timelineCoordinator.Reset();
                    if (settingsWindow != null)
                    {
                        noPlaybackSinceUtc = null;
                        ShowIsland();
                        return;
                    }

                    if (IsStartupHintActive() || IsRepeatedLaunchRevealActive())
                    {
                        noPlaybackSinceUtc = null;
                        ShowIsland();
                        return;
                    }

                    if (placementSettings.NoPlaybackAutoRetractSeconds == 0)
                    {
                        noPlaybackSinceUtc = null;
                        if (islandVisible)
                        {
                            ShowIsland();
                        }
                        return;
                    }

                    if (!noPlaybackSinceUtc.HasValue)
                    {
                        noPlaybackSinceUtc = DateTimeOffset.UtcNow;
                    }

                    var noPlaybackFor = DateTimeOffset.UtcNow - noPlaybackSinceUtc.Value;
                    if (noPlaybackFor < TimeSpan.FromSeconds(placementSettings.NoPlaybackAutoRetractSeconds))
                    {
                        if (islandVisible)
                        {
                            ShowIsland();
                        }
                        return;
                    }

                    currentTrack = null;
                    currentLyrics = new TimedLyrics(new LyricLine[0]);
                    lyricsSearchFinished = false;
                    pausedSinceUtc = null;
                    lyricLoadGeneration++;

                    HideIsland(true);
                    return;
                }

                playbackIntents.CancelUnless(selected.SessionId);
                playbackIntents.Confirm(selected.SessionId, selected.PlaybackStatus);

                noPlaybackSinceUtc = null;
                startupHintTimer?.Stop();
                if (selected.PlaybackStatus == MediaPlaybackStatus.Playing)
                {
                    repeatedLaunchRevealTimer?.Stop();
                }

                if (selected.PlaybackStatus != MediaPlaybackStatus.Playing)
                {
                    lyricLineBoundaryTimer?.Stop();
                    if (!pausedSinceUtc.HasValue) pausedSinceUtc = DateTimeOffset.UtcNow;
                }
                else
                {
                    pausedSinceUtc = null;
                }

                var pausedFor = pausedSinceUtc.HasValue
                    ? DateTimeOffset.UtcNow - pausedSinceUtc.Value
                    : TimeSpan.Zero;
                if (PlaybackVisibilityPolicy.ShouldHide(
                    true,
                    selected.Title,
                    selected.PlaybackStatus,
                    pausedFor,
                    IsStartupHintActive() || IsRepeatedLaunchRevealActive() || settingsWindow != null,
                    false,
                    placementSettings.NoPlaybackAutoRetractSeconds == 0
                        ? TimeSpan.MaxValue
                        : TimeSpan.FromSeconds(placementSettings.NoPlaybackAutoRetractSeconds)))
                {
                    HideIsland(true);
                    return;
                }

                var track = TrackIdentityCleaner.Clean(
                    new TrackIdentity(selected.Title, selected.Artist, selected.Duration, selected.Album));
                var isNewTrack = IsNewTrack(track);
                if (!isNewTrack && IsSameTrack(currentTrack, track))
                {
                    // SMTC commonly publishes title/artist before duration. Treat the later
                    // 0 -> known duration transition as metadata hydration for the same song,
                    // not a second track change that resets the smooth timeline.
                    currentTrack = track;
                }
                if (!string.Equals(timelineSessionId, selected.SessionId, StringComparison.OrdinalIgnoreCase) || isNewTrack)
                {
                    timelineSessionId = selected.SessionId ?? string.Empty;
                    ClearPendingSeek();
                    timelineCoordinator.Reset();
                }

                // SMTC snapshot construction can still be waiting on artwork after the
                // timeline was sampled. Project that delivery age before anchoring the
                // shared clock so lyrics do not inherit the artwork/dispatch delay.
                var nowUtc = DateTimeOffset.UtcNow;
                var deliveredPosition = TimelineSampleCompensator.ProjectDeliveredPosition(selected, nowUtc);
                deliveredPosition = ApplyPendingSeekAnchor(selected, deliveredPosition, nowUtc);
                var timeline = timelineCoordinator.Update(
                    deliveredPosition,
                    selected.HasReliableTimeline,
                    selected.PlaybackStatus);
                currentEffectivePosition = timeline.Position;
                currentTimelineReliability = timeline.Reliability;
                if (isNewTrack)
                {
                    lyricLineBoundaryTimer?.Stop();
                    // Offset hotkeys adjust only the current song. Carrying that value into
                    // the next song makes newly loaded synchronized lyrics appear late/early
                    // until the user explicitly resets them.
                    lyricOffset = TimeSpan.Zero;
                    currentTrack = track;
                    currentLyrics = new TimedLyrics(new LyricLine[0]);
                    lyricsSearchFinished = false;
                    SetIslandText(FormatTrack(track), "正在搜索同步歌词...");
                    ShowIsland();
                    _ = LoadLyricsAsync(track, false, ++lyricLoadGeneration);
                    return;
                }

                if (currentLyrics.Lines.Count == 0)
                {
                    lyricLineBoundaryTimer?.Stop();
                    SetIslandText(
                        FormatTrack(track),
                        lyricsSearchFinished ? "未找到同步歌词" : "正在搜索同步歌词...");
                    ShowIsland();
                    return;
                }

                var effectiveLyricOffset = GetEffectiveLyricOffset(lyricOffset);
                var displayLyrics = GetDisplayLyrics();
                var lines = LyricsDisplaySelector.Select(
                    displayLyrics,
                    timeline.Position,
                    effectiveLyricOffset,
                    placementSettings.UseMultiLineDisplay,
                    placementSettings.ShowTranslation);
                // The taskbar dock keeps its own lines/translation preference, independent
                // from the island, so select a second snapshot with the dock settings.
                var dockLines = LyricsDisplaySelector.Select(
                    displayLyrics,
                    timeline.Position,
                    effectiveLyricOffset,
                    placementSettings.LyricDockUseMultiLineDisplay,
                    placementSettings.LyricDockShowTranslation);
                var lineDuration = currentLyrics.GetCurrentLineDuration(
                    timeline.Position,
                    effectiveLyricOffset,
                    TimeSpan.FromSeconds(4));
                var currentLine = displayLyrics.GetCurrentLine(timeline.Position, effectiveLyricOffset);
                var wordProgress = currentLine.GetWordProgress(timeline.Position + effectiveLyricOffset);
                ScheduleLyricLineBoundaryRefresh(
                    currentLine,
                    lineDuration,
                    timeline.Position + effectiveLyricOffset,
                    selected.PlaybackStatus == MediaPlaybackStatus.Playing);
                SetIslandText(
                    lines.Count > 0 ? lines[0].Text : string.Empty,
                    lines.Count > 1 ? lines[1].Text : string.Empty,
                    lineDuration,
                    dockLines.Count > 0 ? dockLines[0].Text : string.Empty,
                    dockLines.Count > 1 ? dockLines[1].Text : string.Empty,
                    wordProgress,
                    currentLine,
                    timeline.Position + effectiveLyricOffset);
                ShowIsland();
            }
            catch (Exception ex)
            {
                SetIslandText("读取播放状态失败", ex.Message);
                ShowIsland();
            }
            finally
            {
                refreshingState = false;
                UpdateRefreshTimerInterval();
                PresentFullscreenLyrics();
            }
        }

        private async Task LoadLyricsAsync(TrackIdentity track, bool forceRefresh, int generation)
        {
            string acceptedPackage = string.Empty;
            TimedLyrics acceptedLyrics = null;
            var freshAccepted = false;
            try
            {
                string cachedPackage = string.Empty;
                var cacheHit = false;
                try
                {
                    cacheHit = cache.TryRead(track, out cachedPackage) &&
                        LyricsPackageValidator.TryAccept(track, cachedPackage, out acceptedLyrics);
                }
                catch
                {
                    // Cache storage is optional. A read failure is a miss and must not
                    // prevent the provider chain from recovering the current track.
                    cacheHit = false;
                }
                if (cacheHit) acceptedPackage = cachedPackage;

                var needsTranslation = (placementSettings.ShowTranslation || placementSettings.LyricDockShowTranslation) &&
                    !LyricsPackageParser.HasTranslation(acceptedPackage) &&
                    !LyricsDisplaySelector.ShouldIgnoreTranslation(acceptedLyrics);
                var needsWordTracking = IsWordTrackingRequested(placementSettings) && !LyricsPackageParser.HasWordTiming(acceptedPackage);
                if (forceRefresh || !cacheHit || needsTranslation || needsWordTracking)
                {
                    try
                    {
                        var freshPackage = await lyricsClient.GetSyncedLyricsAsync(track);
                        if (LyricsPackageValidator.TryAccept(track, freshPackage, out var freshLyrics))
                        {
                            acceptedPackage = freshPackage;
                            acceptedLyrics = freshLyrics;
                            freshAccepted = true;
                        }
                    }
                    catch { }
                }

                if (generation == lyricLoadGeneration && IsSameTrack(track, currentTrack))
                {
                    currentLyrics = acceptedLyrics ?? new TimedLyrics(new LyricLine[0]);
                    lyricsSearchFinished = true;
                    if (freshAccepted)
                    {
                        try { cache.Write(track, acceptedPackage); }
                        catch { }
                    }
                }
            }
            catch
            {
                if (generation == lyricLoadGeneration && IsSameTrack(track, currentTrack))
                {
                    currentLyrics = new TimedLyrics(new LyricLine[0]);
                    lyricsSearchFinished = true;
                }
            }
        }

        private bool IsNewTrack(TrackIdentity track)
        {
            return currentTrack == null ||
                !currentTrack.Title.Equals(track.Title, StringComparison.OrdinalIgnoreCase) ||
                !currentTrack.Artist.Equals(track.Artist, StringComparison.OrdinalIgnoreCase) ||
                HasMaterialDurationChange(currentTrack.Duration, track.Duration);
        }

        private static bool IsSameTrack(TrackIdentity first, TrackIdentity second)
        {
            return first != null &&
                second != null &&
                first.Title.Equals(second.Title, StringComparison.OrdinalIgnoreCase) &&
                first.Artist.Equals(second.Artist, StringComparison.OrdinalIgnoreCase) &&
                !HasMaterialDurationChange(first.Duration, second.Duration);
        }

        private static bool HasMaterialDurationChange(TimeSpan first, TimeSpan second)
        {
            // Zero means the player has not published duration yet. It must not create a
            // second synthetic track transition when the real duration arrives moments later.
            return first > TimeSpan.Zero &&
                second > TimeSpan.Zero &&
                Math.Abs((first - second).TotalSeconds) > 2;
        }

        private static string FormatTrack(TrackIdentity track)
        {
            if (string.IsNullOrWhiteSpace(track.Artist))
            {
                return track.Title;
            }

            return track.Title + " - " + track.Artist;
        }

        private void ShowIsland()
        {
            if (fullscreenLyricsWindow != null)
            {
                ApplyIslandHiddenState(false);
                return;
            }
            if (!placementSettings.IslandEnabled && !lyricDockRuntimeFallbackToIsland)
            {
                return;
            }

            islandVisibilityRequested = true;
            if (islandFullscreenSuppressed)
            {
                ApplyIslandHiddenState(true);
                return;
            }

            EnsureIslandTopmost(!islandVisible);
            if (islandVisible)
            {
                UpdateInteractionStateLayout();
                hoverProximityTimer.Start();
                UpdateHoverProximity();
                return;
            }

            hoverRetreatController.Reset();
            ApplyInteractionState(interactionController.GetState(GetInteractionClock()));
            var point = GetVisiblePosition();
            AnimateTo(point.Left, point.Top);
            islandVisible = true;
            hoverProximityTimer.Start();
            UpdateHoverProximity();
        }

        private void EnsureIslandTopmost(bool force)
        {
            var now = DateTimeOffset.UtcNow;
            if (!force && now - lastIslandTopmostReassertionUtc < IslandTopmostReassertionInterval)
            {
                return;
            }

            var handle = new WindowInteropHelper(this).Handle;
            if (NativeWindowPlacement.EnsureTopmost(handle))
            {
                lastIslandTopmostReassertionUtc = now;
            }
        }

        private void HideIsland(bool animated)
        {
            if ((settingsWindow != null || tutorialFlow.IsActive) && placementSettings.IslandEnabled)
            {
                ShowIsland();
                return;
            }

            islandVisibilityRequested = false;
            ApplyIslandHiddenState(animated);
        }

        private void ApplyIslandHiddenState(bool animated)
        {
            if (animated && !islandVisible)
            {
                return;
            }

            hoverProximityTimer.Stop();
            HideHoverTransparency();
            hoverRetreatController.Reset();
            interactionController.PointerLeft(GetInteractionClock());
            ApplyInteractionState(IslandInteractionState.Collapsed);
            var point = GetHiddenPosition();
            if (animated)
            {
                AnimateTo(point.Left, point.Top);
            }
            else
            {
                ClearPositionAnimation();
                Left = point.Left;
                Top = point.Top;
            }

            islandVisible = false;
        }

        private void ConfigureFullscreenMonitor()
        {
            fullscreenMonitorTimer.Interval = powerSavingActive
                ? PowerSavingFullscreenMonitorInterval
                : FullscreenMonitorInterval;
            if (placementSettings.HideIslandInFullscreen || placementSettings.LyricDockEnabled)
            {
                fullscreenMonitorTimer.Start();
                UpdateFullscreenSuppression();
                return;
            }

            fullscreenMonitorTimer.Stop();
            SetFullscreenSuppressed(false);
        }

        private void UpdateFullscreenSuppression()
        {
            // LyricDock must follow the taskbar even when playback/lyrics are idle and
            // RenderCurrentModuleState is not producing presentation snapshots.
            LyricDockController?.RefreshPlacement();
            var shouldSuppress = placementSettings.HideIslandInFullscreen &&
                ForegroundFullscreenDetector.IsForegroundWindowFullscreen(
                    placementSettings.ScreenName,
                    new WindowInteropHelper(this).Handle);
            SetFullscreenSuppressed(shouldSuppress);
        }

        private void SetFullscreenSuppressed(bool suppressed)
        {
            if (islandFullscreenSuppressed == suppressed)
            {
                return;
            }

            islandFullscreenSuppressed = suppressed;
            if (suppressed)
            {
                ApplyIslandHiddenState(true);
            }
            else if (islandVisibilityRequested)
            {
                ShowIsland();
            }
        }

        private void AnimateTo(
            double targetLeft,
            double targetTop,
            int? durationMilliseconds = null,
            bool useResponsiveEaseOut = false)
        {
            if (powerSavingActive)
            {
                ClearPositionAnimation();
                Left = targetLeft;
                Top = targetTop;
                return;
            }

            if (!positionAnimationTargets.TrySet(targetLeft, targetTop))
            {
                return;
            }

            var version = ++positionAnimationVersion;
            var startLeft = Left;
            var startTop = Top;
            var retracting = targetTop < startTop;
            var duration = TimeSpan.FromMilliseconds(
                durationMilliseconds ?? (retracting ? 300 : 360));
            var started = DateTime.UtcNow;

            StopPositionAnimationFrames();
            BeginAnimation(LeftProperty, null);
            BeginAnimation(TopProperty, null);
            positionAnimationFrameHandler = (sender, args) =>
            {
                if (version != positionAnimationVersion)
                {
                    StopPositionAnimationFrames();
                    return;
                }

                var progress = Math.Max(
                    0,
                    Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / duration.TotalMilliseconds));
                var eased = useResponsiveEaseOut
                    ? 1 - Math.Pow(1 - progress, 3)
                    : retracting
                        ? Math.Pow(progress, 3)
                        : 1 - Math.Pow(1 - progress, 4);
                Left = startLeft + (targetLeft - startLeft) * eased;
                Top = startTop + (targetTop - startTop) * eased;

                if (progress < 1)
                {
                    return;
                }

                StopPositionAnimationFrames();
                positionAnimationTargets.Clear();
                Left = targetLeft;
                Top = targetTop;
            };
            CompositionTarget.Rendering += positionAnimationFrameHandler;
        }

        private void ClearPositionAnimation()
        {
            positionAnimationVersion++;
            positionAnimationTargets.Clear();
            StopPositionAnimationFrames();
            BeginAnimation(LeftProperty, null);
            BeginAnimation(TopProperty, null);
        }

        private void StopPositionAnimationFrames()
        {
            if (positionAnimationFrameHandler == null)
            {
                return;
            }

            CompositionTarget.Rendering -= positionAnimationFrameHandler;
            positionAnimationFrameHandler = null;
        }

        private void StopRuntimeActivity()
        {
            runtimeStopped = true;
            timer.Stop();
            hoverProximityTimer.Stop();
            fullscreenMonitorTimer.Stop();
            startupHintTimer?.Stop();
            repeatedLaunchRevealTimer?.Stop();
            lyricLineBoundaryTimer?.Stop();
            moduleDragLeaveTimer.Stop();
            islandSizeAnimationVersion++;
            StopIslandSizeAnimationFrames();
            ClearPositionAnimation();
            HideHoverTransparency();
        }

        private void ShowHoverTransparency(Point localPoint)
        {
            ShowHoverTransparency(localPoint, 1.0);
        }

        private void ShowHoverTransparency(Point localPoint, double intensity)
        {
            if (placementSettings.HoverAvoidanceMode != HoverAvoidanceMode.SoftAura)
            {
                HideHoverTransparency();
                return;
            }

            if (powerSavingActive)
            {
                return;
            }

            if (IsHoverAvoidanceSuppressed())
            {
                if (backgroundHoverOpacityMask != null || lyricsHoverOpacityMask != null)
                {
                    HideHoverTransparency();
                }

                return;
            }

            if (hoverFadeOutActive)
            {
                HideHoverTransparency();
            }

            if (backgroundHoverOpacityMask == null)
            {
                var backgroundRadius = GetHoverMaskRadius(1.0);
                var lyricsRadius = GetHoverMaskRadius(HoverMaskContentRadiusScale);
                activeHoverSpectrumStops = (placementSettings.HoverSpectrumStops ?? OverlayPlacementSettings.CreateDefaultHoverSpectrumStops())
                    .OrderBy(item => item.PositionPercent)
                    .ToArray();
                backgroundHoverOpacityMask = CreateHoverOpacityMask(
                    backgroundRadius.Width,
                    backgroundRadius.Height,
                    activeHoverSpectrumStops,
                    0);
                lyricsHoverOpacityMask = CreateHoverOpacityMask(
                    lyricsRadius.Width,
                    lyricsRadius.Height,
                    activeHoverSpectrumStops,
                    0);
                IslandShape.OpacityMask = backgroundHoverOpacityMask;
                ModuleHost.OpacityMask = lyricsHoverOpacityMask;
            }

            if (!hoverSamples.TryUpdate(localPoint.X, localPoint.Y, intensity))
            {
                return;
            }

            UpdateHoverOpacityMaskIntensity(backgroundHoverOpacityMask, activeHoverSpectrumStops, 0, intensity);
            UpdateHoverOpacityMaskIntensity(lyricsHoverOpacityMask, activeHoverSpectrumStops, 0, intensity);

            backgroundHoverOpacityMask.Center = localPoint;
            backgroundHoverOpacityMask.GradientOrigin = localPoint;

            var lyricsPoint = IslandShell.TranslatePoint(localPoint, ModuleHost);
            lyricsHoverOpacityMask.Center = lyricsPoint;
            lyricsHoverOpacityMask.GradientOrigin = lyricsPoint;
        }

        private Size GetHoverMaskRadius(double scale)
        {
            var aspectRatio = Math.Max(OverlayPlacementSettings.MinHoverAuraAspectRatio, Math.Min(OverlayPlacementSettings.MaxHoverAuraAspectRatio, placementSettings.HoverAuraAspectRatio));
            var shapeScale = Math.Sqrt(aspectRatio);
            return new Size(
                placementSettings.HoverAuraSize * scale * shapeScale,
                placementSettings.HoverAuraSize * scale / shapeScale);
        }

        private static RadialGradientBrush CreateHoverOpacityMask(double radiusX, double radiusY, System.Collections.Generic.IReadOnlyList<HoverSpectrumStop> spectrumStops, int extraTransparencyPercent)
        {
            var mask = new RadialGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                RadiusX = radiusX,
                RadiusY = radiusY
            };
            foreach (var stop in spectrumStops)
            {
                var transparency = Math.Max(0, Math.Min(100, stop.TransparencyPercent + extraTransparencyPercent));
                mask.GradientStops.Add(new GradientStop(
                    Color.FromArgb(GetOpacityAlpha(transparency), 255, 255, 255),
                    Math.Max(0, Math.Min(0.9, stop.PositionPercent / 100.0 * 0.9))));
            }
            mask.GradientStops.Add(new GradientStop(Colors.White, 1.0));

            return mask;
        }

        private static void UpdateHoverOpacityMaskIntensity(RadialGradientBrush mask, System.Collections.Generic.IReadOnlyList<HoverSpectrumStop> spectrumStops, int extraTransparencyPercent, double intensity)
        {
            var normalizedIntensity = Math.Max(0, Math.Min(1, intensity));
            for (var index = 0; index < mask.GradientStops.Count && index < spectrumStops.Count; index++)
            {
                var transparency = Math.Max(0, Math.Min(100, spectrumStops[index].TransparencyPercent + extraTransparencyPercent));
                var fadedTransparency = (int)Math.Round(transparency * normalizedIntensity);
                mask.GradientStops[index].Color = Color.FromArgb(GetOpacityAlpha(fadedTransparency), 255, 255, 255);
            }
        }

        private void UpdateHoverProximity()
        {
            var temporaryInteractionHeld = IsTemporaryInteractionHeld();
            var temporaryExpansionChanged = interactionController.SetTemporaryExpanded(
                placementSettings?.IslandLayouts?.Mode == IslandLayoutMode.Expandable &&
                temporaryInteractionHeld,
                GetInteractionClock());
            if (temporaryExpansionChanged)
            {
                RestartNoPlaybackAutoRetractCountdown();
            }
            UpdateInteractionStateLayout();
            var suppressHoverAvoidance = IsHoverAvoidanceSuppressed();
            ModuleHost.SetPlaybackInteractionEnabled(temporaryInteractionHeld);
            if (!islandVisible || !IsVisible)
            {
                HideHoverTransparency();
                hoverRetreatController.Reset();
                return;
            }

            if (suppressHoverAvoidance)
            {
                HideHoverTransparency();
                ResetHoverRetreat(true);
                return;
            }

            if (powerSavingActive)
            {
                HideHoverTransparency();
                ResetHoverRetreat(true);
                return;
            }

            UpdateInteractionStateLayout();
            var localPoint = GetPointerRelativeToVisibleIsland();
            var distance = GetDistanceToIsland(localPoint);
            if (placementSettings.HoverAvoidanceMode == HoverAvoidanceMode.EdgeRetreat)
            {
                HideHoverTransparency();
                UpdateHoverRetreat(IsPointerInsideIslandShape(localPoint), distance);
                return;
            }

            ResetHoverRetreat(true);
            var detectionRange = GetHoverDetectionRange();
            if (IsInteractiveMouseSource(InputHitTest(localPoint) as DependencyObject))
            {
                HideHoverTransparency();
                return;
            }

            if (distance >= detectionRange)
            {
                if (!horizontalDragActive)
                {
                    FadeOutHoverTransparency();
                }

                return;
            }

            var intensity = 1.0 - Math.Max(0, distance) / detectionRange;
            intensity = 1.0 - Math.Pow(1.0 - intensity, 2.0);
            ShowHoverTransparency(ClampToIsland(localPoint), intensity);
        }

        private double GetHoverDetectionRange()
        {
            return Math.Max(OverlayPlacementSettings.MinHoverDetectionRange, placementSettings.HoverDetectionRange);
        }

        private bool IsHoverAvoidanceSuppressed()
        {
            return tutorialHoverSuppressed || settingsWindowHoverSuppressed || moduleDragActive || IsTemporaryInteractionHeld();
        }

        private Point GetPointerRelativeToVisibleIsland()
        {
            var cursor = Forms.Cursor.Position;
            var localPoint = PointFromScreen(new Point(cursor.X, cursor.Y));
            var visiblePosition = GetVisiblePosition();
            return new Point(
                localPoint.X + Left - visiblePosition.Left,
                localPoint.Y + Top - visiblePosition.Top);
        }

        private bool IsPointerInsideIslandShape(Point localPoint)
        {
            var geometry = IslandShape?.Data;
            if (geometry == null)
            {
                return false;
            }

            var shapePoint = TranslatePoint(localPoint, IslandShape);
            return geometry.FillContains(shapePoint);
        }

        private void UpdateHoverRetreat(bool isTouching, double distance)
        {
            if (!hoverRetreatController.Update(
                true,
                isTouching,
                distance,
                GetInteractionClock()))
            {
                return;
            }

            var target = hoverRetreatController.IsRetreated
                ? GetHiddenPosition()
                : GetVisiblePosition();
            var durationMilliseconds = hoverRetreatController.IsRetreated
                ? HoverRetreatDurationMilliseconds
                : HoverRetreatRestoreDurationMilliseconds;
            AnimateTo(target.Left, target.Top, durationMilliseconds, true);
        }

        private void ResetHoverRetreat(bool restoreVisiblePosition)
        {
            if (!hoverRetreatController.Reset() || !restoreVisiblePosition || !islandVisible || islandFullscreenSuppressed)
            {
                return;
            }

            var target = GetVisiblePosition();
            AnimateTo(
                target.Left,
                target.Top,
                HoverRetreatRestoreDurationMilliseconds,
                true);
        }

        private string GetTemporaryInteractionGesture()
        {
            var gesture = placementSettings?.LyricOffsetHotkeys?.TemporaryInteraction;
            return string.IsNullOrWhiteSpace(gesture) ? "Ctrl" : gesture.Trim();
        }

        private bool IsTemporaryInteractionHeld()
        {
            return HotkeyGestureParser.IsPressed(GetTemporaryInteractionGesture());
        }

        private double GetDistanceToIsland(Point localPoint)
        {
            var dx = Math.Max(Math.Max(-localPoint.X, 0), localPoint.X - Width);
            var dy = Math.Max(Math.Max(-localPoint.Y, 0), localPoint.Y - Height);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private Point ClampToIsland(Point localPoint)
        {
            return new Point(
                Math.Max(0, Math.Min(Width, localPoint.X)),
                Math.Max(0, Math.Min(Height, localPoint.Y)));
        }

        private void HideHoverTransparency()
        {
            hoverFadeAnimationVersion++;
            hoverFadeOutActive = false;
            IslandShape.OpacityMask = null;
            ModuleHost.OpacityMask = null;
            backgroundHoverOpacityMask = null;
            lyricsHoverOpacityMask = null;
            activeHoverSpectrumStops = null;
            hoverSamples.Clear();
        }

        private void FadeOutHoverTransparency()
        {
            if (backgroundHoverOpacityMask == null || lyricsHoverOpacityMask == null || hoverFadeOutActive)
            {
                return;
            }

            hoverFadeOutActive = true;
            var version = ++hoverFadeAnimationVersion;
            var attachedCompletion = false;
            foreach (var stop in backgroundHoverOpacityMask.GradientStops.Concat(lyricsHoverOpacityMask.GradientStops))
            {
                var animation = new ColorAnimation
                {
                    To = Color.FromArgb(255, 255, 255, 255),
                    Duration = TimeSpan.FromMilliseconds(260),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };

                if (!attachedCompletion)
                {
                    animation.Completed += (sender, args) =>
                    {
                        if (version == hoverFadeAnimationVersion)
                        {
                            HideHoverTransparency();
                        }
                    };
                    attachedCompletion = true;
                }

                stop.BeginAnimation(GradientStop.ColorProperty, animation);
            }
        }

        private bool IsStartupHintActive()
        {
            return startupHintTimer != null && startupHintTimer.IsEnabled;
        }

        private bool IsRepeatedLaunchRevealActive()
        {
            return repeatedLaunchRevealTimer != null && repeatedLaunchRevealTimer.IsEnabled;
        }

        private OverlayPoint GetVisiblePosition()
        {
            var screen = ResolveScreen();
            return GetVisiblePosition(placementSettings.ToPlacement(), screen, GetOverlaySize());
        }

        private OverlayPoint GetVisiblePosition(OverlayPlacement placement, OverlayScreenArea screen, OverlaySize size)
        {
            var point = OverlayPositioner.GetVisiblePosition(placement, screen, size);
            return new OverlayPoint(point.Left, point.Top + IslandAppearanceRendering.GetScreenEdgeOffset(placementSettings));
        }

        private OverlayPoint GetHiddenPosition()
        {
            var screen = ResolveScreen();
            return OverlayPositioner.GetHiddenPosition(placementSettings.ToPlacement(), screen, GetOverlaySize());
        }

        private OverlayScreenArea ResolveScreen()
        {
            var screens = screenCatalog.GetScreens();
            var screen = screens.FirstOrDefault(item => item.Name == placementSettings.ScreenName) ?? screens.FirstOrDefault();
            if (screen != null && screen.Name != placementSettings.ScreenName)
            {
                placementSettings.ScreenName = screen.Name;
            }

            return screen ?? new OverlayScreenArea("primary", 0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight, 0, 0, SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height);
        }

        private OverlaySize GetOverlaySize()
        {
            return new OverlaySize(Width, Height);
        }

        private void ApplyPowerSavingState()
        {
            var powerSaving = placementSettings.EnablePowerSavingMode;
            powerSavingActive = powerSaving;
            fullscreenLyricsWindow?.SetSettingsPowerSaving(powerSaving);
            UpdateRefreshTimerInterval();
            hoverProximityTimer.Interval = powerSaving ? PowerSavingHoverTimerInterval : NormalHoverTimerInterval;
            fullscreenMonitorTimer.Interval = powerSaving
                ? PowerSavingFullscreenMonitorInterval
                : FullscreenMonitorInterval;
            ModuleHost.SetAnimationsEnabled(!powerSaving);
            if (powerSaving)
            {
                ClearPositionAnimation();
                islandSizeAnimationVersion++;
                StopIslandSizeAnimationFrames();
                HideHoverTransparency();
            }
        }

        private OverlayPlacementSettings ApplyPlacementSettings(OverlayPlacementSettings settings)
        {
            return settingsStateCoordinator.ApplyDraft(settings, SynchronizePlacementSettingsRuntime);
        }

        private OverlayPlacementSettings ApplyIslandShapeSettings(OverlayPlacementSettings settings)
        {
            return settingsStateCoordinator.ApplyDraft(settings, SynchronizeIslandShapeSettingsRuntime);
        }

        private void PreviewIslandShapeSettings(OverlayPlacementSettings settings)
        {
            var previous = placementSettings.DeepClone();
            var preview = placementSettings.DeepClone();
            CopyIslandShapeSettings(settings, preview);
            preview.Normalize();
            settingsStateCoordinator.SetTransientRuntimeSnapshot(preview);
            SynchronizeIslandShapeSettingsRuntime(previous, preview);
        }

        private void SynchronizeIslandShapeSettingsRuntime(
            OverlayPlacementSettings previousSettings,
            OverlayPlacementSettings runtimeSettings)
        {
            if (!HasOnlyIslandShapeChanges(previousSettings, runtimeSettings))
            {
                SynchronizePlacementSettingsRuntime(previousSettings, runtimeSettings);
                return;
            }

            runtimeSettings.Normalize();
            var positionChanged =
                !previousSettings.IslandTopCornersConvex.Equals(runtimeSettings.IslandTopCornersConvex) ||
                !previousSettings.IslandConvexScreenEdgeDistance.Equals(runtimeSettings.IslandConvexScreenEdgeDistance);
            if (positionChanged)
            {
                ClearPositionAnimation();
            }
            UpdateIslandShape();
            UpdateIslandTextPixelAlignment();
            if (positionChanged && !islandSizeAnimationActive)
            {
                var adjustedPosition = islandVisible ? GetVisiblePosition() : GetHiddenPosition();
                AnimateTo(adjustedPosition.Left, adjustedPosition.Top);
            }
        }

        private static bool HasOnlyIslandShapeChanges(
            OverlayPlacementSettings previousSettings,
            OverlayPlacementSettings runtimeSettings)
        {
            if (previousSettings == null || runtimeSettings == null)
            {
                return false;
            }

            var comparison = previousSettings.DeepClone();
            CopyIslandShapeSettings(runtimeSettings, comparison);
            comparison.Normalize();
            runtimeSettings.Normalize();
            return string.Equals(
                JsonSerializer.Serialize(comparison),
                JsonSerializer.Serialize(runtimeSettings),
                StringComparison.Ordinal);
        }

        private static void CopyIslandShapeSettings(
            OverlayPlacementSettings source,
            OverlayPlacementSettings target)
        {
            target.IslandConcaveRadius = source.IslandConcaveRadius;
            target.IslandConvexRadius = source.IslandConvexRadius;
            target.IslandConvexScreenEdgeDistance = source.IslandConvexScreenEdgeDistance;
            target.IslandConvexContentEdgeDistance = source.IslandConvexContentEdgeDistance;
            target.IslandTopCornersConvex = source.IslandTopCornersConvex;
        }

        private async Task RestoreFreeProCustomizationDefaultsAsync()
        {
            var result = await proEntitlementService.RefreshAsync();
            var entitlement = PlacementSettingsWindow.ResolveSessionProEntitlement(result.Kind);
            var entitlementWasVerified = result.StoreQuerySucceeded ||
                result.UsedCache ||
                PlacementSettingsWindow.HasSessionProEntitlementOverride;
            if (!entitlementWasVerified || entitlement != ProEntitlementKind.None)
            {
                return;
            }

            var settings = placementSettings.DeepClone();
            if (!settings.ResetProCustomizationToDefaults())
            {
                return;
            }

            try
            {
                ApplyPlacementSettings(settings);
            }
            catch (System.IO.IOException)
            {
                // Keep the last committed settings when the settings file is temporarily unavailable.
            }
            catch (UnauthorizedAccessException)
            {
                // Keep the last committed settings when Windows blocks the settings file.
            }
        }

        private void SynchronizePlacementSettingsRuntime(
            OverlayPlacementSettings previousSettings,
            OverlayPlacementSettings runtimeSettings)
        {
            var previousShowTranslation = previousSettings.ShowTranslation || previousSettings.LyricDockShowTranslation;
            runtimeSettings.Normalize();
            interactionController.ExpandedDuration = TimeSpan.FromSeconds(runtimeSettings.ExpandedAutoCollapseSeconds);
            cache.SetMaxBytes(GetCacheLimitBytes(runtimeSettings));
            selectedLyricsSource = runtimeSettings.LyricsSource;
            lyricsClient = CreateLyricsClient(runtimeSettings.LyricsSourcePriority, IsWordTrackingRequested(runtimeSettings));
            SynchronizeLyricDockRuntime(runtimeSettings);
            UiLanguageService.SetPreference(runtimeSettings.Language);
            ApplyTrayMenuTheme(runtimeSettings.SettingsTheme);
            if (HasIslandModuleAppearanceChanged(previousSettings, runtimeSettings))
            {
                ModuleHost.ApplyAppearance(runtimeSettings);
            }
            RegisterGlobalHotkeys();
            UpdateIslandShape();
            UpdateIslandTextPixelAlignment();
            // Re-select cached lyrics immediately, including when playback is paused or
            // idle refreshes are throttled. Rendering preferences must not wait on a fetch.
            _ = RefreshAsync();
            if (!previousSettings.IslandTopCornersConvex.Equals(runtimeSettings.IslandTopCornersConvex) ||
                !previousSettings.IslandConvexScreenEdgeDistance.Equals(runtimeSettings.IslandConvexScreenEdgeDistance))
            {
                ClearPositionAnimation();
                var adjustedPosition = islandVisible ? GetVisiblePosition() : GetHiddenPosition();
                Left = adjustedPosition.Left;
                Top = adjustedPosition.Top;
            }
            ApplyPowerSavingState();
            ConfigureFullscreenMonitor();
            if (!runtimeSettings.IslandEnabled && !lyricDockRuntimeFallbackToIsland)
            {
                HideIsland(true);
            }
            if (currentTrack != null && !previousSettings.LyricsSourcePriority.SequenceEqual(runtimeSettings.LyricsSourcePriority))
            {
                RefreshCurrentTrackLyrics(true);
                return;
            }

            if (currentTrack != null && !IsWordTrackingRequested(previousSettings) && IsWordTrackingRequested(runtimeSettings))
            {
                RefreshCurrentTrackLyrics(true);
                return;
            }

            if (currentTrack != null &&
                !previousShowTranslation &&
                (runtimeSettings.ShowTranslation || runtimeSettings.LyricDockShowTranslation) &&
                !LyricsDisplaySelector.ShouldIgnoreTranslation(currentLyrics))
            {
                RefreshCurrentTrackLyrics(false);
                return;
            }

            if (currentTrack == null)
            {
                ShowWaitingForPlaybackHint();
            }
            else
            {
                ShowIsland();
            }
            if (previousSettings.ShouldUseTraditionalChineseLyrics() != runtimeSettings.ShouldUseTraditionalChineseLyrics())
            {
                _ = RefreshAsync();
            }
        }

        private TimedLyrics GetDisplayLyrics()
        {
            var script = placementSettings.ShouldUseTraditionalChineseLyrics()
                ? ChineseLyricsScript.Traditional
                : ChineseLyricsScript.Simplified;
            var includeVogueIntro = VogueIntroLyrics.Matches(currentTrack);
            if (!ReferenceEquals(convertedLyricsSource, currentLyrics) || convertedLyricsScript != script ||
                convertedLyricsIncludesVogueIntro != includeVogueIntro)
            {
                var lyrics = includeVogueIntro ? VogueIntroLyrics.Complete(currentLyrics) : currentLyrics;
                convertedLyrics = ChineseLyricsConverter.Convert(lyrics, script);
                convertedLyricsSource = currentLyrics;
                convertedLyricsScript = script;
                convertedLyricsIncludesVogueIntro = includeVogueIntro;
            }
            return convertedLyrics;
        }

        private static bool HasIslandModuleAppearanceChanged(
            OverlayPlacementSettings previousSettings,
            OverlayPlacementSettings runtimeSettings)
        {
            return previousSettings == null ||
                runtimeSettings == null ||
                !string.Equals(
                    previousSettings.IslandChineseFontFamily,
                    runtimeSettings.IslandChineseFontFamily,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(
                    previousSettings.IslandEnglishFontFamily,
                    runtimeSettings.IslandEnglishFontFamily,
                    StringComparison.OrdinalIgnoreCase) ||
                !previousSettings.IslandLyricsFontSize.Equals(runtimeSettings.IslandLyricsFontSize);
        }

        private bool SynchronizeLyricDockRuntime(OverlayPlacementSettings runtimeSettings)
        {
            LyricDockController.ApplyTypography(
                runtimeSettings.LyricDockChineseFontFamily,
                runtimeSettings.LyricDockEnglishFontFamily,
                runtimeSettings.LyricDockLyricsFontSize);
            var dockConfigured = LyricDockController.Configure(
                runtimeSettings.LyricDockEnabled,
                runtimeSettings.ScreenName,
                runtimeSettings.LyricDockAlignment);
            lyricDockRuntimeFallbackToIsland = runtimeSettings.LyricDockEnabled &&
                !dockConfigured &&
                !runtimeSettings.IslandEnabled;
            if (dockConfigured)
            {
                settingsWindow?.ClearLyricDockRuntimeStatus();
            }

            return dockConfigured;
        }

        private void SnapCurrentPositionToNearestEdge()
        {
            var screens = screenCatalog.GetScreens();
            var placement = OverlayPositioner.SnapToNearestEdge(Left, Top, GetOverlaySize(), screens);
            settingsStateCoordinator.CommitRuntimeSnapshot(CreateSettingsFromPlacement(placement));
            UpdateIslandShape();
            if (currentTrack == null)
            {
                ShowWaitingForPlaybackHint();
            }
            else
            {
                ShowIsland();
            }
        }

        private void BeginPotentialHorizontalDrag(MouseButtonEventArgs e)
        {
            Focus();
            horizontalDragPending = true;
            horizontalDragActive = false;
            horizontalDragStartScreenPoint = GetPointerScreenPoint(e.GetPosition(this));
            horizontalDragStartScreenName = placementSettings.ScreenName ?? string.Empty;
            CaptureMouse();
        }

        private void MoveOverlayToPointer(MouseEventArgs e)
        {
            var pointer = GetPointerScreenPoint(e.GetPosition(this));
            var screens = screenCatalog.GetScreens();
            var placement = OverlayPositioner.GetHorizontalDragPlacement(pointer.X, pointer.Y, GetOverlaySize(), screens);
            settingsStateCoordinator.SetTransientRuntimeSnapshot(CreateSettingsFromPlacement(placement));

            var screen = screenCatalog.FindScreen(placement.ScreenName) ?? ResolveScreen();
            var position = GetVisiblePosition(placement, screen, GetOverlaySize());
            ClearPositionAnimation();
            Left = position.Left;
            Top = position.Top;
        }

        private Point GetPointerScreenPoint(Point localPoint)
        {
            var point = PointToScreen(localPoint);
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                point = source.CompositionTarget.TransformFromDevice.Transform(point);
            }

            return point;
        }

        private static double GetDragDistance(Point current, Point start)
        {
            var deltaX = current.X - start.X;
            var deltaY = current.Y - start.Y;
            return Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
        }

        private void FinishHorizontalDrag()
        {
            if (!horizontalDragActive && !horizontalDragPending)
            {
                return;
            }

            var shouldFollowIsland = LyricDockScreenFollowPolicy.ShouldFollow(
                horizontalDragActive,
                placementSettings.LyricDockEnabled,
                horizontalDragStartScreenName,
                placementSettings.ScreenName);
            horizontalDragActive = false;
            horizontalDragPending = false;
            ReleaseMouseCapture();
            settingsStateCoordinator.PersistCurrentRuntimeState();
            if (shouldFollowIsland)
            {
                SynchronizeLyricDockRuntime(placementSettings);
            }
            UpdateIslandShape();
            UpdateHoverProximity();
        }

        private bool ShouldForwardLeftClickThrough()
        {
            return placementSettings != null &&
                placementSettings.PassThroughOnHover &&
                !IsTemporaryInteractionHeld() &&
                islandVisible &&
                IsVisible;
        }

        private void ForwardClickThroughToUnderlyingWindow()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            var originalStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, originalStyle | WS_EX_TRANSPARENT);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                }
                finally
                {
                    SetWindowLong(hwnd, GWL_EXSTYLE, originalStyle);
                }
            }), DispatcherPriority.Input);
        }

        private void UpdateIslandShape()
        {
            ApplyInteractionState(interactionController.GetState(GetInteractionClock()));
            IslandShape.Visibility = Visibility.Visible;
            IslandBackground.Opacity = 1.0;
            HideHoverTransparency();
        }

        private void ApplyInteractionState(IslandInteractionState state, bool forceSizeAnimation = false)
        {
            if (settingsWindow != null && placementSettings.IslandEnabled)
            {
                state = IslandInteractionState.Expanded;
            }
            var layouts = placementSettings?.IslandLayouts ?? IslandLayoutDefaults.Create();
            layouts.Normalize();
            var animateSize = forceSizeAnimation ||
                (!layoutEditing &&
                 layouts.Mode == IslandLayoutMode.Expandable &&
                 (appliedInteractionState == IslandInteractionState.Collapsed && state == IslandInteractionState.Expanded ||
                  appliedInteractionState == IslandInteractionState.Expanded && state == IslandInteractionState.Collapsed));

            var tutorialOwnsLayout = tutorialFlow.IsActive &&
                tutorialLayoutOverride != null &&
                (!layoutEditing || tutorialFlow.Step == TutorialStep.ShowingLayouts);
            var profile = tutorialOwnsLayout
                ? tutorialLayoutOverride
                : layoutEditing && layoutEditSession != null
                ? layoutEditSession.Draft
                : layouts.Mode == IslandLayoutMode.HorizontalBlocks
                ? layouts.Horizontal
                : state == IslandInteractionState.Collapsed || state == IslandInteractionState.Hidden
                    ? layouts.CompactCollapsed
                    : layouts.CompactExpanded;

            appliedInteractionState = state;
            ModuleHost.ApplyLayout(EnsureTutorialLyricsVisible(profile));
            var sizeAnimated = ApplyMeasuredIslandSize(animateSize);
            if (islandVisible && !sizeAnimated && positionAnimationFrameHandler == null)
            {
                var point = GetVisiblePosition();
                ClearPositionAnimation();
                Left = point.Left;
                Top = point.Top;
            }
        }

        private void UpdateInteractionStateLayout()
        {
            var state = interactionController.GetState(GetInteractionClock());
            if (state != appliedInteractionState)
            {
                ApplyInteractionState(state);
            }
        }

        private TimeSpan GetInteractionClock()
        {
            return DateTimeOffset.UtcNow - interactionClockOriginUtc;
        }

        private bool ApplyMeasuredIslandSize(bool animated = false)
        {
            var contentSize = ModuleHost.MeasureContentSize();
            var screen = ResolveScreen();
            var shapePadding = IslandAppearanceRendering.GetHorizontalShapePadding(placementSettings);
            var targetWidth = Math.Min(screen.WorkWidth, Math.Max(240, contentSize.Width + shapePadding));
            var targetHeight = Math.Max(
                60,
                contentSize.Height + IslandAppearanceRendering.GetVerticalShapePadding(placementSettings));
            var currentWidth = islandVisualWidth > 0 ? islandVisualWidth : ActualWidth > 0 ? ActualWidth : Width;
            var currentHeight = islandVisualHeight > 0 ? islandVisualHeight : ActualHeight > 0 ? ActualHeight : Height;
            var sizeChanged = Math.Abs(targetWidth - currentWidth) >= 0.5 ||
                Math.Abs(targetHeight - currentHeight) >= 0.5;
            if (IsLoaded && sizeChanged)
            {
                var shrinking = targetWidth < currentWidth - 0.5 || targetHeight < currentHeight - 0.5;
                var durationMilliseconds = shrinking ? 140 : animated ? 360 : 320;
                AnimateIslandSize(targetWidth, targetHeight, durationMilliseconds);
                return true;
            }

            islandSizeAnimationVersion++;
            StopIslandSizeAnimationFrames();
            BeginAnimation(WidthProperty, null);
            BeginAnimation(HeightProperty, null);
            UpdateIslandSizeVisuals(targetWidth, targetHeight);
            Width = targetWidth;
            Height = targetHeight;
            IslandShellTranslate.X = 0;
            IslandShellTranslate.Y = 0;
            return false;
        }

        private void QueueModuleContentSizeUpdate()
        {
            if (moduleContentSizeUpdateQueued)
            {
                return;
            }

            moduleContentSizeUpdateQueued = true;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                moduleContentSizeUpdateQueued = false;
                if (IsLoaded && !runtimeStopped)
                {
                    ApplyMeasuredIslandSize(true);
                }
            }), DispatcherPriority.Loaded);
        }

        private void PreviewModuleDragSize(double previewWidth)
        {
            previewWidth = Math.Max(0, previewWidth);
            if (Math.Abs(moduleDragPreviewWidth - previewWidth) < 0.5)
            {
                return;
            }

            moduleDragPreviewWidth = previewWidth;
            var contentSize = ModuleHost.MeasureContentSize();
            var screen = ResolveScreen();
            var targetWidth = Math.Min(
                screen.WorkWidth,
                Math.Max(
                    240,
                    contentSize.Width + IslandAppearanceRendering.GetHorizontalShapePadding(placementSettings)));
            var targetHeight = Math.Max(
                60,
                contentSize.Height + IslandAppearanceRendering.GetVerticalShapePadding(placementSettings));
            AnimateIslandSize(targetWidth, targetHeight, 180);
        }

        private void ClearModuleDragSizePreview(bool animated)
        {
            if (moduleDragPreviewWidth <= 0)
            {
                return;
            }

            moduleDragPreviewWidth = 0;
            ApplyMeasuredIslandSize(animated);
        }

        private void AnimateIslandSize(double targetWidth, double targetHeight, int durationMilliseconds = 360)
        {
            var startWidth = islandVisualWidth > 0 ? islandVisualWidth : ActualWidth > 0 ? ActualWidth : Width;
            var startHeight = islandVisualHeight > 0 ? islandVisualHeight : ActualHeight > 0 ? ActualHeight : Height;
            if (islandSizeAnimationActive &&
                Math.Abs(islandSizeAnimationTargetWidth - targetWidth) < 0.5 &&
                Math.Abs(islandSizeAnimationTargetHeight - targetHeight) < 0.5)
            {
                return;
            }

            if (powerSavingActive)
            {
                islandSizeAnimationVersion++;
                StopIslandSizeAnimationFrames();
                BeginAnimation(WidthProperty, null);
                BeginAnimation(HeightProperty, null);
                ModuleHost.BeginAnimation(OpacityProperty, null);
                ModuleHost.Opacity = 1.0;
                UpdateIslandSizeVisuals(targetWidth, targetHeight);
                Width = targetWidth;
                Height = targetHeight;
                IslandShellTranslate.X = 0;
                IslandShellTranslate.Y = 0;
                var directPosition = GetVisiblePosition(
                    placementSettings.ToPlacement(), ResolveScreen(), new OverlaySize(targetWidth, targetHeight));
                Left = directPosition.Left;
                Top = directPosition.Top;
                return;
            }

            if (Math.Abs(targetWidth - startWidth) < 0.5 && Math.Abs(targetHeight - startHeight) < 0.5)
            {
                islandSizeAnimationVersion++;
                StopIslandSizeAnimationFrames();
                UpdateIslandSizeVisuals(targetWidth, targetHeight);
                Width = targetWidth;
                Height = targetHeight;
                IslandShellTranslate.X = 0;
                IslandShellTranslate.Y = 0;
                return;
            }
            var expanding = targetWidth > startWidth || targetHeight > startHeight;
            var version = ++islandSizeAnimationVersion;
            var duration = TimeSpan.FromMilliseconds(durationMilliseconds);
            var started = DateTime.UtcNow;
            var outerWidth = Math.Max(startWidth, targetWidth);
            var outerHeight = Math.Max(startHeight, targetHeight);
            var screen = ResolveScreen();
            var placement = placementSettings.ToPlacement();
            var currentShellLeft = Left + IslandShellTranslate.X;
            var currentShellTop = Top + IslandShellTranslate.Y;
            var newStartPosition = GetVisiblePosition(
                placement, screen, new OverlaySize(startWidth, startHeight));
            var placementDeltaX = currentShellLeft - newStartPosition.Left;
            var placementDeltaY = currentShellTop - newStartPosition.Top;
            var outerPosition = GetVisiblePosition(
                placement, screen, new OverlaySize(outerWidth, outerHeight));

            StopIslandSizeAnimationFrames();
            islandSizeAnimationActive = true;
            islandSizeAnimationTargetWidth = targetWidth;
            islandSizeAnimationTargetHeight = targetHeight;
            BeginAnimation(WidthProperty, null);
            BeginAnimation(HeightProperty, null);
            ModuleHost.BeginAnimation(OpacityProperty, null);
            ModuleHost.Opacity = 1.0;
            UpdateIslandSizeVisuals(startWidth, startHeight);
            Width = Math.Max(startWidth, targetWidth);
            Height = Math.Max(startHeight, targetHeight);
            Left = outerPosition.Left + placementDeltaX;
            Top = outerPosition.Top + placementDeltaY;
            IslandShellTranslate.X = newStartPosition.Left - outerPosition.Left;
            IslandShellTranslate.Y = newStartPosition.Top - outerPosition.Top;

            islandSizeAnimationFrameHandler = (sender, args) =>
            {
                if (version != islandSizeAnimationVersion)
                {
                    StopIslandSizeAnimationFrames();
                    return;
                }

                var progress = Math.Max(0, Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / duration.TotalMilliseconds));
                var eased = expanding
                    ? 1 - Math.Pow(1 - progress, 4)
                    : progress < 0.5
                        ? 8 * Math.Pow(progress, 4)
                        : 1 - Math.Pow(-2 * progress + 2, 4) / 2;
                var width = startWidth + (targetWidth - startWidth) * eased;
                var height = startHeight + (targetHeight - startHeight) * eased;
                var visualPosition = GetVisiblePosition(
                    placement, screen, new OverlaySize(width, height));
                Left = outerPosition.Left + placementDeltaX * (1 - eased);
                Top = outerPosition.Top + placementDeltaY * (1 - eased);
                IslandShellTranslate.X = visualPosition.Left - outerPosition.Left;
                IslandShellTranslate.Y = visualPosition.Top - outerPosition.Top;
                UpdateIslandSizeVisuals(width, height);

                if (progress < 1)
                {
                    return;
                }

                UpdateIslandSizeVisuals(targetWidth, targetHeight);
                Width = targetWidth;
                Height = targetHeight;
                IslandShellTranslate.X = 0;
                IslandShellTranslate.Y = 0;
                var targetPosition = GetVisiblePosition(
                    placement, screen, new OverlaySize(targetWidth, targetHeight));
                Left = targetPosition.Left;
                Top = targetPosition.Top;
                StopIslandSizeAnimationFrames();
            };

            CompositionTarget.Rendering += islandSizeAnimationFrameHandler;
        }

        private void StopIslandSizeAnimationFrames()
        {
            islandSizeAnimationActive = false;
            islandSizeAnimationTargetWidth = double.NaN;
            islandSizeAnimationTargetHeight = double.NaN;
            if (islandSizeAnimationFrameHandler == null)
            {
                return;
            }

            CompositionTarget.Rendering -= islandSizeAnimationFrameHandler;
            islandSizeAnimationFrameHandler = null;
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!islandSizeAnimationActive)
            {
                UpdateIslandSizeVisuals(ActualWidth, ActualHeight);
            }
            if (!islandSizeAnimationActive &&
                islandVisible &&
                !horizontalDragActive &&
                positionAnimationFrameHandler == null)
            {
                var point = GetVisiblePosition();
                Left = point.Left;
                Top = point.Top;
            }
        }

        private void UpdateIslandSizeVisuals(double width, double height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            IslandShell.Width = width;
            IslandShell.Height = height;
            islandVisualWidth = width;
            islandVisualHeight = height;
            var geometry = IslandAppearanceRendering.CreateGeometry(width, height, placementSettings);
            IslandShape.Data = geometry;
            IslandShell.Clip = geometry;
        }

        private void SetIslandText(string primary, string secondary)
        {
            SetIslandText(primary, secondary, TimeSpan.FromSeconds(4));
        }

        private void SetIslandText(string primary, string secondary, TimeSpan lineDuration)
        {
            SetIslandText(primary, secondary, lineDuration, null, null);
        }

        private void SetIslandText(
            string primary,
            string secondary,
            TimeSpan lineDuration,
            string dockPrimary,
            string dockSecondary,
            double wordTrackingProgress = -1,
            LyricLine wordTrackingLine = null,
            TimeSpan? wordTrackingPosition = null)
        {
            currentPrimaryText = primary ?? string.Empty;
            currentSecondaryText = secondary ?? string.Empty;
            currentLineDuration = lineDuration;
            currentWordTrackingProgress = wordTrackingProgress;
            currentWordTrackingLine = wordTrackingLine;
            currentWordTrackingPosition = wordTrackingPosition ?? TimeSpan.Zero;
            dockLyricOverrideActive = dockPrimary != null;
            dockLyricPrimaryText = dockPrimary ?? string.Empty;
            dockLyricSecondaryText = dockSecondary ?? string.Empty;
            RenderCurrentModuleState();
        }

        private void RenderCurrentModuleState()
        {
            var tutorialActive = tutorialFlow.IsActive;
            var taskbarSnapshot = new LyricsPresentationSnapshot
            {
                Session = currentSession,
                PendingPlaybackStatus = playbackIntents.GetDesiredStatus(currentSession?.SessionId),
                PrimaryText = dockLyricOverrideActive ? dockLyricPrimaryText : currentPrimaryText,
                SecondaryText = dockLyricOverrideActive ? dockLyricSecondaryText : currentSecondaryText,
                AccentText = string.Empty,
                TimelineReliability = currentTimelineReliability,
                EffectivePosition = currentEffectivePosition,
                LineDuration = currentLineDuration,
                PrimaryWordTrackingProgress = placementSettings.LyricDockWordTrackingEnabled ? currentWordTrackingProgress : -1,
                PrimaryWordTrackingLine = placementSettings.LyricDockWordTrackingEnabled ? currentWordTrackingLine : null,
                WordTrackingPosition = currentWordTrackingPosition,
                IsWaitingForPlayback = currentSession == null
            };
            // Share the media clock, but keep the island's independently selected text.
            var islandState = taskbarSnapshot.ToIslandRenderState(currentPrimaryText, currentSecondaryText);
            islandState.PrimaryWordTrackingProgress = placementSettings.IslandWordTrackingEnabled
                ? currentWordTrackingProgress
                : -1;
            islandState.PrimaryWordTrackingLine = placementSettings.IslandWordTrackingEnabled
                ? currentWordTrackingLine
                : null;
            islandState.WordTrackingPosition = currentWordTrackingPosition;
            if (tutorialActive)
            {
                islandState.IsTutorialControlPractice = tutorialFlow.Step == TutorialStep.AwaitingControlClick;
                islandState.PrimaryLyric = tutorialPrimaryText;
                islandState.SecondaryLyric = tutorialSecondaryText;
                islandState.PrimaryAccent = tutorialAccentText;
                islandState.PrimaryWordTrackingProgress = -1;
                islandState.PrimaryWordTrackingLine = null;
            }
            ModuleHost.Update(islandState);
            LyricDockController?.Present(taskbarSnapshot);
            PresentFullscreenLyrics();
        }

        private void PresentFullscreenLyrics()
        {
            fullscreenLyricsWindow?.Present(new FullscreenLyricsPresentation
            {
                Session = currentSession,
                Lyrics = GetDisplayLyrics(),
                Position = currentEffectivePosition,
                Offset = GetEffectiveLyricOffset(lyricOffset),
                LyricsSearchFinished = lyricsSearchFinished
            });
        }

        private void OpenFullscreenLyrics()
        {
            if (fullscreenLyricsWindow != null)
            {
                fullscreenLyricsWindow.Activate();
                return;
            }

            var window = new FullscreenLyricsWindow(settingsStateCoordinator.CreateEditSnapshot());
            fullscreenLyricsWindow = window;
            window.Owner = null;
            window.PreviousRequested += async (sender, args) => await PreviousRequested();
            window.PlayPauseRequested += async (sender, args) => await PlayPauseRequested();
            window.NextRequested += async (sender, args) => await NextRequested();
            window.SeekRequested += async (sender, position) => await SeekRequested(position);
            window.SettingsApplyRequested += (sender, draft) =>
            {
                try
                {
                    var committed = ApplyPlacementSettings(draft);
                    window.ApplyCommittedSettings(committed);
                }
                catch (System.IO.IOException) { }
                catch (UnauthorizedAccessException) { }
            };
            window.Closed += async (sender, args) =>
            {
                fullscreenLyricsWindow = null;
                await RefreshAsync();
            };
            HideIsland(false);
            window.Show();
            PresentFullscreenLyrics();
        }

        private void ToggleFullscreenLyrics()
        {
            if (fullscreenLyricsWindow != null)
            {
                fullscreenLyricsWindow.Close();
                return;
            }

            OpenFullscreenLyrics();
        }

#if DEBUG
        internal void OpenFullscreenLyricsPreview()
        {
            OpenFullscreenLyrics();
            var lines = new[]
            {
                new LyricLine(TimeSpan.Zero, "But it's all reused"),
                new LyricLine(TimeSpan.FromSeconds(4), "That was the show we talked about"),
                new LyricLine(TimeSpan.FromSeconds(9), "Played you the song she's singing now"),
                new LyricLine(TimeSpan.FromSeconds(14), "Do you get déjà vu when she's with you?"),
                new LyricLine(TimeSpan.FromSeconds(20), "很长的一句歌词会保持字号并自然换行，用来验证中英日文混排 Lyrics テスト")
            };
            var translations = new[]
            {
                new LyricLine(TimeSpan.Zero, "但一切都在重演"),
                new LyricLine(TimeSpan.FromSeconds(4), "那是我们聊过的节目"),
                new LyricLine(TimeSpan.FromSeconds(9), "播放着她如今唱给你的歌"),
                new LyricLine(TimeSpan.FromSeconds(14), "当她陪着你，你是否也有似曾相识？"),
                new LyricLine(TimeSpan.FromSeconds(20), "Long mixed-script line preview")
            };
            fullscreenLyricsWindow?.Present(new FullscreenLyricsPresentation
            {
                Session = new MediaSessionSnapshot
                {
                    SessionId = "debug-preview",
                    Title = "deja vu",
                    Artist = "Olivia Rodrigo",
                    Album = "SOUR",
                    Duration = TimeSpan.FromMinutes(3.5),
                    PlaybackStatus = MediaPlaybackStatus.Playing,
                    HasReliableTimeline = true
                },
                Lyrics = new TimedLyrics(lines, "deja vu", "Olivia Rodrigo", translations),
                Position = TimeSpan.FromSeconds(5),
                LyricsSearchFinished = true
            });
        }
#endif

        private async Task SeekRequested(TimeSpan position)
        {
            var session = currentSession;
            if (session?.Controls?.CanSeek != true) return;
            var target = position < TimeSpan.Zero ? TimeSpan.Zero : position;
            if (session.Duration > TimeSpan.Zero && target > session.Duration) target = session.Duration;
            pendingSeekPosition = target;
            pendingSeekRequestedUtc = DateTimeOffset.UtcNow;
            pendingSeekSessionId = session.SessionId ?? string.Empty;
            pendingSeekShouldAdvance = session.PlaybackStatus == MediaPlaybackStatus.Playing;
            timelineCoordinator.Reset();
            currentEffectivePosition = target;
            PresentFullscreenLyrics();
            try
            {
                if (await mediaSessions.TrySeekAsync(session.SessionId, target))
                {
                    if (session.PlaybackStatus != MediaPlaybackStatus.Playing)
                    {
                        pendingSeekShouldAdvance = await mediaSessions.TryPlayAsync(session.SessionId);
                    }
                    await mediaSessions.RefreshAsync();
                    await RefreshAsync();
                    return;
                }
            }
            catch { }
            ClearPendingSeek();
            await RefreshAsync();
        }

        private TimeSpan ApplyPendingSeekAnchor(
            MediaSessionSnapshot session,
            TimeSpan deliveredPosition,
            DateTimeOffset nowUtc)
        {
            if (!pendingSeekPosition.HasValue) return deliveredPosition;
            if (session == null || !string.Equals(
                pendingSeekSessionId,
                session.SessionId ?? string.Empty,
                StringComparison.OrdinalIgnoreCase))
            {
                ClearPendingSeek();
                return deliveredPosition;
            }

            var elapsed = nowUtc - pendingSeekRequestedUtc;
            if (!ShouldHoldPendingSeek(deliveredPosition, pendingSeekPosition.Value, elapsed))
            {
                ClearPendingSeek();
                return deliveredPosition;
            }

            var projected = pendingSeekPosition.Value;
            if (pendingSeekShouldAdvance && elapsed > TimeSpan.Zero) projected += elapsed;
            if (session.Duration > TimeSpan.Zero && projected > session.Duration) projected = session.Duration;
            return projected < TimeSpan.Zero ? TimeSpan.Zero : projected;
        }

        private static bool ShouldHoldPendingSeek(
            TimeSpan deliveredPosition,
            TimeSpan targetPosition,
            TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero || elapsed > TimeSpan.FromSeconds(3)) return false;
            var expected = targetPosition + elapsed;
            return Math.Abs((deliveredPosition - expected).TotalMilliseconds) > 1200 ||
                elapsed < TimeSpan.FromMilliseconds(750);
        }

        private void ClearPendingSeek()
        {
            pendingSeekPosition = null;
            pendingSeekRequestedUtc = default;
            pendingSeekSessionId = string.Empty;
            pendingSeekShouldAdvance = false;
        }

        private static TimeSpan GetEffectiveLyricOffset(TimeSpan userOffset) =>
            userOffset + LyricSynchronizationLead;

        private Task PreviousRequested()
        {
            return ExecuteTrackChangeCommandAsync(mediaSessions.TrySkipPreviousAsync);
        }

        private Task PlayPauseRequested()
        {
            if (tutorialFlow.ControlClicked(IsTemporaryInteractionHeld()))
            {
                _ = ContinueTutorialAfterControlAsync(tutorialCancellation?.Token ?? CancellationToken.None);
            }

            var session = currentSession;
            if (session == null)
            {
                return Task.CompletedTask;
            }

            playbackIntents.Toggle(session.SessionId, session.PlaybackStatus);
            RenderCurrentModuleState();
            return SynchronizePlaybackIntentAsync(session.SessionId);
        }

        private async Task SynchronizePlaybackIntentAsync(string sessionId)
        {
            await playbackCommandGate.WaitAsync();
            try
            {
                while (true)
                {
                    var desired = playbackIntents.GetDesiredStatus(sessionId);
                    if (!desired.HasValue)
                    {
                        return;
                    }

                    var observed = mediaSessions.GetPlaybackStatus(sessionId);
                    if (observed == desired)
                    {
                        playbackIntents.Confirm(sessionId, observed.Value);
                        await mediaSessions.RefreshAsync();
                        AdoptRefreshedSession(sessionId);
                        RenderCurrentModuleState();
                        return;
                    }

                    var accepted = desired == MediaPlaybackStatus.Playing
                        ? await mediaSessions.TryPlayAsync(sessionId)
                        : await mediaSessions.TryPauseAsync(sessionId);
                    if (!accepted || !await WaitForPlaybackStatusAsync(sessionId, desired.Value))
                    {
                        playbackIntents.Cancel(sessionId);
                        await mediaSessions.RefreshAsync();
                        AdoptRefreshedSession(sessionId);
                        RenderCurrentModuleState();
                        return;
                    }

                    await mediaSessions.RefreshAsync();
                    AdoptRefreshedSession(sessionId);
                    var confirmed = mediaSessions.GetPlaybackStatus(sessionId);
                    if (confirmed.HasValue)
                    {
                        playbackIntents.Confirm(sessionId, confirmed.Value);
                    }
                    RenderCurrentModuleState();
                }
            }
            catch
            {
                playbackIntents.Cancel(sessionId);
                RenderCurrentModuleState();
            }
            finally
            {
                playbackCommandGate.Release();
            }
        }

        private async Task<bool> WaitForPlaybackStatusAsync(string sessionId, MediaPlaybackStatus desired)
        {
            for (var attempt = 0; attempt < 16; attempt++)
            {
                if (!playbackIntents.GetDesiredStatus(sessionId).HasValue)
                {
                    return false;
                }

                if (mediaSessions.GetPlaybackStatus(sessionId) == desired)
                {
                    return true;
                }

                await Task.Delay(75);
            }

            return mediaSessions.GetPlaybackStatus(sessionId) == desired;
        }

        private void AdoptRefreshedSession(string sessionId)
        {
            if (!string.Equals(currentSession?.SessionId, sessionId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var refreshed = mediaSessions.Sessions.FirstOrDefault(session =>
                string.Equals(session.SessionId, sessionId, StringComparison.OrdinalIgnoreCase));
            if (refreshed != null)
            {
                currentSession = refreshed;
            }
        }

        private Task NextRequested()
        {
            return ExecuteTrackChangeCommandAsync(mediaSessions.TrySkipNextAsync);
        }

        private async Task ExecuteTrackChangeCommandAsync(Func<string, Task<bool>> command)
        {
            var session = currentSession;
            if (session == null)
            {
                return;
            }

            var originalTitle = session.Title ?? string.Empty;
            var originalArtist = session.Artist ?? string.Empty;
            var generation = ++trackChangeGeneration;
            try
            {
                if (!await command(session.SessionId))
                {
                    return;
                }

                for (var attempt = 0; attempt < 12; attempt++)
                {
                    await Task.Delay(attempt == 0 ? 80 : 120);
                    if (generation != trackChangeGeneration)
                    {
                        return;
                    }
                    await mediaSessions.RefreshAsync();
                    var refreshed = mediaSessions.Sessions.FirstOrDefault(candidate =>
                        string.Equals(candidate.SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase));
                    if (refreshed != null &&
                        (!string.Equals(refreshed.Title, originalTitle, StringComparison.OrdinalIgnoreCase) ||
                         !string.Equals(refreshed.Artist, originalArtist, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (generation != trackChangeGeneration)
                        {
                            return;
                        }
                        currentSession = refreshed;
                        await RefreshAsync();
                        return;
                    }
                }

                await RefreshAsync();
            }
            catch
            {
                // The player may close or replace its SMTC session while changing tracks.
            }
        }

        private async Task ExecuteMediaCommandAsync(Func<string, Task<bool>> command)
        {
            var session = currentSession;
            if (session == null) return;

            try
            {
                if (await command(session.SessionId))
                {
                    await mediaSessions.RefreshAsync();
                }
            }
            catch
            {
                // SMTC commands can fail when the player closes or changes sessions between click and dispatch.
            }
        }

        private void RefreshCurrentTrackLyrics(bool forceRefresh)
        {
            if (currentTrack == null)
            {
                return;
            }

            currentLyrics = new TimedLyrics(new LyricLine[0]);
            lyricsSearchFinished = false;
            SetIslandText(FormatTrack(currentTrack), "正在搜索同步歌词...");
            ShowIsland();
            _ = LoadLyricsAsync(currentTrack, forceRefresh, ++lyricLoadGeneration);
        }

        private void DisableTaskbarLyrics(LyricDockFailureReason reason)
        {
            // FeatureDisabled is a runtime safety state. Keep the persisted user intent
            // so a later settings retry or the next launch can attempt recovery again.
            // The controller has already hidden its surface and queued lease restoration.
            lyricDockRuntimeFallbackToIsland = placementSettings.LyricDockEnabled && !placementSettings.IslandEnabled;
            settingsWindow?.NotifyLyricDockUnavailable();
            if (lyricDockRuntimeFallbackToIsland) ShowIsland();
        }

        private void RequestApplicationShutdown()
        {
            Close();
        }

        private async void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs args)
        {
            if (shutdownFinalizing)
            {
                return;
            }

            args.Cancel = true;
            if (shutdownWaitingForDockRestore)
            {
                return;
            }

            shutdownWaitingForDockRestore = true;
            StopRuntimeActivity();
            tutorialCancellation?.Cancel();
            CloseTutorialWindows();
            LyricDockController?.Dispose();
            try
            {
                if (LyricDockController != null)
                {
                    await LyricDockController.WaitForWidgetsOperationsAsync();
                }
            }
            finally
            {
                shutdownFinalizing = true;
                // An already-completed queue resumes this async handler inside the
                // current Closing stack. Schedule application shutdown after that stack
                // returns: Close alone leaves the independently-created, hidden dock
                // window alive under the default OnLastWindowClose policy.
                _ = Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()));
            }
        }

        private void ShowWidgetsSettingsConfirmation()
        {
            if (widgetsSettingsConfirmationShowing) return;
            widgetsSettingsConfirmationShowing = true;
            try
            {
                var dialog = new WidgetsSettingsConfirmationWindow(this, placementSettings.SettingsTheme);
                if (dialog.ShowDialog() == true)
                {
                    LyricDockController.TryHideWidgetsThroughSettingsUi();
                }
            }
            finally
            {
                widgetsSettingsConfirmationShowing = false;
            }
        }

        private TimeSpan GetRefreshTimerInterval()
        {
            if (!powerSavingActive)
            {
                return NormalTimerInterval;
            }

            return IsPowerSavingRefreshIdle()
                ? PowerSavingIdleTimerInterval
                : PowerSavingTimerInterval;
        }

        private void ScheduleLyricLineBoundaryRefresh(
            LyricLine currentLine,
            TimeSpan lineDuration,
            TimeSpan adjustedPosition,
            bool isPlaying)
        {
            lyricLineBoundaryTimer?.Stop();
            if (!isPlaying ||
                currentLine == null ||
                string.IsNullOrWhiteSpace(currentLine.Text) ||
                lineDuration <= TimeSpan.Zero)
            {
                return;
            }

            var remaining = currentLine.Timestamp + lineDuration - adjustedPosition;
            if (remaining <= TimeSpan.Zero)
            {
                return;
            }

            if (lyricLineBoundaryTimer == null)
            {
                lyricLineBoundaryTimer = new DispatcherTimer(DispatcherPriority.Render);
                lyricLineBoundaryTimer.Tick += (sender, args) =>
                {
                    lyricLineBoundaryTimer.Stop();
                    if (refreshingState)
                    {
                        lyricLineBoundaryTimer.Interval = MinimumLyricBoundaryDelay;
                        lyricLineBoundaryTimer.Start();
                        return;
                    }

                    _ = RefreshAsync();
                };
            }

            lyricLineBoundaryTimer.Interval = remaining < MinimumLyricBoundaryDelay
                ? MinimumLyricBoundaryDelay
                : remaining;
            lyricLineBoundaryTimer.Start();
        }

        private bool IsPowerSavingRefreshIdle()
        {
            return currentSession == null &&
                !islandVisible &&
                settingsWindow == null &&
                !tutorialFlow.IsActive &&
                !LyricDockController.IsEnabled;
        }

        private void UpdateRefreshTimerInterval()
        {
            if (timer != null)
            {
                timer.Interval = GetRefreshTimerInterval();
            }
        }

        private void OpenPlacementSettingsWindow(bool focusTaskbarLyrics = false)
        {
            // Heal runtime/setting divergence before the window clones the settings: a dock
            // that is actually showing must read as enabled, whatever was last persisted.
            if (LyricDockController.IsEnabled && !placementSettings.LyricDockEnabled)
            {
                placementSettings.LyricDockEnabled = true;
                settingsStore.Save(placementSettings);
            }

            if (settingsWindow != null)
            {
                SetSettingsWindowHoverSuppressed(true);
                ShowIsland();
                settingsWindow.MoveToScreen(placementSettings.ScreenName);
                settingsWindow.Activate();
                if (focusTaskbarLyrics) settingsWindow.FocusTaskbarLyricsSettings();
                return;
            }

            settingsWindow = new PlacementSettingsWindow(
                screenCatalog.GetScreens(),
                settingsStateCoordinator.CreateEditSnapshot(),
                ApplyPlacementSettings,
                mediaSessions.Sessions,
                InstalledPlayerCatalog.Detect(),
                BeginLayoutEditing,
                SaveLayoutEditing,
                CancelLayoutEditing,
                UpdateLyricsWidth,
                UpdateDividerSettings,
                RemoveDividers,
                SetModuleDragActive,
                GetLayoutDraftSnapshot,
                () => _ = StartTutorialAsync(),
                OnTutorialSettingsSectionChanged,
                TryExitTutorial,
                () => RefreshCurrentTrackLyrics(true),
                ApplyIslandShapeSettings,
                PreviewIslandShapeSettings);
            settingsWindow.Closed += async (sender, args) =>
            {
                settingsWindow = null;
                RestartNoPlaybackAutoRetractCountdown();
                SetSettingsWindowHoverSuppressed(false);
                await RefreshAsync();
            };
            SetSettingsWindowHoverSuppressed(true);
            ShowIsland();
            settingsWindow.Show();
            if (focusTaskbarLyrics) settingsWindow.FocusTaskbarLyricsSettings();
            OnTutorialSettingsOpened();
            BringTutorialSurfacesForward();
        }

        private void BeginLayoutEditing(IslandLayoutMode mode, bool resetToDefault)
        {
            committedModuleDrops.Reset();
            layoutEditingMode = mode;
            var profile = resetToDefault
                ? GetDefaultLayoutProfile(mode)
                : GetEditableLayoutProfile(mode);
            layoutEditSession = new LayoutEditSession(profile);
            layoutEditing = true;
            ModuleHost.LayoutEditingEnabled = true;
            ModuleHost.IsHitTestVisible = true;
            interactionController.SetEditing(true);
            ApplyInteractionState(IslandInteractionState.Editing);
            ShowIsland();
        }

        private IslandLayoutProfile GetLayoutDraftSnapshot(IslandLayoutMode mode)
        {
            return layoutEditing && layoutEditSession != null && mode == layoutEditingMode
                ? layoutEditSession.GetDraftSnapshot()
                : null;
        }

        private void UpdateLyricsWidth(IslandLayoutMode mode, double width)
        {
            if (!layoutEditing || layoutEditSession == null)
            {
                return;
            }

            var normalized = IslandModuleInstance.NormalizeLyricsWidth(width);
            foreach (var module in layoutEditSession.Draft.Modules.Where(module => module.Type == IslandModuleType.Lyrics))
            {
                module.LyricsWidth = normalized;
            }

            ApplyInteractionState(IslandInteractionState.Editing);
        }

        private void UpdateDividerSettings(IslandLayoutMode mode, double opacity, double spacing)
        {
            if (!layoutEditing || layoutEditSession == null || mode != layoutEditingMode)
            {
                return;
            }

            var normalizedOpacity = Math.Max(0, Math.Min(1, opacity));
            var normalizedSpacing = Math.Max(0, Math.Min(64, spacing));
            foreach (var divider in layoutEditSession.Draft.Modules.Where(module => module.Type == IslandModuleType.Divider))
            {
                divider.DividerOpacity = normalizedOpacity;
                divider.MarginBefore = normalizedSpacing;
                divider.MarginAfter = normalizedSpacing;
            }

            ApplyInteractionState(IslandInteractionState.Editing);
        }

        private void RemoveDividers(IslandLayoutMode mode)
        {
            if (!layoutEditing || layoutEditSession == null || mode != layoutEditingMode)
            {
                return;
            }

            layoutEditSession.Draft.Modules.RemoveAll(module => module.Type == IslandModuleType.Divider);
            ApplyInteractionState(IslandInteractionState.Editing);
        }

        private void RemoveModuleAfterOutsideDrop(string instanceId)
        {
            if (!layoutEditing || layoutEditSession == null || string.IsNullOrWhiteSpace(instanceId))
            {
                return;
            }

            layoutEditSession.Remove(instanceId);
            ApplyInteractionState(IslandInteractionState.Editing, true);
            settingsWindow?.NotifyExternalSettingsChanged();
        }

        private void SetModuleDragActive(bool value)
        {
            if (moduleDragActive == value)
            {
                return;
            }

            moduleDragActive = value;
            if (value)
            {
                HideHoverTransparency();
            }
            else
            {
                var pendingOutsideClear = moduleDragLeaveTimer.IsEnabled;
                moduleDragLeaveTimer.Stop();
                if (pendingOutsideClear)
                {
                    queuedModuleDragPayload = null;
                    ModuleHost.ClearInsertionPreview();
                    ClearModuleDragSizePreview(true);
                }
                UpdateHoverProximity();
            }
        }

        private void RestartNoPlaybackAutoRetractCountdown()
        {
            if (currentSession != null)
            {
                noPlaybackSinceUtc = null;
                return;
            }

            startupHintTimer?.Stop();
            if (placementSettings.NoPlaybackAutoRetractSeconds <= 0)
            {
                noPlaybackSinceUtc = null;
                ShowIsland();
                return;
            }

            noPlaybackSinceUtc = DateTimeOffset.UtcNow;
            ShowIsland();
        }

        private void SetSettingsWindowHoverSuppressed(bool value)
        {
            if (settingsWindowHoverSuppressed == value)
            {
                return;
            }

            settingsWindowHoverSuppressed = value;
            if (value)
            {
                HideHoverTransparency();
            }
            else
            {
                UpdateHoverProximity();
            }
        }

        private void SaveLayoutEditing()
        {
            if (!layoutEditing || layoutEditSession == null)
            {
                return;
            }

            layoutEditSession.Commit();
            committedModuleDrops.Reset();
            layoutEditSession = null;
            layoutEditing = false;
            ModuleHost.LayoutEditingEnabled = false;
            interactionController.SetEditing(false);
            UpdateIslandShape();
        }

        private void CancelLayoutEditing()
        {
            if (!layoutEditing)
            {
                return;
            }

            layoutEditSession?.Cancel();
            committedModuleDrops.Reset();
            layoutEditSession = null;
            layoutEditing = false;
            ModuleHost.LayoutEditingEnabled = false;
            interactionController.SetEditing(false);
            UpdateIslandShape();
        }

        private IslandLayoutProfile GetEditableLayoutProfile(IslandLayoutMode mode)
        {
            placementSettings.IslandLayouts.Normalize();
            return mode == IslandLayoutMode.HorizontalBlocks
                ? placementSettings.IslandLayouts.Horizontal
                : placementSettings.IslandLayouts.CompactExpanded;
        }

        private static IslandLayoutProfile GetDefaultLayoutProfile(IslandLayoutMode mode)
        {
            return mode == IslandLayoutMode.HorizontalBlocks
                ? IslandLayoutDefaults.CreateHorizontal()
                : IslandLayoutDefaults.CreateExpanded();
        }

        private void SetEditableLayoutProfile(IslandLayoutMode mode, IslandLayoutProfile profile)
        {
            placementSettings.IslandLayouts = placementSettings.IslandLayouts ?? IslandLayoutDefaults.Create();
            if (mode == IslandLayoutMode.HorizontalBlocks)
            {
                placementSettings.IslandLayouts.Horizontal = profile;
            }
            else
            {
                placementSettings.IslandLayouts.CompactExpanded = profile;
            }
        }

        private void ModuleHost_DragOver(object sender, DragEventArgs e)
        {
            moduleDragLeaveTimer.Stop();
            if (!layoutEditing || layoutEditSession == null)
            {
                ClearModuleDragSizePreview(true);
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            var payload = IslandLayoutDragPayload.FromData(e.Data);
            if (payload == null || !IsIslandDropPoint(e))
            {
                ScheduleModuleDragPreviewClear(payload);
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            var acceptedEffect = payload?.NewType.HasValue == true
                ? DragDropEffects.Copy
                : DragDropEffects.Move;
            e.Effects = acceptedEffect;
            QueueModuleDragPreview(payload, e.GetPosition(ModuleHost).X);
            e.Handled = true;
        }

        private void ModuleHost_Drop(object sender, DragEventArgs e)
        {
            moduleDragLeaveTimer.Stop();
            var payload = IslandLayoutDragPayload.FromData(e.Data);
            var validTarget = payload != null && IsIslandDropPoint(e);
            queuedModuleDragPayload = null;
            var destinationIndex = validTarget
                ? FindModuleInsertionIndex(e.GetPosition(ModuleHost).X, payload)
                : -1;
            var index = validTarget
                ? ModuleHost.GetCommittedInsertionIndex(payload, destinationIndex)
                : -1;
            var hadSizePreview = moduleDragPreviewWidth > 0;
            var layoutChanged = false;
            var forceSizeAnimation = false;
            if (!layoutEditing || layoutEditSession == null)
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                QueueModuleDropCompletion(false, false, hadSizePreview);
                return;
            }

            if (index >= 0 && payload != null)
            {
                if (!committedModuleDrops.TryCommit(payload.OperationId))
                {
                    e.Handled = true;
                    QueueModuleDropCompletion(false, false, hadSizePreview);
                    return;
                }

                if (payload.NewType.HasValue)
                {
                    layoutEditSession.Add(payload.NewType.Value, index);
                }
                else if (!string.IsNullOrWhiteSpace(payload.ExistingInstanceId))
                {
                    layoutEditSession.Move(payload.ExistingInstanceId, index);
                }

                layoutChanged = true;
                forceSizeAnimation = payload.NewType.HasValue;
                e.Effects = payload.NewType.HasValue ? DragDropEffects.Copy : DragDropEffects.Move;
            }
            else if (hadSizePreview)
            {
                e.Effects = DragDropEffects.None;
            }
            else if (!validTarget)
            {
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
            QueueModuleDropCompletion(layoutChanged, forceSizeAnimation, hadSizePreview);
        }

        private void QueueModuleDropCompletion(bool layoutChanged, bool forceSizeAnimation, bool hadSizePreview)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                if (runtimeStopped)
                {
                    return;
                }

                if (layoutChanged && layoutEditing && layoutEditSession != null)
                {
                    moduleDragPreviewWidth = 0;
                    ApplyInteractionState(IslandInteractionState.Editing, forceSizeAnimation);
                    settingsWindow?.NotifyExternalSettingsChanged();
                }
                else
                {
                    ModuleHost.ClearInsertionPreview();
                    moduleDragPreviewWidth = 0;
                    if (hadSizePreview)
                    {
                        ApplyMeasuredIslandSize(true);
                    }
                }
            }));
        }

        private void ModuleHost_DragLeave(object sender, DragEventArgs e)
        {
            if (IsIslandDropPoint(e))
            {
                e.Handled = true;
                return;
            }

            var payload = IslandLayoutDragPayload.FromData(e.Data);
            if (!string.IsNullOrWhiteSpace(payload?.ExistingInstanceId))
            {
                moduleDragLeaveTimer.Stop();
                ModuleHost.ShowRemovalPreview(payload.ExistingInstanceId);
            }
            else
            {
                ScheduleModuleDragPreviewClear(payload);
            }
            queuedModuleDragPayload = null;
            e.Handled = true;
        }

        private void ScheduleModuleDragPreviewClear(IslandLayoutDragPayload payload)
        {
            if (payload?.NewType.HasValue != true)
            {
                moduleDragLeaveTimer.Stop();
                ModuleHost.ClearInsertionPreview();
                ClearModuleDragSizePreview(true);
                return;
            }

            // Resizing a layered WPF window can briefly synthesize DragLeave even while
            // the pointer is still over the island. Give DragOver one short interval to
            // cancel the clear so the preview cannot shrink and immediately expand again.
            moduleDragLeaveTimer.Stop();
            moduleDragLeaveTimer.Start();
        }

        private int FindModuleInsertionIndex(double pointerX, IslandLayoutDragPayload payload)
        {
            return ModuleHost.FindInsertionIndex(pointerX, payload);
        }

        private void QueueModuleDragPreview(IslandLayoutDragPayload payload, double pointerX)
        {
            queuedModuleDragPayload = payload;
            queuedModuleDragPointerX = pointerX;
            if (moduleDragPreviewQueued)
            {
                return;
            }

            moduleDragPreviewQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
            {
                moduleDragPreviewQueued = false;
                var latestPayload = queuedModuleDragPayload;
                if (latestPayload == null || !layoutEditing || layoutEditSession == null)
                {
                    return;
                }

                var index = FindModuleInsertionIndex(queuedModuleDragPointerX, latestPayload);
                var previewWidth = ModuleHost.GetDragPreviewWidth(latestPayload);
                ModuleHost.ShowInsertionPreview(index, previewWidth, latestPayload);
                PreviewModuleDragSize(latestPayload.NewType.HasValue ? previewWidth : 0);
            }));
        }

        private bool IsIslandDropPoint(DragEventArgs e)
        {
            var point = e.GetPosition(IslandShape);
            return IslandShape.InputHitTest(point) != null;
        }

        private static ILyricsClient CreateLyricsClient(IEnumerable<LyricsSourcePreference> sourcePriority, bool preferWordTiming)
        {
            var fallback = new CompositeLyricsClient(CreateLyricsSourceChain(sourcePriority).Select(CreateSingleLyricsClient).ToArray());
            return preferWordTiming
                ? (ILyricsClient)new WordTimedPreferredLyricsClient(
                    new ILyricsClient[] { new QQMusicLyricsClient(true), new NetEaseLyricsClient(true) },
                    fallback)
                : fallback;
        }

        private static bool IsWordTrackingRequested(OverlayPlacementSettings settings)
        {
            return settings != null && (settings.IslandWordTrackingEnabled || settings.LyricDockWordTrackingEnabled);
        }

        private static LyricsSourcePreference[] CreateLyricsSourceChain(IEnumerable<LyricsSourcePreference> sourcePriority)
        {
            var fallbackOrder = new[]
            {
                LyricsSourcePreference.LrcLib,
                LyricsSourcePreference.QQMusic,
                LyricsSourcePreference.NetEase
            };

            return (sourcePriority ?? Enumerable.Empty<LyricsSourcePreference>())
                .Where(source => source != LyricsSourcePreference.Automatic && fallbackOrder.Contains(source))
                .Concat(fallbackOrder)
                .Distinct()
                .ToArray();
        }

        private static ILyricsClient CreateSingleLyricsClient(LyricsSourcePreference source)
        {
            switch (source)
            {
                case LyricsSourcePreference.LrcLib:
                    return new LrcLibClient();
                case LyricsSourcePreference.QQMusic:
                    return new QQMusicLyricsClient();
                case LyricsSourcePreference.NetEase:
                    return new NetEaseLyricsClient();
                default:
                    return new LrcLibClient();
            }
        }

        private static long GetCacheLimitBytes(OverlayPlacementSettings settings)
        {
            var megabytes = settings?.CacheLimitMegabytes ?? LyricsCache.DefaultMaxMegabytes;
            return megabytes * 1024L * 1024L;
        }

        private OverlayPlacementSettings CreateSettingsFromPlacement(OverlayPlacement placement)
        {
            var clone = placementSettings.DeepClone();
            clone.ScreenName = placement.ScreenName;
            clone.Edge = placement.Edge;
            clone.OffsetRatio = placement.OffsetRatio;
            return clone;
        }

        private static byte GetOpacityAlpha(int transparencyPercent)
        {
            var normalized = Math.Max(0, Math.Min(100, transparencyPercent));
            return (byte)Math.Round(255 * (100 - normalized) / 100.0);
        }

        private async Task StartTutorialAsync()
        {
            await tutorialStartGate.WaitAsync();
            try
            {
                await StopTutorialAsync(false, false);

                tutorialCancellation = new CancellationTokenSource();
                tutorialFlow.Start();
                RegisterTutorialEscapeHotkey();
                tutorialHoverSuppressed = true;
                startupHintTimer?.Stop();
                HideHoverTransparency();
                tutorialLayoutOverride = CreateTutorialProfile(IslandModuleType.Lyrics);
                SetTutorialText("即将开始教学模式", "单击LyricHover继续");
                ApplyInteractionState(IslandInteractionState.Expanded, true);
                RenderCurrentModuleState();
                ShowIsland();

                tutorialMaskWindow = new TutorialMaskWindow();
                tutorialMaskWindow.Show();
                tutorialExitWindow = CreateTutorialActionWindow(
                    "退出教学模式", Color.FromRgb(75, 85, 99), true,
                    () => _ = StopTutorialAsync(true, true));
                tutorialExitWindow.Show();
                BringTutorialSurfacesForward();
                await Task.WhenAll(
                    tutorialMaskWindow.FadeInAsync(TimeSpan.FromMilliseconds(500)),
                    tutorialExitWindow.FadeInAsync(TimeSpan.FromMilliseconds(500)));
            }
            finally
            {
                tutorialStartGate.Release();
            }
        }

        private void OnTutorialSettingsOpened()
        {
            var purpose = tutorialFlow.SettingsOpened();
            if (purpose == TutorialSettingsOpenPurpose.FirstSettings)
            {
                _ = RunTutorialBasicsAsync(tutorialCancellation?.Token ?? CancellationToken.None);
            }
            else if (purpose == TutorialSettingsOpenPurpose.CustomModules)
            {
                SetTutorialText("请点击左侧“模块布局”", string.Empty);
            }
        }

        private void OnTutorialSettingsSectionChanged(string section)
        {
            if (string.Equals(section, "Layout", StringComparison.Ordinal) && tutorialFlow.LayoutPageSelected())
            {
                settingsWindow?.PulseLayoutEditSettingsHighlight();
                _ = RunTutorialCustomizationIntroAsync(tutorialCancellation?.Token ?? CancellationToken.None);
            }
        }

        private async Task RunTutorialBasicsAsync(CancellationToken cancellationToken)
        {
            try
            {
                SetTutorialText("真棒！", string.Empty);
                await DelayTutorialAsync(1100, cancellationToken);
                SetTutorialText("拖动LyricHover可左右移动", "在“设置-位置”里也可以调整位置");
                await FadeOutSettingsWindowAsync(TimeSpan.FromSeconds(1));
                await DelayTutorialAsync(2600, cancellationToken);

                SetTutorialText("接下来演示鼠标避让", "请把鼠标移动到岛上");
                await DelayTutorialAsync(1000, cancellationToken);
                tutorialHoverSuppressed = false;
                UpdateHoverProximity();
                tutorialHoverEnteredCompletion = new TaskCompletionSource<bool>();
                await WaitForTutorialHoverAsync(cancellationToken);
                await DelayTutorialAsync(900, cancellationToken);

                SetTutorialText("该功能可方便看到岛下内容", "无需频繁拖动LyricHover，助你高效工作");
                await DelayTutorialAsync(3200, cancellationToken);
                SetTutorialText("可以透过岛直接左键点击控制岛下内容", string.Empty);
                await DelayTutorialAsync(3000, cancellationToken);

                tutorialLayoutOverride = CreateTutorialProfile(IslandModuleType.Lyrics, IslandModuleType.Divider, IslandModuleType.PlaybackControls);
                ApplyInteractionState(IslandInteractionState.Expanded, true);
                await ModuleHost.AnimateModulesInAsync(
                    new[] { tutorialDividerModuleId, tutorialControlsModuleId },
                    260,
                    120,
                    cancellationToken);
                SetTutorialText("新版本增加了音乐控制功能", string.Empty);
                await DelayTutorialAsync(2200, cancellationToken);

                tutorialFlow.BeginControlClickPractice();
                SetTutorialText("按下" + GetTemporaryInteractionGesture() + "可暂时关闭鼠标避让来点击控制按钮", "来试试看！");
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                tutorialHoverEnteredCompletion = null;
            }
        }

        private async Task ContinueTutorialAfterControlAsync(CancellationToken cancellationToken)
        {
            try
            {
                SetTutorialText("快捷键可在设置中修改", string.Empty);
                await DelayTutorialAsync(1800, cancellationToken);
                await ModuleHost.AnimateModulesOutAsync(
                    new[] { tutorialControlsModuleId, tutorialDividerModuleId },
                    260,
                    120,
                    cancellationToken);
                tutorialLayoutOverride = CreateTutorialProfile(IslandModuleType.Lyrics);
                ApplyInteractionState(IslandInteractionState.Expanded, true);

                placementSettings.IslandLayouts = placementSettings.IslandLayouts ?? IslandLayoutDefaults.Create();
                placementSettings.IslandLayouts.Mode = IslandLayoutMode.HorizontalBlocks;
                tutorialLayoutOverride = null;
                tutorialFlow.RequestCustomSettings();
                SetTutorialText("现在我们来体验自定义模块", "现在右键岛打开设置");
                ApplyInteractionState(IslandInteractionState.Expanded, true);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task RunTutorialCustomizationIntroAsync(CancellationToken cancellationToken)
        {
            try
            {
                SetTutorialText("您可以直接拖动“自定义模块”部分的内容到岛里", "进行自定义布局");
                await DelayTutorialAsync(3500, cancellationToken);
                SetTutorialText("所有模块可直接鼠标拖入岛添加、拖动排序、拖出岛删除", "同一模块可拖入多个");
                await DelayTutorialAsync(4600, cancellationToken);
                SetTutorialText("来拖动试试看吧", string.Empty);

                tutorialNextWindow?.Close();
                tutorialNextWindow = CreateTutorialActionWindow(
                    "下一步", Color.FromRgb(22, 119, 255), false,
                    () => _ = CompleteTutorialCustomizationAsync());
                tutorialNextWindow.Show();
                BringTutorialSurfacesForward();
                await tutorialNextWindow.PulseInAsync(TimeSpan.FromMilliseconds(820));
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task CompleteTutorialCustomizationAsync()
        {
            if (!tutorialFlow.CompleteCustomization())
            {
                return;
            }

            tutorialNextWindow?.Close();
            tutorialNextWindow = null;
            settingsWindow?.ApplyPendingChangesForTutorial();
            tutorialLayoutOverride = null;
            await RunTutorialLayoutDemoAsync(tutorialCancellation?.Token ?? CancellationToken.None);
        }

        private async Task RunTutorialLayoutDemoAsync(CancellationToken cancellationToken)
        {
            try
            {
                var layouts = placementSettings.IslandLayouts ?? IslandLayoutDefaults.Create();
                tutorialLayoutOverride = layouts.Horizontal;
                ApplyInteractionState(IslandInteractionState.Expanded, true);
                SetTutorialText("现在我们来看看两种布局模式", string.Empty);
                await DelayTutorialAsync(2400, cancellationToken);
                SetTutorialText("水平积木", string.Empty);
                await DelayTutorialAsync(1700, cancellationToken);
                SetTutorialText("你设置的布局一字排开，信息一眼可见", string.Empty);
                await DelayTutorialAsync(3000, cancellationToken);
                SetTutorialText("刚刚你设置的模块布局已经保存在了水平积木", string.Empty);
                await DelayTutorialAsync(3000, cancellationToken);

                // Keep the user's current horizontal layout visible while explaining the
                // alternate hold-to-expand behavior; the tutorial should not switch modes.
                SetTutorialText("自动折叠模式", "按住 " + GetTemporaryInteractionGesture() + " 即时展开，松开后自动折叠");
                await DelayTutorialAsync(1800, cancellationToken);
                SetTutorialText("平时保持紧凑，只显示核心模块", string.Empty);
                await DelayTutorialAsync(2500, cancellationToken);
                SetTutorialText("按住 " + GetTemporaryInteractionGesture() + " 后显示你的完整模块布局", "与水平积木布局独立");
                await DelayTutorialAsync(3500, cancellationToken);
                SetTutorialText("🎉教学模式已结束！快去体验吧！！", string.Empty);
                await DelayTutorialAsync(2300, cancellationToken);
                tutorialFlow.Complete();
                await StopTutorialAsync(true, true);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private Task StopTutorialAsync(bool fadeMask, bool refresh)
        {
            if (tutorialStopping)
            {
                return tutorialStopTask;
            }

            tutorialStopping = true;
            tutorialStopTask = StopTutorialCoreAsync(fadeMask, refresh);
            return tutorialStopTask;
        }

        private async Task StopTutorialCoreAsync(bool fadeMask, bool refresh)
        {
            try
            {
                var cancellation = tutorialCancellation;
                tutorialCancellation = null;
                cancellation?.Cancel();
                hotkeyService?.Unregister(TutorialEscapeHotkeyId);
                if (fadeMask)
                {
                    var fadeDuration = TimeSpan.FromSeconds(1);
                    await Task.WhenAll(
                        tutorialMaskWindow?.FadeOutAsync(fadeDuration) ?? Task.CompletedTask,
                        tutorialExitWindow?.FadeOutAsync(fadeDuration) ?? Task.CompletedTask,
                        tutorialNextWindow?.FadeOutAsync(fadeDuration) ?? Task.CompletedTask);
                }

                CloseTutorialWindows();
                tutorialFlow.Exit();
                tutorialLayoutOverride = null;
                tutorialPrimaryText = string.Empty;
                tutorialSecondaryText = string.Empty;
                tutorialAccentText = string.Empty;
                tutorialHoverSuppressed = false;
                tutorialHoverEnteredCompletion = null;
                ApplyInteractionState(interactionController.GetState(GetInteractionClock()), true);
                RenderCurrentModuleState();
                if (refresh && IsLoaded)
                {
                    await RefreshAsync();
                }
            }
            finally
            {
                tutorialStopping = false;
            }
        }

        private void CloseTutorialWindows()
        {
            tutorialNextWindow?.Close();
            tutorialExitWindow?.Close();
            tutorialMaskWindow?.Close();
            tutorialNextWindow = null;
            tutorialExitWindow = null;
            tutorialMaskWindow = null;
        }

        private TutorialActionWindow CreateTutorialActionWindow(string text, Color color, bool topRight, Action clicked)
        {
            var window = new TutorialActionWindow(text, color, clicked, () => TryExitTutorial(), !topRight);
            var screen = ResolveScreen();
            window.Left = screen.WorkLeft + screen.WorkWidth - window.Width - 24;
            window.Top = topRight ? screen.WorkTop + 24 : screen.WorkTop + (screen.WorkHeight - window.Height) / 2;
            return window;
        }

        private void BringTutorialSurfacesForward()
        {
            if (!tutorialFlow.IsActive)
            {
                return;
            }

            Topmost = false;
            Topmost = true;
            tutorialExitWindow?.BringForward();
            tutorialNextWindow?.BringForward();
        }

        private async Task FadeOutSettingsWindowAsync(TimeSpan duration)
        {
            var window = settingsWindow;
            if (window == null)
            {
                return;
            }

            var completion = new TaskCompletionSource<bool>();
            var animation = new DoubleAnimation(0, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            animation.Completed += (sender, args) => completion.TrySetResult(true);
            window.BeginAnimation(OpacityProperty, animation);
            await completion.Task;
            if (ReferenceEquals(settingsWindow, window))
            {
                window.Close();
            }
        }

        private async Task WaitForTutorialHoverAsync(CancellationToken cancellationToken)
        {
            var hoverTask = tutorialHoverEnteredCompletion?.Task ?? Task.CompletedTask;
            var cancellationTask = Task.Delay(Timeout.Infinite, cancellationToken);
            var completed = await Task.WhenAny(hoverTask, cancellationTask);
            if (completed == cancellationTask)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        private static Task DelayTutorialAsync(int milliseconds, CancellationToken cancellationToken) => Task.Delay(milliseconds, cancellationToken);

        private void SetTutorialText(string primary, string secondary, string accent = "")
        {
            tutorialPrimaryText = primary ?? string.Empty;
            tutorialSecondaryText = secondary ?? string.Empty;
            tutorialAccentText = accent ?? string.Empty;
            currentLineDuration = TimeSpan.FromSeconds(5);
            RenderCurrentModuleState();
        }

        private bool TryExitTutorial()
        {
            if (!tutorialFlow.IsActive)
            {
                return false;
            }

            _ = StopTutorialAsync(true, true);
            return true;
        }

        private IslandLayoutProfile EnsureTutorialLyricsVisible(IslandLayoutProfile profile)
        {
            return tutorialFlow.IsActive ? EnsureProfileHasLyrics(profile) : profile;
        }

        private IslandLayoutProfile EnsureProfileHasLyrics(IslandLayoutProfile profile)
        {
            if (profile?.Modules?.Any(module => module != null && module.Type == IslandModuleType.Lyrics) == true)
            {
                return profile;
            }

            var clone = CloneProfile(profile);
            clone.Modules.Insert(0, CreateTutorialModule(IslandModuleType.Lyrics));
            return clone;
        }

        private IslandLayoutProfile CreateTutorialProfile(params IslandModuleType[] types)
        {
            return new IslandLayoutProfile { Modules = types.Select(CreateTutorialModule).ToList() };
        }

        private IslandModuleInstance CreateTutorialModule(IslandModuleType type)
        {
            return new IslandModuleInstance(type)
            {
                Id = type == IslandModuleType.Lyrics
                    ? tutorialLyricsModuleId
                    : type == IslandModuleType.Divider
                        ? tutorialDividerModuleId
                        : type == IslandModuleType.PlaybackControls
                            ? tutorialControlsModuleId
                            : Guid.NewGuid().ToString("N"),
                LyricsWidth = type == IslandModuleType.Lyrics ? 680 : IslandModuleInstance.DefaultLyricsWidth,
                DividerOpacity = 0.32,
                MarginBefore = type == IslandModuleType.Divider ? 6 : 4,
                MarginAfter = type == IslandModuleType.Divider ? 6 : 4
            };
        }

        private static IslandLayoutProfile CloneProfile(IslandLayoutProfile profile)
        {
            return new IslandLayoutProfile
            {
                Modules = (profile?.Modules ?? new System.Collections.Generic.List<IslandModuleInstance>())
                    .Where(module => module != null)
                    .Select(module => new IslandModuleInstance(module.Type)
                    {
                        Id = module.Id,
                        LyricsWidth = module.LyricsWidth,
                        DividerOpacity = module.DividerOpacity,
                        MarginBefore = module.MarginBefore,
                        MarginAfter = module.MarginAfter
                    }).ToList()
            };
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            if (IsInteractiveMouseSource(source))
            {
                return;
            }

            if (IsTemporaryInteractionHeld() &&
                ModuleHost.IsMouseSourceOfType(source, IslandModuleType.Lyrics))
            {
                RefreshCurrentTrackLyrics(true);
                e.Handled = true;
                return;
            }

            if (settingsWindow != null)
            {
                return;
            }

            if (layoutEditing && IsModuleHostMouseSource(source))
            {
                return;
            }

            BeginPotentialHorizontalDrag(e);
            e.Handled = true;
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            tutorialHoverEnteredCompletion?.TrySetResult(true);
            if (islandVisible)
            {
                if (placementSettings.HoverAvoidanceMode == HoverAvoidanceMode.EdgeRetreat)
                {
                    UpdateHoverProximity();
                }
                else if (IsInteractiveMouseSource(e.OriginalSource as DependencyObject))
                {
                    HideHoverTransparency();
                }
                else
                {
                    ShowHoverTransparency(e.GetPosition(IslandShell));
                }
            }

            if (horizontalDragPending && !horizontalDragActive)
            {
                if (e.LeftButton != MouseButtonState.Pressed)
                {
                    FinishHorizontalDrag();
                    return;
                }

                var pointer = GetPointerScreenPoint(e.GetPosition(this));
                if (GetDragDistance(pointer, horizontalDragStartScreenPoint) < DragStartThreshold)
                {
                    e.Handled = true;
                    return;
                }

                ClearPositionAnimation();
                horizontalDragActive = true;
            }

            if (!horizontalDragActive)
            {
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                FinishHorizontalDrag();
                return;
            }

            MoveOverlayToPointer(e);
            e.Handled = true;
        }

        private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (IsInteractiveMouseSource(e.OriginalSource as DependencyObject))
            {
                FinishHorizontalDrag();
                return;
            }

            var shouldForwardClick = horizontalDragPending && !horizontalDragActive && ShouldForwardLeftClickThrough();
            var shouldHandleIslandClick = horizontalDragPending && !horizontalDragActive;
            var shouldContinueTutorial = shouldHandleIslandClick && tutorialFlow.Step == TutorialStep.AwaitingIslandClick;
            FinishHorizontalDrag();
            if (shouldContinueTutorial && tutorialFlow.ContinueFromIslandClick())
            {
                SetTutorialText("请右键LyricHover打开设置", "从菜单中选择“偏好设置”");
                e.Handled = true;
                return;
            }

            if (shouldForwardClick)
            {
                ForwardClickThroughToUnderlyingWindow();
            }

            e.Handled = true;
        }

        private static bool IsInteractiveMouseSource(DependencyObject source)
        {
            while (source != null)
            {
                if (source is Button)
                {
                    return true;
                }

                source = GetMouseSourceParent(source);
            }

            return false;
        }

        private bool IsModuleHostMouseSource(DependencyObject source)
        {
            while (source != null)
            {
                if (ReferenceEquals(source, ModuleHost))
                {
                    return true;
                }

                source = GetMouseSourceParent(source);
            }

            return false;
        }

        private static DependencyObject GetMouseSourceParent(DependencyObject source)
        {
            if (source is ContentElement contentElement)
            {
                var contentParent = ContentOperations.GetParent(contentElement);
                if (contentParent != null)
                {
                    return contentParent;
                }
            }

            if (source is Visual || source is Visual3D)
            {
                var visualParent = VisualTreeHelper.GetParent(source);
                if (visualParent != null)
                {
                    return visualParent;
                }
            }

            return LogicalTreeHelper.GetParent(source);
        }

        private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            Focus();
            OpenPlacementSettingsWindow();
            e.Handled = true;
        }

        private void Window_MouseEnter(object sender, MouseEventArgs e)
        {
            tutorialHoverEnteredCompletion?.TrySetResult(true);
            interactionController.PointerEntered(GetInteractionClock());
            UpdateInteractionStateLayout();
            if (islandVisible)
            {
                if (placementSettings.HoverAvoidanceMode == HoverAvoidanceMode.EdgeRetreat)
                {
                    UpdateHoverProximity();
                }
                else
                {
                    ShowHoverTransparency(e.GetPosition(IslandShell));
                }
            }
        }

        private void Window_MouseLeave(object sender, MouseEventArgs e)
        {
            interactionController.PointerLeft(GetInteractionClock());
            UpdateInteractionStateLayout();
            UpdateHoverProximity();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && TryExitTutorial())
            {
                e.Handled = true;
                return;
            }

            if (IsTemporaryInteractionHeld())
            {
                ModuleHost.SetPlaybackInteractionEnabled(true);
                HideHoverTransparency();
                e.Handled = true;
                return;
            }

        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            ModuleHost.SetPlaybackInteractionEnabled(IsTemporaryInteractionHeld());
            UpdateHoverProximity();
        }
    }
}


