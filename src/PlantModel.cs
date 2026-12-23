using System;

namespace Geothermal
{
    /// <summary>
    /// The steam plant: three wells, a separator station, silencers with a brine pond, cooling cells and a hall. It is 14 x 12
    /// tiles, x -14..14 and z -12..12. How high it may be is in the layout in <see cref="GeothermalMod"/>. Steam pipes leave at
    /// x 14 and z -5, -7 and -9, and water comes in at x -14 and z 3 and 1, all one unit above the ground.
    /// </summary>
    public static class PlantModel
    {
        private const double PAD = 0.3;
        private const double HEADER_Z = 3;
        /// <summary>The cold water runs low, under the hot pipes.</summary>
        private const double COLD_Y = 0.62, COLD_Z = 2;

        public static ModelKit Create()
        {
            var m = new ModelKit();
            m.Box(Paint.Concrete, 0, 0, 0, 27.8, PAD, 23.8, 0.1);
            foreach (int k in new[] { -1, 1 })
            {
                m.Box(Paint.Yellow, 0, PAD - 0.01, k * 11.5, 27.1, 0.03, 0.12, 0);
                m.Box(Paint.Yellow, k * 13.5, PAD - 0.01, 0, 0.12, 0.03, 23.1, 0);
            }
            wells(m);
            injection(m);
            gathering(m);
            separators(m);
            silencers(m);
            pond(m);
            coolingCells(m);
            hall(m);
            steamExport(m);

            m.Collider(0, 0, 0, 27.8, 1.2, 23.8);
            m.Collider(-10, 0, 8, 4, 13.4, 4);
            m.Collider(-3, 0, 8, 5, 3, 5);
            m.Collider(3, 0, 8, 5, 3, 5);
            m.Collider(-8, 0, -1.6, 9, 7.6, 2.6);
            m.Collider(4.2, 0, -8, 8, 5.4, 5);
            m.Collider(10.5, 0, 6, 6, 7.4, 11);
            return m;
        }

        private static void wells(ModelKit m)
        {
            // One is still being drilled deeper, the others are finished and covered.
            m.Offset = new V3(-10, 0, 5);
            WellModel.derrick(m);
            WellModel.wellhead(m);
            m.Offset = new V3(0, 0, 0);
            m.Run(Paint.Insulation, 0.3, 0.3, 0.46, -10, 2.7, 7.7, -10, 2.7, 5.2, -10, 1.3, 5.2, -10, 1.3, HEADER_Z);

            foreach (double x in new[] { -3.0, 3.0 })
            {
                m.Cylinder(Paint.DarkConcrete, x, PAD, 8, 2.6, 0.35, 30);
                m.GeodesicDome(x, 0.65, 8, 2.35);
                m.Box(Paint.Gray, x, 0.6, 5.75, 1.3, 1.7, 0.9);
                m.Box(Paint.Dark, x, 0.65, 5.27, 0.8, 1.35, 0.06, 0);
                // Out of the side of the dome, around the entrance.
                m.Run(Paint.Insulation, 0.28, 0, 0.46, x + 1.2, 1.3, 7.4, x + 2.6, 1.3, 7.4, x + 2.6, 1.3, HEADER_Z);
                m.Box(Paint.Red, x + 2.6, 0.9, 5.0, 0.7, 0.8, 0.6);
                m.Ring(Paint.Yellow, x + 2.6, 1.95, 5.0, 0.22, 0.34, 0.08, 18);
                m.Cylinder(Paint.Steel, x + 2.6, 1.6, 5.0, 0.07, 0.4, 8);
            }
            // Drill pipes next to the derrick.
            for (int i = 0; i < 5; i++)
                m.Lathe(Paint.Steel, new V3(-13.2 + i * 0.32, PAD + 0.4, 5.2), new V3(0, 0, 1), 10, 0, 0, 0.14, 0, 0.14, 5.2, 0, 5.2);
            foreach (double z in new[] { 6.0, 9.6 }) m.Box(Paint.Dark, -12.55, PAD, z, 1.8, 0.26, 0.25, 0);
        }

