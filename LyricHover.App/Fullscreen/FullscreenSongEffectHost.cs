using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using LyricHover.Core;
using LyricHover.Core.Media;

namespace LyricHover.App.Fullscreen
{
    internal sealed class SongEffectRenderContext
    {
        public Rect Bounds { get; set; }
        public Rect LyricsSafeArea { get; set; }
        public Rect CurrentLineSafeArea { get; set; }
        public FullscreenRenderQuality Quality { get; set; }
        public bool ReduceMotion { get; set; }
        public string TrackKey { get; set; }
        public BitmapSource Artwork { get; set; }
        public Func<TimeSpan> MediaPosition { get; set; }
        public TimedLyrics Lyrics { get; set; }
        public TimeSpan LyricsOffset { get; set; }
        public TimeSpan TrackDuration { get; set; }
        public bool IsPlaying { get; set; }
        public bool IsVisible { get; set; } = true;
    }

    internal interface IFullscreenSongEffectRenderer : IDisposable
    {
        bool IsActive { get; }
        bool IsRendering { get; }
        int VisualCount { get; }
        void Activate(SongEffectDescriptor descriptor, SongEffectRenderContext context);
        void UpdateContext(SongEffectRenderContext context);
        void Deactivate();
    }

    internal sealed class FullscreenSongEffectHost : IDisposable
    {
        private readonly Canvas layer;
        private readonly SongEffectCatalog catalog;
        private IFullscreenSongEffectRenderer renderer;
        private string rendererType = string.Empty;
        private SongEffectDescriptor activeDescriptor;
        private bool disposed;

        public FullscreenSongEffectHost(Canvas layer)
            : this(layer, SongEffectCatalog.LoadDefault())
        {
        }

        internal FullscreenSongEffectHost(Canvas layer, SongEffectCatalog catalog)
        {
            this.layer = layer ?? throw new ArgumentNullException(nameof(layer));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        internal string RequestedEffectId => activeDescriptor?.Id ?? string.Empty;
        internal string ActiveEffectId => renderer?.IsActive == true ? RequestedEffectId : string.Empty;
        internal bool IsRendering => renderer?.IsRendering == true;
        internal int VisualCount => renderer?.VisualCount ?? 0;

        internal SongEffectDescriptor Resolve(MediaSessionSnapshot session, OverlayPlacementSettings settings)
        {
            var playable = session?.PlaybackStatus == MediaPlaybackStatus.Playing ||
                session?.PlaybackStatus == MediaPlaybackStatus.Paused;
            if (!playable || settings == null) return null;
            var descriptor = catalog.Resolve(session);
            if (descriptor == null) return null;
            var enabled = IsSuperEffect(descriptor.Id)
                ? settings.FullscreenSuperEasterEggsEnabled ?? settings.FullscreenSongEasterEggsEnabled
                : settings.FullscreenSongEasterEggsEnabled;
            return enabled ? descriptor : null;
        }

        internal static bool IsSuperEffect(string effectId) =>
            effectId == VogueProjectionRenderer.EffectId || effectId == LoverCloudRenderer.EffectId ||
            effectId == CalmDownPoolRenderer.EffectId || effectId == PokerFaceProjectionRenderer.EffectId;

        public void Update(MediaSessionSnapshot session, OverlayPlacementSettings settings, SongEffectRenderContext context)
        {
            UpdateResolved(Resolve(session, settings), settings, context);
        }

        internal void UpdateResolved(SongEffectDescriptor descriptor, OverlayPlacementSettings settings, SongEffectRenderContext context)
        {
            if (disposed) return;
            activeDescriptor = descriptor;
            context = context ?? new SongEffectRenderContext();
            context.Quality = settings?.FullscreenRenderQuality ?? FullscreenRenderQuality.High60Fps;
            context.ReduceMotion = settings?.FullscreenReduceMotion == true;
            if (descriptor == null)
            {
                renderer?.Deactivate();
                return;
            }

            if (renderer == null || !string.Equals(rendererType, descriptor.Effect.Type, StringComparison.Ordinal))
            {
                renderer?.Dispose();
                renderer = CreateRenderer(descriptor.Effect.Type);
                rendererType = descriptor.Effect.Type ?? string.Empty;
            }
            if (renderer == null) return;
            renderer.Activate(descriptor, context);
        }

        public void UpdateSafeAreas(SongEffectRenderContext context)
        {
            if (disposed || renderer == null || context == null) return;
            renderer.UpdateContext(context);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            renderer?.Dispose();
            renderer = null;
            activeDescriptor = null;
            layer.Children.Clear();
        }

        private IFullscreenSongEffectRenderer CreateRenderer(string effectType)
        {
            if (string.Equals(effectType, MapleLeafFallRenderer.EffectType, StringComparison.Ordinal))
                return new MapleLeafFallRenderer(layer);
            if (string.Equals(effectType, FlyingPaperStormRenderer.EffectType, StringComparison.Ordinal))
                return new FlyingPaperStormRenderer(layer);
            if (string.Equals(effectType, SnakeCrawlRenderer.EffectType, StringComparison.Ordinal))
                return new SnakeCrawlRenderer(layer);
            if (string.Equals(effectType, RainStreakRenderer.EffectType, StringComparison.Ordinal))
                return new RainStreakRenderer(layer);
            if (AmbientVectorDriftRenderer.Supports(effectType))
                return new AmbientVectorDriftRenderer(layer);
            if (string.Equals(effectType, EdgeFireworksRenderer.EffectType, StringComparison.Ordinal))
                return new EdgeFireworksRenderer(layer);
            if (string.Equals(effectType, VogueProjectionRenderer.EffectType, StringComparison.Ordinal))
                return new VogueProjectionRenderer(layer);
            if (string.Equals(effectType, LoverCloudRenderer.EffectType, StringComparison.Ordinal))
                return new LoverCloudRenderer(layer);
            if (string.Equals(effectType, CalmDownPoolRenderer.EffectType, StringComparison.Ordinal))
                return new CalmDownPoolRenderer(layer);
            if (string.Equals(effectType, PokerFaceProjectionRenderer.EffectType, StringComparison.Ordinal))
                return new PokerFaceProjectionRenderer(layer);
            return null;
        }

        internal static bool IsRegisteredEffectType(string effectType)
        {
            return string.Equals(effectType, MapleLeafFallRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, FlyingPaperStormRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, SnakeCrawlRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, RainStreakRenderer.EffectType, StringComparison.Ordinal) ||
                AmbientVectorDriftRenderer.Supports(effectType) ||
                string.Equals(effectType, EdgeFireworksRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, VogueProjectionRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, LoverCloudRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, CalmDownPoolRenderer.EffectType, StringComparison.Ordinal) ||
                string.Equals(effectType, PokerFaceProjectionRenderer.EffectType, StringComparison.Ordinal);
        }
    }
}
