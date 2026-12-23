using System;

namespace Geothermal
{
    /// <summary>
    /// The well. Has to stay inside the layout in <see cref="GeothermalMod"/>: x -4..4, z -6..6 without the corner at
    /// x below -2 and z below -2. Up to 14 high at x -2..2, z 0..6, up to 8 at x -2..2, z -2..0, and up to 4 elsewhere.
    /// The steam pipe leaves at x 4, z -1 and the water comes in at x -4, z -1, both one unit above the ground.
    /// </summary>
    public static class WellModel
    {
        private const double PAD = 0.35;
        private const double WELL_Z = 3;

        public static ModelKit Create()
        {
            var m = new ModelKit();
            m.Box(Paint.Concrete, 0, 0, 2, 7.8, PAD, 7.8, 0.1);
            m.Box(Paint.Concrete, 1, 0, -3.95, 5.8, PAD, 4.0, 0.1);

            derrick(m);
            wellhead(m);
            injection(m);
            separator(m);
            silencers(m);
            cabin(m);
            tank(m);

            m.Collider(0, 0, WELL_Z, 4, 13.4, 4);
            m.Collider(0, 0, 2, 7.8, 3.6, 7.8);
            m.Collider(-0.6, 0, -1, 2.4, 7.6, 2);
            m.Collider(1, 0, -4, 5.8, 3.6, 4);
            return m;
        }

        /// <summary>Lattice tower that narrows towards the top.</summary>
        internal static void derrick(ModelKit m)
        {
            const double BASE = 1.75, TOP = 0.6, HEIGHT = 11.6;
            const int LEVELS = 5;
            V3 at(double level, int corner)
            {
                double t = level / LEVELS, half = BASE + (TOP - BASE) * t;
                int sx = corner == 0 || corner == 3 ? -1 : 1, sz = corner < 2 ? -1 : 1;
                return new V3(sx * half, PAD + (HEIGHT - PAD) * t, WELL_Z + sz * half);
            }
            for (int c = 0; c < 4; c++)
            {
                int next = (c + 1) % 4;
                m.Beam(Paint.Derrick, at(0, c), at(LEVELS, c), 0.26);
                V3 foot = at(0, c);
                m.Box(Paint.DarkConcrete, foot.X * 0.97, 0, WELL_Z + (foot.Z - WELL_Z) * 0.97, 0.7, 0.75, 0.7, 0.08);
                for (int l = 0; l < LEVELS; l++)
                {
                    m.Beam(Paint.Derrick, at(l + 1, c), at(l + 1, next), 0.15);
                    // The lowest side towards the separator stays open for the pipe.
                    if (l == 0 && c == 0) continue;
                    m.Beam(Paint.Derrick, at(l, c), at(l + 1, next), 0.11);
                    m.Beam(Paint.Derrick, at(l, next), at(l + 1, c), 0.11);
                }
            }

            // Crown with the cable wheels, and a cable down to the well.
            m.Box(Paint.Grate, 0, HEIGHT, WELL_Z, 1.9, 0.16, 1.9, 0);
            double z0 = WELL_Z - 0.9, z1 = WELL_Z + 0.9;
            m.Railing(-0.9, z0, 0.9, z0, HEIGHT + 0.16);
            m.Railing(-0.9, z1, 0.9, z1, HEIGHT + 0.16);
            m.Railing(-0.9, z0, -0.9, z1, HEIGHT + 0.16);
            m.Railing(0.9, z0, 0.9, z1, HEIGHT + 0.16);
            foreach (double x in new[] { -0.22, 0.22 })
            {
                m.Lathe(Paint.Red, new V3(x - 0.07, HEIGHT + 0.75, WELL_Z), new V3(1, 0, 0), 20,
                    0, 0, 0.55, 0, 0.48, 0.07, 0.55, 0.14, 0, 0.14);
            }
            m.Beam(Paint.Dark, new V3(-0.5, HEIGHT + 0.75, WELL_Z), new V3(0.5, HEIGHT + 0.75, WELL_Z), 0.14);
            m.Beam(Paint.Dark, new V3(0, 6.6, WELL_Z), new V3(0, HEIGHT + 0.6, WELL_Z), 0.07);
            m.Box(Paint.Yellow, 0, 6.0, WELL_Z, 0.6, 0.8, 0.45);
            m.Ladder(0, PAD, WELL_Z + 1.72, 3.6, alongX: true);
        }

