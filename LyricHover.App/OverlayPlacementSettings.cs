using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using LyricHover.Core;
using LyricHover.Core.Layout;
using LyricHover.App.LyricDock;
using LyricHover.App.Fullscreen;

namespace LyricHover.App
{
    public enum HoverAvoidanceMode
    {
        SoftAura = 0,
        EdgeRetreat = 1
    }

    public sealed class OverlayPlacementSettings
    {
        public const int MinCacheLimitMegabytes = 1;
        public const int MaxCacheLimitMegabytes = 1024;
        public const int MinHoverAuraSize = 40;
        public const int MaxHoverAuraSize = 220;
        public const int MinHoverDetectionRange = 60;
        public const int MaxHoverDetectionRange = 640;
        public const double MinHoverAuraAspectRatio = 0.8;
        public const double MaxHoverAuraAspectRatio = 2.0;
        public const int MinHoverTransparencyPercent = 0;
        public const int MaxHoverTransparencyPercent = 100;
        public const int DefaultHoverAuraSize = 86;
        public const int DefaultHoverDetectionRange = 60;
        public const double DefaultHoverAuraAspectRatio = 1.27;
        public const int DefaultHoverSpectrumMidPosition = 56;
        public const int DefaultHoverSpectrumCenterTransparency = 98;
        public const int DefaultHoverSpectrumMidTransparency = 97;
        public const int DefaultHoverSpectrumEdgeTransparency = 0;
        public const bool DefaultPassThroughOnHover = true;
        public const int MinAutoRetractSeconds = 1;
        public const int MinNoPlaybackAutoRetractSeconds = 0;
        public const int MaxAutoRetractSeconds = 300;

        public const double DefaultIslandLyricsFontSize = 17.1;
        public const double LegacyIslandLyricsFontSize = 15;
        public const double DefaultIslandFontScale = 1;
        public const string DefaultChineseFontFamily = "Microsoft YaHei UI";
        public const string DefaultEnglishFontFamily = "Segoe UI";
        public const double DefaultIslandConcaveRadius = 26.1;
        public const double DefaultIslandConvexRadius = 18.5;
        public const double DefaultIslandConvexContentEdgeDistance = 9;
        public const double MaxIslandConvexContentEdgeDistance = 48;

        public const double DefaultLyricDockLyricsFontSize = 13;
        public const double MinLyricDockLyricsFontSize = 8;
        public const double MaxLyricDockLyricsFontSize = 18;

        public const double DefaultFullscreenPrimaryFontSize = 60;
        public const double DefaultFullscreenTranslationFontSize = 32;
        public const double DefaultFullscreenLineHeightRatio = 1.26;

        public int SchemaVersion { get; set; } = 11;

        public IslandLayoutSettings IslandLayouts { get; set; } = IslandLayoutDefaults.Create();

        public string ScreenName { get; set; }

        public OverlayDockEdge Edge { get; set; } = OverlayDockEdge.Top;

        public double OffsetRatio { get; set; } = 0.5;

        public int CacheLimitMegabytes { get; set; } = LyricsCache.DefaultMaxMegabytes;

        public int HoverAuraSize { get; set; } = DefaultHoverAuraSize;

        public int HoverDetectionRange { get; set; } = DefaultHoverDetectionRange;

        public double HoverAuraAspectRatio { get; set; } = DefaultHoverAuraAspectRatio;

        public int HoverTransparencyPercent { get; set; } = DefaultHoverSpectrumCenterTransparency;

        public List<HoverSpectrumStop> HoverSpectrumStops { get; set; } = CreateDefaultHoverSpectrumStops();

        public bool PassThroughOnHover { get; set; } = DefaultPassThroughOnHover;

        public HoverAvoidanceMode HoverAvoidanceMode { get; set; } = HoverAvoidanceMode.SoftAura;

        public SettingsThemePreference SettingsTheme { get; set; } = SettingsThemePreference.System;

        public AppLanguagePreference Language { get; set; } = AppLanguagePreference.System;

        // Kept for backwards compatibility with existing settings files. New code
        // uses LyricsSourcePriority and keeps this value synchronized to its first item.
        public LyricsSourcePreference LyricsSource { get; set; } = LyricsSourcePreference.LrcLib;

        public List<LyricsSourcePreference> LyricsSourcePriority { get; set; } = CreateDefaultLyricsSourcePriority();

        public List<string> PlayerPriority { get; set; } = new List<string>();

