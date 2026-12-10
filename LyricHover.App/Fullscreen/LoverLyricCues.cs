using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LyricHover.Core;

namespace LyricHover.App.Fullscreen
{
    internal sealed class LoverLyricCues
    {
        private static readonly Regex LoverWord = new Regex(@"\blover\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex BridgeOpening = new Regex(@"\bladies\b.*\bgentlemen\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly List<Cue> refrains = new List<Cue>();
        private LyricLine finalRefrain;
        private Match finalWord;
        private readonly double bridgeStart = double.PositiveInfinity;
        private readonly double bridgeEnd = double.PositiveInfinity;

        public LoverLyricCues(TimedLyrics lyrics, double duration)
        {
            var lines = lyrics?.Lines;
            if (lines == null) return;

            double? pendingBridge = null;
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var start = line.Timestamp.TotalSeconds;
                var next = i + 1 < lines.Count ? lines[i + 1].Timestamp.TotalSeconds : duration;
                if (BridgeOpening.IsMatch(line.Text) && double.IsPositiveInfinity(bridgeStart))
                {
                    bridgeStart = start;
                    pendingBridge = start;
                }

                var match = LoverWord.Match(line.Text);
                if (!match.Success) continue;
                foreach (Match later in LoverWord.Matches(line.Text)) match = later;
                finalRefrain = line;
                finalWord = match;
                if (pendingBridge.HasValue && start - pendingBridge.Value > 15)
                {
                    bridgeEnd = start;
                    pendingBridge = null;
                }

                var word = line.Words.LastOrDefault(candidate => LoverWord.IsMatch(candidate.Text));
                var span = next > start ? Math.Clamp(next - start, .8, 8) : 3;
                var estimatedOffset = span * .64 * match.Index / Math.Max(1, line.Text.Length - match.Length);
                var onset = start + (word?.Offset.TotalSeconds ?? estimatedOffset);
                var sustain = word != null && word.Duration > TimeSpan.Zero
                    ? Math.Clamp(word.Duration.TotalSeconds, .60, 4.5)
                    : Math.Clamp(span - estimatedOffset, .8, 3.4);
                refrains.Add(new Cue(onset, sustain));
            }
            if (pendingBridge.HasValue) bridgeEnd = pendingBridge.Value + 32;
        }

        internal bool IsBridgeLine(LyricLine line) => line.Timestamp.TotalSeconds >= bridgeStart &&
            line.Timestamp.TotalSeconds < bridgeEnd;

        internal int GetSignatureIndex(LyricLine line) => ReferenceEquals(line, finalRefrain) && finalWord != null ? finalWord.Index : -1;

        internal (double Opening, double Glow) At(double lyricSeconds)
        {
            var opening = double.IsPositiveInfinity(bridgeStart) ? 0 :
                Smooth((lyricSeconds - bridgeStart) / 3.2) * (1 - Smooth((lyricSeconds - bridgeEnd) / 3.8));
            for (var i = refrains.Count - 1; i >= 0; i--)
            {
                var cue = refrains[i];
                var elapsed = lyricSeconds - cue.Start;
                if (elapsed < 0) continue;
                var write = Smooth(elapsed / Math.Clamp(cue.Sustain * .48, .40, 1.25));
                var release = 1 - Smooth((elapsed - cue.Sustain) / 2.25);
                var intensity = refrains.Count == 1 ? .65 : .43 + .57 * i / (refrains.Count - 1);
                var glow = intensity * Smooth((write - .58) / .42) * release;
                return (opening, glow);
            }
            return (opening, 0);
        }

        internal static double Smooth(double value)
        {
            var t = Math.Clamp(value, 0, 1);
            return t * t * (3 - 2 * t);
        }

        private readonly struct Cue
        {
            public Cue(double start, double sustain)
            {
                Start = start;
                Sustain = sustain;
            }

            public double Start { get; }
            public double Sustain { get; }
        }
    }
}