        /// <summary>From the two inlets through the pumps and down into all three wells, where the rock heats the water.</summary>
        private static void injection(ModelKit m)
        {
            foreach (double z in new[] { 3.0, 1.0 })
            {
                m.Run(Paint.Teal, 0.3, ModelKit.FLANGE, 0, -14, 1, z, -12.8, 1, z);
                InjectionPump(m, -12.8, z);
            }
            m.Run(Paint.Teal, 0.22, 0, 0, -12.8, COLD_Y, 2.7, -12.8, COLD_Y, 1.3);
            // Ends in the last dome, the other two wells branch off.
            m.Run(Paint.Teal, 0.22, 0.22, 0, -12.8, COLD_Y, COLD_Z, 1.75, COLD_Y, COLD_Z, 1.75, COLD_Y, 4.3, 1.75, 1.2, 5.2, 1.75, 1.2, 7.2);
            m.Run(Paint.Teal, 0.22, 0.3, 0, -4.3, COLD_Y, COLD_Z, -4.3, COLD_Y, 4.3, -4.3, 1.2, 5.2, -4.3, 1.2, 7.2);
            m.Run(Paint.Teal, 0.2, 0.3, 0, -9.35, COLD_Y, COLD_Z, -9.35, COLD_Y, 4.6, -9.35, 0.98, 5.6, -9.35, 0.98, 7.9, -10.1, 0.98, 8.1);
        }

        /// <summary>A pump on a block, with its motor on top.</summary>
        internal static void InjectionPump(ModelKit m, double x, double z)
        {
            m.Box(Paint.DarkConcrete, x, PAD, z, 1.1, 0.16, 1.0, 0.04);
            m.Box(Paint.Steel, x, 0.44, z, 0.8, 0.86, 0.72, 0.1);
            m.Cylinder(Paint.Teal, x, 1.3, z, 0.27, 0.46, 18);
            m.Cylinder(Paint.Dark, x, 1.76, z, 0.2, 0.1, 18);
        }

        /// <summary>The pipe that collects from all wells, with the loops that let it grow when it gets hot.</summary>
        private static void gathering(ModelKit m)
        {
            const double Y = 1.3, Z = HEADER_Z;
            // The loops have to stay clear of the pipes that join: x -10.5, -10, -7.1, -3.7, -0.4 and 5.6.
            m.Run(Paint.Insulation, 0.42, ModelKit.CAP, ModelKit.CAP, -11.6, Y, Z, -6.3, Y, Z, -6.3, 3.3, Z, -4.6, 3.3, Z, -4.6, Y, Z,
                -2.9, Y, Z, -2.9, 3.3, Z, -1.3, 3.3, Z, -1.3, Y, Z, 6.2, Y, Z);
            foreach (double x in new[] { -11.4, -8.8, 1.2, 3.6 })
            {
                m.Box(Paint.DarkConcrete, x, PAD, Z, 0.5, 0.3, 1.3, 0.04);
                m.Box(Paint.Dark, x, 0.6, Z, 0.2, 0.35, 1.0, 0);
            }
        }

