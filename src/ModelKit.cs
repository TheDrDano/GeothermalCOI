using System;
using System.Collections.Generic;

namespace Geothermal
{
    public struct V3
    {
        public float X, Y, Z;
        public V3(double x, double y, double z) { X = (float)x; Y = (float)y; Z = (float)z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, double k) => new V3(a.X * k, a.Y * k, a.Z * k);
        public static double Dot(V3 a, V3 b) => (double)a.X * b.X + (double)a.Y * b.Y + (double)a.Z * b.Z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public double Length => Math.Sqrt(Dot(this, this));
        public V3 Unit => this * (1 / Math.Max(1e-9, Length));
    }

    /// <summary>What a surface is painted with, matched by <see cref="Paint"/>.</summary>
    public enum Tex { Plain, Panels, Concrete, Ribs, Hazard, Windows, Grate }

    public sealed class Paint
    {
        public readonly string Name;
        public readonly int Color;
        public readonly float Metal, Smooth;
        public readonly Tex Tex;
        public readonly bool Glows;

        private Paint(string name, int color, float metal, float smooth, Tex tex = Tex.Plain, bool glows = false)
        {
            Name = name; Color = color; Metal = metal; Smooth = smooth; Tex = tex; Glows = glows;
        }

        public static readonly Paint
            White = new Paint("White", 0xD9DCDD, 0f, 0.35f, Tex.Panels),
            Insulation = new Paint("Insulation", 0xD5DADD, 0.35f, 0.5f, Tex.Ribs),
            Gray = new Paint("Gray", 0x7C858C, 0.3f, 0.4f, Tex.Panels),
            Dark = new Paint("Dark", 0x353C43, 0.4f, 0.45f),
            Steel = new Paint("Steel", 0xA9B1B7, 0.75f, 0.6f),
            Derrick = new Paint("Derrick", 0xD9531E, 0f, 0.4f),
            Red = new Paint("Red", 0xB3261E, 0f, 0.5f),
            Yellow = new Paint("Yellow", 0xE3B21C, 0f, 0.45f),
            Concrete = new Paint("Concrete", 0xA3A19B, 0f, 0.1f, Tex.Concrete),
            DarkConcrete = new Paint("DarkConcrete", 0x77766F, 0f, 0.1f, Tex.Concrete),
            Hazard = new Paint("Hazard", 0xFFFFFF, 0f, 0.35f, Tex.Hazard),
            Windows = new Paint("Windows", 0xFFFFFF, 0.2f, 0.8f, Tex.Windows),
            Grate = new Paint("Grate", 0xFFFFFF, 0.5f, 0.4f, Tex.Grate),
            Ribbed = new Paint("Ribbed", 0x8E989E, 0.1f, 0.35f, Tex.Ribs),
            Teal = new Paint("Teal", 0x1F7F8C, 0.1f, 0.5f),
            Roof = new Paint("Roof", 0x4E6E84, 0.2f, 0.4f, Tex.Ribs),
            DomeLight = new Paint("DomeLight", 0xE3E7E8, 0.25f, 0.55f),
            DomeDark = new Paint("DomeDark", 0xB4BDC2, 0.25f, 0.55f),
            Brine = new Paint("Brine", 0x55B4C2, 0f, 0.92f),
            Silica = new Paint("Silica", 0xDDE6E2, 0f, 0.2f, Tex.Concrete),
            Magma = new Paint("Magma", 0xFF5A14, 0f, 0.6f, Tex.Plain, glows: true);
    }

    public sealed class Surface
    {
        public readonly List<V3> Pos = new List<V3>();
        public readonly List<V3> Nor = new List<V3>();
        public readonly List<float> U = new List<float>();
        public readonly List<float> V = new List<float>();
        public readonly List<int> Tris = new List<int>();
    }

    /// <summary>
    /// Builds models out of simple shapes, one mesh per paint. Units are the game's: a tile is 2 wide, Y is up, and the
    /// origin is the middle of the building on the ground. Free of Unity types so models can be looked at outside of the game.
    /// </summary>
    public sealed class ModelKit
    {
        private const double UV = 1 / 4.0;

        public readonly Dictionary<Paint, Surface> Surfaces = new Dictionary<Paint, Surface>();
        /// <summary>Moves everything that is added from now on, to place parts of other models.</summary>
        public V3 Offset;
        /// <summary>Steam effects: the bottom of the cloud and its size relative to the game's cooling tower.</summary>
        public readonly List<KeyValuePair<V3, float>> Plumes = new List<KeyValuePair<V3, float>>();
        /// <summary>Center and size of boxes that can be clicked.</summary>
        public readonly List<KeyValuePair<V3, V3>> Colliders = new List<KeyValuePair<V3, V3>>();

