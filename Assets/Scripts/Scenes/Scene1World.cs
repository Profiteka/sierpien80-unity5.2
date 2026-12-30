// Scena 1, część budująca świat: stocznia o świcie widziana z kabiny żurawia.
// Układ: początek w osi obrotu żurawia gracza, +Z w stronę bramy, +X w stronę pochylni i morza.
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed partial class Scene1
    {
        const float WaterLevel = -1.4f;
        const float SupportTop = 1f;
        float quayX = 170f;

        static Vector3 Polar(float angleDeg, float dist, float y = 0f)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * dist, y, Mathf.Cos(a) * dist);
        }

        // ---------- żuraw ----------

        /// <summary>Kratownica o czterech pasach między dwoma przekrojami prostokątnymi.</summary>
        internal static void Lattice(Mb mb, Vector3 a, Vector3 b, Vector3 side, Vector3 up, float wa, float ha, float wb, float hb, int bays, float chord, float brace)
        {
            var ca = new Vector3[4];
            var cb = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float sx = (i == 0 || i == 3) ? -1f : 1f;
                float sy = i < 2 ? -1f : 1f;
                ca[i] = a + side * (sx * wa * 0.5f) + up * (sy * ha * 0.5f);
                cb[i] = b + side * (sx * wb * 0.5f) + up * (sy * hb * 0.5f);
                mb.Cyl(ca[i], cb[i], chord, chord, 6, true);
            }
            for (int k = 0; k < bays; k++)
            {
                float t0 = (float)k / bays;
                float t1 = (float)(k + 1) / bays;
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Vector3 p0 = Vector3.Lerp(ca[i], cb[i], t0);
                    Vector3 p1 = Vector3.Lerp(ca[j], cb[j], t1);
                    Vector3 q0 = Vector3.Lerp(ca[j], cb[j], t0);
                    if (k % 2 == 0)
                    {
                        mb.Cyl(p0, p1, brace, brace, 4, false);
                    }
                    else
                    {
                        mb.Cyl(q0, Vector3.Lerp(ca[i], cb[i], t1), brace, brace, 4, false);
                    }
                    mb.Cyl(p0, q0, brace, brace, 4, false);
                }
            }
        }

        /// <summary>Brama żurawia na szynach i wieża do poziomu obrotnicy.</summary>
        internal static void CraneBase(Mb mb, float topY, int paint)
        {
            mb.Mat(L.Paint, paint);
            float half = 5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 foot = new Vector3(sx * half, 0.9f, sz * half);
                    Vector3 knee = new Vector3(sx * 3.2f, 9f, sz * 3.2f);
                    mb.Box(new Vector3(sx * half, 0.5f, sz * half), new Vector3(1.3f, 0.9f, 3.2f), 0.12f);
                    mb.Cyl(foot, knee, 0.55f, 0.45f, 12, false);
                }
                mb.Box(new Vector3(sx * 4.1f, 5f, 0f), new Vector3(0.4f, 0.5f, 8.2f), 0.06f);
                mb.Box(new Vector3(0f, 5f, sx * 4.1f), new Vector3(8.2f, 0.5f, 0.4f), 0.06f);
            }
            mb.Box(new Vector3(0f, 9.4f, 0f), new Vector3(7.4f, 1.1f, 7.4f), 0.2f);
            mb.Cyl(new Vector3(0f, 9.9f, 0f), new Vector3(0f, topY - 1.2f, 0f), 1.5f, 1.25f, 20, false);
            for (int i = 0; i < 4; i++)
            {
                float y = 13f + i * 4.6f;
                if (y < topY - 3f)
                {
                    mb.Cyl(new Vector3(0f, y, 0f), new Vector3(0f, y + 0.22f, 0f), 1.58f, 1.58f, 20, true);
                }
            }
            // Drabina i pomosty na wieży.
            mb.Mat(L.Steel, 0x5a5850);
            for (int i = 0; i < 2; i++)
            {
                float x = -0.25f + i * 0.5f;
                mb.Cyl(new Vector3(x, 10f, 1.62f), new Vector3(x, topY - 1.5f, 1.4f), 0.03f, 0.03f, 4, false);
            }
            mb.Mat(L.Paint, paint);
            mb.Cyl(new Vector3(0f, topY - 1.2f, 0f), new Vector3(0f, topY - 0.3f, 0f), 2.6f, 2.9f, 24, true);
        }

        /// <summary>Część obrotowa żurawia bez wysięgnika: maszynownia, przeciwwaga, kozioł, kabina z zewnątrz.</summary>
        internal static void CraneTop(Mb mb, float floorY, int paint, bool withCabinShell)
        {
            mb.Mat(L.Paint, paint);
            mb.Box(new Vector3(0f, floorY - 0.15f, -2.2f), new Vector3(5.6f, 0.5f, 10.5f), 0.1f);
            mb.Mat(L.Corrugated, 0x6f7466);
            mb.Box(new Vector3(0.2f, floorY + 2.05f, -3.6f), new Vector3(4.6f, 3.9f, 6.6f), 0.08f);
            mb.Mat(L.Roof, 0x4a4944);
            mb.Box(new Vector3(0.2f, floorY + 4.1f, -3.6f), new Vector3(4.9f, 0.2f, 6.9f), 0.05f);
            mb.Mat(L.Concrete, 0x6a665e);
            mb.Box(new Vector3(0.2f, floorY + 0.9f, -8.3f), new Vector3(4.2f, 2.2f, 1.8f), 0.12f);
            // Kozioł z krążkami lin wysięgnika.
            mb.Mat(L.Paint, paint);
            Vector3 top = new Vector3(0f, floorY + 13.5f, -2.6f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                mb.Cyl(new Vector3(sx * 1.6f, floorY + 4.2f, -0.4f), top + new Vector3(sx * 0.5f, 0f, 0f), 0.2f, 0.16f, 8, true);
                mb.Cyl(new Vector3(sx * 1.6f, floorY + 4.2f, -6.2f), top + new Vector3(sx * 0.5f, 0f, 0f), 0.18f, 0.15f, 8, true);
            }
            mb.Cyl(top + new Vector3(-0.8f, 0f, 0f), top + new Vector3(0.8f, 0f, 0f), 0.45f, 0.45f, 14, true);
            if (withCabinShell)
            {
                // Kabina widziana z zewnątrz (u innych żurawi).
                mb.Mat(L.Paint, 0x7d8a72);
                mb.Box(new Vector3(-1.75f, floorY + 1.15f, 3.6f), new Vector3(1.8f, 2.3f, 2.3f), 0.1f);
                mb.Mat(L.Smooth, 0x1c2a33);
                mb.Box(new Vector3(-1.75f, floorY + 1.45f, 4.77f), new Vector3(1.5f, 1.3f, 0.04f));
            }
        }

        /// <summary>Wysięgnik kratowy wzdłuż osi +Z, od przegubu w początku układu.</summary>
        internal static void Boom(Mb mb, float length, int paint)
        {
            mb.Mat(L.Paint, paint);
            Lattice(mb, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, length), Vector3.right, Vector3.up, 1.5f, 1.5f, 0.55f, 0.6f, 20, 0.085f, 0.04f);
            mb.Cyl(new Vector3(-0.85f, 0f, 0f), new Vector3(0.85f, 0f, 0f), 0.26f, 0.26f, 12, true);
            mb.Cyl(new Vector3(-0.45f, 0f, length), new Vector3(0.45f, 0f, length), 0.42f, 0.42f, 14, true);
            mb.Mat(L.Steel, 0x4b4a45);
            mb.Box(new Vector3(0f, -0.55f, 0.5f * length), new Vector3(0.5f, 0.05f, length - 2f));
        }

        internal static void BuildOtherCrane(Mb mb, float x, float z, float slew, float reach, int paint)
        {
            float floorY = 31.2f;
            mb.Push(new Vector3(x, 0f, z), 0f);
            CraneBase(mb, floorY, paint);
            mb.Push(Vector3.zero, slew);
            CraneTop(mb, floorY, paint, true);
            float phi = Mathf.Acos(Mathf.Clamp((reach - 1.1f) / 44f, 0f, 1f)) * Mathf.Rad2Deg;
            mb.Push(new Vector3(0f, floorY + 0.9f, 1.1f), Quaternion.Euler(-phi, 0f, 0f));
            Boom(mb, 44f, paint);
            mb.Pop();
            Vector3 tip = new Vector3(0f, floorY + 0.9f + Mathf.Sin(phi * Mathf.Deg2Rad) * 44f, 1.1f + Mathf.Cos(phi * Mathf.Deg2Rad) * 44f);
            mb.Mat(L.Steel, 0x2a2a28);
            mb.Cyl(tip, new Vector3(0f, 22f, tip.z), 0.035f, 0.035f, 4, false);
            mb.Box(new Vector3(0f, 21.4f, tip.z), new Vector3(0.7f, 1.2f, 0.5f), 0.1f);
            mb.Cyl(new Vector3(0f, floorY + 13.5f, -2.6f), tip, 0.03f, 0.03f, 4, false);
            mb.Pop();
            mb.Pop();
        }

        // ---------- zabudowa ----------

        /// <summary>Hala: mury z cegły, dach dwuspadowy z papą, pasy okien, wrota. Dłuższy bok wzdłuż osi Z.</summary>
        internal static void Hall(Mb mb, Vector3 centre, float width, float length, float wall, float yaw, int brick, System.Random rng, bool windowsLit)
        {
            mb.Push(centre, yaw);
            mb.Mat(L.Brick, brick);
            mb.Box(new Vector3(0f, wall * 0.5f, 0f), new Vector3(width, wall, length));
            float rise = width * 0.16f;
            mb.Mat(L.Roof, 0x45433f);
            float slope = Mathf.Sqrt(width * width * 0.25f + rise * rise) + 0.6f;
            float ang = Mathf.Atan2(rise, width * 0.5f) * Mathf.Rad2Deg;
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Push(new Vector3(s * width * 0.25f, wall + rise * 0.5f + 0.12f, 0f), Quaternion.Euler(0f, 0f, -s * ang));
                mb.Box(Vector3.zero, new Vector3(slope, 0.22f, length + 1.2f), 0.05f);
                mb.Pop();
            }
            // Szczyty.
            mb.Mat(L.Brick, brick);
            for (int s = -1; s <= 1; s += 2)
            {
                float zz = s * (length * 0.5f - 0.2f);
                var ring0 = new[] { new Vector3(-width * 0.5f, wall, zz - 0.2f), new Vector3(0f, wall + rise, zz - 0.2f), new Vector3(width * 0.5f, wall, zz - 0.2f) };
                var ring1 = new[] { new Vector3(-width * 0.5f, wall, zz + 0.2f), new Vector3(0f, wall + rise, zz + 0.2f), new Vector3(width * 0.5f, wall, zz + 0.2f) };
                mb.Fan(ring0, false);
                mb.Fan(ring1, true);
            }
            // Świetlik na kalenicy.
            mb.Mat(L.Corrugated, 0x5d6058);
            mb.Box(new Vector3(0f, wall + rise + 0.7f, 0f), new Vector3(width * 0.2f, 1.5f, length * 0.8f), 0.06f);
            // Pasy okien po obu stronach: brudne szyby w stalowych ramach.
            int bays = Mathf.Max(2, Mathf.RoundToInt(length / 7f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < bays; i++)
                {
                    float zc = -length * 0.5f + (i + 0.5f) * (length / bays);
                    bool lit = windowsLit && rng.NextDouble() < 0.3;
                    mb.Mat(L.Smooth, lit ? 0xd9b46a : 0x26323a, lit ? 0.9f : 0f);
                    mb.Box(new Vector3(s * (width * 0.5f + 0.03f), wall * 0.62f, zc), new Vector3(0.08f, wall * 0.36f, length / bays * 0.62f));
                    mb.Mat(L.Concrete, 0x77736a);
                    mb.Box(new Vector3(s * (width * 0.5f + 0.05f), wall * 0.42f, zc), new Vector3(0.16f, 0.18f, length / bays * 0.7f), 0.03f);
                }
            }
            // Wrota w szczytach i na bokach.
            mb.Mat(L.Corrugated, 0x4f5a52);
            mb.Box(new Vector3(0f, 3.2f, length * 0.5f + 0.04f), new Vector3(Mathf.Min(7f, width * 0.4f), 6.4f, 0.12f), 0.03f);
            mb.Box(new Vector3(0f, 3.2f, -length * 0.5f - 0.04f), new Vector3(Mathf.Min(7f, width * 0.4f), 6.4f, 0.12f), 0.03f);
            mb.Pop();
        }

        /// <summary>Sekcja kadłuba: otwarta skrzynia z blach z żebrami w środku.</summary>
        static void Section(Mb mb, float w, float len, float h, int paint)
        {
            float t = 0.12f;
            mb.Mat(L.Hull, paint);
            mb.Box(new Vector3(0f, t * 0.5f, 0f), new Vector3(w, t, len), 0.02f);
            mb.Box(new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, len), 0.02f);
            mb.Box(new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, len), 0.02f);
            mb.Box(new Vector3(0f, h * 0.5f, -len * 0.5f + t * 0.5f), new Vector3(w, h, t), 0.02f);
            mb.Mat(L.Hull, 0x6b3a2c);
            for (int i = 1; i < 5; i++)
            {
                float x = -w * 0.5f + i * w / 5f;
                mb.Box(new Vector3(x, h * 0.42f, 0f), new Vector3(0.06f, h * 0.8f, len - 0.3f));
            }
            for (int i = 1; i < 3; i++)
            {
                mb.Box(new Vector3(0f, h * (0.3f * i + 0.05f), 0f), new Vector3(w - 0.3f, 0.07f, len - 0.3f));
            }
            mb.Mat(L.Steel, 0x8a8478);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    mb.Cyl(new Vector3(sx * (w * 0.5f - 0.6f), h, sz * (len * 0.5f - 0.6f)), new Vector3(sx * (w * 0.5f - 0.6f), h + 0.25f, sz * (len * 0.5f - 0.6f)), 0.12f, 0.12f, 8, true);
                }
            }
        }

        /// <summary>Kadłub na pochylni: powłoka z blach, grodzie, rusztowania.</summary>
        static void Hull(Mb mb, float x0, float x1, float zc, float beam, float height)
        {
            mb.Mat(L.Hull, 0x7a3d2e);
            var rings = new List<Vector3[]>();
            int n = 14;
            int sections = 12;
            for (int s = 0; s <= sections; s++)
            {
                float f = (float)s / sections;
                float x = Mathf.Lerp(x0, x1, f);
                float taper = Mathf.Sin(Mathf.Clamp01(f * 3.2f) * Mathf.PI * 0.5f) * Mathf.Lerp(1f, 0.78f, Mathf.Clamp01((f - 0.75f) * 4f));
                float half = Mathf.Max(beam * 0.5f * taper, 0.4f);
                float keel = 1.2f + f * -1.6f + 1.6f * 0.5f;
                var ring = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    // Przekrój w kształcie litery U, otwarty od góry (pokład jeszcze nie położony).
                    float a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 1.5f, (float)k / n);
                    float cz = Mathf.Cos(a);
                    float sy = Mathf.Sin(a);
                    float sq = Mathf.Sign(cz) * Mathf.Pow(Mathf.Abs(cz), 0.45f);
                    float yy = sy < 0f ? keel + (1f + sy) * height * 0.55f * 0.3f : keel + height * 0.165f + sy * height * 0.835f;
                    ring[k] = new Vector3(x, yy, zc + sq * half);
                }
                rings.Add(ring);
            }
            mb.Loft(rings, true, true, false);
            // Rusztowania wzdłuż burt.
            mb.Mat(L.Steel, 0x6a665c);
            for (int side = -1; side <= 1; side += 2)
            {
                float z = zc + side * (beam * 0.5f + 1.2f);
                for (float x = x0 + 10f; x < x1 - 6f; x += 6f)
                {
                    mb.Cyl(new Vector3(x, 0f, z), new Vector3(x, height + 1.5f, z), 0.06f, 0.06f, 5, false);
                    mb.Cyl(new Vector3(x, 0f, z + side * 1.0f), new Vector3(x, height + 1.5f, z + side * 1.0f), 0.06f, 0.06f, 5, false);
                }
                for (int level = 1; level <= 3; level++)
                {
                    float y = level * (height / 3.2f);
                    mb.Mat(L.Wood, 0x8a7558);
                    mb.Box(new Vector3((x0 + x1) * 0.5f + 2f, y, z + side * 0.5f), new Vector3(x1 - x0 - 16f, 0.07f, 1.1f));
                    mb.Mat(L.Steel, 0x6a665c);
                    mb.Cyl(new Vector3(x0 + 10f, y + 1f, z + side * 1.0f), new Vector3(x1 - 6f, y + 1f, z + side * 1.0f), 0.035f, 0.035f, 4, false);
                }
            }
        }

        /// <summary>Statek przy nabrzeżu wyposażeniowym: kadłub, nadbudówka, komin, maszty.</summary>
        static void Ship(Mb mb, float length, float beam, int hull, int upper)
        {
            mb.Mat(L.Hull, hull);
            var rings = new List<Vector3[]>();
            int n = 12;
            for (int s = 0; s <= 10; s++)
            {
                float f = (float)s / 10f;
                float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, f);
                float taper = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(f * 1.02f + 0.02f) * Mathf.PI), 0.45f);
                float half = Mathf.Max(beam * 0.5f * taper, 0.3f);
                float sheer = 6.5f + Mathf.Pow(Mathf.Abs(f - 0.45f) * 1.6f, 2f) * 2.5f;
                var ring = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    float a = (float)k / n * Mathf.PI * 2f;
                    float cx = Mathf.Cos(a);
                    float sy = Mathf.Sin(a);
                    float sq = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.5f);
                    float y = sy < 0f ? -4f + sy * 1.5f : -4f + sy * (sheer + 4f);
                    ring[k] = new Vector3(sq * half, Mathf.Max(y, -5.5f), z);
                }
                rings.Add(ring);
            }
            mb.Loft(rings, true, true, true);
            mb.Mat(L.Paint, upper);
            mb.Box(new Vector3(0f, 9.5f, -length * 0.28f), new Vector3(beam * 0.8f, 6f, length * 0.2f), 0.3f);
            mb.Box(new Vector3(0f, 13.6f, -length * 0.28f), new Vector3(beam * 0.62f, 2.4f, length * 0.14f), 0.25f);
            mb.Mat(L.Smooth, 0x1a252c);
            mb.Box(new Vector3(0f, 13.9f, -length * 0.28f + length * 0.07f + 0.02f), new Vector3(beam * 0.56f, 0.9f, 0.06f));
            mb.Mat(L.Paint, 0x2f2c2a);
            mb.Cyl(new Vector3(0f, 14.5f, -length * 0.34f), new Vector3(0f, 20f, -length * 0.35f), 1.5f, 1.2f, 16, true);
            mb.Mat(L.Paint, 0xa8a08c);
            mb.Cyl(new Vector3(0f, 7f, length * 0.12f), new Vector3(0f, 22f, length * 0.12f), 0.3f, 0.18f, 8, true);
            mb.Cyl(new Vector3(0f, 7f, length * 0.33f), new Vector3(0f, 19f, length * 0.33f), 0.28f, 0.16f, 8, true);
            mb.Cyl(new Vector3(0f, 16f, length * 0.12f), new Vector3(0f, 9f, length * 0.26f), 0.14f, 0.1f, 6, true);
            mb.Mat(L.Steel, 0x55524a);
            for (int i = 0; i < 4; i++)
            {
                mb.Box(new Vector3(0f, 7f, -length * 0.1f + i * length * 0.11f), new Vector3(beam * 0.5f, 0.8f, length * 0.08f), 0.1f);
            }
        }

        /// <summary>Sylwetki dalekiej zabudowy: bloki, hale, kominy, wieże. Bez szczegółów, rozmyte mgłą.</summary>
        internal static void Skyline(Mb mb, Vector3 from, Vector3 to, int count, float minH, float maxH, System.Random rng, bool chimneys)
        {
            for (int i = 0; i < count; i++)
            {
                float f = (i + (float)rng.NextDouble() * 0.8f) / count;
                Vector3 p = Vector3.Lerp(from, to, f);
                p += Vector3.Cross(Vector3.up, (to - from).normalized) * ((float)rng.NextDouble() - 0.5f) * 160f;
                float h = Mathf.Lerp(minH, maxH, (float)(rng.NextDouble() * rng.NextDouble()));
                float w = 18f + (float)rng.NextDouble() * 55f;
                float d = 14f + (float)rng.NextDouble() * 30f;
                int[] tones = { 0x6f6a62, 0x7b756a, 0x5f5d5a, 0x80766a, 0x6a6f70 };
                mb.Mat(L.Plaster, tones[rng.Next(tones.Length)]);
                mb.Push(new Vector3(p.x, 0f, p.z), (float)rng.NextDouble() * 30f - 15f + Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg);
                mb.Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(d, h, w));
                if (h > 26f)
                {
                    // Blok mieszkalny: rzędy ciemnych okien, kilka świeci o świcie.
                    mb.Mat(L.Smooth, 0x2a3138);
                    for (float y = 4f; y < h - 2f; y += 3.2f)
                    {
                        mb.Box(new Vector3(-d * 0.5f - 0.1f, y, 0f), new Vector3(0.15f, 1.3f, w * 0.9f));
                    }
                }
                if (chimneys && rng.NextDouble() < 0.28)
                {
                    mb.Mat(L.Brick, 0x7a5a4c);
                    float ch = 45f + (float)rng.NextDouble() * 50f;
                    mb.Cyl(new Vector3(d * 0.4f, 0f, w * 0.2f), new Vector3(d * 0.4f, ch, w * 0.2f), 2.6f, 1.5f, 12, true);
                }
                mb.Pop();
            }
        }

        // ---------- cały świat ----------

        void BuildWorld()
        {
            var rng = new System.Random(1980);
            quayX = layout["otoczenie"]["nabrzeze_po_prawej"].Or(170f);
            float hallX = -layout["otoczenie"]["hale_po_lewej"].Or(80f);
            float gateZ = layout["otoczenie"]["brama_na_wprost"].Or(250f);

            // Nawierzchnia: pola o różnym materiale, bez nakładających się płaszczyzn.
            var ground = new Mb();
            const float Cell = 12f;
            for (float x = -420f; x < quayX - 0.1f; x += Cell)
            {
                float x1 = Mathf.Min(x + Cell, quayX);
                for (float z = -300f; z < 420f; z += Cell)
                {
                    float cx = (x + x1) * 0.5f;
                    float cz = z + Cell * 0.5f;
                    bool road = Mathf.Abs(cx) < 7f && cz > -80f;
                    bool cross = Mathf.Abs(cz - 64f) < 6.5f && cx > -90f && cx < 110f;
                    bool slip = cx > 12f && Mathf.Abs(cz - 15f) < 15f;
                    bool yard = cx > -70f && cx < quayX && cz > -70f && cz < 200f;
                    bool square = cz > 200f && cz < gateZ + 4f && Mathf.Abs(cx) < 52f;
                    if (road || cross || square)
                    {
                        ground.Mat(L.Asphalt, 0x55534f);
                    }
                    else if (slip)
                    {
                        ground.Mat(L.Concrete, 0x86817a);
                    }
                    else if (yard)
                    {
                        ground.Mat(L.Concrete, (((int)(cx / Cell) + (int)(cz / Cell)) & 1) == 0 ? 0x77736b : 0x6e6a63);
                    }
                    else
                    {
                        ground.Mat(L.Ground, 0x5d5a4c);
                    }
                    ground.Quad(new Vector3(x, 0f, z), new Vector3(x, 0f, z + Cell), new Vector3(x1, 0f, z + Cell), new Vector3(x1, 0f, z));
                }
            }
            ground.ToChunks("Nawierzchnia", Env.Surface, root.transform, false, 96f);

            var mb = new Mb();

            // Szyny żurawi i tory kolejowe.
            mb.Mat(L.Steel, 0x4a4844);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(new Vector3(s * 5f, 0.09f, 20f), new Vector3(0.14f, 0.18f, 200f));
                // Tory żurawi po obu stronach pochylni.
                mb.Box(new Vector3(98f, 0.09f, 45f + s * 5f), new Vector3(130f, 0.18f, 0.14f));
                mb.Box(new Vector3(98f, 0.09f, -15f + s * 5f), new Vector3(130f, 0.18f, 0.14f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(new Vector3(64f, 0.07f, -30f + s * 0.75f), new Vector3(150f, 0.14f, 0.09f));
            }
            mb.Mat(L.Wood, 0x4f4334);
            for (float x = -10f; x < 138f; x += 0.9f)
            {
                mb.Box(new Vector3(x, 0.035f, -30f), new Vector3(0.24f, 0.07f, 2.4f));
            }

            // Pochylnia z kadłubem w budowie i rama celu z podporami.
            Hull(mb, 46f, 128f, 15f, 17f, 12.5f);
            mb.Mat(L.Concrete, 0x8d8880);
            for (float x = 50f; x < 126f; x += 6f)
            {
                mb.Box(new Vector3(x, 0.6f, 15f), new Vector3(1.6f, 1.2f, 2.2f), 0.08f);
                mb.Box(new Vector3(x, 0.5f, 9f), new Vector3(1.2f, 1f, 1.2f), 0.08f);
                mb.Box(new Vector3(x, 0.5f, 21f), new Vector3(1.2f, 1f, 1.2f), 0.08f);
            }
            Vector3 target = TargetPos();
            float targetYaw = layout["ladunek"]["cel"]["kierunek"].F;
            mb.Push(target, targetYaw);
            float lw = layout["ladunek"]["szerokosc"].F;
            float ll = layout["ladunek"]["dlugosc"].F;
            mb.Mat(L.Paint, 0xe2b222, 0.25f);
            mb.Box(new Vector3(0f, 0.06f, ll * 0.5f + 0.5f), new Vector3(lw + 1.4f, 0.12f, 0.4f));
            mb.Box(new Vector3(0f, 0.06f, -ll * 0.5f - 0.5f), new Vector3(lw + 1.4f, 0.12f, 0.4f));
            mb.Box(new Vector3(lw * 0.5f + 0.5f, 0.06f, 0f), new Vector3(0.4f, 0.12f, ll + 0.6f));
            mb.Box(new Vector3(-lw * 0.5f - 0.5f, 0.06f, 0f), new Vector3(0.4f, 0.12f, ll + 0.6f));
            mb.Mat(L.Concrete, 0x9a958c);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    mb.Box(new Vector3(sx * (lw * 0.5f - 1.2f), SupportTop * 0.5f, sz * (ll * 0.5f - 1f)), new Vector3(1.4f, SupportTop, 1.2f), 0.06f);
                }
            }
            mb.Pop();

            // Plac prefabrykacji po lewej: gotowe sekcje, stosy blach, butle, kontenery warsztatowe.
            int[] sectionPaint = { 0x7a3d2e, 0x6d4636, 0x84503a, 0x5c4a40 };
            // Sekcje i stoły stoją tam, gdzie patrzą ludzie przy pracy (scena1-ludzie.json).
            float[,] sectionSpots =
            {
                { -47.5f, -7f, 6f, 7f, 3.2f }, { -62.5f, 13f, 5f, 6f, 2.6f }, { -49.5f, 39f, 6f, 8f, 3.6f },
                { -30f, 1.6f, 5f, 2.6f, 1.4f }, { -20f, 26.4f, 5f, 2.8f, 1.6f }, { -58f, 30f, 7f, 6f, 3f }, { -66f, -8f, 6f, 9f, 3.4f },
            };
            for (int i = 0; i < sectionSpots.GetLength(0); i++)
            {
                var at = new Vector3(sectionSpots[i, 0], 0f, sectionSpots[i, 1]);
                mb.Push(at + new Vector3(0f, 0.6f, 0f), 0f);
                Section(mb, sectionSpots[i, 2], sectionSpots[i, 3], sectionSpots[i, 4], sectionPaint[i % sectionPaint.Length]);
                mb.Pop();
                mb.Mat(L.Wood, 0x5a4a38);
                mb.Box(at + new Vector3(-sectionSpots[i, 2] * 0.3f, 0.3f, 0f), new Vector3(0.5f, 0.6f, sectionSpots[i, 3] * 0.9f));
                mb.Box(at + new Vector3(sectionSpots[i, 2] * 0.3f, 0.3f, 0f), new Vector3(0.5f, 0.6f, sectionSpots[i, 3] * 0.9f));
            }
            // Podkłady, z których żuraw zabrał sekcję.
            mb.Mat(L.Wood, 0x5a4a38);
            mb.Push(StartPos(), layout["ladunek"]["start"]["kierunek"].F);
            mb.Box(new Vector3(-3f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 5.4f));
            mb.Box(new Vector3(3f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 5.4f));
            mb.Pop();
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = new Vector3(-58f + (i % 3) * 9f, 0f, -30f - (i / 3) * 8f);
                int sheets = 4 + rng.Next(7);
                mb.Mat(L.Steel, 0x5c6066);
                for (int k = 0; k < sheets; k++)
                {
                    mb.Box(p + new Vector3((float)rng.NextDouble() * 0.2f, 0.1f + k * 0.07f, (float)rng.NextDouble() * 0.2f), new Vector3(6f, 0.05f, 2.4f));
                }
            }
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3(-30f + (i % 7) * 0.45f, 0f, -18f - (i / 7) * 0.5f);
                mb.Mat(L.Paint, i % 3 == 0 ? 0x2f5a8a : 0x8a3a30);
                mb.Capsule(p + new Vector3(0f, 0.25f, 0f), p + new Vector3(0f, 1.35f, 0f), 0.11f, 0.11f, 8, 2);
            }
            for (int i = 0; i < 5; i++)
            {
                mb.Push(new Vector3(-66f + i * 0.2f, 0f, 44f + i * 7.5f), 90f);
                mb.Mat(L.Corrugated, i % 2 == 0 ? 0x5c6a58 : 0x6a5a4c);
                mb.Box(new Vector3(0f, 1.35f, 0f), new Vector3(6f, 2.7f, 2.5f), 0.05f);
                mb.Mat(L.Smooth, 0x232c30);
                mb.Box(new Vector3(-1.2f, 1.6f, 1.27f), new Vector3(1.2f, 0.9f, 0.04f));
                mb.Pop();
            }
            // Ciężarówka z epoki i wózek z butlami przy drodze.
            mb.Push(new Vector3(9.5f, 0f, 78f), 4f);
            mb.Mat(L.Paint, 0x3f5d74);
            mb.Box(new Vector3(0f, 1.75f, 2.4f), new Vector3(2.3f, 1.7f, 1.9f), 0.25f);
            mb.Mat(L.Smooth, 0x1b262c);
            mb.Box(new Vector3(0f, 2.05f, 3.37f), new Vector3(1.9f, 0.75f, 0.04f));
            mb.Mat(L.Wood, 0x6b5a44);
            mb.Box(new Vector3(0f, 1.55f, -1.3f), new Vector3(2.4f, 0.9f, 4.6f), 0.04f);
            mb.Mat(L.Steel, 0x2b2a28);
            mb.Box(new Vector3(0f, 0.95f, 0.3f), new Vector3(1.1f, 0.3f, 7.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Cyl(new Vector3(s * 1.0f, 0.5f, 2.4f), new Vector3(s * 1.28f, 0.5f, 2.4f), 0.5f, 0.5f, 14, true);
                mb.Cyl(new Vector3(s * 1.0f, 0.5f, -2.2f), new Vector3(s * 1.28f, 0.5f, -2.2f), 0.5f, 0.5f, 14, true);
            }
            mb.Pop();

            // Hale po lewej, hale wzdłuż drogi do bramy, hala za pochylnią.
            Hall(mb, new Vector3(hallX - 22f, 0f, 20f), 44f, 150f, 14f, 0f, 0x7a4d3c, rng, true);
            Hall(mb, new Vector3(hallX - 20f, 0f, -110f), 40f, 80f, 12f, 0f, 0x6f5142, rng, true);
            Hall(mb, new Vector3(-38f, 0f, 117f), 44f, 62f, 13f, 0f, 0x74503f, rng, true);
            Hall(mb, new Vector3(38f, 0f, 117f), 44f, 62f, 13f, 0f, 0x7c5645, rng, true);
            Hall(mb, new Vector3(-40f, 0f, 178f), 46f, 36f, 11f, 0f, 0x6b4a3c, rng, true);
            Hall(mb, new Vector3(40f, 0f, 178f), 46f, 36f, 11f, 0f, 0x76503d, rng, true);
            Hall(mb, new Vector3(125f, 0f, 96f), 30f, 70f, 12f, 90f, 0x705043, rng, true);
            Hall(mb, new Vector3(30f, 0f, -70f), 36f, 90f, 12f, 90f, 0x6c4c3e, rng, false);
            Hall(mb, new Vector3(-150f, 0f, 150f), 50f, 120f, 15f, 20f, 0x6a4a3c, rng, false);

            // Wrota hal, z których w etapach S1-3 i S1-4 wychodzą ludzie.
            mb.Mat(L.Corrugated, 0x2f3632);
            mb.Box(new Vector3(hallX - 0.02f, 2.6f, 53f), new Vector3(0.3f, 5.2f, 7f));
            mb.Box(new Vector3(103f, 2.6f, 80.95f), new Vector3(8f, 5.2f, 0.3f));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(new Vector3(s * 15.95f, 2.4f, 98f), new Vector3(0.3f, 4.8f, 7f));
                mb.Box(new Vector3(s * 15.95f, 2.4f, 137f), new Vector3(0.3f, 4.8f, 7f));
            }

            // Komin kotłowni z dymem i wieża ciśnień.
            mb.Mat(L.Brick, 0x7b5546);
            mb.Cyl(new Vector3(-128f, 0f, -40f), new Vector3(-128f, 62f, -40f), 3f, 1.7f, 18, true);
            mb.Mat(L.Concrete, 0x8a857c);
            mb.Cyl(new Vector3(84f, 0f, 150f), new Vector3(84f, 24f, 150f), 1.6f, 1.4f, 14, true);
            mb.Revolve(new Vector3(84f, 24f, 150f), Vector3.up, new[] { 0f, 2f, 7f, 8.5f }, new[] { 1.5f, 5f, 5f, 0.4f }, 18, true, false, true);

            // Brama nr 2 w oddali: mur, budynek dyrekcji, plac.
            mb.Mat(L.Brick, 0x7a5a4a);
            mb.Box(new Vector3(-70f, 1.25f, gateZ), new Vector3(132f, 2.5f, 0.4f));
            mb.Box(new Vector3(70f, 1.25f, gateZ), new Vector3(132f, 2.5f, 0.4f));
            mb.Mat(L.Paint, 0x54605a);
            for (float x = -3.9f; x <= 3.9f; x += 0.6f)
            {
                mb.Box(new Vector3(x, 1.5f, gateZ), new Vector3(0.08f, 3f, 0.08f));
            }
            mb.Mat(L.Concrete, 0x8c867c);
            mb.Box(new Vector3(-4.35f, 1.75f, gateZ), new Vector3(0.7f, 3.5f, 0.7f), 0.05f);
            mb.Box(new Vector3(4.35f, 1.75f, gateZ), new Vector3(0.7f, 3.5f, 0.7f), 0.05f);
            mb.Mat(L.Plaster, 0x8f8676);
            mb.Box(new Vector3(-62f, 9f, 228f), new Vector3(26f, 18f, 44f), 0.1f);
            mb.Mat(L.Smooth, 0x2a3238);
            for (float y = 3f; y < 17f; y += 3.4f)
            {
                mb.Box(new Vector3(-48.95f, y, 228f), new Vector3(0.12f, 1.5f, 40f));
            }
            mb.Mat(L.Plaster, 0x8a8172);
            mb.Box(new Vector3(9.4f, 1.65f, gateZ + 3.5f), new Vector3(8.4f, 3.3f, 7f), 0.06f);

            // Latarnie wzdłuż drogi i na placach.
            for (float z = -20f; z < 240f; z += 32f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 b = new Vector3(s * 8.6f, 0f, z + (s > 0 ? 14f : 0f));
                    mb.Mat(L.Concrete, 0x8e8a80);
                    mb.Cyl(b, b + new Vector3(0f, 8f, 0f), 0.14f, 0.09f, 8, false);
                    mb.Cyl(b + new Vector3(0f, 8f, 0f), b + new Vector3(-s * 1.4f, 8.5f, 0f), 0.06f, 0.05f, 6, false);
                    mb.Mat(L.Smooth, 0xd8d2b8, 0.2f);
                    mb.Sphere(b + new Vector3(-s * 1.5f, 8.4f, 0f), new Vector3(0.32f, 0.14f, 0.2f), 8, 4);
                }
            }

            // Inne żurawie.
            J cranes = layout["otoczenie"]["inne_zurawie"];
            int[] cranePaint = { 0x6f7d5c, 0x76806a, 0x7c7458 };
            for (int i = 0; i < cranes.Count; i++)
            {
                BuildOtherCrane(mb, cranes[i]["x"].F, -cranes[i]["z"].F, cranes[i]["obrot"].F, cranes[i]["wysieg"].F, cranePaint[i % 3]);
            }
            otherCraneTop = new Vector3(cranes[0]["x"].F, 34f, -cranes[0]["z"].F);
            BuildOtherCrane(mb, 150f, 120f, -120f, 30f, 0x70785e);
            BuildOtherCrane(mb, 152f, -70f, 140f, 22f, 0x7a7a60);

            // Własny żuraw: brama i wieża (część nieruchoma).
            CraneBase(mb, FloorY, 0x71805f);
            mb.GroundAo(0, 0f, 1.2f, 0.28f);
            // Stocznia jest dzielona na części po 48 m: kamera i każda kaskada cienia rysują tylko to, co obejmują.
            mb.ToChunks("Stocznia", Env.Surface, root.transform, true, 48f);

            // Nabrzeże, pirs, statek i dalekie brzegi: osobna siatka z kaustyką i odbiciem w wodzie.
            var shore = new Mb();
            shore.Mat(L.Concrete, 0x7d786f);
            shore.Box(new Vector3(quayX - 1.5f, -3.3f, 60f), new Vector3(3f, 6.6f, 720f));
            shore.Box(new Vector3(quayX + 60f, -2.4f, 190f), new Vector3(120f, 5.6f, 14f), 0.15f);
            shore.Box(new Vector3(quayX + 45f, -2.4f, -150f), new Vector3(90f, 5.6f, 12f), 0.15f);
            shore.Mat(L.Steel, 0x3a3835);
            for (float z = -260f; z < 400f; z += 18f)
            {
                shore.Cyl(new Vector3(quayX - 0.8f, 0f, z), new Vector3(quayX - 0.8f, 0.55f, z), 0.22f, 0.3f, 10, true);
            }
            shore.Push(new Vector3(quayX + 16f, WaterLevel, 78f), 2f);
            Ship(shore, 118f, 17f, 0x3a4a52, 0xcfc8b6);
            shore.Pop();
            shore.Push(new Vector3(quayX + 16f, WaterLevel, -62f), -3f);
            Ship(shore, 86f, 14f, 0x6b2f28, 0xbfb8a4);
            shore.Pop();
            shore.Push(new Vector3(quayX + 420f, WaterLevel, 330f), 68f);
            Ship(shore, 140f, 20f, 0x2c3238, 0xb9b2a0);
            shore.Pop();
            // Drugi brzeg basenu: magazyny, żurawie, kominy.
            shore.Mat(L.Concrete, 0x6f6a62);
            shore.Box(new Vector3(quayX + 900f, -2f, 200f), new Vector3(700f, 5f, 1800f));
            Skyline(shore, new Vector3(quayX + 640f, 0f, -600f), new Vector3(quayX + 700f, 0f, 1000f), 26, 10f, 34f, rng, true);
            BuildOtherCrane(shore, quayX + 590f, -180f, -70f, 30f, 0x6c7460);
            BuildOtherCrane(shore, quayX + 600f, 60f, -110f, 26f, 0x70785e);
            BuildOtherCrane(shore, quayX + 615f, 330f, -60f, 34f, 0x6a725c);
            var shoreGo = shore.ToChunks("Nabrzeże", Env.SurfaceWater, root.transform, false, 160f);
            var mirror = new GameObject("Odbicie w wodzie");
            mirror.transform.SetParent(root.transform, false);
            foreach (MeshFilter part in shoreGo.GetComponentsInChildren<MeshFilter>())
            {
                var reflection = new GameObject("Odbicie");
                reflection.transform.SetParent(mirror.transform, false);
                reflection.AddComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                var mmr = reflection.AddComponent<MeshRenderer>();
                mmr.sharedMaterial = Env.Mirror;
                mmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Odbicie jest rysowane pod lustrem wody, więc obszar widoczności obejmuje bryłę i jej odbicie.
                Bounds b = part.sharedMesh.bounds;
                Vector3 lo = b.min;
                Vector3 hi = b.max;
                b.Encapsulate(new Vector3(lo.x, 2f * WaterLevel - hi.y, lo.z));
                b.Encapsulate(new Vector3(hi.x, 2f * WaterLevel - lo.y, hi.z));
                mmr.localBounds = b;
            }

            // Miasto za bramą i dalekie zabudowania po lewej.
            var far = new Mb();
            Skyline(far, new Vector3(-700f, 0f, 520f), new Vector3(700f, 0f, 620f), 34, 14f, 48f, rng, true);
            Skyline(far, new Vector3(-600f, 0f, 760f), new Vector3(800f, 0f, 900f), 26, 20f, 60f, rng, false);
            Skyline(far, new Vector3(-520f, 0f, -350f), new Vector3(-640f, 0f, 520f), 22, 10f, 30f, rng, true);
            Skyline(far, new Vector3(-420f, 0f, -420f), new Vector3(150f, 0f, -460f), 14, 10f, 26f, rng, true);
            far.Mat(L.Brick, 0x6f5548);
            far.Cyl(new Vector3(-90f, 0f, 700f), new Vector3(-90f, 78f, 700f), 9f, 7.5f, 4, true);
            far.Revolve(new Vector3(-90f, 78f, 700f), Vector3.up, new[] { 0f, 18f }, new[] { 6f, 0.3f }, 4, true);
            far.Mat(L.Ground, 0x55523f);
            far.Quad(new Vector3(-3000f, -0.05f, 420f), new Vector3(-3000f, -0.05f, 3000f), new Vector3(quayX + 400f, -0.05f, 3000f), new Vector3(quayX + 400f, -0.05f, 420f));
            far.Quad(new Vector3(-3000f, -0.05f, -3000f), new Vector3(-3000f, -0.05f, 420f), new Vector3(-420f, -0.05f, 420f), new Vector3(-420f, -0.05f, -3000f));
            far.Quad(new Vector3(-420f, -0.05f, -3000f), new Vector3(-420f, -0.05f, -300f), new Vector3(quayX, -0.05f, -300f), new Vector3(quayX, -0.05f, -3000f));
            far.ToChunks("Dalekie zabudowania", Env.Surface, root.transform, false, 400f);

            // Morze.
            var sea = new GameObject("Morze");
            sea.transform.SetParent(root.transform, false);
            var seaMesh = new Mesh();
            float e = 9000f;
            seaMesh.vertices = new[]
            {
                new Vector3(quayX - 0.4f, WaterLevel, -e), new Vector3(quayX - 0.4f, WaterLevel, e), new Vector3(e, WaterLevel, e), new Vector3(e, WaterLevel, -e),
            };
            seaMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            seaMesh.RecalculateBounds();
            sea.AddComponent<MeshFilter>().sharedMesh = seaMesh;
            var smr = sea.AddComponent<MeshRenderer>();
            smr.sharedMaterial = Env.Water;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            BuildGuidance();
        }

        Vector3 TargetPos()
        {
            return Polar(layout["ladunek"]["cel"]["kierunek"].F, layout["ladunek"]["cel"]["odleglosc"].F);
        }

        Vector3 StartPos()
        {
            return Polar(layout["ladunek"]["start"]["kierunek"].F, layout["ladunek"]["start"]["odleglosc"].F);
        }

        /// <summary>Ślad strzałek na nawierzchni od sygnalisty do ramy celu.</summary>
        void BuildGuidance()
        {
            J g = layout["prowadzenie"];
            J trail = g["slad"];
            float step = g["odstep"].Or(4.4f);
            var mb = new Mb();
            mb.Mat(L.Paint, 0xf2c230, 0.55f);
            var points = new List<Vector3>();
            // Pierwszy odcinek biegnie po łuku wokół żurawia, drugi po prostej do ramy.
            float a0 = trail[0]["kierunek"].F;
            float a1 = trail[1]["kierunek"].F;
            float r0 = trail[0]["odleglosc"].F;
            float arc = Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * r0;
            int n = Mathf.Max(2, Mathf.RoundToInt(arc / step));
            for (int i = 0; i <= n; i++)
            {
                points.Add(Polar(Mathf.Lerp(a0, a1, (float)i / n), r0));
            }
            Vector3 last = Polar(trail[2]["kierunek"].F, trail[2]["odleglosc"].F);
            Vector3 from = points[points.Count - 1];
            int m = Mathf.Max(1, Mathf.RoundToInt((last - from).magnitude / step));
            for (int i = 1; i <= m; i++)
            {
                points.Add(Vector3.Lerp(from, last, (float)i / m));
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 dir = (points[i + 1] - points[i]).normalized;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                mb.Push(points[i] + new Vector3(0f, 0.07f, 0f), yaw);
                // Strzałka: trzon i grot, płaskie na nawierzchni.
                mb.Quad(new Vector3(-0.35f, 0f, -1.1f), new Vector3(-0.35f, 0f, 0.3f), new Vector3(0.35f, 0f, 0.3f), new Vector3(0.35f, 0f, -1.1f));
                mb.Fan(new[] { new Vector3(-0.95f, 0f, 0.3f), new Vector3(0f, 0f, 1.5f), new Vector3(0.95f, 0f, 0.3f) }, false);
                mb.Pop();
            }
            trailObject = mb.ToObject("Ślad strzałek", Env.SurfaceClean, root.transform, false);
        }
    }
}