        /// <summary>Cyclones that split the steam from the brine, and the drum that takes out the last drops.</summary>
        private static void separators(ModelKit m)
        {
            const double Z = -1.6;
            foreach (double x in new[] { -11.4, -8.0, -4.6 })
            {
                // Enters from the side, so the steam spins.
                m.Run(Paint.Insulation, 0.3, 0.46, 0, x + 0.9, 1.3, HEADER_Z, x + 0.9, 1.3, 1.0,
                    x + 0.9, 3.4, 1.0, x + 0.9, 3.4, -0.9, x + 0.2, 3.4, -1.5);
                m.Cylinder(Paint.DarkConcrete, x, PAD, Z, 1.15, 0.3);
                for (int i = 0; i < 4; i++)
                {
                    double a = Math.PI / 4 + i * Math.PI / 2;
                    m.Box(Paint.Dark, x + Math.Cos(a) * 0.8, 0.6, Z + Math.Sin(a) * 0.8, 0.18, 1.2, 0.18, 0);
                }
                m.Lathe(Paint.Insulation, new V3(x, 1.0, Z), new V3(0, 1, 0), 26, 0, 0, 0.3, 0, 1.0, 0.8);
                m.Tank(Paint.Insulation, x, 1.8, Z, 1.0, 4.2, 26);
                foreach (double y in new[] { 2.0, 4.0, 5.8 }) m.Ring(Paint.Steel, x, y, Z, 1.0, 1.08, 0.16, 26);
                m.Run(Paint.Insulation, 0.26, 0.2, 0.4, x, 6.1, Z, x, 7.0, Z, x, 7.0, Z - 1.3);
                m.Run(Paint.Steel, 0.18, 0, 0.26, x, 1.25, Z, x, 0.75, Z, x, 0.75, -4.4);
            }
            m.Run(Paint.Insulation, 0.36, ModelKit.CAP, 0.55, -11.9, 7.0, Z - 1.3, -2.4, 7.0, Z - 1.3, -2.4, 2.6, Z - 1.3, -0.85, 2.6, Z - 1.3);
            // Platform between the cyclones.
            foreach (double x in new[] { -9.7, -6.3 })
            {
                m.Box(Paint.Grate, x, 4.4, Z, 1.6, 0.12, 1.6, 0);
                m.Railing(x - 0.8, Z - 0.75, x + 0.8, Z - 0.75, 4.52);
                m.Railing(x - 0.8, Z + 0.75, x + 0.8, Z + 0.75, 4.52);
            }
            m.Ladder(-9.7, PAD, Z + 0.85, 5.2, alongX: true);

            m.Run(Paint.Steel, 0.22, ModelKit.CAP, 0.45, -11.8, 0.75, -4.4, -2.6, 0.75, -4.4, -2.6, 0.75, -5.6);
            foreach (double x in new[] { 0.4, 4.4 }) m.Box(Paint.DarkConcrete, x, PAD, -2.9, 0.6, 1.3, 1.8);
            m.Bullet(Paint.White, new V3(2.4, 2.6, -2.9), alongX: true, 1.15, 6.4);
            foreach (double x in new[] { 0.4, 4.4 })
                m.Lathe(Paint.Steel, new V3(x - 0.15, 2.6, -2.9), new V3(1, 0, 0), 26, 1.15, 0, 1.22, 0, 1.22, 0.3, 1.15, 0.3);
            m.Cylinder(Paint.Steel, 2.4, 3.65, -2.9, 0.4, 0.4);
        }

        /// <summary>Twin towers where the brine boils off, before it flows into the pond.</summary>
        private static void silencers(ModelKit m)
        {
            foreach (double z in new[] { -6.6, -9.8 })
            {
                m.Ring(Paint.DarkConcrete, -2.6, PAD, z, 1.15, 1.4, 4.0, 32);
                m.Cylinder(Paint.Dark, -2.6, PAD, z, 1.16, 3.2, 32);
                foreach (double y in new[] { 1.0, 2.6, 4.1 }) m.Ring(Paint.Steel, -2.6, y, z, 1.4, 1.46, 0.16, 32);
                m.Plumes.Add(new System.Collections.Generic.KeyValuePair<V3, float>(new V3(-2.6, 4.2, z), 0.45f));
            }
            m.Run(Paint.Steel, 0.22, 0, 0, -2.6, 2.2, -7.6, -2.6, 2.2, -8.8);
            // Open channel from between the towers, over the wall and into the pond.
            m.Box(Paint.DarkConcrete, -4.0, PAD, -8.2, 3.2, 0.66, 1.0, 0);
            foreach (int k in new[] { -1, 1 }) m.Box(Paint.DarkConcrete, -4.0, 0.9, -8.2 + k * 0.42, 3.2, 0.22, 0.16, 0);
            m.Box(Paint.Brine, -4.03, 0.96, -8.2, 3.3, 0.06, 0.68, 0);
            m.Box(Paint.Brine, -5.66, 0.5, -8.2, 0.08, 0.52, 0.68, 0);
        }