        public bool AutoSelectPlayer { get; set; } = true;

        public bool UseMultiLineDisplay { get; set; } = true;

        public bool ShowTranslation { get; set; } = true;

        public bool? TraditionalChineseLyricsOverride { get; set; }

        public bool ShouldUseTraditionalChineseLyrics() => TraditionalChineseLyricsOverride ??
            (UiLanguageService.Resolve(AppLanguagePreference.System) == AppLanguagePreference.TraditionalChinese);

        public bool IslandWordTrackingEnabled { get; set; } = true;

        public string IslandChineseFontFamily { get; set; } = DefaultChineseFontFamily;

        public string IslandEnglishFontFamily { get; set; } = DefaultEnglishFontFamily;

        public double IslandLyricsFontSize { get; set; } = DefaultIslandLyricsFontSize;

        public double IslandFontScale { get; set; } = DefaultIslandFontScale;

        public double IslandConcaveRadius { get; set; } = DefaultIslandConcaveRadius;

        public double IslandConvexRadius { get; set; } = DefaultIslandConvexRadius;

        public double IslandConvexScreenEdgeDistance { get; set; }

        public double IslandConvexContentEdgeDistance { get; set; } = DefaultIslandConvexContentEdgeDistance;

        public bool IslandTopCornersConvex { get; set; }

        public bool IslandEnabled { get; set; } = true;

        public bool HideIslandInFullscreen { get; set; }

        public bool LyricDockEnabled { get; set; }

        public bool LyricDockUseMultiLineDisplay { get; set; } = true;

        public bool LyricDockShowTranslation { get; set; } = true;

        public bool LyricDockWordTrackingEnabled { get; set; } = true;

        public string LyricDockChineseFontFamily { get; set; } = DefaultChineseFontFamily;

        public string LyricDockEnglishFontFamily { get; set; } = DefaultEnglishFontFamily;

        public double LyricDockLyricsFontSize { get; set; } = DefaultLyricDockLyricsFontSize;

        public bool FullscreenShowTranslation { get; set; } = true;
        public string FullscreenPrimaryChineseFontFamily { get; set; } = DefaultChineseFontFamily;
        public string FullscreenPrimaryEnglishFontFamily { get; set; } = DefaultEnglishFontFamily;
        public string FullscreenTranslationChineseFontFamily { get; set; } = DefaultChineseFontFamily;
        public string FullscreenTranslationEnglishFontFamily { get; set; } = DefaultEnglishFontFamily;
        public double FullscreenPrimaryFontSize { get; set; } = DefaultFullscreenPrimaryFontSize;
        public double FullscreenTranslationFontSize { get; set; } = DefaultFullscreenTranslationFontSize;
        public int FullscreenPrimaryFontWeight { get; set; } = 600;
        public int FullscreenTranslationFontWeight { get; set; } = 400;
        public double FullscreenLineHeightRatio { get; set; } = DefaultFullscreenLineHeightRatio;
        public FullscreenMotionMode FullscreenMotionMode { get; set; } = FullscreenMotionMode.Ambient;
        public FullscreenMotionIntensity FullscreenMotionIntensity { get; set; } = FullscreenMotionIntensity.Medium;
        public FullscreenRenderQuality FullscreenRenderQuality { get; set; } = FullscreenRenderQuality.High60Fps;
        public bool FullscreenReduceMotion { get; set; }
        public bool FullscreenSongEasterEggsEnabled { get; set; } = true;
        public bool? FullscreenSuperEasterEggsEnabled { get; set; }
        public bool FullscreenStageEdgeLights { get; set; }
        public StageEdgeLightSettings FullscreenStageEdgeLightOptions { get; set; } = new StageEdgeLightSettings();

        public bool EnablePowerSavingMode { get; set; }

        public LyricDockAlignment LyricDockAlignment { get; set; } = global::LyricHover.App.LyricDock.LyricDockAlignment.Center;

        public HotkeySettings LyricOffsetHotkeys { get; set; } = HotkeySettings.CreateDefault();

        // Retained for settings-file compatibility. Runtime lyric offset is per-track and
        // always starts at zero; older builds persisted an implicit +800ms compensation.
        public int DefaultLyricOffsetMilliseconds { get; set; }

        public int NoPlaybackAutoRetractSeconds { get; set; } = 6;

        public int ExpandedAutoCollapseSeconds { get; set; } = 5;

