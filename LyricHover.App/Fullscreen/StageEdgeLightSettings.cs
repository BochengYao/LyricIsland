using System;
using System.Globalization;
using System.Windows.Media;

namespace LyricHover.App.Fullscreen
{
    public enum StageEdgeAnimation { Orbit, Pulse, Wave, Segments }
    public enum StageEdgeColorSource { Artwork, Preset, Custom }
    public enum StageEdgeColorMode { Gradient, Solid }
    public enum StageEdgePalette
    {
        Aurora, Sunset, Glacier, Theater, Moonlight, Rainbow, Neon, Tide, Forest, Honey, Berry, Polar
    }

    public sealed class StageEdgeLightTuning
    {
        public double FadeMilliseconds { get; set; } = 460;
        public double WaveCount { get; set; } = 3;
        public double SegmentCount { get; set; } = 8;
        public double ActiveSegmentCount { get; set; } = 1;
        public double SegmentGap { get; set; } = 18;

        internal void Normalize()
        {
            FadeMilliseconds = Clamp(FadeMilliseconds, 180, 1200, 460);
            WaveCount = Math.Round(Clamp(WaveCount, 2, 6, 3));
            SegmentCount = Math.Round(Clamp(SegmentCount, 4, 16, 8));
            ActiveSegmentCount = Math.Round(Clamp(ActiveSegmentCount, 1, SegmentCount, 1));
            SegmentGap = Clamp(SegmentGap, 5, 45, 18);
        }

        internal static double Clamp(double value, double min, double max, double fallback) =>
            double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Clamp(value, min, max);
    }

    public sealed class StageEdgeLightSettings
    {
        public StageEdgeAnimation Animation { get; set; } = StageEdgeAnimation.Pulse;
        public StageEdgeColorSource ColorSource { get; set; }
        public StageEdgeColorMode ColorMode { get; set; }
        public StageEdgePalette Preset { get; set; }
        public double BeatSensitivity { get; set; } = 50;
        public string FirstColor { get; set; } = "#75A8FF";
        public string SecondColor { get; set; } = "#DC91FF";
        public StageEdgeLightTuning Orbit { get; set; } = new StageEdgeLightTuning();
        public StageEdgeLightTuning Pulse { get; set; } = new StageEdgeLightTuning();
        public StageEdgeLightTuning Wave { get; set; } = new StageEdgeLightTuning();
        public StageEdgeLightTuning Segments { get; set; } = new StageEdgeLightTuning();

        internal StageEdgeLightTuning CurrentTuning => Animation switch
        {
            StageEdgeAnimation.Pulse => Pulse,
            StageEdgeAnimation.Wave => Wave,
            StageEdgeAnimation.Segments => Segments,
            _ => Orbit
        };

        internal void Normalize()
        {
            if (!Enum.IsDefined(typeof(StageEdgeAnimation), Animation)) Animation = StageEdgeAnimation.Pulse;
            if (!Enum.IsDefined(typeof(StageEdgeColorSource), ColorSource)) ColorSource = StageEdgeColorSource.Artwork;
            if (!Enum.IsDefined(typeof(StageEdgeColorMode), ColorMode)) ColorMode = StageEdgeColorMode.Gradient;
            if (!Enum.IsDefined(typeof(StageEdgePalette), Preset)) Preset = StageEdgePalette.Aurora;
            BeatSensitivity = Math.Round(StageEdgeLightTuning.Clamp(BeatSensitivity, 0, 100, 50));
            FirstColor = ToHex(ParseColor(FirstColor, Color.FromRgb(117, 168, 255)));
            SecondColor = ToHex(ParseColor(SecondColor, Color.FromRgb(220, 145, 255)));
            (Orbit ??= new StageEdgeLightTuning()).Normalize();
            (Pulse ??= new StageEdgeLightTuning()).Normalize();
            (Wave ??= new StageEdgeLightTuning()).Normalize();
            (Segments ??= new StageEdgeLightTuning()).Normalize();
        }

        internal Color[] ResolveColors(AlbumThemePalette artwork)
        {
            var colors = ColorSource switch
            {
                StageEdgeColorSource.Custom => new[] { ParseColor(FirstColor, Colors.White), ParseColor(SecondColor, Colors.White) },
                StageEdgeColorSource.Preset => Preset switch
                {
                    StageEdgePalette.Sunset => FromRgb(0xFF6960, 0xFFC567),
                    StageEdgePalette.Glacier => FromRgb(0x5DB9FF, 0xC0F4FF),
                    StageEdgePalette.Theater => FromRgb(0xFF3558, 0xCB82FF),
                    StageEdgePalette.Moonlight => FromRgb(0xFFF1D3, 0x96A5D6),
                    StageEdgePalette.Rainbow => FromRgb(0xFF436A, 0xFF934B, 0xFFDE55, 0x5DEC78,
                        0x43E4F4, 0x589EFF, 0xAD70FF, 0xFF5BC7, 0xFF436A),
                    StageEdgePalette.Neon => FromRgb(0xFF47BA, 0x4B9FFF, 0x55FFD1, 0xFF47BA),
                    StageEdgePalette.Tide => FromRgb(0x15B3FF, 0x55E5FF, 0x8CFFE1, 0x15B3FF),
                    StageEdgePalette.Forest => FromRgb(0x45DB99, 0xB1EF65, 0xF3FFAB, 0x45DB99),
                    StageEdgePalette.Honey => FromRgb(0xFF8741, 0xFFC648, 0xFFF2AE, 0xFF8741),
                    StageEdgePalette.Berry => FromRgb(0xFF507C, 0xFF8FD0, 0xAC71FF, 0xFF507C),
                    StageEdgePalette.Polar => FromRgb(0xA894FF, 0x99C3FF, 0xE4F4FF, 0xA894FF),
                    _ => FromRgb(0x53F2B5, 0x8E7BFF)
                },
                _ when artwork?.AccentColors?.Count >= 2 =>
                    new[] { Lighten(artwork.AccentColors[0]), Lighten(artwork.AccentColors[1]) },
                _ => FromRgb(0x75A8FF, 0xDC91FF)
            };
            return ColorMode == StageEdgeColorMode.Solid ? new[] { colors[0] } : colors;
        }

        private static Color[] FromRgb(params int[] colors) =>
            Array.ConvertAll(colors, rgb => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

        internal static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        internal static Color ParseColor(string text, Color fallback)
        {
            var hex = text?.Trim().TrimStart('#');
            return hex?.Length == 6 && uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb)
                ? Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb) : fallback;
        }

        private static Color Lighten(Color color)
        {
            var peak = Math.Max(color.R, Math.Max(color.G, color.B));
            var gain = 1.0 / Math.Max((int)peak, 32);
            return Color.FromRgb((byte)(79 + 176 * (color.R * gain)),
                (byte)(79 + 176 * (color.G * gain)), (byte)(79 + 176 * (color.B * gain)));
        }
    }
}