        public void Collider(double x, double y, double z, double sx, double sy, double sz) =>
            Colliders.Add(new KeyValuePair<V3, V3>(new V3(x, y + sy / 2, z) + Offset, new V3(sx, sy, sz)));

        private Surface surface(Paint p)
        {
            if (!Surfaces.TryGetValue(p, out Surface s)) Surfaces.Add(p, s = new Surface());
            return s;
        }

        private int vertex(Surface s, V3 p, V3 n, double u, double v)
        {
            s.Pos.Add(p + Offset); s.Nor.Add(n); s.U.Add((float)u); s.V.Add((float)v);
            return s.Pos.Count - 1;
        }

        private static void triangle(Surface s, int a, int b, int c)
        {
            // Front faces are the ones whose winding agrees with their normals.
            V3 face = V3.Cross(s.Pos[b] - s.Pos[a], s.Pos[c] - s.Pos[a]);
            if (face.Length < 1e-7) return;
            bool ok = V3.Dot(face, s.Nor[a] + s.Nor[b] + s.Nor[c]) > 0;
            s.Tris.Add(a); s.Tris.Add(ok ? b : c); s.Tris.Add(ok ? c : b);
        }

        private static void flatUv(V3 p, V3 n, out double u, out double v)
        {
            if (Math.Abs(n.Y) > 0.7) { u = p.X * UV; v = p.Z * UV; }
            else if (Math.Abs(n.X) > Math.Abs(n.Z)) { u = p.Z * UV; v = p.Y * UV; }
            else { u = p.X * UV; v = p.Y * UV; }
        }

        /// <summary>Flat face that points away from <paramref name="inside"/>.</summary>
        private void face(Paint paint, V3 inside, params V3[] c)
        {
            Surface s = surface(paint);
            V3 n = V3.Cross(c[1] - c[0], c[2] - c[0]).Unit;
            if (V3.Dot(n, c[0] - inside) < 0) n = n * -1;
            var idx = new int[c.Length];
            for (int i = 0; i < c.Length; i++)
            {
                flatUv(c[i], n, out double u, out double v);
                idx[i] = vertex(s, c[i], n, u, v);
            }
            for (int i = 2; i < c.Length; i++) triangle(s, idx[0], idx[i - 1], idx[i]);
        }

        /// <summary>Box standing on y, centered on x and z, with cut upper edges.</summary>
        public void Box(Paint paint, double x, double y, double z, double sx, double sy, double sz, double cut = 0.12)
        {
            Box(paint, new V3(x, y, z), new V3(1, 0, 0), new V3(0, 1, 0), new V3(0, 0, 1), sx, sy, sz, cut);
        }

        /// <summary>Same box, turned around the vertical axis.</summary>
        public void BoxTurned(Paint paint, double angle, V3 foot, double sx, double sy, double sz, double cut = 0.12)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            Box(paint, foot, new V3(c, 0, s), new V3(0, 1, 0), new V3(-s, 0, c), sx, sy, sz, cut);
        }

        private void Box(Paint paint, V3 foot, V3 ax, V3 ay, V3 az, double sx, double sy, double sz, double cut)
        {
            cut = Math.Min(cut, Math.Min(sx, Math.Min(sy, sz)) * 0.3);
            V3 at(double u, double v, double w) => foot + ax * u + ay * v + az * w;
            V3 mid = at(0, sy / 2, 0);
            double a = sx / 2, b = sz / 2, h = sy - cut, i = a - cut, j = b - cut;
            face(paint, mid, at(-i, sy, -j), at(i, sy, -j), at(i, sy, j), at(-i, sy, j));
            face(paint, mid, at(-a, 0, -b), at(a, 0, -b), at(a, 0, b), at(-a, 0, b));
            foreach (int k in new[] { -1, 1 })
            {
                face(paint, mid, at(-a, 0, k * b), at(a, 0, k * b), at(a, h, k * b), at(-a, h, k * b));
                face(paint, mid, at(k * a, 0, -b), at(k * a, 0, b), at(k * a, h, b), at(k * a, h, -b));
                if (cut <= 0) continue;
                face(paint, mid, at(-a, h, k * b), at(a, h, k * b), at(i, sy, k * j), at(-i, sy, k * j));
                face(paint, mid, at(k * a, h, -b), at(k * a, h, b), at(k * i, sy, j), at(k * i, sy, -j));
            }
        }

