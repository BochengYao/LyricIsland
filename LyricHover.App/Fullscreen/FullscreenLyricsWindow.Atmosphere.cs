using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace LyricHover.App.Fullscreen
{
    public partial class FullscreenLyricsWindow
    {
        private AlbumThemePalette edgeArtworkPalette;
        private bool atmosphereOpen;
        private bool loadingAtmosphere;
        private bool previewEdgeLights;

        private void Atmosphere_Click(object sender, RoutedEventArgs e)
        {
            if (atmosphereOpen)
            {
                CancelAtmosphere_Click(sender, e);
                return;
            }
            if (settingsPanelOpen) CancelSettings_Click(sender, e);
            draftSettings = appliedSettings.DeepClone();
            LoadAtmosphereControls();
            SetAtmosphereVisible(true);
        }

        private void SetAtmosphereVisible(bool visible)
        {
            atmosphereOpen = visible;
            SetFullscreenPanelVisibility(AtmospherePanel, visible);
            if (visible)
            {
                RefreshEdgeColors();
                FadeAuxiliaryControls(true);
                AtmosphereScroll.ScrollToTop();
                SongEasterEggsCheck.Focus();
            }
            else
            {
                EdgePalette.IsDropDownOpen = false;
                previewEdgeLights = false;
                StageLights.SetPreview(false);
                EnsureAudioState();
                FadeAuxiliaryControls(true);
                AtmosphereButton.Focus();
            }
        }

        private void ApplyAtmosphere_Click(object sender, RoutedEventArgs e)
        {
            SettingsApplyRequested?.Invoke(this, draftSettings.DeepClone());
            SetAtmosphereVisible(false);
        }

        private void CancelAtmosphere_Click(object sender, RoutedEventArgs e)
        {
            previewEdgeLights = false;
            var updateSongEffect = draftSettings.FullscreenSongEasterEggsEnabled != appliedSettings.FullscreenSongEasterEggsEnabled ||
                draftSettings.FullscreenSuperEasterEggsEnabled != appliedSettings.FullscreenSuperEasterEggsEnabled;
            draftSettings = appliedSettings.DeepClone();
            ConfigureStageLights();
            if (updateSongEffect) UpdateSongEffect();
            SetAtmosphereVisible(false);
        }

        private void ResetAtmosphere_Click(object sender, RoutedEventArgs e)
        {
            previewEdgeLights = false;
            draftSettings.FullscreenStageEdgeLights = false;
            draftSettings.FullscreenStageEdgeLightOptions = new StageEdgeLightSettings();
            draftSettings.FullscreenSongEasterEggsEnabled = true;
            draftSettings.FullscreenSuperEasterEggsEnabled = null;
            LoadAtmosphereControls();
            ConfigureStageLights();
            EnsureAudioState();
            UpdateSongEffect();
        }

        private void LoadAtmosphereControls()
        {
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            loadingAtmosphere = true;
            SongEasterEggsCheck.IsChecked = draftSettings.FullscreenSongEasterEggsEnabled;
            SuperEasterEggsCheck.IsChecked = draftSettings.FullscreenSuperEasterEggsEnabled ??
                draftSettings.FullscreenSongEasterEggsEnabled;
            StageEdgeLightsCheck.IsChecked = draftSettings.FullscreenStageEdgeLights;
            EdgeAnimation.SelectedValue = options.Animation.ToString();
            EdgeColorSource.SelectedValue = options.ColorSource.ToString();
            EdgeColorMode.SelectedValue = options.ColorMode.ToString();
            EdgePalette.SelectedValue = options.Preset.ToString();
            EdgeSensitivity.Value = options.BeatSensitivity;
            LoadEdgeTuning();
            loadingAtmosphere = false;
            RefreshEdgeControls();
        }

        private void LoadEdgeTuning()
        {
            var tuning = draftSettings.FullscreenStageEdgeLightOptions.CurrentTuning;
            EdgeFade.Value = tuning.FadeMilliseconds;
            EdgeWaves.Value = tuning.WaveCount;
            EdgeSegmentCount.Value = tuning.SegmentCount;
            EdgeActiveSegmentCount.Maximum = tuning.SegmentCount;
            EdgeActiveSegmentCount.Value = tuning.ActiveSegmentCount;
            EdgeSegmentGap.Value = tuning.SegmentGap;
        }

        private void AtmosphereOption_Changed(object sender, RoutedEventArgs e)
        {
            if (!atmosphereOpen || loadingAtmosphere) return;
            if (sender == StageEdgeLightsCheck)
            {
                draftSettings.FullscreenStageEdgeLights = StageEdgeLightsCheck.IsChecked == true;
                ConfigureStageLights();
                EnsureAudioState();
            }
            else
            {
                draftSettings.FullscreenSongEasterEggsEnabled = SongEasterEggsCheck.IsChecked == true;
                draftSettings.FullscreenSuperEasterEggsEnabled = SuperEasterEggsCheck.IsChecked == true;
                UpdateSongEffect();
            }
        }

        private void AtmosphereChoice_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!atmosphereOpen || loadingAtmosphere) return;
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            options.Animation = ReadEnumTag(EdgeAnimation, options.Animation);
            options.ColorSource = ReadEnumTag(EdgeColorSource, options.ColorSource);
            options.ColorMode = ReadEnumTag(EdgeColorMode, options.ColorMode);
            options.Preset = ReadEnumTag(EdgePalette, options.Preset);
            if (sender == EdgeAnimation)
            {
                loadingAtmosphere = true;
                LoadEdgeTuning();
                loadingAtmosphere = false;
            }
            ConfigureStageLights();
            EnsureAudioState();
        }

        private void EdgeTuning_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!atmosphereOpen || loadingAtmosphere) return;
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            options.BeatSensitivity = EdgeSensitivity.Value;
            var tuning = options.CurrentTuning;
            tuning.FadeMilliseconds = EdgeFade.Value;
            tuning.WaveCount = EdgeWaves.Value;
            tuning.SegmentCount = System.Math.Round(EdgeSegmentCount.Value);
            loadingAtmosphere = true;
            EdgeActiveSegmentCount.Maximum = tuning.SegmentCount;
            tuning.ActiveSegmentCount = System.Math.Round(EdgeActiveSegmentCount.Value);
            loadingAtmosphere = false;
            tuning.SegmentGap = EdgeSegmentGap.Value;
            StageLights.Configure(draftSettings);
        }

        private void EdgePreview_Click(object sender, RoutedEventArgs e)
        {
            previewEdgeLights = !previewEdgeLights;
            ConfigureStageLights();
            EnsureAudioState();
        }

        private void PickEdgeColor_Click(object sender, RoutedEventArgs e)
        {
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            var first = sender == EdgeFirstColorButton;
            var selected = StageEdgeLightSettings.ParseColor(first ? options.FirstColor : options.SecondColor, Colors.White);
            using (var picker = new System.Windows.Forms.ColorDialog
            {
                FullOpen = true,
                Color = System.Drawing.Color.FromArgb(selected.R, selected.G, selected.B)
            })
            {
                var owner = new ColorDialogOwner(new WindowInteropHelper(this).Handle);
                if (picker.ShowDialog(owner) != System.Windows.Forms.DialogResult.OK) return;
                var color = StageEdgeLightSettings.ToHex(Color.FromRgb(picker.Color.R, picker.Color.G, picker.Color.B));
                if (first) options.FirstColor = color;
                else options.SecondColor = color;
            }
            RefreshEdgeColors();
        }

        private void ConfigureStageLights()
        {
            StageLights.Configure(draftSettings);
            if (!StageLights.Enabled) previewEdgeLights = false;
            StageLights.SetPreview(previewEdgeLights);
            RefreshEdgeControls();
        }

        private void RefreshEdgeControls()
        {
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            var style = options.Animation;
            var enabled = draftSettings.FullscreenStageEdgeLights;
            EdgeOptions.IsEnabled = enabled;
            EdgeOptions.Opacity = enabled ? 1 : 0.58;
            EdgePresetOptions.Visibility = When(options.ColorSource == StageEdgeColorSource.Preset);
            EdgeCustomOptions.Visibility = When(options.ColorSource == StageEdgeColorSource.Custom);
            EdgeSecondColorButton.Visibility = When(options.ColorMode == StageEdgeColorMode.Gradient);
            EdgeFadeRow.Visibility = When(style == StageEdgeAnimation.Pulse || style == StageEdgeAnimation.Segments);
            EdgeWavesRow.Visibility = When(style == StageEdgeAnimation.Wave);
            EdgeSegmentsRow.Visibility = When(style == StageEdgeAnimation.Segments);
            EdgeMotionHint.Visibility = When(enabled && !StageLights.Enabled);
            EdgePreviewButton.IsEnabled = StageLights.Enabled;
            EdgePreviewButton.Content = previewEdgeLights ? "停止试灯" : "试灯";
            RefreshEdgeColors();
        }

        private void SetEdgeArtworkPalette(AlbumThemePalette palette)
        {
            edgeArtworkPalette = palette;
            RefreshEdgeColors();
        }

        private void RefreshEdgeColors()
        {
            var options = draftSettings.FullscreenStageEdgeLightOptions;
            var colors = options.ResolveColors(edgeArtworkPalette);
            StageLights.SetColors(colors);
            if (!atmosphereOpen) return;
            var preview = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            for (var index = 0; index < colors.Length; index++)
                preview.GradientStops.Add(new GradientStop(colors[index], index / (double)System.Math.Max(1, colors.Length - 1)));
            preview.Freeze();
            EdgePalettePreview.Background = colors.Length == 1 ? (Brush)new SolidColorBrush(colors[0]) : preview;
            EdgeFirstHex.Text = options.FirstColor;
            EdgeSecondHex.Text = options.SecondColor;
            EdgeFirstSwatch.Background = new SolidColorBrush(StageEdgeLightSettings.ParseColor(options.FirstColor, Colors.White));
            EdgeSecondSwatch.Background = new SolidColorBrush(StageEdgeLightSettings.ParseColor(options.SecondColor, Colors.White));
        }

        private static Visibility When(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

        private sealed class ColorDialogOwner : System.Windows.Forms.IWin32Window
        {
            public ColorDialogOwner(System.IntPtr handle) => Handle = handle;
            public System.IntPtr Handle { get; }
        }
    }
}
