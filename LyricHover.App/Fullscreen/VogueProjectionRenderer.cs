using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LyricHover.App.Fullscreen
{
    internal sealed class VogueProjectionRenderer : IFullscreenSongEffectRenderer
    {
        public const string EffectId = "madonna-vogue-projection";
        public const string EffectType = "vogue-projection";
        private const int DesignWidth = 960;
        private const int DesignHeight = 540;
        private const double Beat = 60.0 / 116;
        private const double Phrase = Beat * 16;
        private const double PoseHold = Beat * .5;
        private const double MirrorSweepDuration = .76;
        private const double ReferenceDuration = 317.08;
        private static readonly Brush[] Palette = { Gray(23), Gray(37), Gray(59), Gray(85), Gray(119), Gray(170) };
        private static readonly Brush Base = Gray(17);
        private static readonly Brush Ivory = Gray(230);
        private static readonly Lazy<ProjectionData> Data = new Lazy<ProjectionData>(Load);
        private static readonly Lazy<BitmapSource> Editorial =
            new Lazy<BitmapSource>(() => LoadEditorial("vogue-editorial.png"));
        private static readonly Lazy<BitmapSource> EditorialDetail =
            new Lazy<BitmapSource>(() => LoadEditorial("vogue-editorial-detail.png"));
        private const int BeamHeight = 580;
        private const int BeamHalfWidth = 76;
        private static readonly BitmapSource Uplight = CreateUplight();
        private static readonly Lazy<BitmapSource> LyricsShadeTexture = new Lazy<BitmapSource>(CreateLyricsShadeTexture);
        private static readonly (double X, double Angle, double Width, double Strength, double Phase)[] Uplights =
        {
            (46, 8, 1.40, .68, .3),
            (149, -15, .86, .89, 2.6),
            (224, 3, 1.12, .70, 4.8),
            (341, 10, 1.30, .85, 1.1),
            (467, -16, .95, .65, 3.7)
        };

        private readonly Canvas layer;
        private readonly Surface surface = new Surface();
        private readonly Dictionary<(string Look, bool SplitPortrait), PlateVisual> plates =
            new Dictionary<(string Look, bool SplitPortrait), PlateVisual>();
        private SongEffectRenderContext context;
        private BitmapSource artwork;
        private BitmapSource grayArtwork;
        private TimeSpan? lastFrame;
        private double lastPosition = double.NaN;
        private double opacity;
        private Rect lyricsShade = Rect.Empty;
        private bool disposed;

        public VogueProjectionRenderer(Canvas layer)
        {
            this.layer = layer;
            surface.IsHitTestVisible = false;
            surface.ClipToBounds = true;
            layer.Children.Add(surface);
        }

        public bool IsActive { get; private set; }
        public bool IsRendering { get; private set; }
        public int VisualCount => IsActive && !context.Bounds.IsEmpty ? 1 : 0;
        internal bool HasCover => grayArtwork != null;
        private bool StaticMode => context.ReduceMotion || context.Quality == FullscreenRenderQuality.Static;

        public void Activate(SongEffectDescriptor descriptor, SongEffectRenderContext nextContext)
        {
            if (disposed) return;
            IsActive = Data.Value != null && Editorial.Value != null;
            opacity = descriptor.Effect.MaxOpacity;
            UpdateContext(nextContext);
        }

        public void UpdateContext(SongEffectRenderContext nextContext)
        {
            if (disposed || !IsActive || nextContext == null) return;
            var change = context == null || context.Bounds != nextContext.Bounds ||
                context.LyricsSafeArea != nextContext.LyricsSafeArea ||
                context.TrackKey != nextContext.TrackKey || context.TrackDuration != nextContext.TrackDuration ||
                context.IsPlaying != nextContext.IsPlaying || context.ReduceMotion != nextContext.ReduceMotion ||
                context.Quality != nextContext.Quality || context.IsVisible != nextContext.IsVisible;
            context = nextContext;
            if (!ReferenceEquals(artwork, context.Artwork))
            {
                artwork = context.Artwork;
                grayArtwork = ToGray(artwork);
                plates.Clear();
                change = true;
            }

            var visible = context.IsVisible && !context.Bounds.IsEmpty && context.Bounds.Width > 0 && context.Bounds.Height > 0;
            surface.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SetRendering(visible && !StaticMode && context.IsPlaying && context.MediaPosition != null);
            if (!visible) return;
            if (change)
            {
                surface.Width = context.Bounds.Width;
                surface.Height = context.Bounds.Height;
                Canvas.SetLeft(surface, context.Bounds.X);
                Canvas.SetTop(surface, context.Bounds.Y);
                lyricsShade = BuildLyricsShade(context.Bounds, context.LyricsSafeArea);
                lastPosition = double.NaN;
            }
            Render();
        }

        public void Deactivate()
        {
            if (!IsActive) return;
            IsActive = false;
            SetRendering(false);
            surface.Visibility = Visibility.Collapsed;
            using (surface.Drawing.RenderOpen()) { }
            plates.Clear();
            artwork = grayArtwork = null;
            context = null;
            lastPosition = double.NaN;
        }

        public void Dispose()
        {
            if (disposed) return;
            Deactivate();
            disposed = true;
            layer.Children.Remove(surface);
        }

        private void SetRendering(bool enabled)
        {
            if (IsRendering == enabled) return;
            IsRendering = enabled;
            lastFrame = null;
            if (enabled) CompositionTarget.Rendering += OnRendering;
            else CompositionTarget.Rendering -= OnRendering;
        }

        private void OnRendering(object sender, EventArgs args)
        {
            if (!(args is RenderingEventArgs frame)) return;
            var interval = context.Quality == FullscreenRenderQuality.Balanced30Fps ? 32 : 15;
            if (lastFrame.HasValue && (frame.RenderingTime - lastFrame.Value).TotalMilliseconds < interval) return;
            lastFrame = frame.RenderingTime;
            Render();
        }

        private void Render()
        {
            var position = context.MediaPosition?.Invoke().TotalSeconds ?? 119.1;
            var duration = context.TrackDuration > TimeSpan.Zero ? context.TrackDuration.TotalSeconds : ReferenceDuration;
            var model = Data.Value;
            var (cueIndex, t) = ResolveFrame(model, Math.Clamp(position, 0, duration), StaticMode);
            if (Math.Abs(t - lastPosition) < .001) return;
            lastPosition = t;
            var cue = model.Cues[cueIndex];
            var state = LookAt(model, cue, t, StaticMode);
            var priorCue = state.Since > cue.T ? cue : model.Cues[Math.Max(0, cueIndex - 1)];
            var previous = LookAt(model, priorCue, state.Since - .001, StaticMode);
            var splitPortrait = !StaticMode && cue.Movement == "bridge";
            var lockPortrait = splitPortrait || (cue.Look == "coverWide" && t < cue.T + Beat * 4);
            var next = GetPlate(state.Name, state.Print, splitPortrait);
            var before = GetPlate(previous.Name, previous.Print);
            var contactCut = state.Print != null && state.Name == previous.Name;
            var poseCut = cue.Pose && state.Since == cue.T;
            var cutStart = state.Since + (poseCut && !StaticMode ? PoseHold : 0);
            var opening = cueIndex == 0 && !StaticMode ? .63 * (1 - Smooth(t / 14)) : 0;
            var fade = Smooth(1 - (duration - t) / 4.88);
            var projectionOpacity = opacity * (1 - Math.Max(Math.Max(fade, opening), StaticMode ? .25 : 0));
            var mirrorSweep = !StaticMode && IsChorus(cue) ? CreateMirrorSweep(t, cue.T, model.KickAt) : null;

            using (var dc = surface.Drawing.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(surface.Width / DesignWidth, surface.Height / DesignHeight));
                var designBounds = new Rect(0, 0, DesignWidth, DesignHeight);
                dc.DrawRectangle(Base, null, designBounds);
                dc.PushOpacity(projectionOpacity);
                for (var i = 0; i < model.Tiles.Length; i++)
                {
                    var tile = model.Tiles[i];
                    var phase = StaticMode || !context.IsPlaying || ReferenceEquals(next, before)
                        ? 1 : Clamp((t - cutStart - tile.Phase * (contactCut ? .008 : .015)) /
                            (contactCut ? .20 : .32));
                    if (contactCut && !state.Print.Photos.ContainsKey(tile.Panel)) phase = 1;
                    if (poseCut && tile.Panel != "hero" && tile.Panel != "footPortrait") phase = 1;
                    if (cue.Phrases != null && state.Since > cue.T && tile.Panel != "footPortrait" &&
                        tile.Panel != "footCenter" && tile.Panel != "upperCenter") phase = 1;
                    var fixedTile = lockPortrait && tile.Panel == "hero";
                    if (fixedTile) phase = 1;
                    var rhythm = StaticMode ? (0d, 0d) : Motion(tile, t, cue, model);
                    var turn = fixedTile ? 0 : Clamp(Math.Sin(Math.PI * phase) + rhythm.Item1);
                    var area = tile.Area;
                    var target = new Rect(area.X, area.Y + turn * 7, area.Width - .9, area.Height * (1 - turn * .42) - .9);
                    var plate = phase >= .5 ? next : before;
                    dc.DrawRectangle(plate.Images[i], null, target);
                    if (mirrorSweep != null && tile.Panel == "hero")
                    {
                        // Inset the reflection to leave a dark break at each moving tile edge.
                        var reflection = target;
                        reflection.Inflate(-1, -1);
                        dc.DrawRectangle(mirrorSweep, null, reflection);
                    }
                    DrawTitleTile(dc, plate, area, target);
                    if (rhythm.Item2 > .03)
                        dc.DrawRectangle(Gray(230, rhythm.Item2 * .45), null,
                            new Rect(target.X, target.Y, target.Width, Math.Min(2.1, target.Height)));
                }
                DrawUplights(dc, t, cue, StaticMode);
                if (!StaticMode) DrawLines(dc, model, t, cue);
                dc.Pop();
                if (!lyricsShade.IsEmpty) dc.DrawImage(LyricsShadeTexture.Value, lyricsShade);
                dc.Pop();
            }
        }

        internal static (string Name, double Since) ResolveLook(double seconds, bool reducedMotion = false)
        {
            var model = Data.Value;
            var (index, t) = ResolveFrame(model, Math.Clamp(seconds, 0, ReferenceDuration), reducedMotion);
            var look = LookAt(model, model.Cues[index], t, reducedMotion);
            return (PlateKey(look.Name, look.Print), look.Since);
        }

        private static (int Index, double Time) ResolveFrame(ProjectionData model, double t, bool reduced)
        {
            var index = Array.FindLastIndex(model.Cues, cue => cue.T <= t);
            var cue = model.Cues[index];
            // Hold the frame immediately before the lyric cue, then rejoin the media clock.
            return !reduced && cue.Pose && t < cue.T + PoseHold
                ? (index - 1, cue.T - .001) : (index, t);
        }

        private static (string Name, double Since, ContactPrint Print) LookAt(ProjectionData model, Cue cue, double t, bool reduced)
        {
            if (cue.Look == "montage")
            {
                var index = Math.Max(0, Array.FindLastIndex(model.PageTimes, time => time <= t + 1e-7));
                var print = model.ContactPrints[index];
                return !reduced && t >= print.T
                    ? ("montage-" + index, print.T, print) : ("montage-" + index, model.PageTimes[index], null);
            }
            if (!reduced && cue.Phrases?.Length > 0)
            {
                var firstBeat = model.KickAt + Math.Ceiling((cue.T - model.KickAt) / Beat - 1e-7) * Beat;
                var count = (int)(Math.Max(0, t - firstBeat + 1e-7) / Phrase);
                return (cue.Phrases[count % cue.Phrases.Length], count == 0 ? cue.T : firstBeat + count * Phrase, null);
            }
            return (cue.Look, cue.T, null);
        }

        private static string PlateKey(string name, ContactPrint print) => print == null ? name : name + "-detail";

        private PlateVisual GetPlate(string name, ContactPrint print, bool splitPortrait = false)
        {
            var key = (PlateKey(name, print), splitPortrait);
            if (plates.TryGetValue(key, out var cached)) return cached;
            var data = Data.Value;
            var spec = data.Plates[name];
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Base, null, new Rect(0, 0, DesignWidth, DesignHeight));
                dc.PushOpacity(spec.Bg);
                foreach (var tile in data.Tiles)
                    dc.DrawRectangle(Palette[tile.Tone], null, tile.Area);
                dc.Pop();
                foreach (var photo in spec.Photos)
                {
                    var framing = print != null && print.Photos.TryGetValue(photo.Key, out var detail) ? detail : photo.Value;
                    var part = (int)framing[0];
                    var supplemental = part >= 4 && EditorialDetail.Value != null;
                    var atlas = supplemental ? EditorialDetail.Value : Editorial.Value;
                    var columns = supplemental ? 3 : 2;
                    var index = supplemental ? part - 4 : part % 4;
                    var cellWidth = atlas.PixelWidth / columns;
                    var cellHeight = atlas.PixelHeight / 2;
                    var source = new Int32Rect(index % columns * cellWidth + 3, index / columns * cellHeight + 3,
                        cellWidth - 6, cellHeight - 6);
                    if (framing.Length == 6)
                        source = new Int32Rect(source.X + (int)(source.Width * framing[2]), source.Y + (int)(source.Height * framing[3]),
                            Math.Max(1, (int)(source.Width * framing[4])), Math.Max(1, (int)(source.Height * framing[5])));
                    DrawCrop(dc, atlas, ToRect(data.Panels[photo.Key].Bounds), source, framing[1]);
                }
                if (grayArtwork != null)
                {
                    var fragments = data.CoverPanels.GetValueOrDefault(name);
                    if (fragments == null && name.StartsWith("montage-", StringComparison.Ordinal))
                        fragments = data.MontageCover;
                    if (fragments != null)
                    {
                        foreach (var fragment in fragments)
                        {
                            var crop = data.CoverCrops[fragment.Value[0].GetString()];
                            var width = grayArtwork.PixelWidth;
                            var height = grayArtwork.PixelHeight;
                            var source = new Int32Rect((int)(width * crop[0]), (int)(height * crop[1]),
                                Math.Max(1, (int)(width * crop[2])), Math.Max(1, (int)(height * crop[3])));
                            DrawCrop(dc, grayArtwork, ToRect(data.Panels[fragment.Key].Bounds), source,
                                fragment.Value[1].GetDouble());
                        }
                    }
                }
            }

            var bitmap = new RenderTargetBitmap(DesignWidth, DesignHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            var portrait = splitPortrait ? ToRect(data.Panels["hero"].Bounds) : Rect.Empty;
            var brushes = data.Tiles.Select(tile =>
            {
                var crop = splitPortrait && tile.Panel == "hero" ? OffsetPortraitCrop(tile, portrait) : tile.Area;
                var brush = new ImageBrush(bitmap) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = crop, Stretch = Stretch.Fill };
                brush.Freeze();
                return brush;
            }).ToArray();
            var title = ToRect(data.Panels[spec.Title.Panel].Bounds);
            var text = new FormattedText("VOGUE", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Bodoni MT, Times New Roman"), Math.Min(135, title.Width * .284), Ivory, 1);
            var scale = Math.Min(1, (title.Width - 20) / text.WidthIncludingTrailingWhitespace);
            var geometry = new GeometryGroup
            {
                Transform = new ScaleTransform(scale, 1, title.X + 10, 0),
                Children = new GeometryCollection
                {
                    text.BuildGeometry(new Point(title.X + 10, title.Y + (title.Height - text.Height) / 2 + 4))
                }
            };
            geometry.Freeze();
            var result = new PlateVisual(brushes, title, geometry, Gray(230, spec.Title.Opacity));
            plates.Add(key, result);
            return result;
        }

        private static Rect OffsetPortraitCrop(Tile tile, Rect portrait)
        {
            var crop = tile.Area;
            var dx = tile.Phase % 2 == 0 ? 20 : -20;
            var dy = tile.Phase % 3 == 0 ? -13 : 13;
            // Keep sampling the same photograph even at the outside edges of the collage.
            crop.X = Math.Clamp(crop.X + dx, portrait.Left, portrait.Right - crop.Width);
            crop.Y = Math.Clamp(crop.Y + dy, portrait.Top, portrait.Bottom - crop.Height);
            return crop;
        }

        private static void DrawTitleTile(DrawingContext dc, PlateVisual plate, Rect source, Rect target)
        {
            var clip = Rect.Intersect(source, plate.TitleBounds);
            if (clip.IsEmpty || clip.Width <= 0 || clip.Height <= 0 || !clip.IntersectsWith(plate.Masthead.Bounds)) return;
            // Apply the same flip as the photo, but rasterize glyph outlines at the window's
            // actual scale rather than enlarging the 960x540 photo plate.
            var sx = target.Width / source.Width;
            var sy = target.Height / source.Height;
            var tileTransform = new Matrix(sx, 0, 0, sy, target.X - source.X * sx, target.Y - source.Y * sy);
            dc.PushTransform(new MatrixTransform(tileTransform));
            dc.PushClip(new RectangleGeometry(clip));
            dc.DrawGeometry(plate.TitleBrush, null, plate.Masthead);
            dc.Pop();
            dc.Pop();
        }

        private static void DrawCrop(DrawingContext dc, BitmapSource bitmap, Rect destination, Int32Rect source, double alpha)
        {
            var ratio = destination.Width / destination.Height;
            var width = Math.Max(1, (int)Math.Min(source.Width, source.Height * ratio));
            var height = Math.Max(1, (int)Math.Min(source.Height, width / ratio));
            var crop = new CroppedBitmap(bitmap, new Int32Rect(source.X + (source.Width - width) / 2,
                source.Y + (source.Height - height) / 2, width, height));
            dc.PushOpacity(alpha);
            dc.DrawImage(crop, destination);
            dc.Pop();
        }

        private static (double Turn, double Light) Motion(Tile tile, double t, Cue cue, ProjectionData model)
        {
            if (!tile.Accent) return (0, 0);
            var elapsed = t - cue.T;
            var sweep = .5 + .5 * Math.Sin(elapsed * .82 - tile.Stagger * 5);
            var side = tile.Area.X > 125 ? Beat * 2 : 0;
            var beatTime = t - model.KickAt - tile.Stagger * .08;
            var snapTime = t < model.KickAt ? t - model.SnapsAt : beatTime - Beat;
            var snap = tile.Phase % 2 == 0 ? Pulse(snapTime - side, Beat * 4, .27) : 0;
            switch (cue.Movement)
            {
                case "strings": return (0, sweep * .30 * Smooth(elapsed / 5));
                case "snaps": return (0, sweep * .15 + snap * .82);
                case "drums":
                case "build":
                    var drum = Pulse(beatTime, Beat * 4, .45);
                    var cueHit = cue.Pose ? 1 - Smooth((elapsed - PoseHold) / .46) : 0;
                    return (drum * .26, sweep * .10 + snap * .42 + drum * .48 + cueHit * .20);
                case "verse":
                    var direction = cue.Look == "side" ? -1 : 1;
                    var reflection = Math.Pow(.5 + .5 * Math.Sin(elapsed * .8 - direction * tile.Stagger * 7), 2);
                    return (tile.Phase % 3 == 0 ? Pulse(beatTime, Beat * 8, .62) * .13 : 0, reflection * .56);
                case "bridge":
                    var rise = Smooth((elapsed - 6) / 13);
                    return (Pulse(beatTime, Beat * 8, .56) * .14 * rise, sweep * (.30 + .32 * rise));
                case "outro":
                    return (0, (1 - Smooth((t - 296) / 17)) * (sweep * .16 + Pulse(beatTime, Beat * 4, .52) * .32));
                default:
                    if (IsChorus(cue))
                    {
                        var wave = Pulse(beatTime, Beat * 4, .51);
                        return (tile.Phase % 3 == 0 ? wave * .27 : 0, wave * .58);
                    }
                    var press = cue.Look == "proof" ? Pulse(elapsed, ReferenceDuration, .46) : 0;
                    return (press * .17, press * .24);
            }
        }

        private static bool IsChorus(Cue cue) => cue.Look == "cover" || cue.Look == "reverse" || cue.Look == "coverWide";

        internal static double? MirrorSweepProgress(double seconds, double chorusStart, double kickAt)
        {
            var bar = Beat * 4;
            var firstDownbeat = kickAt + Math.Ceiling((chorusStart - kickAt) / bar - 1e-7) * bar;
            var elapsed = seconds - firstDownbeat;
            if (elapsed < 0) return null;
            var progress = elapsed % bar / MirrorSweepDuration;
            return progress < 1 ? progress : (double?)null;
        }

        private static Brush CreateMirrorSweep(double seconds, double chorusStart, double kickAt)
        {
            var progress = MirrorSweepProgress(seconds, chorusStart, kickAt);
            if (!progress.HasValue) return null;

            var x = -36 + 490 * progress.Value;
            var silver = Color.FromRgb(244, 244, 244);
            var softSilver = Color.FromArgb(32, silver.R, silver.G, silver.B);
            var clearSilver = Color.FromArgb(0, silver.R, silver.G, silver.B);
            var brush = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                StartPoint = new Point(x - 31, 242),
                EndPoint = new Point(x + 31, 230),
                Opacity = .50 * Smooth(progress.Value / .12) * Smooth((1 - progress.Value) / .15),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(clearSilver, 0),
                    new GradientStop(softSilver, .32),
                    new GradientStop(silver, .54),
                    new GradientStop(softSilver, .68),
                    new GradientStop(clearSilver, 1)
                }
            };
            brush.Freeze();
            return brush;
        }

        private static BitmapSource CreateUplight()
        {
            return CreateGradientTexture(BeamHalfWidth * 4, BeamHeight * 2, 245, (x, y) =>
            {
                var width = 2 + (BeamHalfWidth - 2) * (1 - y);
                var distance = Math.Abs(2 * x - 1) * BeamHalfWidth / width;
                var falloff = y * (1.38 - .38 * y);
                return .78 * falloff * (1 - Smooth((distance - .14) / .86));
            });
        }

        private static void DrawUplights(DrawingContext dc, double t, Cue cue, bool reducedMotion)
        {
            var elapsed = Math.Max(0, t - cue.T);
            var energy = IsChorus(cue) ? .84 : cue.Movement == "montage" ? .48 :
                cue.Movement == "drums" || cue.Movement == "build" ? .55 : .30;
            if (cue.Movement == "outro") energy *= 1 - Smooth((t - 299) / 15);
            if (reducedMotion) energy *= .46;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, 502, DesignHeight)));
            foreach (var light in Uplights)
            {
                var sway = reducedMotion ? 0 : Math.Sin(t * .72 + light.Phase) * (IsChorus(cue) ? 7 : 4);
                var dimmer = reducedMotion ? 1 : .88 + .12 * Math.Sin(elapsed * .97 + light.Phase);
                var transform = Matrix.Identity;
                transform.Scale(light.Width, 1);
                transform.Rotate(light.Angle + sway);
                transform.Translate(light.X, 556);
                dc.PushOpacity(energy * light.Strength * dimmer);
                dc.PushTransform(new MatrixTransform(transform));
                dc.DrawImage(Uplight, new Rect(-BeamHalfWidth, -BeamHeight, BeamHalfWidth * 2, BeamHeight));
                dc.Pop();
                dc.Pop();
            }
            dc.Pop();
        }

        private static void DrawLines(DrawingContext dc, ProjectionData model, double t, Cue cue)
        {
            var elapsed = t - cue.T;
            var beatTime = t - model.KickAt;
            void Line(int track, double start, double every, double travel, double length, double width, double alpha)
            {
                if (start < 0) return;
                DrawTrace(dc, model.Tracks[track], (start % every) / travel, length, width, alpha);
            }

            switch (cue.Movement)
            {
                case "strings":
                    Line(0, elapsed, 6.8, 6.8, 129, 1.1, .44 * Smooth(elapsed / 3));
                    break;
                case "snaps":
                    Line(0, t, 6.8, 6.8, 91, 1, .26);
                    var snap = (int)(elapsed / (Beat * 2));
                    Line(snap % 2 == 0 ? 1 : 3, elapsed, Beat * 2, .44, 55, 1.8, .68);
                    break;
                case "drums":
                case "build":
                    Line(2, beatTime, Beat * 4, 1.38, 175, 2.6, .53);
                    Line(3, beatTime - Beat, Beat * 4, 1.08, 113, 1.35, .42);
                    break;
                case "verse":
                    Line(cue.Look == "side" ? 3 : 1, beatTime, Beat * 12, 4.9, 105, 1.1, .27);
                    break;
                case "bridge":
                    Line(2, beatTime, Beat * 16, 6.6, 116, 1.15, .25 + .19 * Smooth(elapsed / 19));
                    break;
                case "outro":
                    Line(1, beatTime, Beat * 8, 3.2, 74, 1, .26 * (1 - Smooth((t - 298) / 16)));
                    break;
                case "montage":
                    Line(2, beatTime, Beat * 8, 2.6, 108, 1.35, .24);
                    break;
                default:
                    if (IsChorus(cue))
                    {
                        Line(cue.Look == "reverse" ? 2 : 0, beatTime, Beat * 4, 1.37, 205, 3.2, .53);
                        Line(1, beatTime - Beat, Beat * 4, 1.15, 112, 1.8, .39);
                    }
                    break;
            }
        }

        private static void DrawTrace(DrawingContext dc, Track track, double progress, double length, double width, double alpha)
        {
            if (progress >= 1 || alpha <= 0) return;
            var end = progress * (track.Length + length);
            var start = end - length;
            var geometry = new StreamGeometry();
            var began = false;
            using (var path = geometry.Open())
            {
                foreach (var edge in track.Edges)
                {
                    var from = Math.Max(start, edge.Start);
                    var to = Math.Min(end, edge.Start + edge.Distance);
                    if (to <= from) continue;
                    var a = (from - edge.Start) / edge.Distance;
                    var b = (to - edge.Start) / edge.Distance;
                    if (!began) { path.BeginFigure(edge.At(a), false, false); began = true; }
                    path.LineTo(edge.At(b), true, false);
                }
            }
            if (!began) return;
            geometry.Freeze();
            foreach (var pen in new[] { new Pen(Gray(235, alpha * .17), width + 3), new Pen(Gray(235, alpha), width) })
            {
                pen.Freeze();
                dc.DrawGeometry(null, pen, geometry);
            }
        }

        private static Rect BuildLyricsShade(Rect bounds, Rect lyrics)
        {
            if (lyrics.IsEmpty) return Rect.Empty;
            var scaleX = DesignWidth / bounds.Width;
            var scaleY = DesignHeight / bounds.Height;
            var shade = new Rect((lyrics.X - bounds.X) * scaleX, (lyrics.Y - bounds.Y) * scaleY,
                lyrics.Width * scaleX, lyrics.Height * scaleY);
            var leftBleed = shade.Width * .28;
            var rightBleed = shade.Width * .52;
            var verticalBleed = shade.Height * .36;
            return new Rect(shade.X - leftBleed, shade.Y - verticalBleed,
                shade.Width + leftBleed + rightBleed, shade.Height + 2 * verticalBleed);
        }

        private static BitmapSource CreateLyricsShadeTexture()
        {
            return CreateGradientTexture(1024, 1024, 17, (x, y) =>
            {
                var horizontal = Smooth(x / .27) * Smooth((1 - x) / .74);
                var edgeDistance = Math.Min(y, 1 - y);
                var vertical = Smooth(edgeDistance / .26) * (.68 + .32 * Smooth(2 * edgeDistance));
                return .86 * horizontal * vertical;
            });
        }

        private static BitmapSource CreateGradientTexture(int width, int height, byte gray, Func<double, double, double> opacity)
        {
            var stride = width * 4;
            var pixels = new byte[stride * height];
            // Fixed fine-grained dithering breaks up 8-bit alpha bands without flicker.
            var noise = new Random(761);
            for (var y = 0; y < height; y++)
            {
                var v = (y + .5) / height;
                for (var x = 0; x < width; x++)
                {
                    var alpha = opacity((x + .5) / width, v) * 255;
                    if (alpha <= 0) continue;
                    var a = (byte)Math.Clamp(Math.Round(alpha + (noise.NextDouble() - .5) * 3), 0, 255);
                    var shade = (byte)Math.Round(gray * a / 255d);
                    var offset = y * stride + x * 4;
                    pixels[offset] = pixels[offset + 1] = pixels[offset + 2] = shade;
                    pixels[offset + 3] = a;
                }
            }
            var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
            bitmap.Freeze();
            return bitmap;
        }

        private static BitmapSource ToGray(BitmapSource bitmap)
        {
            if (bitmap == null) return null;
            try
            {
                var scale = Math.Min(1, 720d / Math.Max(bitmap.PixelWidth, bitmap.PixelHeight));
                var source = scale < 1 ? new TransformedBitmap(bitmap, new ScaleTransform(scale, scale)) : bitmap;
                var gray = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
                gray.Freeze();
                return gray;
            }
            catch (NotSupportedException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private static BitmapSource LoadEditorial(string file)
        {
            try
            {
                using (var stream = SongEffectCatalog.OpenEmbeddedResource("Assets.SongEffects." + file))
                {
                    if (stream == null) return null;
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
            catch (System.IO.IOException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        private static ProjectionData Load()
        {
            try
            {
                using (var stream = SongEffectCatalog.OpenEmbeddedResource("Assets.SongEffects.vogue-projection.json"))
                using (var reader = stream == null ? null : new System.IO.StreamReader(stream))
                {
                    if (reader == null) return null;
                    var data = JsonSerializer.Deserialize<ProjectionData>(reader.ReadToEnd(),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (data?.Cues == null || data.Cues.Length < 3 || data.Cues[0].T != 0 || data.Cues[0].Pose ||
                        data.PageTimes == null || data.PageTimes.Length == 0 || data.ContactPrints?.Length != data.PageTimes.Length)
                        return null;
                    data.Tiles = data.Panels.SelectMany((panel, index) => panel.Value.Tiles.Select((bounds, i) => new Tile
                    {
                        Panel = panel.Key,
                        Area = ToRect(bounds),
                        Tone = (index * 5 + i * 7) % Palette.Length,
                        Phase = (index * 3 + i * 5) % 9,
                        Accent = bounds[0] < 500 && (bounds[0] < 100 || bounds[1] < 50 || bounds[3] >= 540),
                        Stagger = (bounds[0] + 540 - bounds[3]) / 1250d
                    })).ToArray();
                    return data;
                }
            }
            catch (JsonException) { return null; }
        }

        private static Rect ToRect(int[] values) => new Rect(values[0], values[1], values[2] - values[0], values[3] - values[1]);
        private static double Clamp(double x) => Math.Clamp(x, 0, 1);
        private static double Smooth(double x) { var u = Clamp(x); return u * u * (3 - 2 * u); }
        internal static double Pulse(double t, double period, double duration)
        {
            if (t < 0) return 0;
            const double attack = .045;
            var phase = t % period;
            return phase <= attack ? Smooth(phase / attack) : 1 - Smooth((phase - attack) / (duration - attack));
        }
        private static SolidColorBrush Gray(byte value, double alpha = 1)
        {
            var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(Clamp(alpha) * 255), value, value, value));
            brush.Freeze();
            return brush;
        }

        private sealed class Surface : FrameworkElement
        {
            public readonly DrawingVisual Drawing = new DrawingVisual();
            public Surface() { AddVisualChild(Drawing); }
            protected override int VisualChildrenCount => 1;
            protected override Visual GetVisualChild(int index) => index == 0 ? Drawing : throw new ArgumentOutOfRangeException(nameof(index));
        }

        private sealed class PlateVisual
        {
            public PlateVisual(ImageBrush[] images, Rect titleBounds, Geometry masthead, Brush titleBrush)
            {
                Images = images;
                TitleBounds = titleBounds;
                Masthead = masthead;
                TitleBrush = titleBrush;
            }
            public ImageBrush[] Images { get; }
            public Rect TitleBounds { get; }
            public Geometry Masthead { get; }
            public Brush TitleBrush { get; }
        }

        public sealed class ProjectionData
        {
            public Cue[] Cues { get; set; }
            public double[] PageTimes { get; set; }
            public ContactPrint[] ContactPrints { get; set; }
            public Dictionary<string, PanelSpec> Panels { get; set; }
            public Dictionary<string, Plate> Plates { get; set; }
            public Dictionary<string, double[]> CoverCrops { get; set; }
            public Dictionary<string, Dictionary<string, JsonElement[]>> CoverPanels { get; set; }
            public Dictionary<string, JsonElement[]> MontageCover { get; set; }
            public Track[] Tracks { get; set; }
            internal Tile[] Tiles;
            internal double SnapsAt => Cues[1].T;
            internal double KickAt => Cues[2].T;
        }
        public sealed class Cue
        {
            public double T { get; set; }
            public string Look { get; set; }
            public string Movement { get; set; }
            public string[] Phrases { get; set; }
            public bool Pose { get; set; }
        }
        public sealed class ContactPrint
        {
            public double T { get; set; }
            public Dictionary<string, double[]> Photos { get; set; }
        }
        public sealed class PanelSpec
        {
            public int[] Bounds { get; set; }
            public int[][] Tiles { get; set; }
        }
        internal sealed class Tile
        {
            public string Panel;
            public Rect Area;
            public int Tone;
            public int Phase;
            public bool Accent;
            public double Stagger;
        }
        public sealed class Plate
        {
            public double Bg { get; set; }
            public Dictionary<string, double[]> Photos { get; set; }
            public TitleSpec Title { get; set; }
        }
        public sealed class TitleSpec
        {
            public string Panel { get; set; }
            public double Opacity { get; set; }
        }
        public sealed class Track
        {
            public Edge[] Edges { get; set; }
            public double Length { get; set; }
        }
        public sealed class Edge
        {
            public double FromX { get; set; }
            public double FromY { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
            public double Start { get; set; }
            public double Distance { get; set; }
            internal Point At(double p) => new Point(FromX + (X - FromX) * p, FromY + (Y - FromY) * p);
        }
    }
}