        public string LockedSourceAppUserModelId { get; set; } = string.Empty;

        public bool HasSeenTutorial { get; set; }

        public OverlayPlacement ToPlacement()
        {
            return new OverlayPlacement(ScreenName ?? string.Empty, NormalizeEdge(Edge), OffsetRatio);
        }

        public OverlayPlacementSettings DeepClone()
        {
            var json = JsonSerializer.Serialize(this);
            return JsonSerializer.Deserialize<OverlayPlacementSettings>(json)
                ?? new OverlayPlacementSettings();
        }

        public bool ResetTypographyToDefaults()
        {
            var changed =
                !string.Equals(IslandChineseFontFamily, DefaultChineseFontFamily, StringComparison.Ordinal) ||
                !string.Equals(IslandEnglishFontFamily, DefaultEnglishFontFamily, StringComparison.Ordinal) ||
                Math.Abs(IslandFontScale - DefaultIslandFontScale) > 0.0001 ||
                Math.Abs(IslandLyricsFontSize - DefaultIslandLyricsFontSize) > 0.0001 ||
                !string.Equals(LyricDockChineseFontFamily, DefaultChineseFontFamily, StringComparison.Ordinal) ||
                !string.Equals(LyricDockEnglishFontFamily, DefaultEnglishFontFamily, StringComparison.Ordinal) ||
                Math.Abs(LyricDockLyricsFontSize - DefaultLyricDockLyricsFontSize) > 0.0001;

            IslandChineseFontFamily = DefaultChineseFontFamily;
            IslandEnglishFontFamily = DefaultEnglishFontFamily;
            IslandFontScale = DefaultIslandFontScale;
            IslandLyricsFontSize = DefaultIslandLyricsFontSize;
            LyricDockChineseFontFamily = DefaultChineseFontFamily;
            LyricDockEnglishFontFamily = DefaultEnglishFontFamily;
            LyricDockLyricsFontSize = DefaultLyricDockLyricsFontSize;
            return changed;
        }

        public bool ResetProCustomizationToDefaults()
        {
            var changed = ResetTypographyToDefaults();
            if (IslandTopCornersConvex)
            {
                IslandTopCornersConvex = false;
                changed = true;
            }

            return changed;
        }