        /// <summary>Glowing shaft with the valve stack that keeps it closed.</summary>
        internal static void wellhead(ModelKit m)
        {
            m.Ring(Paint.Hazard, 0, PAD, WELL_Z, 1.25, 1.45, 0.06, 32);
            m.Ring(Paint.DarkConcrete, 0, PAD, WELL_Z, 0.95, 1.25, 0.3, 32);
            m.Cylinder(Paint.Magma, 0, PAD, WELL_Z, 0.95, 0.2, 32);
            m.Cylinder(Paint.Dark, 0, PAD, WELL_Z, 0.5, 0.9);
            // The hot riser shows between the flanges.
            m.Cylinder(Paint.Magma, 0, 1.2, WELL_Z, 0.36, 4.3, 20);
            foreach (double y in new[] { 1.2, 2.0, 3.1, 3.9, 5.0 }) m.Cylinder(Paint.Steel, 0, y, WELL_Z, 0.66, 0.3);
            m.Box(Paint.Red, 0, 2.3, WELL_Z, 0.95, 0.8, 0.95);
            m.Box(Paint.Red, 0, 4.2, WELL_Z, 0.9, 0.8, 0.9);
            foreach (int k in new[] { -1, 1 })
            {
                foreach (double y in new[] { 2.7, 4.6 })
                {
                    m.Lathe(Paint.Steel, new V3(0, y, WELL_Z), new V3(k, 0, 0), 10, 0.1, 0.4, 0.1, 0.85);
                    m.Lathe(Paint.Yellow, new V3(k * 0.85, y, WELL_Z), new V3(k, 0, 0), 20,
                        0.24, 0, 0.36, 0, 0.36, 0.08, 0.24, 0.08, 0.24, 0);
                    m.Box(Paint.Yellow, k * 0.89, y - 0.3, WELL_Z, 0.05, 0.6, 0.07, 0);
                    m.Box(Paint.Yellow, k * 0.89, y - 0.035, WELL_Z, 0.05, 0.07, 0.6, 0);
                }
            }
        }

        /// <summary>From the inlet through the pump and down into the well, where the rock heats the water.</summary>
        private static void injection(ModelKit m)
        {
            const double X = -2.12;
            m.Run(Paint.Teal, 0.3, ModelKit.FLANGE, 0, -4, 1, -1, -3.1, 1, -1);
            PlantModel.InjectionPump(m, -3.1, -1);
            m.Run(Paint.Teal, 0.2, 0.42, 0.5, -3.1, 0.95, -1, X, 0.95, -1, X, 0.95, WELL_Z, 0, 0.95, WELL_Z);
        }

        /// <summary>Splits the steam from the hot brine. Steam goes to the port, brine to the silencers.</summary>
        private static void separator(ModelKit m)
        {
            const double X = -0.75, Z = -1;
            m.Run(Paint.Insulation, 0.3, 0.4, 0.46, 0, 2.7, WELL_Z - 0.2, 0, 2.7, 0.4, X, 3.6, 0.4, X, 3.6, Z + 0.4);
            m.Cylinder(Paint.DarkConcrete, X, PAD, Z, 0.95, 0.3);
            m.Tank(Paint.Insulation, X, 1.1, Z, 0.82, 5.2);
            m.Cylinder(Paint.Dark, X, 0.6, Z, 0.6, 0.6);
            foreach (double y in new[] { 1.5, 4.0, 5.9 }) m.Ring(Paint.Steel, X, y, Z, 0.82, 0.9, 0.16, 28);
            m.Ladder(X, PAD, Z - 0.92, 5.6, alongX: true);

            m.Run(Paint.Insulation, 0.32, 0.35, ModelKit.FLANGE, X, 6.4, Z, X, 7.2, Z, 1.35, 7.2, Z, 1.35, 1, Z, 4, 1, Z);
            m.Box(Paint.Red, 2.5, 0.6, Z, 0.7, 0.8, 0.85);
            m.Cylinder(Paint.Steel, 2.5, 1.4, Z, 0.09, 0.5, 10);
            m.Ring(Paint.Yellow, 2.5, 1.85, Z, 0.26, 0.38, 0.08, 20);
            m.Beam(Paint.Dark, new V3(1.35, PAD, Z), new V3(1.35, 0.8, Z), 0.3);
        }