        /// <summary>Half a ball of flat triangles with ribs along the edges.</summary>
        public void GeodesicDome(double x, double y, double z, double r, int rows = 4, int sides = 10)
        {
            var center = new V3(x, y, z);
            V3 at(int row, int i)
            {
                double up = Math.PI / 2 * row / rows, t = 2 * Math.PI * (i + row * 0.5) / sides;
                return center + new V3(Math.Cos(t) * Math.Cos(up), Math.Sin(up), Math.Sin(t) * Math.Cos(up)) * r;
            }
            for (int row = 0; row < rows; row++)
            {
                for (int i = 0; i < sides; i++)
                {
                    face((i + row) % 3 == 0 ? Paint.DomeDark : Paint.DomeLight, center, at(row, i), at(row, i + 1), at(row + 1, i));
                    Beam(Paint.Steel, at(row, i), at(row + 1, i), 0.09);
                    if (row + 1 == rows) continue;
                    face((i + row) % 4 == 0 ? Paint.DomeDark : Paint.DomeLight, center, at(row, i + 1), at(row + 1, i), at(row + 1, i + 1));
                    Beam(Paint.Steel, at(row, i + 1), at(row + 1, i), 0.09);
                    Beam(Paint.Steel, at(row + 1, i), at(row + 1, i + 1), 0.09);
                }
            }
        }

        /// <summary>Pitched roof with the ridge along z, gables included.</summary>
        public void Gable(Paint roof, Paint wall, double x, double y, double z, double sx, double rise, double sz)
        {
            double a = sx / 2, b = sz / 2;
            var mid = new V3(x, y + rise * 0.3, z);
            V3 at(double u, double v, double w) => new V3(x + u, y + v, z + w);
            foreach (int k in new[] { -1, 1 })
            {
                face(roof, mid, at(k * a, 0, -b), at(k * a, 0, b), at(0, rise, b), at(0, rise, -b));
                face(wall, mid, at(-a, 0, k * b), at(a, 0, k * b), at(0, rise, k * b));
            }
        }

        /// <summary>Straight square beam between two points.</summary>
        public void Beam(Paint paint, V3 a, V3 b, double size)
        {
            V3 up = (b - a).Unit;
            V3 side = V3.Cross(up, Math.Abs(up.Y) > 0.9 ? new V3(1, 0, 0) : new V3(0, 1, 0)).Unit;
            Box(paint, a, side, up, V3.Cross(up, side), size, (b - a).Length, size, 0);
        }

        /// <summary>Shape turned on a lathe. Profile points are (radius, distance along the axis).</summary>
        public void Lathe(Paint paint, V3 origin, V3 axis, int segments, params double[] profile)
        {
            axis = axis.Unit;
            V3 side = V3.Cross(axis, Math.Abs(axis.Y) > 0.9 ? new V3(1, 0, 0) : new V3(0, 1, 0)).Unit;
            V3 other = V3.Cross(axis, side);
            Surface s = surface(paint);
            double along = 0;
            for (int p = 0; p + 3 < profile.Length; p += 2)
            {
                double r0 = profile[p], h0 = profile[p + 1], r1 = profile[p + 2], h1 = profile[p + 3];
                double len = Math.Sqrt((r1 - r0) * (r1 - r0) + (h1 - h0) * (h1 - h0));
                if (len < 1e-6) continue;
                double nr = (h1 - h0) / len, nh = (r0 - r1) / len;
                int start = s.Pos.Count;
                for (int i = 0; i <= segments; i++)
                {
                    double t = 2 * Math.PI * i / segments;
                    V3 dir = side * Math.Cos(t) + other * Math.Sin(t);
                    V3 n = (dir * nr + axis * nh).Unit;
                    // Whole repeats around, so the texture has no seam.
                    double turns = Math.Max(1, Math.Round(2 * Math.PI * Math.Max(r0, r1) * UV));
                    double u = turns * i / segments;
                    vertex(s, origin + dir * r0 + axis * h0, n, u, along * UV);
                    vertex(s, origin + dir * r1 + axis * h1, n, u, (along + len) * UV);
                }
                for (int i = 0; i < segments; i++)
                {
                    int k = start + i * 2;
                    triangle(s, k, k + 1, k + 2);
                    triangle(s, k + 1, k + 3, k + 2);
                }
                along += len;
            }
        }