        public void Normalize()
        {
            (FullscreenStageEdgeLightOptions ??= new StageEdgeLightSettings()).Normalize();
            var originalSchemaVersion = SchemaVersion;
            if (originalSchemaVersion < 4)
            {
                LyricsSourcePriority = CreateDefaultLyricsSourcePriority(LyricsSource);
                PlayerPriority = string.IsNullOrWhiteSpace(LockedSourceAppUserModelId)
                    ? new List<string>()
                    : new List<string> { LockedSourceAppUserModelId };
                AutoSelectPlayer = string.IsNullOrWhiteSpace(LockedSourceAppUserModelId);
                SchemaVersion = 4;
            }
            if (SchemaVersion < 2 || IslandLayouts == null)
            {
                IslandLayouts = IslandLayoutDefaults.Create();
            }

            if (originalSchemaVersion < 7)
            {
                IslandFontScale = NormalizeRange(
                    IslandLyricsFontSize / DefaultIslandLyricsFontSize,
                    0.5,
                    3.0,
                    DefaultIslandFontScale);
            }
            else if (originalSchemaVersion < 8)
            {
                IslandFontScale = NormalizeRange(
                    IslandFontScale * LegacyIslandLyricsFontSize / DefaultIslandLyricsFontSize,
                    0.5,
                    3.0,
                    DefaultIslandFontScale);
            }

            IslandLayouts.Normalize();
            IslandChineseFontFamily = string.IsNullOrWhiteSpace(IslandChineseFontFamily) ? DefaultChineseFontFamily : IslandChineseFontFamily.Trim();
            IslandEnglishFontFamily = string.IsNullOrWhiteSpace(IslandEnglishFontFamily) ? DefaultEnglishFontFamily : IslandEnglishFontFamily.Trim();
            IslandFontScale = NormalizeRange(IslandFontScale, 0.5, 3.0, DefaultIslandFontScale);
            IslandLyricsFontSize = NormalizeRange(
                DefaultIslandLyricsFontSize * IslandFontScale,
                10,
                48,
                DefaultIslandLyricsFontSize);
            IslandConcaveRadius = NormalizeRange(IslandConcaveRadius, 0, 120, DefaultIslandConcaveRadius);
            IslandConvexRadius = NormalizeRange(IslandConvexRadius, 0, 120, DefaultIslandConvexRadius);
            IslandConvexScreenEdgeDistance = NormalizeRange(IslandConvexScreenEdgeDistance, 0, 120, 0);
            IslandConvexContentEdgeDistance = NormalizeRange(
                IslandConvexContentEdgeDistance,
                0,
                MaxIslandConvexContentEdgeDistance,
                DefaultIslandConvexContentEdgeDistance);
            LyricDockChineseFontFamily = string.IsNullOrWhiteSpace(LyricDockChineseFontFamily) ? DefaultChineseFontFamily : LyricDockChineseFontFamily.Trim();
            LyricDockEnglishFontFamily = string.IsNullOrWhiteSpace(LyricDockEnglishFontFamily) ? DefaultEnglishFontFamily : LyricDockEnglishFontFamily.Trim();
            LyricDockLyricsFontSize = NormalizeRange(
                LyricDockLyricsFontSize,
                MinLyricDockLyricsFontSize,
                MaxLyricDockLyricsFontSize,
                DefaultLyricDockLyricsFontSize);
            FullscreenPrimaryChineseFontFamily = NormalizeFontName(FullscreenPrimaryChineseFontFamily, DefaultChineseFontFamily);
            FullscreenPrimaryEnglishFontFamily = NormalizeFontName(FullscreenPrimaryEnglishFontFamily, DefaultEnglishFontFamily);
            FullscreenTranslationChineseFontFamily = NormalizeFontName(FullscreenTranslationChineseFontFamily, DefaultChineseFontFamily);
            FullscreenTranslationEnglishFontFamily = NormalizeFontName(FullscreenTranslationEnglishFontFamily, DefaultEnglishFontFamily);
            FullscreenPrimaryFontSize = NormalizeRange(FullscreenPrimaryFontSize, 32, 96, DefaultFullscreenPrimaryFontSize);
            FullscreenTranslationFontSize = NormalizeRange(FullscreenTranslationFontSize, 16, 56, DefaultFullscreenTranslationFontSize);
            FullscreenPrimaryFontWeight = Math.Max(300, Math.Min(800, FullscreenPrimaryFontWeight));
            FullscreenTranslationFontWeight = Math.Max(300, Math.Min(700, FullscreenTranslationFontWeight));
            FullscreenLineHeightRatio = NormalizeRange(FullscreenLineHeightRatio, 1.1, 1.6, DefaultFullscreenLineHeightRatio);
            if (!Enum.IsDefined(typeof(FullscreenMotionMode), FullscreenMotionMode)) FullscreenMotionMode = FullscreenMotionMode.Ambient;
            if (!Enum.IsDefined(typeof(FullscreenMotionIntensity), FullscreenMotionIntensity)) FullscreenMotionIntensity = FullscreenMotionIntensity.Medium;
            if (!Enum.IsDefined(typeof(FullscreenRenderQuality), FullscreenRenderQuality)) FullscreenRenderQuality = FullscreenRenderQuality.High60Fps;
            Edge = NormalizeEdge(Edge);
            LockedSourceAppUserModelId = LockedSourceAppUserModelId ?? string.Empty;
            LyricOffsetHotkeys = LyricOffsetHotkeys ?? HotkeySettings.CreateDefault();
            LyricOffsetHotkeys.Normalize();
            DefaultLyricOffsetMilliseconds = 0;
            NoPlaybackAutoRetractSeconds = Math.Max(
                MinNoPlaybackAutoRetractSeconds,
                Math.Min(MaxAutoRetractSeconds, NoPlaybackAutoRetractSeconds));
            ExpandedAutoCollapseSeconds = Math.Max(
                MinAutoRetractSeconds,
                Math.Min(MaxAutoRetractSeconds, ExpandedAutoCollapseSeconds));
            SchemaVersion = 11;
            OffsetRatio = Math.Max(0, Math.Min(1, OffsetRatio));
            CacheLimitMegabytes = Math.Max(MinCacheLimitMegabytes, Math.Min(MaxCacheLimitMegabytes, CacheLimitMegabytes));
            HoverAuraSize = Math.Max(MinHoverAuraSize, Math.Min(MaxHoverAuraSize, HoverAuraSize));
            HoverDetectionRange = Math.Max(MinHoverDetectionRange, Math.Min(MaxHoverDetectionRange, HoverDetectionRange));
            HoverAuraAspectRatio = Math.Max(MinHoverAuraAspectRatio, Math.Min(MaxHoverAuraAspectRatio, HoverAuraAspectRatio));
            HoverTransparencyPercent = Math.Max(MinHoverTransparencyPercent, Math.Min(MaxHoverTransparencyPercent, HoverTransparencyPercent));
            HoverSpectrumStops = NormalizeHoverSpectrumStops(HoverSpectrumStops, HoverTransparencyPercent);
            if (!Enum.IsDefined(typeof(HoverAvoidanceMode), HoverAvoidanceMode))
            {
                HoverAvoidanceMode = HoverAvoidanceMode.SoftAura;
            }
            LyricsSourcePriority = NormalizeLyricsSourcePriority(LyricsSourcePriority);
            LyricsSource = LyricsSourcePriority[0];
            PlayerPriority = NormalizePlayerPriority(PlayerPriority);
            LockedSourceAppUserModelId = AutoSelectPlayer || PlayerPriority.Count == 0
                ? string.Empty
                : PlayerPriority[0];

            if (!Enum.IsDefined(typeof(SettingsThemePreference), SettingsTheme))
            {
                SettingsTheme = SettingsThemePreference.System;
            }

            if (!Enum.IsDefined(typeof(AppLanguagePreference), Language))
            {
                Language = AppLanguagePreference.System;
            }

            if (!Enum.IsDefined(typeof(LyricDockAlignment), LyricDockAlignment))
            {
                LyricDockAlignment = global::LyricHover.App.LyricDock.LyricDockAlignment.Center;
            }

            if (ShowTranslation)
            {
                UseMultiLineDisplay = true;
            }

            if (LyricDockShowTranslation)
            {
                LyricDockUseMultiLineDisplay = true;
            }

            // At least one lyric surface must remain available.  This also repairs
            // legacy or externally edited settings files that disabled both surfaces.
            if (!IslandEnabled && !LyricDockEnabled)
            {
                IslandEnabled = true;
            }
        }

