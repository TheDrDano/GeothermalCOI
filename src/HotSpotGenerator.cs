using System;
using System.Collections.Generic;

namespace Geothermal
{
    /// <summary>Picks hot spot locations from the map seed. The same seed and terrain always give the same spots.</summary>
    public sealed class HotSpotGenerator
    {
        public readonly struct Spot
        {
            public readonly int X, Y, Radius, PeakPercent;

            public Spot(int x, int y, int radius, int peakPercent)
            {
                X = x;
                Y = y;
                Radius = radius;
                PeakPercent = peakPercent;
            }
        }

        public const int MIN_SPOTS = 3;
        private const int CELL = 256;
        private const int CHANCE_PERCENT = 40;
        private const int MIN_RADIUS = 20;
        private const int MAX_RADIUS = 36;
        private const int MIN_PEAK = 70;
        private const int EXTRA_TRIES = 5000;

        private readonly ulong m_seed;

        public HotSpotGenerator(string seed)
        {
            // FNV-1a. string.GetHashCode is not stable between runtimes.
            unchecked
            {
                ulong h = 14695981039346656037UL;
                foreach (char c in seed ?? "") h = (h ^ c) * 1099511628211UL;
                m_seed = h;
            }
        }

        /// <param name="isUsable">Whether the spot's center can be there: on land and inside the map.</param>
        public List<Spot> Generate(int width, int height, Func<int, int, bool> isUsable)
        {
            var spots = new List<Spot>();
            for (int cy = 0; cy * CELL < height; cy++)
            for (int cx = 0; cx * CELL < width; cx++)
            {
                ulong h = hash(cx, cy, 1);
                if ((h >> 52) % 100 >= CHANCE_PERCENT) continue;
                tryAdd(spots, cx * CELL + (int)(h % CELL), cy * CELL + (int)((h >> 12) % CELL), h, isUsable);
            }
            // Small islands can miss every cell, or have all their spots in the ocean.
            for (int i = 0; i < EXTRA_TRIES && spots.Count < MIN_SPOTS; i++)
            {
                ulong h = hash(i, 0, 2);
                tryAdd(spots, (int)((h & 0xFFFFFF) % (ulong)width), (int)(mix(h) % (ulong)height), h, isUsable);
            }
            return spots;
        }

        private static void tryAdd(List<Spot> spots, int x, int y, ulong h, Func<int, int, bool> isUsable)
        {
            if (!isUsable(x, y)) return;
            int radius = MIN_RADIUS + (int)((h >> 24) % (MAX_RADIUS - MIN_RADIUS + 1));
            // A well can only draw from one deposit, so spots must not overlap.
            foreach (Spot s in spots)
            {
                long dx = s.X - x, dy = s.Y - y, min = s.Radius + radius + 1;
                if (dx * dx + dy * dy < min * min) return;
            }
            spots.Add(new Spot(x, y, radius, MIN_PEAK + (int)((h >> 36) % (100 - MIN_PEAK + 1))));
        }

        private ulong hash(int x, int y, ulong salt)
        {
            unchecked
            {
                ulong h = mix((m_seed + salt * 0x9E3779B97F4A7C15UL) ^ (uint)x);
                return mix(h ^ ((ulong)(uint)y << 32));
            }
        }

        /// <summary>SplitMix64.</summary>
        private static ulong mix(ulong h)
        {
            unchecked
            {
                h += 0x9E3779B97F4A7C15UL;
                h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
                h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
                return h ^ (h >> 31);
            }
        }
    }
}