        public void Cylinder(Paint paint, double x, double y, double z, double r, double h, int segments = 24) =>
            Lathe(paint, new V3(x, y, z), new V3(0, 1, 0), segments, 0, 0, r, 0, r, h - 0.1, r - 0.1, h, 0, h);

        /// <summary>Standing tank with a rounded top.</summary>
        public void Tank(Paint paint, double x, double y, double z, double r, double h, int segments = 24, double dome = 0.45)
        {
            var p = new List<double> { r, 0 };
            addDome(p, r, h, r * dome);
            Lathe(paint, new V3(x, y, z), new V3(0, 1, 0), segments, p.ToArray());
        }

        /// <summary>Lying tank with two rounded ends, axis along x or z.</summary>
        public void Bullet(Paint paint, V3 center, bool alongX, double r, double length, int segments = 24)
        {
            double half = length / 2, dome = r * 0.5;
            var p = new List<double>();
            for (int i = 0; i <= 5; i++)
            {
                double t = Math.PI / 2 * i / 5;
                p.Add(r * Math.Sin(t)); p.Add(-half - dome * Math.Cos(t));
            }
            addDome(p, r, half, dome);
            Lathe(paint, center, alongX ? new V3(1, 0, 0) : new V3(0, 0, 1), segments, p.ToArray());
        }

        private static void addDome(List<double> p, double r, double h, double dome)
        {
            for (int i = 0; i <= 5; i++)
            {
                double t = Math.PI / 2 * i / 5;
                p.Add(r * Math.Cos(t)); p.Add(h + dome * Math.Sin(t));
            }
        }

        /// <summary>Flat ring with a rectangular cross section.</summary>
        public void Ring(Paint paint, double x, double y, double z, double inner, double outer, double h, int segments = 48) =>
            Lathe(paint, new V3(x, y, z), new V3(0, 1, 0), segments, inner, h, inner, 0, outer, 0, outer, h - 0.08, outer - 0.08, h, inner, h);

        /// <summary>End of a pipe with a flange on it, for <see cref="Run"/>.</summary>
        public const double FLANGE = -1;
        /// <summary>Rounded, closed end of a pipe, for <see cref="Run"/>.</summary>
        public const double CAP = -2;

        /// <summary>Pipe through points, with round bends and flanges at both ends.</summary>
        public void Pipe(Paint paint, double r, params double[] xyz) => Run(paint, r, FLANGE, FLANGE, xyz);

        /// <summary>
        /// Pipe that joins other parts. Each end is a <see cref="FLANGE"/>, or runs into another part. Then a number above zero
        /// puts a collar that far from the end, where the pipe comes out of the other part.
        /// </summary>
        public void Run(Paint paint, double r, double start, double end, params double[] xyz)
        {
            const int SEGMENTS = 16, STEPS = 6;
            int n = xyz.Length / 3;
            var p = new V3[n];
            for (int i = 0; i < n; i++) p[i] = new V3(xyz[i * 3], xyz[i * 3 + 1], xyz[i * 3 + 2]);

            var center = new List<V3> { p[0] };
            var along = new List<V3> { (p[1] - p[0]).Unit };
            for (int i = 1; i < n - 1; i++)
            {
                V3 a = p[i] - p[i - 1], b = p[i + 1] - p[i];
                double cut = Math.Min(r * 1.9, Math.Min(a.Length, b.Length) * 0.48);
                a = a.Unit; b = b.Unit;
                for (int k = 0; k <= STEPS; k++)
                {
                    double t = k / (double)STEPS;
                    center.Add(p[i] - a * (cut * (1 - t) * (1 - t)) + b * (cut * t * t));
                    along.Add((a * (1 - t) + b * t).Unit);
                }
            }
            center.Add(p[n - 1]);
            along.Add((p[n - 1] - p[n - 2]).Unit);

            Surface s = surface(paint);
            int first = s.Pos.Count;
            V3 side = V3.Cross(along[0], Math.Abs(along[0].Y) > 0.9 ? new V3(1, 0, 0) : new V3(0, 1, 0)).Unit;
            double length = 0;
            for (int i = 0; i < center.Count; i++)
            {
                if (i > 0) length += (center[i] - center[i - 1]).Length;
                // Carried along the pipe, so it does not twist.
                side = (side - along[i] * V3.Dot(side, along[i])).Unit;
                V3 other = V3.Cross(along[i], side);
                for (int k = 0; k <= SEGMENTS; k++)
                {
                    double t = 2 * Math.PI * k / SEGMENTS;
                    V3 dir = side * Math.Cos(t) + other * Math.Sin(t);
                    vertex(s, center[i] + dir * r, dir, k / (double)SEGMENTS, length * UV);
                }
                if (i == 0) continue;
                for (int k = 0; k < SEGMENTS; k++)
                {
                    int q = first + i * (SEGMENTS + 1) + k, o = q - SEGMENTS - 1;
                    triangle(s, o, q, o + 1);
                    triangle(s, q, q + 1, o + 1);
                }
            }
            int last = s.Pos.Count;
            pipeEnd(paint, s, first, last, p[0], p[1], r, start);
            pipeEnd(paint, s, first, last, p[n - 1], p[n - 2], r, end);
        }