        private static double NormalizeRange(double value, double minimum, double maximum, double fallback)
        {
            return double.IsNaN(value) || double.IsInfinity(value)
                ? fallback
                : Math.Max(minimum, Math.Min(maximum, value));
        }

        private static string NormalizeFontName(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private static OverlayDockEdge NormalizeEdge(OverlayDockEdge edge)
        {
            return OverlayDockEdge.Top;
        }

        public static List<HoverSpectrumStop> CreateDefaultHoverSpectrumStops()
        {
            return new List<HoverSpectrumStop>
            {
                new HoverSpectrumStop { PositionPercent = 0, TransparencyPercent = DefaultHoverSpectrumCenterTransparency },
                new HoverSpectrumStop { PositionPercent = DefaultHoverSpectrumMidPosition, TransparencyPercent = DefaultHoverSpectrumMidTransparency },
                new HoverSpectrumStop { PositionPercent = 100, TransparencyPercent = DefaultHoverSpectrumEdgeTransparency }
            };
        }

        public static List<LyricsSourcePreference> CreateDefaultLyricsSourcePriority(LyricsSourcePreference preferred = LyricsSourcePreference.LrcLib)
        {
            var available = new[]
            {
                LyricsSourcePreference.LrcLib,
                LyricsSourcePreference.QQMusic,
                LyricsSourcePreference.NetEase
            };
            var first = available.Contains(preferred) ? preferred : LyricsSourcePreference.LrcLib;
            return new[] { first }.Concat(available.Where(source => source != first)).ToList();
        }

        private static List<LyricsSourcePreference> NormalizeLyricsSourcePriority(IEnumerable<LyricsSourcePreference> values)
        {
            var ordered = (values ?? Enumerable.Empty<LyricsSourcePreference>())
                .Where(value => value != LyricsSourcePreference.Automatic &&
                                Enum.IsDefined(typeof(LyricsSourcePreference), value))
                .Distinct()
                .ToList();
            foreach (var source in CreateDefaultLyricsSourcePriority())
            {
                if (!ordered.Contains(source)) ordered.Add(source);
            }
            return ordered;
        }

        private static List<string> NormalizePlayerPriority(IEnumerable<string> values)
        {
            return (values ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<HoverSpectrumStop> NormalizeHoverSpectrumStops(List<HoverSpectrumStop> stops, int fallbackTransparencyPercent)
        {
            if (stops == null || stops.Count < 3)
            {
                stops = CreateDefaultHoverSpectrumStops();
                stops[0].TransparencyPercent = Math.Max(MinHoverTransparencyPercent, Math.Min(MaxHoverTransparencyPercent, fallbackTransparencyPercent));
            }

            var normalized = stops
                .Where(stop => stop != null)
                .OrderBy(stop => stop.PositionPercent)
                .Take(3)
                .Select(stop => new HoverSpectrumStop
                {
                    PositionPercent = Math.Max(0, Math.Min(100, stop.PositionPercent)),
                    TransparencyPercent = Math.Max(MinHoverTransparencyPercent, Math.Min(MaxHoverTransparencyPercent, stop.TransparencyPercent))
                })
                .ToList();

            while (normalized.Count < 3)
            {
                normalized.Add(CreateDefaultHoverSpectrumStops()[normalized.Count]);
            }

            normalized[0].PositionPercent = 0;
            normalized[1].PositionPercent = Math.Max(5, Math.Min(95, normalized[1].PositionPercent));
            normalized[2].PositionPercent = 100;
            return normalized;
        }
    }

    public sealed class OverlaySettingsStore
    {
        private const double LegacyIslandConcaveRadius = 30;
        private const double LegacyIslandConvexRadius = 13.2;
        private readonly string path;

        public OverlaySettingsStore(string path)
        {
            this.path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public OverlayPlacementSettings Load()
        {
            if (!File.Exists(path)) return new OverlayPlacementSettings();

            OverlayPlacementSettings settings;
            try
            {
                var json = File.ReadAllText(path);
                using (var document = JsonDocument.Parse(json))
                {
                    settings = JsonSerializer.Deserialize<OverlayPlacementSettings>(json) ?? new OverlayPlacementSettings();
                    if (document.RootElement.ValueKind != JsonValueKind.Object) return settings;
                    // Older builds saved false even when the user never touched the switch.
                    if (!document.RootElement.TryGetProperty(nameof(OverlayPlacementSettings.TraditionalChineseLyricsOverride), out _) &&
                        document.RootElement.TryGetProperty("UseTraditionalChineseLyrics", out var legacyScript) &&
                        legacyScript.ValueKind == JsonValueKind.True)
                    {
                        settings.TraditionalChineseLyricsOverride = true;
                    }
                    if (!document.RootElement.TryGetProperty(nameof(OverlayPlacementSettings.IslandConcaveRadius), out _))
                        settings.IslandConcaveRadius = LegacyIslandConcaveRadius;
                    if (!document.RootElement.TryGetProperty(nameof(OverlayPlacementSettings.IslandConvexRadius), out _))
                        settings.IslandConvexRadius = LegacyIslandConvexRadius;
                }
            }
            catch
            {
                TryBackUpCorruptSettings();
                return new OverlayPlacementSettings();
            }

            try
            {
                var originalSchemaVersion = settings.SchemaVersion;
                var originalEdge = settings.Edge;
                var originalOffset = settings.OffsetRatio;
                var originalCacheLimit = settings.CacheLimitMegabytes;
                var originalHoverAuraSize = settings.HoverAuraSize;
                var originalHoverDetectionRange = settings.HoverDetectionRange;
                var originalHoverAuraAspectRatio = settings.HoverAuraAspectRatio;
                var originalHoverTransparency = settings.HoverTransparencyPercent;
                var originalHoverSpectrum = SerializeHoverSpectrum(settings.HoverSpectrumStops);
                var originalPassThroughOnHover = settings.PassThroughOnHover;
                var originalHoverAvoidanceMode = settings.HoverAvoidanceMode;
                var originalSettingsTheme = settings.SettingsTheme;
                var originalLanguage = settings.Language;
                var originalLyricsSource = settings.LyricsSource;
                var originalUseMultiLineDisplay = settings.UseMultiLineDisplay;
                var originalShowTranslation = settings.ShowTranslation;
                var originalIslandWordTracking = settings.IslandWordTrackingEnabled;
                var originalIslandConvexContentEdgeDistance = settings.IslandConvexContentEdgeDistance;
                var originalIslandEnabled = settings.IslandEnabled;
                var originalLyricDockEnabled = settings.LyricDockEnabled;
                var originalLyricDockAlignment = settings.LyricDockAlignment;
                var originalLyricDockUseMultiLineDisplay = settings.LyricDockUseMultiLineDisplay;
                var originalLyricDockShowTranslation = settings.LyricDockShowTranslation;
                var originalLyricDockWordTracking = settings.LyricDockWordTrackingEnabled;
                var originalLyricDockChineseFontFamily = settings.LyricDockChineseFontFamily;
                var originalLyricDockEnglishFontFamily = settings.LyricDockEnglishFontFamily;
                var originalLyricDockLyricsFontSize = settings.LyricDockLyricsFontSize;
                var originalEnablePowerSavingMode = settings.EnablePowerSavingMode;
                settings.Normalize();
                if (settings.SchemaVersion != originalSchemaVersion ||
                    settings.Edge != originalEdge ||
                    Math.Abs(settings.OffsetRatio - originalOffset) > 0.0001 ||
                    settings.CacheLimitMegabytes != originalCacheLimit ||
                    settings.HoverAuraSize != originalHoverAuraSize ||
                    settings.HoverDetectionRange != originalHoverDetectionRange ||
                    Math.Abs(settings.HoverAuraAspectRatio - originalHoverAuraAspectRatio) > 0.0001 ||
                    settings.HoverTransparencyPercent != originalHoverTransparency ||
                    SerializeHoverSpectrum(settings.HoverSpectrumStops) != originalHoverSpectrum ||
                    settings.PassThroughOnHover != originalPassThroughOnHover ||
                    settings.HoverAvoidanceMode != originalHoverAvoidanceMode ||
                    settings.SettingsTheme != originalSettingsTheme ||
                    settings.Language != originalLanguage ||
                    settings.LyricsSource != originalLyricsSource ||
                    settings.UseMultiLineDisplay != originalUseMultiLineDisplay ||
                    settings.ShowTranslation != originalShowTranslation ||
                    settings.IslandWordTrackingEnabled != originalIslandWordTracking ||
                    Math.Abs(settings.IslandConvexContentEdgeDistance - originalIslandConvexContentEdgeDistance) > 0.0001 ||
                    settings.IslandEnabled != originalIslandEnabled ||
                    settings.LyricDockEnabled != originalLyricDockEnabled ||
                    settings.LyricDockAlignment != originalLyricDockAlignment ||
                    settings.LyricDockUseMultiLineDisplay != originalLyricDockUseMultiLineDisplay ||
                    settings.LyricDockShowTranslation != originalLyricDockShowTranslation ||
                    settings.LyricDockWordTrackingEnabled != originalLyricDockWordTracking ||
                    settings.LyricDockChineseFontFamily != originalLyricDockChineseFontFamily ||
                    settings.LyricDockEnglishFontFamily != originalLyricDockEnglishFontFamily ||
                    Math.Abs(settings.LyricDockLyricsFontSize - originalLyricDockLyricsFontSize) > 0.0001 ||
                    settings.EnablePowerSavingMode != originalEnablePowerSavingMode)
                {
                    try { Save(settings); }
                    catch { }
                }

                return settings;
            }
            catch
            {
                // A readable legacy configuration remains useful even when a
                // normalization edge cannot be persisted on this launch.
                return settings ?? new OverlayPlacementSettings();
            }
        }

        private void TryBackUpCorruptSettings()
        {
            try
            {
                if (!File.Exists(path)) return;
                var backup = path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
                File.Copy(path, backup, true);
            }
            catch { }
        }

        public void Save(OverlayPlacementSettings settings)
        {
            var normalized = settings ?? new OverlayPlacementSettings();
            normalized.Normalize();
            var json = JsonSerializer.Serialize(normalized, new JsonSerializerOptions { WriteIndented = true });
            AtomicFileWriter.WriteAllText(path, json);
        }

        private static string SerializeHoverSpectrum(List<HoverSpectrumStop> stops)
        {
            if (stops == null)
            {
                return string.Empty;
            }

            return string.Join("|", stops.Select(stop => (stop?.PositionPercent ?? 0) + ":" + (stop?.TransparencyPercent ?? 0)));
        }
    }

    public sealed class HoverSpectrumStop
    {
        public int PositionPercent { get; set; }

        public int TransparencyPercent { get; set; }
    }

    public enum SettingsThemePreference
    {
        System,
        Light,
        Dark
    }

    public enum AppLanguagePreference
    {
        System,
        SimplifiedChinese,
        TraditionalChinese,
        English,
        Japanese
    }
}