        private static void pond(ModelKit m)
        {
            const double X = -9.1, Z = -8.4;
            foreach (int k in new[] { -1, 1 })
            {
                m.Box(Paint.Silica, X, PAD, Z + k * 2.75, 8.4, 0.6, 0.6, 0.12);
                m.Box(Paint.Silica, X + k * 3.9, PAD, Z, 0.6, 0.6, 4.9, 0.12);
            }
            m.Box(Paint.Brine, X, PAD, Z, 7.2, 0.38, 4.9, 0);
            // Silica crust that the brine leaves behind.
            m.Cylinder(Paint.Silica, X - 2.6, PAD, Z + 1.4, 0.7, 0.45, 9);
            m.Cylinder(Paint.Silica, X - 1.7, PAD, Z + 1.8, 0.45, 0.43, 7);
            m.Cylinder(Paint.Silica, X + 2.4, PAD, Z - 1.6, 0.6, 0.44, 8);
        }

        private static void coolingCells(ModelKit m)
        {
            foreach (double x in new[] { 2.3, 6.1 })
            {
                m.Box(Paint.DarkConcrete, x, PAD, -8.4, 3.7, 0.5, 4.6, 0.06);
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 }) m.Box(Paint.Steel, x + a * 1.6, 0.8, -8.4 + b * 2.05, 0.3, 1.0, 0.3, 0);
                m.Box(Paint.Dark, x, 0.8, -8.4, 2.9, 1.0, 3.8, 0);
                m.Box(Paint.White, x, 1.8, -8.4, 3.6, 2.3, 4.5, 0.08);
                m.Lathe(Paint.Gray, new V3(x, 4.1, -8.4), new V3(0, 1, 0), 32, 1.65, 0, 1.4, 0.5, 1.55, 1.2, 1.4, 1.2, 1.28, 0.5, 1.4, 0);
                m.Cylinder(Paint.Dark, x, 4.1, -8.4, 1.38, 0.15, 28);
                m.Spinners.Add(new System.Collections.Generic.KeyValuePair<V3, ModelKit>(new V3(x, 4.55, -8.4), fan()));
                foreach (int a in new[] { -1, 1 })
                {
                    m.Railing(x + a * 1.7, -10.5, x + a * 1.7, -6.3, 4.08);
                    m.Railing(x - 1.7, -8.4 + a * 2.1, x + 1.7, -8.4 + a * 2.1, 4.08);
                }
                m.Ladder(x - 1.1, 0.8, -6.08, 3.4, alongX: true);
                // Cooling water.
                m.Run(Paint.Teal, 0.22, 0.28, 0, x, 1.0, -5.3, x, 1.0, -7.2);
                m.Plumes.Add(new System.Collections.Generic.KeyValuePair<V3, float>(new V3(x, 5.2, -8.4), 0.6f));
            }
            m.Run(Paint.Teal, 0.24, ModelKit.CAP, 0.65, 1.6, 1.0, -5.3, 8.15, 1.0, -5.3, 8.15, 1.0, 1.4);
            foreach (double z in new[] { -4.3, -0.8 }) m.Box(Paint.DarkConcrete, 8.15, PAD, z, 0.7, 0.5, 0.35, 0.04);
        }

        /// <summary>Six tilted blades with bright tips, around the origin.</summary>
        private static ModelKit fan()
        {
            var m = new ModelKit();
            for (int i = 0; i < 6; i++)
            {
                double angle = i * Math.PI / 3;
                m.Blade(Paint.Steel, angle, 0.12, 0.2, 1.02, 0.42, 0.42);
                m.Blade(Paint.Yellow, angle, 0.12, 1.02, 1.2, 0.42, 0.42);
            }
            m.Cylinder(Paint.Yellow, 0, 0, 0, 0.27, 0.36, 16);
            return m;
        }

        /// <summary>Hall for the pumps and the control room.</summary>
        private static void hall(ModelKit m)
        {
            const double X = 10.5, Z = 6;
            m.Box(Paint.DarkConcrete, X, PAD, Z, 5.8, 0.5, 10.8, 0.05);
            m.Box(Paint.White, X, 0.8, Z, 5.4, 4.2, 10.4, 0);
            m.Gable(Paint.Roof, Paint.White, X, 5.0, Z, 6.0, 1.7, 10.8);
            m.Box(Paint.Gray, X, 6.55, Z, 0.7, 0.45, 8.0);
            foreach (int k in new[] { -1, 1 })
            {
                m.Box(Paint.Windows, X + k * 2.72, 3.2, Z, 0.06, 1.0, 9.2, 0);
                m.Box(Paint.Steel, X + k * 2.72, 2.95, Z, 0.12, 0.12, 9.4, 0);
            }
            // Gate, door and stripe at the front.
            m.Box(Paint.Ribbed, X - 0.6, 0.8, Z - 5.23, 2.4, 2.8, 0.08, 0);
            m.Box(Paint.Hazard, X - 0.6, 3.6, Z - 5.24, 2.6, 0.25, 0.1, 0);
            m.Box(Paint.Dark, X + 1.8, 0.8, Z - 5.23, 0.8, 1.7, 0.08, 0);
            m.Box(Paint.Derrick, X, 4.5, Z, 5.46, 0.3, 10.46, 0);
            // Transformers next to it.
            foreach (double z in new[] { 1.4, -0.4 })
            {
                double x = z > 0 ? 6.7 : 12.4;
                m.Box(Paint.Gray, x, PAD, z, 1.4, 1.5, 1.2);
                foreach (int k in new[] { -1, 0, 1 }) m.Cylinder(Paint.Red, x + k * 0.4, 1.8, z, 0.1, 0.55, 10);
            }
        }

        /// <summary>From the drum to the three ports.</summary>
        private static void steamExport(ModelKit m)
        {
            m.Run(Paint.Insulation, 0.42, 0.75, ModelKit.CAP, 5.4, 2.6, -2.9, 10.6, 2.6, -2.9, 10.6, 1.0, -2.9, 10.6, 1.0, -9.8);
            m.Box(Paint.DarkConcrete, 9.3, PAD, -2.9, 0.6, 0.2, 0.6, 0.04);
            m.Beam(Paint.Dark, new V3(9.3, PAD, -2.9), new V3(9.3, 2.3, -2.9), 0.22);
            foreach (double z in new[] { -4.1, -6.0, -8.0 }) m.Box(Paint.DarkConcrete, 10.6, PAD, z, 1.1, 0.4, 0.35, 0.04);
            foreach (double z in new[] { -4.0, -6.0, -8.0, -10.0 })
            {
                m.Cylinder(Paint.Yellow, 13.3, PAD, z, 0.13, 0.95, 12);
                m.Cylinder(Paint.Dark, 13.3, 0.85, z, 0.135, 0.2, 12);
            }
            foreach (double z in new[] { -5.0, -7.0, -9.0 })
            {
                m.Run(Paint.Insulation, 0.32, 0.46, ModelKit.FLANGE, 10.6, 1, z, 14, 1, z);
                m.Box(Paint.Red, 12.2, 0.6, z, 0.7, 0.8, 0.85);
                m.Cylinder(Paint.Steel, 12.2, 1.4, z, 0.09, 0.5, 10);
                m.Ring(Paint.Yellow, 12.2, 1.85, z, 0.26, 0.38, 0.08, 20);
            }
        }
    }
}