        private void pipeEnd(Paint paint, Surface s, int first, int last, V3 end, V3 before, double r, double kind)
        {
            V3 dir = (before - end).Unit;
            if (kind == CAP)
            {
                Ball(paint, end, r, 16);
                Lathe(Paint.Steel, end, dir, 16, r, 0, r * 1.15, 0, r * 1.15, 0.12, r, 0.12);
                return;
            }
            if (kind < 0) { flange(end, before - end, r); return; }
            Joints.Add(new Joint { End = end + Offset, Before = before + Offset, Pipe = s, First = first, Last = last });
            if (kind > 0) Lathe(Paint.Steel, end + dir * kind, dir, 16, r, 0, r * 1.22, 0, r * 1.22, 0.14, r, 0.14);
        }

        /// <summary>Where a pipe has to run into another part. Only used to check models.</summary>
        public sealed class Joint
        {
            public V3 End, Before;
            public Surface Pipe;
            public int First, Last;
        }

        public readonly List<Joint> Joints = new List<Joint>();

        /// <summary>Parts that turn around their own vertical axis while the machine works.</summary>
        public readonly List<KeyValuePair<V3, ModelKit>> Spinners = new List<KeyValuePair<V3, ModelKit>>();

        /// <summary>Tilted fan blade that points away from the vertical axis at the origin.</summary>
        public void Blade(Paint paint, double angle, double y, double from, double to, double width, double pitch)
        {
            var radial = new V3(Math.Cos(angle), 0, Math.Sin(angle));
            var across = new V3(-Math.Sin(angle), 0, Math.Cos(angle));
            V3 up = new V3(0, Math.Cos(pitch), 0) + across * Math.Sin(pitch);
            Box(paint, radial * ((from + to) / 2) + new V3(0, y, 0), radial, up, V3.Cross(radial, up), to - from, 0.06, width, 0);
        }

        private void flange(V3 at, V3 dir, double r) =>
            Lathe(Paint.Dark, at, dir, 12, 0, 0, r * 1.35, 0, r * 1.35, 0.25, r * 0.9, 0.25);

        public void Ball(Paint paint, V3 c, double r, int segments)
        {
            var p = new List<double>();
            for (int i = 0; i <= 6; i++)
            {
                double t = Math.PI * i / 6 - Math.PI / 2;
                p.Add(r * Math.Cos(t)); p.Add(r * Math.Sin(t));
            }
            Lathe(paint, c, new V3(0, 1, 0), segments, p.ToArray());
        }

        public void Railing(double x0, double z0, double x1, double z1, double y)
        {
            double len = Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            double angle = Math.Atan2(z1 - z0, x1 - x0);
            var mid = new V3((x0 + x1) / 2, y, (z0 + z1) / 2);
            foreach (double h in new[] { 0.55, 1.0 }) BoxTurned(Paint.Yellow, angle, mid + new V3(0, h, 0), len, 0.09, 0.09, 0);
            int posts = Math.Max(1, (int)(len / 1.5));
            for (int i = 0; i <= posts; i++)
            {
                double t = i / (double)posts;
                Box(Paint.Yellow, x0 + (x1 - x0) * t, y, z0 + (z1 - z0) * t, 0.09, 1.08, 0.09, 0);
            }
        }

        public void Ladder(double x, double y, double z, double h, bool alongX)
        {
            double dx = alongX ? 0.35 : 0, dz = alongX ? 0 : 0.35;
            foreach (int k in new[] { -1, 1 }) Box(Paint.Yellow, x + k * dx, y, z + k * dz, 0.08, h, 0.08, 0);
            for (double v = 0.4; v < h; v += 0.45)
            {
                Box(Paint.Yellow, x, y + v, z, alongX ? 0.7 : 0.06, 0.06, alongX ? 0.06 : 0.7, 0);
            }
        }

    }
}