        private static void silencers(ModelKit m)
        {
            foreach (double x in new[] { -0.55, 2.45 })
            {
                m.Ring(Paint.DarkConcrete, x, PAD, -4.4, 0.95, 1.2, 2.9, 32);
                m.Cylinder(Paint.Dark, x, PAD, -4.4, 0.96, 2.3, 32);
                m.Cylinder(Paint.Magma, x, 2.6, -4.4, 0.55, 0.12, 24);
                foreach (double y in new[] { 0.9, 2.6 }) m.Ring(Paint.Steel, x, y, -4.4, 1.2, 1.26, 0.16, 32);
                m.Plumes.Add(new System.Collections.Generic.KeyValuePair<V3, float>(new V3(x, 3.1, -4.4), 0.32f));
            }
            m.Run(Paint.Steel, 0.2, 0, 0.24, -0.75, 0.75, -1.3, -0.75, 0.75, -2.6, 0.95, 0.75, -2.6, 0.95, 0.75, -4.4);
            m.Run(Paint.Steel, 0.2, 0, 0, 0.95, 0.75, -4.4, 0.3, 0.75, -4.4);
            m.Run(Paint.Steel, 0.2, 0, 0, 0.95, 0.75, -4.4, 1.6, 0.75, -4.4);
        }

        private static void cabin(ModelKit m)
        {
            m.Box(Paint.White, -2.95, PAD, 4.1, 1.6, 2.6, 3.0, 0.1);
            m.Box(Paint.Gray, -2.95, 2.95, 4.1, 1.8, 0.2, 3.2, 0.06);
            m.Box(Paint.Windows, -3.77, 1.45, 4.5, 0.08, 1.0, 1.9, 0);
            m.Box(Paint.Dark, -3.77, PAD, 3.05, 0.08, 1.9, 0.7, 0);
            m.Box(Paint.Gray, -2.9, 3.15, 4.6, 0.9, 0.45, 0.9);
            foreach (double z in new[] { 0.2, 1.3 })
            {
                m.Box(Paint.Gray, -3.1, PAD, z, 1.1, 1.7, 0.95);
                m.Box(Paint.Hazard, -3.68, 1.25, z, 0.05, 0.4, 0.4, 0);
            }
        }

        private static void tank(ModelKit m)
        {
            foreach (double z in new[] { 2.0, 4.6 }) m.Box(Paint.DarkConcrete, 2.95, PAD, z, 1.2, 0.8, 0.45);
            m.Bullet(Paint.White, new V3(2.95, 1.65, 3.3), alongX: false, 0.8, 3.6);
            foreach (double z in new[] { 2.0, 4.6 })
                m.Lathe(Paint.Steel, new V3(2.95, 1.65, z - 0.1), new V3(0, 0, 1), 28, 0.8, 0, 0.86, 0, 0.86, 0.2, 0.8, 0.2);
            m.Cylinder(Paint.Steel, 2.95, 2.35, 3.3, 0.3, 0.4);
            m.Run(Paint.Steel, 0.16, 0, 0.36, 2.95, 1.3, 1.7, 2.95, 1.3, -0.2, 2.95, 1.05, -1);
        }
    }
}
