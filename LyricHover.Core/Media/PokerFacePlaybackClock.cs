using System;

namespace LyricHover.Core.Media
{
    public sealed class PokerFacePlaybackClock
    {
        private readonly object sync = new object();
        private bool initialized;
        private bool playing;
        private double lowerOrigin;
        private double upperOrigin;
        private double origin;
        private TimeSpan pausedPosition;
        private TimeSpan previousPosition;

        public TimeSpan Sample(TimeSpan reported, DateTimeOffset updatedAt, DateTimeOffset sampledAt,
            MediaPlaybackStatus status, TimeSpan duration)
        {
            lock (sync)
            {
                if (reported.Ticks % TimeSpan.TicksPerSecond != 0 || updatedAt <= DateTimeOffset.UnixEpoch ||
                    reported < TimeSpan.Zero)
                {
                    initialized = false;
                    return TimelineSampleCompensator.Compensate(reported, updatedAt, sampledAt, status, duration);
                }
                var time = updatedAt.ToUnixTimeMilliseconds();
                var seconds = reported.TotalSeconds;
                if (status != MediaPlaybackStatus.Playing)
                {
                    if (initialized && !playing && previousPosition == reported) return Limit(pausedPosition, duration);
                    var inferred = initialized && playing ? (time - origin) / 1000 : seconds;
                    pausedPosition = TimeSpan.FromSeconds(inferred >= seconds && inferred < seconds + 1 ? inferred : seconds);
                    initialized = true;
                    playing = false;
                    previousPosition = reported;
                    return Limit(pausedPosition, duration);
                }

                // A whole-second SMTC position bounds the true position to [p,p+1).
                // Successive samples recover a continuous origin without repeatedly
                // discarding the fractional part. Seeks/resumes start a new interval.
                var low = time - (seconds + 1) * 1000;
                var high = time - seconds * 1000;
                if (initialized && playing)
                {
                    var intersectionLow = Math.Max(low, lowerOrigin);
                    var intersectionHigh = Math.Min(high, upperOrigin);
                    if (intersectionLow <= intersectionHigh)
                    {
                        low = intersectionLow;
                        high = intersectionHigh;
                    }
                }
                lowerOrigin = low;
                upperOrigin = high;
                origin = (low + high) / 2;
                initialized = true;
                playing = true;
                previousPosition = reported;
                return Limit(TimeSpan.FromMilliseconds(sampledAt.ToUnixTimeMilliseconds() - origin), duration);
            }
        }

        private static TimeSpan Limit(TimeSpan position, TimeSpan duration)
        {
            if (position < TimeSpan.Zero) return TimeSpan.Zero;
            return duration > TimeSpan.Zero && position > duration ? duration : position;
        }
    }
}
