using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LyricHover.App;
using LyricHover.App.Fullscreen;
using LyricHover.Core;
using LyricHover.Core.Media;

namespace LyricHover.Tests
{
    internal enum FullscreenSongEffectProbeMode
    {
        MapleLeaves,
        PaperStorm,
        SnakeCrawl,
        Snowfall,
        LastChristmas,
        LetItGo,
        Umbrella,
        Levitating,
        BlindingLights,
        Thriller,
        Firework,
        Magic24K,
        TwentyTwo,
        Vogue,
        Lover,
        CalmDown,
        PokerFace
    }

    internal static class FullscreenAnimationProbe
    {
        private static readonly byte[] ProbeArtwork = BuildProbeArtwork();

        public static int Run(FullscreenSongEffectProbeMode mode)
        {
            var settings = new OverlayPlacementSettings
            {
                FullscreenMotionMode = FullscreenMotionMode.Ambient,
                FullscreenRenderQuality = FullscreenRenderQuality.High60Fps,
                FullscreenReduceMotion = false,
                FullscreenSongEasterEggsEnabled = true
            };
            settings.Normalize();

            var lyrics = mode == FullscreenSongEffectProbeMode.Lover ? BuildLoverLyrics() :
                mode == FullscreenSongEffectProbeMode.CalmDown ? BuildCalmDownLyrics() : BuildLyrics();
            var playingSession = BuildSession(MediaPlaybackStatus.Playing, mode);
            var pausedSession = BuildSession(MediaPlaybackStatus.Paused, mode);
            var calmDownCues = mode == FullscreenSongEffectProbeMode.CalmDown ? new CalmDownCues(lyrics, playingSession.Duration) : null;
            var calmDownChorus = calmDownCues?.At(4) ?? calmDownCues?.At(46);
            var window = new FullscreenLyricsWindow(settings)
            {
                WindowState = WindowState.Normal,
                Width = 1280,
                Height = 800,
                Left = 48,
                Top = 48,
                ShowInTaskbar = false
            };

            var runtime = Stopwatch.StartNew();
            var renderSamples = new List<double>(360);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
            var stablePrepared = false;
            var stableCaptured = false;
            var transitionStarted = false;
            var transitionCaptured = false;
            var settledCaptured = false;
            var closed = false;
            var exitCode = 1;
            var outputDirectory = Path.Combine(GetSolutionRoot(), "output", ResolveOutputDirectoryName(mode));
            Directory.CreateDirectory(outputDirectory);

            EventHandler rendering = (sender, args) =>
            {
                var elapsed = runtime.Elapsed.TotalSeconds;
                if (elapsed >= 0.75 && elapsed <= 4.65) renderSamples.Add(elapsed);
            };
            CompositionTarget.Rendering += rendering;

            window.Closed += (sender, args) =>
            {
                if (closed) return;
                closed = true;
                CompositionTarget.Rendering -= rendering;
                timer.Stop();
                Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
            };

            timer.Tick += async (sender, args) =>
            {
                var elapsed = runtime.Elapsed.TotalSeconds;
                if (elapsed < 4.70)
                {
                    var start = mode == FullscreenSongEffectProbeMode.Vogue ? 34.5 :
                        calmDownChorus == null ? 0 : calmDownChorus.Beats[0] - .3;
                    var playbackPosition = TimeSpan.FromSeconds(start + Math.Max(0, elapsed - 0.30));
                    window.Present(CreatePresentation(playingSession, lyrics, playbackPosition));
                    return;
                }

                if (!stablePrepared)
                {
                    stablePrepared = true;
                    window.Present(CreatePresentation(pausedSession, lyrics,
                        TimeSpan.FromSeconds(mode == FullscreenSongEffectProbeMode.Vogue ? 35.58 : 2.82)));
                    return;
                }

                if (!stableCaptured && elapsed >= 5.00)
                {
                    stableCaptured = true;
                    Capture(window, Path.Combine(outputDirectory, "01-before.png"));
                    return;
                }

                if (!transitionStarted && elapsed >= 5.10)
                {
                    transitionStarted = true;
                    // Jump to the next lyric to exercise scale, opacity and centered
                    // scroll together without playback-clock uncertainty.
                    window.Present(CreatePresentation(pausedSession, lyrics,
                        TimeSpan.FromSeconds(mode == FullscreenSongEffectProbeMode.Vogue ? 119.05 : 3.50)));
                    return;
                }

                if (transitionStarted && !transitionCaptured && elapsed >= 5.17)
                {
                    transitionCaptured = true;
                    Capture(window, Path.Combine(outputDirectory, "02-transition-70ms.png"));
                    return;
                }

                if (transitionStarted && !settledCaptured && elapsed >= 5.42)
                {
                    settledCaptured = true;
                    Capture(window, Path.Combine(outputDirectory, "03-settled.png"));
                    CaptureBackgroundAt(window, TimeSpan.FromSeconds(18),
                        Path.Combine(outputDirectory, "04-background-flow-18s.png"));
                    var metrics = Analyze(renderSamples);
                    var effectLayer = window.FindName("SongEffectLayer") as System.Windows.Controls.Canvas;
                    var effectSurface = effectLayer?.Children.OfType<System.Windows.Controls.Canvas>().FirstOrDefault();
                    if (effectLayer != null)
                        Capture(effectLayer, Path.Combine(outputDirectory, "05-song-effect-layer.png"));
                    Console.WriteLine("SONG_EFFECT_PROBE effect={0} surfaces={1} visuals={2}",
                        ResolveEffectName(mode),
                        effectLayer?.Children.Count ?? 0, effectSurface?.Children.Count ??
                        (mode == FullscreenSongEffectProbeMode.Vogue || mode == FullscreenSongEffectProbeMode.Lover ||
                            mode == FullscreenSongEffectProbeMode.CalmDown || mode == FullscreenSongEffectProbeMode.PokerFace
                            ? effectLayer?.Children.Count ?? 0 : 0));
                    Console.WriteLine(
                        "ANIMATION_PROBE frames={0} median_ms={1:F2} p95_ms={2:F2} max_ms={3:F2} jank_frames={4}",
                        metrics.FrameCount, metrics.MedianMilliseconds, metrics.P95Milliseconds,
                        metrics.MaxMilliseconds, metrics.JankFrames);
                    Console.WriteLine("ANIMATION_PROBE_OUTPUT " + outputDirectory);
                    exitCode = metrics.FrameCount >= 100 && metrics.P95Milliseconds <= 40 &&
                        metrics.JankFrames <= Math.Max(3, metrics.FrameCount / 20) ? 0 : 1;
                    timer.Stop();
                    if (mode == FullscreenSongEffectProbeMode.PokerFace)
                    {
                        if (effectLayer == null || !effectLayer.Children.OfType<PokerFaceProjectionRenderer>().Any()) exitCode = 1;
                        foreach (var scene in new[] { ("rows", 29d), ("domino", 60d), ("groups", 76d), ("bridge", 150d), ("crossflip", 165d) })
                        {
                            window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(scene.Item2)));
                            await Task.Delay(350);
                            Capture(window, Path.Combine(outputDirectory, scene.Item1 + ".png"));
                        }
                        Capture(effectLayer, Path.Combine(outputDirectory, "paused-before.png"));
                        await Task.Delay(400);
                        Capture(effectLayer, Path.Combine(outputDirectory, "paused-after.png"));
                        if (!File.ReadAllBytes(Path.Combine(outputDirectory, "paused-before.png")).SequenceEqual(File.ReadAllBytes(Path.Combine(outputDirectory, "paused-after.png")))) exitCode = 1;
                        window.Present(CreatePresentation(playingSession, lyrics, TimeSpan.FromSeconds(60)));
                        await Task.Delay(350);
                        var settingsButton = (Button)window.FindName("SettingsToggleButton");
                        if (!await MeasurePanelOpening(settingsButton, "appearance")) exitCode = 1;

                        var settingsPanel = (SettingsGlassChrome)window.FindName("SettingsPanel");
                        var coexist = settingsPanel.IsVisible && SettingsGlass.GetEnabled(settingsPanel) &&
                            effectLayer?.Children.OfType<PokerFaceProjectionRenderer>().Any() == true;
                        Console.WriteLine("GLASS_AND_SONG_EFFECT coexist={0}", coexist);
                        Capture(window, Path.Combine(outputDirectory, "glass-settings-on-poker-face.png"));
                        if (!coexist) exitCode = 1;
                        await Task.Delay(350);
                        var atmosphereButton = (Button)window.FindName("AtmosphereButton");
                        if (!await MeasurePanelOpening(atmosphereButton, "atmosphere")) exitCode = 1;
                        var atmospherePanel = (SettingsGlassChrome)window.FindName("AtmospherePanel");
                        var sameSize = settingsPanel.RenderSize == atmospherePanel.RenderSize;
                        Console.WriteLine("FULLSCREEN_PANEL_SIZE shared={0} size={1}", sameSize, atmospherePanel.RenderSize);
                        if (!sameSize) exitCode = 1;
                        var superEasterEggs = (CheckBox)window.FindName("SuperEasterEggsCheck");
                        var edgeLights = (CheckBox)window.FindName("StageEdgeLightsCheck");
                        edgeLights.IsChecked = true;
                        ((SettingsSegmentSelector)window.FindName("EdgeAnimation")).SelectedValue = "Segments";
                        ((RefractionSlider)window.FindName("EdgeActiveSegmentCount")).Value = 2;
                        ((SettingsSegmentSelector)window.FindName("EdgeColorSource")).SelectedValue = "Preset";
                        ((ComboBox)window.FindName("EdgePalette")).SelectedValue = "Rainbow";
                        ((Button)window.FindName("EdgePreviewButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        await Task.Delay(590);
                        var atmosphereCoexist = atmospherePanel.IsVisible && superEasterEggs.IsChecked == true &&
                            effectLayer?.Children.OfType<PokerFaceProjectionRenderer>().Any() == true;
                        Console.WriteLine("ATMOSPHERE_AND_SONG_EFFECT coexist={0}", atmosphereCoexist);
                        Capture(window, Path.Combine(outputDirectory, "atmosphere-panel.png"));
                        if (!atmosphereCoexist) exitCode = 1;
                        var sensitivity = (RefractionSlider)window.FindName("EdgeSensitivity");
                        if (sensitivity.CanRefract && SettingsGlass.GetEnabled(sensitivity))
                        {
                            var privateInstance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                            var switchKnob = (SettingsGlassChrome)edgeLights.Template.FindName("SwitchKnob", edgeLights);
                            switchKnob.SetSwitchPointerHeld(true);
                            typeof(RefractionSlider).GetMethod("LiftThumb", privateInstance).Invoke(sensitivity, null);
                            await Task.Delay(200);
                            var radius = (double)typeof(SettingsGlassChrome).GetField("sampleBlurRadius", privateInstance).GetValue(switchKnob);
                            var lens = (Border)typeof(RefractionSlider).GetField("lens", privateInstance).GetValue(sensitivity);
                            var pressedGlass = switchKnob.Lens > 0.9 && radius == 0 && lens.IsVisible && lens.Opacity > 0.9;
                            Console.WriteLine("CLEAR_PRESSED_GLASS active={0}", pressedGlass);
                            Capture(window, Path.Combine(outputDirectory, "pressed-glass.png"));
                            switchKnob.SetSwitchPointerHeld(false);
                            typeof(RefractionSlider).GetMethod("StopLift", privateInstance).Invoke(sensitivity, null);
                            if (!pressedGlass) exitCode = 1;
                        }

                        Console.WriteLine("POKER_FACE_PREVIEW exit={0}", exitCode);
                    }
                    else if (mode == FullscreenSongEffectProbeMode.Vogue)
                    {
                        window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(209.35)));
                        Capture(window, Path.Combine(outputDirectory, "06-third-chorus-uplights.png"));
                        window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(254.20)));
                        Capture(window, Path.Combine(outputDirectory, "07-fashion-montage.png"));
                        window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(127.20)));
                        Capture(window, Path.Combine(outputDirectory, "08-cover-rearrangement.png"));
                        CaptureVogueEditorialCues(window, pausedSession, lyrics, outputDirectory);
                        if (!await ProbeVogueTrackSwitch(window, pausedSession, lyrics, settings, outputDirectory))
                            exitCode = 1;
                    }
                    else if (mode == FullscreenSongEffectProbeMode.Lover)
                    {
                        foreach (var scene in new[] { ("intro", 4d), ("first-refrain", 42.1), ("bridge", 94d), ("final-refrain", 127.1) })
                        {
                            window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(scene.Item2)));
                            await Task.Delay(650);
                            Capture(window, Path.Combine(outputDirectory, scene.Item1 + ".png"));
                        }
                        var mark = (System.Windows.Controls.Image)window.FindName("LoverAlbumMark");
                        var cover = (System.Windows.Controls.Image)window.FindName("ArtworkImage");
                        var lyricsStack = (System.Windows.Controls.StackPanel)window.FindName("LyricsStack");
                        var firstLine = (System.Windows.Controls.Grid)((System.Windows.Controls.Border)lyricsStack.Children[0]).Child;
                        var firstPrimary = firstLine.Children.OfType<System.Windows.Controls.StackPanel>().Single()
                            .Children.OfType<LyricHover.App.Modules.WordTrackingTextBlock>().Single();
                        var fontLoaded = firstPrimary.EnglishFontFamily.GetTypefaces().Any(face =>
                            face.TryGetGlyphTypeface(out var glyphs) && glyphs.FamilyNames.Values.Any(name => name.StartsWith("Kalam", StringComparison.Ordinal)));
                        var signatureRows = lyricsStack.Children.OfType<System.Windows.Controls.Border>()
                            .Select(border => ((System.Windows.Controls.Grid)border.Child).Children.OfType<System.Windows.Controls.StackPanel>().Single())
                            .Where(row => row.Children.OfType<System.Windows.Controls.TextBlock>().Any(block =>
                                block.Inlines.OfType<System.Windows.Documents.InlineUIContainer>().Any())).ToArray();
                        var finalSignature = signatureRows.Length == 1 &&
                            signatureRows[0].Children.OfType<LyricHover.App.Modules.WordTrackingTextBlock>().Single().Visibility == Visibility.Collapsed;
                        var beforeDrift = Path.Combine(outputDirectory, "paused-clouds-before.png");
                        var afterDrift = Path.Combine(outputDirectory, "paused-clouds-after.png");
                        Capture(effectLayer, beforeDrift);
                        await Task.Delay(1500);
                        Capture(effectLayer, afterDrift);
                        var cloudsDrifted = !File.ReadAllBytes(beforeDrift).SequenceEqual(File.ReadAllBytes(afterDrift));
                        var coverAndMark = cover.IsVisible && cover.Source != null && mark.IsVisible && mark.Source != null;
                        var stillMarkOnAlbum = ProbeLoverAlbumMark(window, mark, pausedSession, lyrics);
                        Console.WriteLine("LOVER_PREVIEW font={0} cover={1} mark={2} paused_cloud_drift={3} final_signature={4}",
                            fontLoaded, coverAndMark, stillMarkOnAlbum, cloudsDrifted, finalSignature);
                        if (!fontLoaded || !coverAndMark || !stillMarkOnAlbum || !cloudsDrifted || !finalSignature) exitCode = 1;
                    }
                    else if (mode == FullscreenSongEffectProbeMode.CalmDown)
                    {
                        if (calmDownChorus == null)
                        {
                            exitCode = 1;
                        }
                        else
                        {
                            foreach (var scene in new[] { ("pool", calmDownChorus.Beats[0] - 2),
                                ("three-rainbows", calmDownChorus.Beats[2] + .23),
                                ("five-rainbows", calmDownChorus.Beats[4] + .36), ("release", calmDownChorus.Settle + .55) })
                            {
                                window.Present(CreatePresentation(pausedSession, lyrics, TimeSpan.FromSeconds(scene.Item2)));
                                await Task.Delay(630);
                                Capture(window, Path.Combine(outputDirectory, scene.Item1 + ".png"));
                            }
                            Console.WriteLine("CALM_DOWN_BEATS " + string.Join(", ", calmDownChorus.Beats));
                            if (calmDownChorus.Beats[0] > 40 && new[] { 46, 58, 108, 120, 142, 154 }
                                .Any(second => calmDownCues.At(second)?.Beats.Count != 5)) exitCode = 1;
                        }
                        var cover = (System.Windows.Controls.Image)window.FindName("ArtworkImage");
                        var mark = (System.Windows.Controls.Image)window.FindName("LoverAlbumMark");
                        if (!(effectLayer?.Children.OfType<CalmDownPoolRenderer>().SingleOrDefault()?.IsActive == true) ||
                            !cover.IsVisible || cover.Source == null || !mark.IsVisible) exitCode = 1;
                    }
                    window.Close();
                }
            };

            window.Present(CreatePresentation(playingSession, lyrics, TimeSpan.Zero));
            window.Show();
            timer.Start();
            Dispatcher.Run();
            window.Dispose();
            return exitCode;
        }

        private static bool ProbeLoverAlbumMark(FullscreenLyricsWindow window, System.Windows.Controls.Image mark,
            MediaSessionSnapshot session, TimedLyrics lyrics)
        {
            var artistAlbum = (System.Windows.Controls.TextBlock)window.FindName("ArtistAlbumText");
            session.Title = "Cruel Summer";
            session.Album = string.Empty;
            window.Present(CreatePresentation(session, lyrics, TimeSpan.Zero));
            var keptMark = mark.Visibility == Visibility.Visible && artistAlbum.Text == "Taylor Swift";
            session.Title = "Red";
            session.Artist = "Taylor Swift";
            session.Album = "Red";
            window.Present(CreatePresentation(session, lyrics, TimeSpan.Zero));
            return keptMark && mark.Visibility == Visibility.Collapsed && artistAlbum.Text.EndsWith(" — Red", StringComparison.Ordinal);
        }

        private static void CaptureVogueEditorialCues(FullscreenLyricsWindow window, MediaSessionSnapshot vogue,
            TimedLyrics lyrics, string outputDirectory)
        {
            var second = new LyricLine(TimeSpan.FromSeconds(64.16), "Strike a pose");
            var intro = VogueIntroLyrics.Complete(new TimedLyrics(new[] { second }, "Vogue", "Madonna"));
            foreach (var frame in new[]
            {
                (53.70, intro, "12-first-pose.png"),
                (64.32, intro, "13-second-pose.png"),
                (64.87, intro, "14-second-pose-release.png"),
                (249.35, lyrics, "15-contact-sheet-wide.png"),
                (251.38, lyrics, "16-contact-sheet-close.png"),
                (120.04, lyrics, "17-mirror-sweep-left.png"),
                (120.32, lyrics, "18-mirror-sweep-right.png"),
                (120.65, lyrics, "19-mirror-sweep-cleared.png"),
                (207.86, lyrics, "20-bridge-split-portrait.png"),
                (207.88, lyrics, "21-third-chorus-aligned-portrait.png"),
                (209.17, lyrics, "22-third-chorus-mirror-sweep.png")
            })
            {
                window.Present(CreatePresentation(vogue, frame.Item2, TimeSpan.FromSeconds(frame.Item1)));
                Capture(window, Path.Combine(outputDirectory, frame.Item3));
            }
        }

        private static async Task<bool> ProbeVogueTrackSwitch(FullscreenLyricsWindow window, MediaSessionSnapshot vogue,
            TimedLyrics lyrics, OverlayPlacementSettings settings, string outputDirectory)
        {
            var ordinary = new MediaSessionSnapshot
            {
                SessionId = vogue.SessionId,
                Title = "Ordinary track",
                Artist = "Animation probe",
                Duration = TimeSpan.FromSeconds(200),
                PlaybackStatus = MediaPlaybackStatus.Paused,
                ArtworkBytes = BuildProbeArtwork(true)
            };
            var normalLyrics = new TimedLyrics(new[] { new LyricLine(TimeSpan.Zero, "The previous song 上一首歌") });
            var normalTrack = CreatePresentation(ordinary, normalLyrics, TimeSpan.Zero);
            var vogueTrack = CreatePresentation(vogue, lyrics, TimeSpan.FromSeconds(119.05));
            var previous = (Image)window.FindName("PreviousSongScene");
            var cover = (Grid)window.FindName("ArtworkFrame");
            var lyricsPanel = (Grid)window.FindName("LyricsPanel");

            window.Present(normalTrack);
            var fadedOut = previous.Source != null && cover.Visibility == Visibility.Visible;
            await Task.Delay(730);
            var normalSettled = previous.Source == null;
            Capture(window, Path.Combine(outputDirectory, "09-before-vogue.png"));

            window.Present(vogueTrack);
            var fadedIn = previous.Source != null && cover.Visibility == Visibility.Hidden;
            await Task.Delay(270);
            var blended = previous.Opacity > 0 && previous.Opacity < 1 && lyricsPanel.Opacity == 0;
            Capture(window, Path.Combine(outputDirectory, "10-into-vogue.png"));
            await Task.Delay(460);
            var vogueSettled = previous.Source == null && lyricsPanel.Opacity == 1;
            Capture(window, Path.Combine(outputDirectory, "11-vogue-settled.png"));

            window.Present(normalTrack);
            var outgoing = previous.Source;
            await Task.Delay(140);
            window.Present(vogueTrack);
            var reversed = previous.Source;
            window.Present(vogueTrack);
            var reversedCleanly = outgoing != null && reversed != null && !ReferenceEquals(outgoing, reversed) &&
                ReferenceEquals(reversed, previous.Source);
            await Task.Delay(730);
            var reversalSettled = previous.Source == null;

            settings.FullscreenReduceMotion = true;
            window.ApplyCommittedSettings(settings);
            window.Present(normalTrack);
            window.Present(vogueTrack);
            var reducedMotion = previous.Source == null;
            settings.FullscreenReduceMotion = false;
            settings.FullscreenRenderQuality = FullscreenRenderQuality.Static;
            window.ApplyCommittedSettings(settings);
            window.Present(normalTrack);
            window.Present(vogueTrack);
            var staticQuality = previous.Source == null;
            Console.WriteLine(
                $"VOGUE_TRACK_SWITCH enter={fadedIn} exit={fadedOut} blend={blended} settled={normalSettled && vogueSettled} " +
                $"rapid_switch={reversedCleanly && reversalSettled} reduced_motion={reducedMotion} static_quality={staticQuality}");
            return fadedOut && fadedIn && blended && normalSettled && vogueSettled && reversedCleanly &&
                reversalSettled && reducedMotion && staticQuality;
        }

        private static TimedLyrics BuildLyrics()
        {
            var lines = new List<LyricLine>();
            for (var index = 0; index < 18; index++)
            {
                var timestamp = TimeSpan.FromMilliseconds(index * 700);
                var text = index % 3 == 0
                    ? "Smooth lyrics 混合文字第 " + index + " 行"
                    : index % 3 == 1
                        ? "动画必须保持清晰并且持续居中 " + index
                        : "No duplicate glyph layer during scale " + index;
                var words = BuildWords(text);
                lines.Add(new LyricLine(timestamp, text, words));
            }
            return new TimedLyrics(lines, "animation-probe", "LyricHover");
        }

        private static TimedLyrics BuildCalmDownLyrics()
        {
            var path = Environment.GetEnvironmentVariable("LYRICHOVER_CALM_DOWN_PROBE_LYRICS");
            if (!string.IsNullOrEmpty(path)) return LyricsPackageParser.Parse(File.ReadAllText(path));
            return new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "Let's go by the pool"),
                new LyricLine(TimeSpan.FromSeconds(3.65), "Oh-oh, oh-oh, oh-oh, oh-oh, oh-oh"),
                new LyricLine(TimeSpan.FromSeconds(5.88), "You need to calm down"),
                new LyricLine(TimeSpan.FromSeconds(7.15), "Take it slow")
            });
        }

        private static TimedLyrics BuildLoverLyrics()
        {
            var chorus = new[] { new LyricWord(TimeSpan.FromSeconds(.9), TimeSpan.FromSeconds(2.6), "lover") };
            var lines = new[]
            {
                new LyricLine(TimeSpan.FromSeconds(9), "Meet me where the daylight turns to rose"),
                new LyricLine(TimeSpan.FromSeconds(30), "We'll watch the sky together"),
                new LyricLine(TimeSpan.FromSeconds(40), "My lover", chorus),
                new LyricLine(TimeSpan.FromSeconds(50), "Every color softens in the evening"),
                new LyricLine(TimeSpan.FromSeconds(90), "Ladies and gentlemen, will you please stand?"),
                new LyricLine(TimeSpan.FromSeconds(93), "Put your hand in mine beneath the evening sky"),
                new LyricLine(TimeSpan.FromSeconds(121), "Always and forever, my"),
                new LyricLine(TimeSpan.FromSeconds(125), "Lover", chorus)
            };
            var translations = new[]
            {
                new LyricLine(TimeSpan.FromSeconds(40), "我的爱人"),
                new LyricLine(TimeSpan.FromSeconds(93), "请在黄昏的天空下牵起我的手"),
                new LyricLine(TimeSpan.FromSeconds(125), "我的爱人")
            };
            return new TimedLyrics(lines, "Lover", "Taylor Swift", translations);
        }

        private static IReadOnlyList<LyricWord> BuildWords(string text)
        {
            var tokens = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var words = new List<LyricWord>(tokens.Length);
            for (var index = 0; index < tokens.Length; index++)
                words.Add(new LyricWord(TimeSpan.FromMilliseconds(index * 120), TimeSpan.FromMilliseconds(150), tokens[index]));
            return words;
        }

        private static MediaSessionSnapshot BuildSession(MediaPlaybackStatus status, FullscreenSongEffectProbeMode mode)
        {
            var title = "All Too Well (10 Minute Version) [Taylor's Version] [From The Vault]";
            var album = "Red (Taylor's Version)";
            var artist = "Taylor Swift";
            if (mode == FullscreenSongEffectProbeMode.PaperStorm)
            {
                title = "Fortnight (feat. Post Malone)";
                album = "THE TORTURED POETS DEPARTMENT";
            }
            else if (mode == FullscreenSongEffectProbeMode.SnakeCrawl)
            {
                title = "Look What You Made Me Do";
                album = "reputation";
            }
            else if (mode == FullscreenSongEffectProbeMode.Snowfall)
            {
                title = "All I Want for Christmas Is You";
                album = "Merry Christmas";
                artist = "Mariah Carey";
            }
            else if (mode == FullscreenSongEffectProbeMode.LastChristmas)
            {
                title = "Last Christmas";
                album = "Music from the Edge of Heaven";
                artist = "Wham!";
            }
            else if (mode == FullscreenSongEffectProbeMode.LetItGo)
            {
                title = "Let It Go";
                album = "Frozen";
                artist = "Idina Menzel";
            }
            else if (mode == FullscreenSongEffectProbeMode.Umbrella)
            {
                title = "Umbrella (feat. JAY-Z)";
                album = "Good Girl Gone Bad";
                artist = "Rihanna";
            }
            else if (mode == FullscreenSongEffectProbeMode.Levitating)
            {
                title = "Levitating";
                album = "Future Nostalgia";
                artist = "Dua Lipa";
            }
            else if (mode == FullscreenSongEffectProbeMode.BlindingLights)
            {
                title = "Blinding Lights";
                album = "After Hours";
                artist = "The Weeknd";
            }
            else if (mode == FullscreenSongEffectProbeMode.Thriller)
            {
                title = "Thriller";
                album = "Thriller";
                artist = "Michael Jackson";
            }
            else if (mode == FullscreenSongEffectProbeMode.Firework)
            {
                title = "Firework";
                album = "Teenage Dream";
                artist = "Katy Perry";
            }
            else if (mode == FullscreenSongEffectProbeMode.Magic24K)
            {
                title = "24K Magic";
                album = "24K Magic";
                artist = "Bruno Mars";
            }
            else if (mode == FullscreenSongEffectProbeMode.TwentyTwo)
            {
                title = "22 (Taylor's Version)";
                album = "Red (Taylor's Version)";
            }
            else if (mode == FullscreenSongEffectProbeMode.Vogue)
            {
                title = "Vogue";
                album = "Celebration";
                artist = "Madonna";
            }
            else if (mode == FullscreenSongEffectProbeMode.Lover)
            {
                title = "Lover";
                album = "Lover";
                artist = "Taylor Swift — Lover";
            }
            else if (mode == FullscreenSongEffectProbeMode.CalmDown)
            {
                title = "You Need to Calm Down";
                album = "Lover";
            }
            if (mode == FullscreenSongEffectProbeMode.PokerFace) { title = "Poker Face"; artist = "Lady Gaga"; album = "The Fame"; }
            return new MediaSessionSnapshot
            {
                SessionId = "fullscreen-animation-probe",
                Title = title,
                Artist = artist,
                Album = album,
                Duration = TimeSpan.FromSeconds(mode == FullscreenSongEffectProbeMode.PokerFace ? 237 : mode == FullscreenSongEffectProbeMode.Vogue ? 316 :
                    mode == FullscreenSongEffectProbeMode.Lover ? 221 : mode == FullscreenSongEffectProbeMode.CalmDown &&
                    !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LYRICHOVER_CALM_DOWN_PROBE_LYRICS")) ? 171 : 13),
                PlaybackStatus = status,
                ArtworkBytes = mode == FullscreenSongEffectProbeMode.Lover || mode == FullscreenSongEffectProbeMode.CalmDown
                    ? ReadLoverProbeArtwork() : ProbeArtwork
            };
        }

        private static byte[] ReadLoverProbeArtwork()
        {
            var path = Environment.GetEnvironmentVariable("LYRICHOVER_LOVER_PROBE_ARTWORK");
            return string.IsNullOrWhiteSpace(path) ? ProbeArtwork : File.ReadAllBytes(path);
        }

        private static string ResolveOutputDirectoryName(FullscreenSongEffectProbeMode mode)
        {
            if (mode == FullscreenSongEffectProbeMode.PaperStorm) return "fullscreen-paper-probe";
            if (mode == FullscreenSongEffectProbeMode.SnakeCrawl) return "fullscreen-snake-probe";
            if (mode == FullscreenSongEffectProbeMode.Snowfall) return "fullscreen-snow-probe";
            if (mode == FullscreenSongEffectProbeMode.LastChristmas) return "fullscreen-last-christmas-probe";
            if (mode == FullscreenSongEffectProbeMode.LetItGo) return "fullscreen-let-it-go-probe";
            if (mode == FullscreenSongEffectProbeMode.Umbrella) return "fullscreen-umbrella-probe";
            if (mode == FullscreenSongEffectProbeMode.Levitating) return "fullscreen-levitating-probe";
            if (mode == FullscreenSongEffectProbeMode.BlindingLights) return "fullscreen-blinding-lights-probe";
            if (mode == FullscreenSongEffectProbeMode.Thriller) return "fullscreen-thriller-probe";
            if (mode == FullscreenSongEffectProbeMode.Firework) return "fullscreen-firework-probe";
            if (mode == FullscreenSongEffectProbeMode.Magic24K) return "fullscreen-24k-magic-probe";
            if (mode == FullscreenSongEffectProbeMode.TwentyTwo) return "fullscreen-22-probe";
            if (mode == FullscreenSongEffectProbeMode.Vogue) return "fullscreen-vogue-probe";
            if (mode == FullscreenSongEffectProbeMode.Lover) return "fullscreen-lover-probe";
            if (mode == FullscreenSongEffectProbeMode.CalmDown) return "fullscreen-calm-down-probe";
            if (mode == FullscreenSongEffectProbeMode.PokerFace) return "fullscreen-poker-face-probe";
            return "fullscreen-animation-probe";
        }

        private static string ResolveEffectName(FullscreenSongEffectProbeMode mode)
        {
            if (mode == FullscreenSongEffectProbeMode.PaperStorm) return "paper-storm";
            if (mode == FullscreenSongEffectProbeMode.SnakeCrawl) return "snake-crawl";
            if (mode == FullscreenSongEffectProbeMode.Snowfall) return "snowfall";
            if (mode == FullscreenSongEffectProbeMode.LastChristmas) return "last-christmas-snowfall";
            if (mode == FullscreenSongEffectProbeMode.LetItGo) return "ice-snowfall";
            if (mode == FullscreenSongEffectProbeMode.Umbrella) return "rain-streaks";
            if (mode == FullscreenSongEffectProbeMode.Levitating) return "cosmic-drift";
            if (mode == FullscreenSongEffectProbeMode.BlindingLights) return "neon-speed-lines";
            if (mode == FullscreenSongEffectProbeMode.Thriller) return "bat-swarm";
            if (mode == FullscreenSongEffectProbeMode.Firework) return "edge-fireworks";
            if (mode == FullscreenSongEffectProbeMode.Magic24K) return "gold-confetti";
            if (mode == FullscreenSongEffectProbeMode.TwentyTwo) return "falling-ribbons";
            if (mode == FullscreenSongEffectProbeMode.Vogue) return VogueProjectionRenderer.EffectType;
            if (mode == FullscreenSongEffectProbeMode.Lover) return LoverCloudRenderer.EffectType;
            if (mode == FullscreenSongEffectProbeMode.CalmDown) return CalmDownPoolRenderer.EffectType;
            if (mode == FullscreenSongEffectProbeMode.PokerFace) return PokerFaceProjectionRenderer.EffectType;
            return "maple-leaves";
        }

        private static byte[] BuildProbeArtwork(bool mirrored = false)
        {
            using (var bitmap = new System.Drawing.Bitmap(512, 512))
            using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
            using (var stream = new MemoryStream())
            {
                graphics.Clear(System.Drawing.Color.FromArgb(18, 22, 50));
                using (var magenta = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(178, 28, 112)))
                using (var orange = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(220, 105, 42)))
                using (var blue = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(42, 88, 184)))
                using (var violet = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(92, 42, 142)))
                {
                    graphics.FillEllipse(magenta, -100, -80, 430, 430);
                    graphics.FillEllipse(orange, 250, -60, 360, 360);
                    graphics.FillEllipse(blue, -80, 260, 370, 370);
                    graphics.FillEllipse(violet, 220, 220, 390, 390);
                }
                if (mirrored) bitmap.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipX);
                bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                return stream.ToArray();
            }
        }

        private static FullscreenLyricsPresentation CreatePresentation(
            MediaSessionSnapshot session,
            TimedLyrics lyrics,
            TimeSpan position)
        {
            return new FullscreenLyricsPresentation
            {
                Session = session,
                Lyrics = lyrics,
                Position = position,
                LyricsSearchFinished = true
            };
        }

        private static void Capture(FrameworkElement element, string path)
        {
            element.UpdateLayout();
            var width = Math.Max(1, (int)Math.Round(element.ActualWidth));
            var height = Math.Max(1, (int)Math.Round(element.ActualHeight));
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(path)) encoder.Save(stream);
        }

        private static void CaptureBackgroundAt(FullscreenLyricsWindow window, TimeSpan time, string path)
        {
            var background = (FrameworkElement)window.FindName("AmbientBackground");
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            background.GetType().GetMethod("Stop", flags)?.Invoke(background, null);
            background.GetType().GetMethod("RenderFrame", flags)?.Invoke(background, new object[] { time });
            Capture(window, path);
        }

        private static async Task<bool> MeasurePanelOpening(Button button, string panel)
        {
            var watch = Stopwatch.StartNew();
            var samples = new List<double> { 0 };
            EventHandler rendering = (sender, args) => samples.Add(watch.Elapsed.TotalSeconds);
            CompositionTarget.Rendering += rendering;
            double clickMilliseconds;
            try
            {
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                clickMilliseconds = watch.Elapsed.TotalMilliseconds;
                await Task.Delay(280);
            }
            finally { CompositionTarget.Rendering -= rendering; }
            var metrics = Analyze(samples);
            Console.WriteLine("PANEL_OPEN panel={0} click_ms={1:F2} frames={2} p95_ms={3:F2} max_ms={4:F2}",
                panel, clickMilliseconds, metrics.FrameCount, metrics.P95Milliseconds, metrics.MaxMilliseconds);
            return metrics.FrameCount >= 6 && metrics.P95Milliseconds <= 40 && metrics.MaxMilliseconds <= 75;
        }

        private static ProbeMetrics Analyze(IReadOnlyList<double> samples)
        {
            var intervals = new List<double>(Math.Max(0, samples.Count - 1));
            for (var index = 1; index < samples.Count; index++)
                intervals.Add((samples[index] - samples[index - 1]) * 1000);
            intervals.Sort();
            if (intervals.Count == 0) return new ProbeMetrics();
            var median = Percentile(intervals, 0.50);
            var p95 = Percentile(intervals, 0.95);
            var threshold = Math.Max(40, median * 2.5);
            return new ProbeMetrics
            {
                FrameCount = intervals.Count,
                MedianMilliseconds = median,
                P95Milliseconds = p95,
                MaxMilliseconds = intervals[intervals.Count - 1],
                JankFrames = intervals.Count(value => value > threshold)
            };
        }

        private static double Percentile(IReadOnlyList<double> sorted, double percentile)
        {
            var index = (int)Math.Round((sorted.Count - 1) * percentile);
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, index))];
        }

        private static string GetSolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyricHover.sln")))
                directory = directory.Parent;
            return directory?.FullName ?? Directory.GetCurrentDirectory();
        }

        private sealed class ProbeMetrics
        {
            public int FrameCount { get; set; }
            public double MedianMilliseconds { get; set; }
            public double P95Milliseconds { get; set; }
            public double MaxMilliseconds { get; set; }
            public int JankFrames { get; set; }
        }
    }
}
