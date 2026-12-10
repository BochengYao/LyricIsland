using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LyricHover.Core;

namespace LyricHover.App.Fullscreen
{
    internal sealed class CalmDownCues
    {
        internal const int BeatCount = 5;
        private const double QuarterNote = 60.0 / 85;
        private const double AlbumFirstOh = 45.72;
        private static readonly int[] AlbumRefrainBeats = { 0, 16, 88, 104, 136, 152 };
        private static readonly Regex Oh = new Regex(@"\boh\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex SustainedOh = new Regex(@"\bo+h{3,}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly List<Chorus> choruses = new List<Chorus>();

        public CalmDownCues(TimedLyrics lyrics, TimeSpan duration = default)
        {
            // The album master repeats five pairs on consecutive quarter notes. The intro
            // phase is estimated from the six aligned lyric timestamps for this recording.
            if (duration.TotalSeconds >= 170 && duration.TotalSeconds <= 172.5)
            {
                foreach (var offset in AlbumRefrainBeats)
                {
                    var start = AlbumFirstOh + offset * QuarterNote;
                    choruses.Add(new Chorus(FiveQuarterNotes(start), start + 6.75 * QuarterNote));
                }
                return;
            }
            if (lyrics == null) return;
            var lines = lyrics.Lines;
            for (var i = 0; i < lines.Count; i++)
            {
                if (SustainedOh.IsMatch(lines[i].Text) && Oh.Matches(lines[i].Text).Count < BeatCount)
                {
                    var following = i + 1 < lines.Count ? lines[i + 1].Timestamp.TotalSeconds : double.NaN;
                    AddSustainedChorus(lines[i], following);
                    continue;
                }
                if (!Oh.IsMatch(lines[i].Text)) continue;
                var start = i;
                while (i + 1 < lines.Count && Oh.IsMatch(lines[i + 1].Text) &&
                    (lines[i + 1].Timestamp - lines[i].Timestamp).TotalSeconds <= 2.2) i++;
                var next = i + 1 < lines.Count ? lines[i + 1].Timestamp.TotalSeconds : double.NaN;
                AddChorus(lines.Skip(start).Take(i - start + 1), next);
            }
        }

        private void AddSustainedChorus(LyricLine line, double nextLine)
        {
            // Some providers collapse all five Oh-oh pairs into one long vocalization.
            var word = line.Words.FirstOrDefault(item => SustainedOh.IsMatch(item.Text));
            var start = (line.Timestamp + (word?.Offset ?? TimeSpan.Zero)).TotalSeconds;
            var wordDuration = word?.Duration.TotalSeconds ?? 0;
            var available = nextLine - start;
            var duration = wordDuration >= 2 ? wordDuration : available >= 2 ? available : 4.8;
            duration = Math.Clamp(duration, 2.2, 7);
            var end = Math.Max(start + duration, start + 4.5 * QuarterNote);
            choruses.Add(new Chorus(FiveQuarterNotes(start), end));
        }

        private static double[] FiveQuarterNotes(double start) =>
            Enumerable.Range(0, BeatCount).Select(i => start + i * QuarterNote).ToArray();

        private void AddChorus(IEnumerable<LyricLine> lines, double nextLine)
        {
            var section = lines.ToArray();
            var count = section.Sum(line => Oh.Matches(line.Text).Count);
            if (count < BeatCount) return;
            var start = section[0].Timestamp.TotalSeconds;
            var timedSyllables = section.SelectMany(line => line.Words.Where(word => Oh.IsMatch(word.Text))
                .Select(word => (Time: (line.Timestamp + word.Offset).TotalSeconds, Count: Oh.Matches(word.Text).Count))).ToArray();
            var beats = new List<double>(BeatCount);
            if (timedSyllables.Length >= BeatCount)
            {
                var stride = timedSyllables.Length >= BeatCount * 2 && timedSyllables.All(word => word.Count == 1) ? 2 : 1;
                for (var i = 0; i < BeatCount; i++) beats.Add(timedSyllables[i * stride].Time);
            }
            else if (section.Length == BeatCount)
            {
                beats.AddRange(section.Select(line => line.Timestamp.TotalSeconds));
            }
            if (beats.Count != BeatCount || beats.Zip(beats.Skip(1), (a, b) => b - a).Any(gap => gap < .12))
            {
                var step = double.IsNaN(nextLine) ? .54 : Math.Clamp((nextLine - start) / BeatCount, .42, .90);
                beats.Clear();
                for (var i = 0; i < BeatCount; i++) beats.Add(start + i * step);
            }

            var end = double.IsNaN(nextLine) ? beats[4] + .50 : Math.Clamp(nextLine, beats[4] + .25, beats[4] + 1.15);
            choruses.Add(new Chorus(beats.ToArray(), end));
        }

        public Chorus At(double time) => choruses.LastOrDefault(chorus => time >= chorus.Beats[0] &&
            time < chorus.Settle + (IsFinal(chorus) ? 5.14 : 1.76));

        public bool IsFinal(Chorus chorus) => choruses.Count > 0 && ReferenceEquals(chorus, choruses[choruses.Count - 1]);

        internal sealed class Chorus
        {
            public Chorus(double[] beats, double settle)
            {
                Beats = beats;
                Settle = settle;
            }

            public IReadOnlyList<double> Beats { get; }
            public double Settle { get; }
        }
    }
}
