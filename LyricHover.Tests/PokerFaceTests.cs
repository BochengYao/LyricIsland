using System;
using LyricHover.App.Fullscreen;
using LyricHover.Core.Media;

namespace LyricHover.Tests
{
    partial class Program
    {
        static void PokerFaceClockAndMatching()
        {
            var catalog = SongEffectCatalog.LoadDefault();
            var session = BuildSongEffectSession("Poker Face", "Lady Gaga");
            session.Duration = TimeSpan.FromSeconds(237);
            Assert.Equal(PokerFaceProjectionRenderer.EffectId, catalog.Resolve(session)?.Id);
            session.Title = "Poker Face (Live)";
            Assert.True(catalog.Resolve(session) == null);
            session.Title = "Poker Face";
            session.Duration = TimeSpan.FromSeconds(280);
            Assert.True(catalog.Resolve(session) == null);
            session.Duration = TimeSpan.FromSeconds(237);
            session.Artist = "Another Artist";
            Assert.True(catalog.Resolve(session) == null);

            Assert.Equal(0, PokerFaceProjectionRenderer.SceneAt(24.65));
            Assert.Equal(1, PokerFaceProjectionRenderer.SceneAt(24.66));
            Assert.Equal(9, PokerFaceProjectionRenderer.SceneAt(144.76));
            var layer = new System.Windows.Controls.Canvas();
            var renderer = new PokerFaceProjectionRenderer(layer);
            renderer.Activate(catalog.Entries[0], new SongEffectRenderContext
            {
                Bounds = new System.Windows.Rect(0, 0, 1280, 800),
                IsVisible = true, IsPlaying = true,
                Quality = FullscreenRenderQuality.High60Fps,
                MediaPosition = () => TimeSpan.FromSeconds(29)
            });
            Assert.True(renderer.IsRendering);
            renderer.UpdateContext(new SongEffectRenderContext
            {
                Bounds = new System.Windows.Rect(0, 0, 1280, 800),
                IsVisible = true, IsPlaying = true, ReduceMotion = true,
                MediaPosition = () => TimeSpan.FromSeconds(29)
            });
            Assert.False(renderer.IsRendering);
            renderer.Dispose();
            Assert.Equal(0, layer.Children.Count);
            var clock = new PokerFacePlaybackClock();
            var start = DateTimeOffset.UtcNow;
            var duration = TimeSpan.FromSeconds(237);
            // Samples on both sides of a second boundary constrain the true origin.
            clock.Sample(TimeSpan.FromSeconds(10), start.AddSeconds(10.95), start.AddSeconds(10.95), MediaPlaybackStatus.Playing, duration);
            var projected = clock.Sample(TimeSpan.FromSeconds(11), start.AddSeconds(11.05), start.AddSeconds(11.25), MediaPlaybackStatus.Playing, duration);
            Assert.True(Math.Abs(projected.TotalSeconds - 11.25) < .06);
            var paused = clock.Sample(TimeSpan.FromSeconds(11), start.AddSeconds(11.4), start.AddSeconds(11.4), MediaPlaybackStatus.Paused, duration);
            var repeated = clock.Sample(TimeSpan.FromSeconds(11), start.AddSeconds(12), start.AddSeconds(12), MediaPlaybackStatus.Paused, duration);
            Assert.Equal(paused, repeated);
            var seek = clock.Sample(TimeSpan.FromSeconds(90), start.AddSeconds(12.1), start.AddSeconds(12.1), MediaPlaybackStatus.Playing, duration);
            Assert.True(seek.TotalSeconds >= 90 && seek.TotalSeconds < 91);
            var fractional = clock.Sample(TimeSpan.FromSeconds(90.25), start.AddSeconds(13), start.AddSeconds(13.1), MediaPlaybackStatus.Playing, duration);
            Assert.True(Math.Abs(fractional.TotalSeconds - 90.35) < .002);
        }
    }
}
