using System;
using System.Linq;
using LyricHover.Core;

namespace LyricHover.App
{
    internal static class VogueIntroLyrics
    {
        private const string PoseText = "Strike a pose";
        private static readonly TimeSpan[] PoseTimes = { TimeSpan.FromSeconds(53.5), TimeSpan.FromSeconds(64.16) };
        private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(1.35);

        public static bool Matches(TrackIdentity track) => track != null &&
            track.Title.Equals("Vogue", StringComparison.OrdinalIgnoreCase) &&
            track.Artist.Equals("Madonna", StringComparison.OrdinalIgnoreCase) &&
            track.Duration.TotalSeconds >= 314 && track.Duration.TotalSeconds <= 319;

        public static TimedLyrics Complete(TimedLyrics lyrics)
        {
            var poses = PoseTimes.Select(time => lyrics.Lines.FirstOrDefault(line =>
                IsNear(line, time) && line.Text.Trim().TrimEnd('.', '!', '?', '。', '！', '？')
                    .Equals(PoseText, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (poses.All(line => line != null)) return lyrics;

            var existingPose = poses.FirstOrDefault(line => line != null);
            if (existingPose == null && !lyrics.Lines.Any(line => line.Timestamp.TotalSeconds >= 83 &&
                line.Timestamp.TotalSeconds <= 88 && line.Text.TrimStart().StartsWith("Look around", StringComparison.OrdinalIgnoreCase)))
                return lyrics;

            var lines = lyrics.Lines.ToList();
            var translations = lyrics.TranslationLines.ToList();
            var translation = lyrics.GetTranslationForLine(existingPose, Tolerance);
            for (var i = 0; i < PoseTimes.Length; i++)
            {
                if (poses[i] != null) continue;
                var time = PoseTimes[i];
                lines.Add(new LyricLine(time, PoseText));
                if (translation != null && !translations.Any(line => IsNear(line, time)))
                    translations.Add(new LyricLine(time, translation.Text));
            }
            return new TimedLyrics(lines, lyrics.Title, lyrics.Artist, translations, lyrics.TranslationLanguage);
        }

        private static bool IsNear(LyricLine line, TimeSpan time) => (line.Timestamp - time).Duration() <= Tolerance;
    }
}
