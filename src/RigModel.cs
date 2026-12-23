using System;

namespace Geothermal
{
    /// <summary>
    /// The survey rig. Has to stay inside the layout in <see cref="GeothermalMod"/>: x and z -4..4, up to 14 high at
    /// -2..2 and up to 4 elsewhere. Drill bits come in at x -4, z 1, one unit above the ground.
    /// </summary>
    public static class RigModel
    {
        private const double PAD = 0.3;

        public static ModelKit Create()
        {
            var m = new ModelKit();
            m.Box(Paint.Concrete, 0, 0, 0, 7.8, PAD, 7.8, 0.1);
            mast(m);

            // Raised drill floor with the turntable.
            m.Box(Paint.Grate, 0, 1.6, 0, 3.7, 0.16, 3.7, 0);
            m.Cylinder(Paint.Dark, 0, PAD, 0, 0.35, 1.4);
            m.Ring(Paint.Hazard, 0, PAD, 0, 0.6, 0.9, 0.06, 32);
            m.Cylinder(Paint.Red, 0, 1.76, 0, 0.75, 0.45);
            m.Railing(-1.8, -1.8, 1.8, -1.8, 1.76);
            m.Railing(-1.8, 1.8, 1.8, 1.8, 1.76);

            // Intake for drill bits.
            m.Box(Paint.Gray, -3.0, PAD, 1, 1.9, 1.9, 1.7);
            m.Box(Paint.Hazard, -3.0, 2.2, 1, 1.5, 0.06, 1.3, 0);

            // Engine with its exhaust, and the control cabin.
            m.Box(Paint.Yellow, 2.95, PAD, 0.3, 1.6, 1.7, 2.8);
            m.Box(Paint.Dark, 3.72, 0.7, 0.3, 0.1, 0.9, 2.0, 0);
            m.Cylinder(Paint.Dark, 2.95, 2.0, -0.6, 0.16, 1.5, 12);
            m.Box(Paint.White, -2.95, PAD, -2.4, 1.6, 2.6, 2.4, 0.1);
            m.Box(Paint.Gray, -2.95, 2.9, -2.4, 1.8, 0.2, 2.6, 0.06);
            m.Box(Paint.Windows, -3.76, 1.4, -2.4, 0.08, 1.0, 1.7, 0);

            // Mud tank and spare pipes.
            m.Bullet(Paint.Steel, new V3(1.3, 1.35, -3.0), alongX: true, 0.75, 3.2);
            foreach (double x in new[] { 0.3, 2.3 }) m.Box(Paint.DarkConcrete, x, PAD, -3.0, 0.4, 0.7, 1.1);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 4 - row; i++)
                {
                    m.Lathe(Paint.Steel, new V3(-1.6, PAD + 0.45 + row * 0.33, 2.55 + row * 0.19 + i * 0.38), new V3(1, 0, 0), 12,
                        0, 0, 0.18, 0, 0.18, 4.8, 0, 4.8);
                }
            }
            foreach (double x in new[] { -1.0, 2.6 }) m.Box(Paint.Dark, x, PAD, 3.1, 0.25, 0.27, 1.6, 0);

            m.Collider(0, 0, 0, 4, 12.5, 4);
            m.Collider(0, 0, 0, 7.8, 2.8, 7.8);
            return m;
        }

        private static void mast(ModelKit m)
        {
            const double BASE = 1.75, TOP = 0.55, HEIGHT = 11.4;
            const int LEVELS = 5;
            V3 at(double level, int corner)
            {
                double t = level / LEVELS, half = BASE + (TOP - BASE) * t;
                return new V3(corner == 0 || corner == 3 ? -half : half, PAD + (HEIGHT - PAD) * t, corner < 2 ? -half : half);
            }
            for (int c = 0; c < 4; c++)
            {
                int next = (c + 1) % 4;
                m.Beam(Paint.Yellow, at(0, c), at(LEVELS, c), 0.22);
                for (int l = 0; l < LEVELS; l++)
                {
                    m.Beam(Paint.Yellow, at(l + 1, c), at(l + 1, next), 0.13);
                    if (l == 0) continue;
                    if ((l + c) % 2 == 0) m.Beam(Paint.Yellow, at(l, c), at(l + 1, next), 0.1);
                    else m.Beam(Paint.Yellow, at(l, next), at(l + 1, c), 0.1);
                }
            }
            m.Box(Paint.Dark, 0, HEIGHT, 0, 1.4, 0.3, 1.4);
            m.Lathe(Paint.Red, new V3(-0.1, HEIGHT + 0.75, 0), new V3(1, 0, 0), 20, 0, 0, 0.5, 0, 0.5, 0.2, 0, 0.2);

            // Cable, drive head and the drill string.
            m.Beam(Paint.Dark, new V3(0, 8.0, 0), new V3(0, HEIGHT, 0), 0.08);
            m.Box(Paint.Red, 0, 7.0, 0, 0.8, 1.1, 0.7);
            m.Cylinder(Paint.Steel, 0, 2.2, 0, 0.17, 4.9, 12);
        }
    }
}
