using System;

namespace Geothermal
{
    /// <summary>
    /// Small repeating textures, 4 x 4 units each (2 x 2 tiles). Mostly light gray, the color comes from the paint. Free of
    /// Unity types, same as <see cref="ModelKit"/>.
    /// </summary>
    public static class Textures
    {
        public const int SIZE = 256;

        /// <summary>RGB bytes from the bottom row up, or null if the paint is a plain color.</summary>
        public static byte[] Make(Tex tex)
        {
            if (tex == Tex.Plain) return null;
            var random = new Random(7 + (int)tex);
            float[] coarse = noise(random, 8), fine = noise(random, 32);
            var px = new byte[SIZE * SIZE * 3];
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    int i = y * SIZE + x;
                    double dirt = (coarse[i] - 0.5) * 0.10 + (fine[i] - 0.5) * 0.06;
                    double r = 0, g = 0, b = 0;
                    switch (tex)
                    {
                        case Tex.Panels:
                        {
                            // Two staggered rows of panels.
                            int row = y / 128, px0 = (x + row * 64) % 128, py = y % 128;
                            int edge = Math.Min(Math.Min(px0, 127 - px0), Math.Min(py, 127 - py));
                            double v = edge < 2 ? 0.62 : edge < 4 ? 1.0 : 0.94;
                            bool bolt = Math.Abs(Math.Min(px0, 127 - px0) - 9) < 2 && Math.Abs(Math.Min(py, 127 - py) - 9) < 2;
                            r = g = b = (bolt ? 0.72 : v) + dirt;
                            break;
                        }
                        case Tex.Concrete:
                        {
                            int ex = Math.Min(x, SIZE - 1 - x), ey = Math.Min(y, SIZE - 1 - y);
                            r = g = b = (Math.Min(ex, ey) < 2 ? 0.7 : 0.9) + dirt * 2 + (random.NextDouble() - 0.5) * 0.07;
                            break;
                        }
                        case Tex.Ribs:
                            r = g = b = 0.86 + 0.12 * Math.Sin(x * 2 * Math.PI / 32) + dirt;
                            break;
                        case Tex.Hazard:
                            if ((x + y) % 64 < 32) { r = 0.90; g = 0.68; b = 0.08; }
                            else { r = g = b = 0.10; }
                            r += dirt; g += dirt; b += dirt;
                            break;
                        case Tex.Windows:
                        {
                            bool frame = x % 64 < 6 || y % 128 < 6;
                            double sky = 0.10 + 0.08 * ((x % 64) / 64.0);
                            if (frame) r = g = b = 0.55;
                            else { r = sky; g = sky * 1.7; b = sky * 2.2; }
                            break;
                        }
                        case Tex.Grate:
                            r = g = b = x % 16 < 5 || y % 32 < 4 ? 0.62 : 0.16;
                            break;
                    }
                    px[i * 3] = to8(r); px[i * 3 + 1] = to8(g); px[i * 3 + 2] = to8(b);
                }
            }
            return px;
        }

        private static byte to8(double v) => (byte)Math.Round(255 * Math.Max(0, Math.Min(1, v)));

        /// <summary>Smooth noise that repeats without a seam.</summary>
        private static float[] noise(Random random, int cells)
        {
            var grid = new double[cells * cells];
            for (int i = 0; i < grid.Length; i++) grid[i] = random.NextDouble();
            var result = new float[SIZE * SIZE];
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    double fx = x * cells / (double)SIZE, fy = y * cells / (double)SIZE;
                    int x0 = (int)fx, y0 = (int)fy, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                    double tx = smooth(fx - x0), ty = smooth(fy - y0);
                    double top = grid[y0 * cells + x0] * (1 - tx) + grid[y0 * cells + x1] * tx;
                    double bottom = grid[y1 * cells + x0] * (1 - tx) + grid[y1 * cells + x1] * tx;
                    result[y * SIZE + x] = (float)(top * (1 - ty) + bottom * ty);
                }
            }
            return result;
        }

        private static double smooth(double t) => t * t * (3 - 2 * t);
    }
}
