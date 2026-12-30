// Scena 2, część budująca świat: plac pod bramą nr 2 o zmierzchu.
// Układ: początek pod graczem na placu, brama na +Z (dane w Content/scena2-uklad.json mają bramę na −Z, więc Z zmienia znak).
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed partial class Scene2
    {
        float gateZ = 5f;
        readonly List<Transform> glows = new List<Transform>();
        Vector3 hornPos;

        /// <summary>Prostokąt zwrócony do placu (normalna −Z).</summary>
        static void Front(Mb mb, float x0, float y0, float x1, float y1, float z)
        {
            mb.Quad(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z));
        }

        static List<float> Axis(float a, float b, float coarse, float c, float fine, float d)
        {
            var list = new List<float>();
            for (float v = a; v < b - 0.01f; v += coarse)
            {
                list.Add(v);
            }
            for (float v = b; v < c - 0.01f; v += fine)
            {
                list.Add(v);
            }
            for (float v = c; v <= d + 0.01f; v += coarse)
            {
                list.Add(v);
            }
            return list;
        }

        static Color LampColor(string kind)
        {
            switch (kind)
            {
                case "zarowki": return new Color(1f, 0.62f, 0.45f);
                case "okno": return new Color(1f, 0.8f, 0.5f);
                case "ulica": return new Color(0.72f, 0.92f, 0.86f);
                default: return new Color(1f, 0.7f, 0.4f);
            }
        }

        void Glow(Vector3 pos, Color c, float size)
        {
            var go = new GameObject("Poświata");
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = Ui.QuadMesh(size, size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Env.Unlit(new Color(c.r, c.g, c.b, 0.55f), true, 1, false, 3200);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glows.Add(go.transform);
        }

        void BuildWorld()
        {
            var rng = new System.Random(2708);
            J gate = layout["brama"];
            gateZ = -gate["z"].F;
            float gw = gate["szerokosc"].F;
            float gh = gate["wysokosc"].F;
            float half = gw * 0.5f;
            float pb = gate["slup"]["bok"].F;
            float ph = gate["slup"]["wysokosc"].F;

            // Nawierzchnia: gęsta siatka przy bramie, żeby światło lamp układało się w plamy.
            List<float> xs = Axis(-72f, -16f, 4f, 16f, 1f, 72f);
            List<float> zs = Axis(-76f, -12f, 4f, 13f, 1f, 93f);
            var ground = new Mb();
            for (int i = 0; i < xs.Count - 1; i++)
            {
                for (int j = 0; j < zs.Count - 1; j++)
                {
                    float cx = (xs[i] + xs[i + 1]) * 0.5f;
                    float cz = (zs[j] + zs[j + 1]) * 0.5f;
                    if (cz > gateZ)
                    {
                        if (Mathf.Abs(cx) < 5f)
                        {
                            ground.Mat(L.Asphalt, 0x55534f);
                        }
                        else
                        {
                            ground.Mat(L.Concrete, 0x77736b);
                        }
                    }
                    else if (cz < -34f)
                    {
                        ground.Mat(L.Asphalt, 0x4e4c49);
                    }
                    else
                    {
                        ground.Mat(L.Cobble, Mathf.Abs(cx) < 4.2f ? 0x7c776e : 0x8a857b);
                    }
                    ground.Quad(new Vector3(xs[i], 0f, zs[j]), new Vector3(xs[i], 0f, zs[j + 1]), new Vector3(xs[i + 1], 0f, zs[j + 1]), new Vector3(xs[i + 1], 0f, zs[j]));
                }
            }
            ground.ToChunks("Plac", Env.Surface, root.transform, false, 40f);

            var mb = new Mb();

            // Słupy bramy z czapami.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (half + pb * 0.5f);
                mb.Mat(L.Concrete, 0x8d877b);
                mb.Box(new Vector3(x, ph * 0.5f, gateZ), new Vector3(pb, ph, pb), 0.035f);
                mb.Box(new Vector3(x, ph + 0.07f, gateZ), new Vector3(pb + 0.14f, 0.14f, pb + 0.14f), 0.03f);
                mb.Mat(L.Concrete, 0x6a655c);
                mb.Box(new Vector3(x, 0.2f, gateZ), new Vector3(pb + 0.08f, 0.4f, pb + 0.08f), 0.02f);
            }

            // Krata: pręty co 0,2 m, ramy skrzydeł, poprzeczki.
            float step = gate["odstep_pretow"].F;
            float br = gate["grubosc_preta"].F * 0.5f;
            mb.Mat(L.Paint, 0x5a6870);
            int nb = Mathf.RoundToInt(gw / step);
            for (int i = 0; i <= nb; i++)
            {
                float x = -half + i * step;
                mb.Cyl(new Vector3(x, 0.07f, gateZ), new Vector3(x, gh + (i % 2 == 0 ? 0.1f : 0.02f), gateZ), br, br, 6, true);
            }
            float[] rails = { 0.13f, 1.0f, gh - 0.09f };
            for (int i = 0; i < rails.Length; i++)
            {
                mb.Box(new Vector3(0f, rails[i], gateZ), new Vector3(gw, 0.055f, 0.04f), 0.008f);
            }
            float[] stiles = { -half + 0.03f, -0.035f, 0.035f, half - 0.03f };
            for (int i = 0; i < stiles.Length; i++)
            {
                mb.Box(new Vector3(stiles[i], gh * 0.5f + 0.04f, gateZ), new Vector3(0.06f, gh - 0.02f, 0.05f), 0.008f);
            }
            // Kółka skrzydeł i szyna w nawierzchni.
            mb.Mat(L.Steel, 0x3a3936);
            mb.Box(new Vector3(0f, 0.012f, gateZ), new Vector3(gw + 0.4f, 0.024f, 0.07f));

            // Mur z cegły z czapą i lizenami.
            J wall = layout["mur"];
            float wh = wall["wysokosc"].F;
            float wt = wall["grubosc"].F;
            J office = layout["biuro_przepustek"];
            float ox0 = office["x_od"].F;
            float ox1 = office["x_do"].F;
            float oz = -office["z_przod"].F;
            float od = office["glebokosc"].F;
            float oh = office["wysokosc"].F;
            float[,] walls = { { wall["lewy_koniec"].F, -(half + pb) }, { half + pb, ox0 }, { ox1, wall["prawy_koniec"].F } };
            for (int i = 0; i < 3; i++)
            {
                if (walls[i, 1] - walls[i, 0] < 0.05f)
                {
                    continue;
                }
                mb.Mat(L.Brick, 0x7a5a4a);
                mb.BoxMM(new Vector3(walls[i, 0], 0f, gateZ - wt * 0.5f), new Vector3(walls[i, 1], wh, gateZ + wt * 0.5f));
                mb.Mat(L.Concrete, 0x8c867c);
                mb.BoxMM(new Vector3(walls[i, 0], wh, gateZ - wt * 0.5f - 0.05f), new Vector3(walls[i, 1], wh + 0.09f, gateZ + wt * 0.5f + 0.05f), 0.02f);
                mb.Mat(L.Brick, 0x70523f);
                for (float x = walls[i, 0] + 2f; x < walls[i, 1] - 1f; x += 4f)
                {
                    mb.Box(new Vector3(x, wh * 0.5f, gateZ), new Vector3(0.4f, wh, wt + 0.14f), 0.015f);
                }
            }

            // Biuro przepustek: tynk, cokół, dach, okno ze światłem, drzwi.
            mb.Mat(L.Plaster, 0x938a79);
            mb.BoxMM(new Vector3(ox0, 0f, oz), new Vector3(ox1, oh, oz + od));
            mb.Mat(L.Concrete, 0x5f5b55);
            mb.BoxMM(new Vector3(ox0 - 0.03f, 0f, oz - 0.03f), new Vector3(ox1 + 0.03f, 0.45f, oz + od + 0.03f), 0.01f);
            mb.Mat(L.Roof, 0x403e3b);
            mb.BoxMM(new Vector3(ox0 - 0.25f, oh, oz - 0.3f), new Vector3(ox1 + 0.25f, oh + 0.16f, oz + od + 0.25f), 0.03f);
            J win = office["okno"];
            float wx0 = win["x_od"].F;
            float wx1 = win["x_do"].F;
            float wy0 = win["y_od"].F;
            float wy1 = win["y_do"].F;
            mb.Mat(L.Smooth, 0xe9c074, 1.25f);
            Front(mb, wx0, wy0, wx1, wy1, oz - 0.012f);
            mb.Mat(L.Paint, 0x4f5a4c);
            mb.BoxMM(new Vector3(wx0 - 0.06f, wy0 - 0.06f, oz - 0.05f), new Vector3(wx1 + 0.06f, wy0, oz - 0.005f), 0.01f);
            mb.BoxMM(new Vector3(wx0 - 0.06f, wy1, oz - 0.05f), new Vector3(wx1 + 0.06f, wy1 + 0.06f, oz - 0.005f), 0.01f);
            mb.BoxMM(new Vector3(wx0 - 0.06f, wy0, oz - 0.05f), new Vector3(wx0, wy1, oz - 0.005f), 0.01f);
            mb.BoxMM(new Vector3(wx1, wy0, oz - 0.05f), new Vector3(wx1 + 0.06f, wy1, oz - 0.005f), 0.01f);
            for (int i = 1; i < 3; i++)
            {
                float x = Mathf.Lerp(wx0, wx1, i / 3f);
                mb.BoxMM(new Vector3(x - 0.02f, wy0, oz - 0.04f), new Vector3(x + 0.02f, wy1, oz - 0.014f));
            }
            mb.BoxMM(new Vector3(wx0, wy1 - 0.42f, oz - 0.04f), new Vector3(wx1, wy1 - 0.38f, oz - 0.014f));
            mb.Mat(L.Concrete, 0x8a8478);
            mb.BoxMM(new Vector3(wx0 - 0.1f, wy0 - 0.11f, oz - 0.1f), new Vector3(wx1 + 0.1f, wy0 - 0.06f, oz), 0.01f);
            J door = office["drzwi"];
            mb.Mat(L.Wood, 0x5c4632);
            mb.BoxMM(new Vector3(door["x_od"].F, 0f, oz - 0.035f), new Vector3(door["x_do"].F, door["wysokosc"].F, oz - 0.002f), 0.008f);
            mb.Mat(L.Steel, 0x9a9282);
            mb.Sphere(new Vector3(door["x_od"].F + 0.1f, 1.02f, oz - 0.07f), new Vector3(0.022f, 0.022f, 0.022f), 8, 5);

            // Tablice na ścianie biura: deski z rzędami nieczytelnych kresek.
            J boards = layout["plyty"];
            float by = boards["dol"].F;
            float bh = boards["wysokosc"].F;
            float bw = boards["szerokosc"].F;
            int rows = boards["wierszy"].I;
            for (int b = 0; b < boards["x"].Count; b++)
            {
                float bx = boards["x"][b].F;
                mb.Mat(L.Wood, 0xcdbb92);
                mb.BoxMM(new Vector3(bx - bw * 0.5f, by, oz - 0.045f), new Vector3(bx + bw * 0.5f, by + bh, oz - 0.004f), 0.006f);
                mb.Mat(L.Paper, 0x2b2824);
                for (int r = 0; r < rows; r++)
                {
                    float y = by + bh - 0.12f - r * (bh - 0.2f) / rows;
                    float x = bx - bw * 0.5f + 0.07f;
                    float end = bx + bw * 0.5f - 0.07f - (float)rng.NextDouble() * 0.3f;
                    while (x < end)
                    {
                        float len = 0.04f + (float)rng.NextDouble() * 0.13f;
                        Front(mb, x, y, Mathf.Min(x + len, end), y + 0.034f, oz - 0.0475f);
                        x += len + 0.025f;
                    }
                }
            }

            // Słup z głośnikami przy bramie.
            J sp = layout["glosniki"];
            Vector3 pole = new Vector3(sp["x"].F, 0f, -sp["z"].F);
            float poleH = sp["wysokosc_slupa"].F;
            mb.Mat(L.Wood, 0x4a3f33);
            mb.Cyl(pole, pole + new Vector3(0f, poleH, 0f), 0.09f, 0.065f, 10, true);
            hornPos = pole + new Vector3(-0.1f, sp["wysokosc_tub"].F - 0.25f, -0.25f);
            Vector3[] hornDirs = { new Vector3(-0.55f, -0.12f, -1f), new Vector3(0.9f, -0.1f, -0.45f) };
            for (int i = 0; i < hornDirs.Length; i++)
            {
                Vector3 d = hornDirs[i].normalized;
                Vector3 a = pole + new Vector3(0f, poleH - 0.35f - i * 0.05f, 0f) + d * 0.08f;
                mb.Mat(L.Paint, 0x7f8478);
                mb.Revolve(a, d, new[] { 0f, 0.06f, 0.3f, 0.44f, 0.46f }, new[] { 0.05f, 0.055f, 0.1f, 0.2f, 0.21f }, 14, true, true, false);
                mb.Mat(L.Smooth, 0x1a1a1a);
                mb.Revolve(a + d * 0.44f, -d, new[] { 0f, 0.3f }, new[] { 0.2f, 0.04f }, 14, true, false, true);
            }
            mb.Mat(L.Smooth, 0x1c1c1c);
            mb.Tube(new List<Vector3> { pole + new Vector3(0f, poleH - 0.5f, 0f), pole + new Vector3(1.5f, poleH - 1.3f, 0.6f), new Vector3(ox0 + 0.8f, oh + 0.1f, oz + 0.3f) }, 0.012f, 5);

            // Wianek z kolorowych żarówek na bramie.
            J gar = layout["wianek_zarowek"];
            Vector3 gc = new Vector3(gar["x"].F, gar["y"].F, gateZ - 0.04f);
            float gr = gar["promien"].F;
            int bulbs = gar["zarowek"].I;
            var ring = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f;
                ring.Add(gc + new Vector3(Mathf.Cos(a) * gr, Mathf.Sin(a) * gr, 0f));
            }
            mb.Mat(L.Smooth, 0x2a3326);
            mb.Tube(ring, 0.007f, 5);
            int[] bulbColors = { 0xd8402e, 0xe6b631, 0x3f9d54, 0x3d6fc4, 0xe07d2a, 0xddd3ae };
            for (int i = 0; i < bulbs; i++)
            {
                float a = (i + 0.5f) / bulbs * Mathf.PI * 2f;
                mb.Mat(L.Smooth, bulbColors[i % bulbColors.Length], 2.4f);
                mb.Sphere(gc + new Vector3(Mathf.Cos(a) * gr, Mathf.Sin(a) * gr, -0.012f), new Vector3(0.024f, 0.03f, 0.024f), 8, 5);
            }

            // Dwie ramy na bramie: wypełnienie z rozmytych, ukośnych pasm stonowanych barw (nieczytelne).
            J frames = layout["ramy"]["lista"];
            float lath = layout["ramy"]["listwa"].F;
            float fz = gateZ - layout["ramy"]["przed_pretami"].F;
            int[] muted = { 0x6a5a48, 0x8a7a5c, 0x4c4c56, 0x7c6c6a, 0x5c5444, 0x9a8a70, 0x58606a };
            var frameRects = new List<Rect>();
            for (int f = 0; f < frames.Count; f++)
            {
                float fx = frames[f]["x"].F;
                float fy = frames[f]["y"].F;
                float fw = frames[f]["szerokosc"].F;
                float fh = frames[f]["wysokosc"].F;
                float bands = frames[f]["pasma"].F;
                float skew = frames[f]["skos"].F;
                frameRects.Add(new Rect(fx - fw * 0.5f, fy - fh * 0.5f, fw, fh));
                mb.Mat(L.Wood, 0x6b4f33);
                mb.BoxMM(new Vector3(fx - fw * 0.5f, fy + fh * 0.5f - lath, fz - 0.03f), new Vector3(fx + fw * 0.5f, fy + fh * 0.5f, fz), 0.008f);
                mb.BoxMM(new Vector3(fx - fw * 0.5f, fy - fh * 0.5f, fz - 0.03f), new Vector3(fx + fw * 0.5f, fy - fh * 0.5f + lath, fz), 0.008f);
                mb.BoxMM(new Vector3(fx - fw * 0.5f, fy - fh * 0.5f + lath, fz - 0.03f), new Vector3(fx - fw * 0.5f + lath, fy + fh * 0.5f - lath, fz), 0.008f);
                mb.BoxMM(new Vector3(fx + fw * 0.5f - lath, fy - fh * 0.5f + lath, fz - 0.03f), new Vector3(fx + fw * 0.5f, fy + fh * 0.5f - lath, fz), 0.008f);
                const int Nx = 6;
                const int Ny = 8;
                for (int i = 0; i < Nx; i++)
                {
                    for (int j = 0; j < Ny; j++)
                    {
                        float u = (i + 0.5f) / Nx;
                        float v = (j + 0.5f) / Ny;
                        int band = Mathf.FloorToInt((u * skew + v) * 2.6f + bands * 7f + (float)rng.NextDouble() * 0.9f);
                        mb.Mat(L.Paper, muted[((band % muted.Length) + muted.Length) % muted.Length]);
                        float x0 = fx - fw * 0.5f + lath + (fw - 2f * lath) * i / Nx;
                        float x1 = fx - fw * 0.5f + lath + (fw - 2f * lath) * (i + 1) / Nx;
                        float y0 = fy - fh * 0.5f + lath + (fh - 2f * lath) * j / Ny;
                        float y1 = fy - fh * 0.5f + lath + (fh - 2f * lath) * (j + 1) / Ny;
                        Front(mb, x0, y0, x1, y1, fz - 0.012f);
                    }
                }
            }

            // Kwiaty wetknięte między pręty.
            J fl = layout["kwiaty"];
            var frng = new System.Random(fl["ziarno"].I);
            float flz = gateZ - fl["przed_pretami"].F;
            float margin = fl["odstep_od_ram"].F;
            int[] petals = { 0xe9e1d2, 0xc23b3b, 0xd97c92, 0xe2ba42, 0xd96b31, 0x9b5bb1, 0xe9e1d2, 0xc23b3b };
            J bandsJ = fl["pasy"];
            J freeJ = fl["wolne"];
            for (int b = 0; b < bandsJ.Count; b++)
            {
                float y = bandsJ[b]["y"].F;
                float gap = bandsJ[b]["odstep"].F;
                float stems = bandsJ[b]["lodygi"].F;
                for (float x = bandsJ[b]["x_od"].F; x <= bandsJ[b]["x_do"].F; x += gap * (0.75f + (float)frng.NextDouble() * 0.5f))
                {
                    bool skip = false;
                    for (int k = 0; k < freeJ.Count; k++)
                    {
                        if (x > freeJ[k]["x_od"].F && x < freeJ[k]["x_do"].F && y > freeJ[k]["y_od"].F && y < freeJ[k]["y_do"].F)
                        {
                            skip = true;
                        }
                    }
                    for (int k = 0; k < frameRects.Count; k++)
                    {
                        Rect r = frameRects[k];
                        if (x > r.xMin - margin && x < r.xMax + margin && y > r.yMin - margin - 0.08f && y < r.yMax + margin + 0.08f)
                        {
                            skip = true;
                        }
                    }
                    if (skip)
                    {
                        continue;
                    }
                    int blooms = 3 + frng.Next(3);
                    int tone = frng.Next(petals.Length);
                    for (int k = 0; k < blooms; k++)
                    {
                        Vector3 c = new Vector3(x + ((float)frng.NextDouble() - 0.5f) * 0.11f, y + ((float)frng.NextDouble() - 0.5f) * 0.1f, flz - (float)frng.NextDouble() * 0.03f);
                        float s = 0.028f + (float)frng.NextDouble() * 0.02f;
                        mb.Mat(L.Fabric, petals[(tone + (k == 0 ? 0 : frng.Next(2))) % petals.Length]);
                        mb.Sphere(c, new Vector3(s, s * 0.8f, s * 0.7f), 7, 4);
                        mb.Mat(L.Fabric, 0x3b5c31);
                        mb.Cyl(c + new Vector3(0f, -s * 0.5f, 0.01f), new Vector3(x + ((float)frng.NextDouble() - 0.5f) * 0.03f, y - stems, gateZ - 0.01f), 0.0035f, 0.0035f, 4, false);
                    }
                    mb.Mat(L.Fabric, 0x47683a);
                    mb.Sphere(new Vector3(x, y - 0.07f, flz + 0.01f), new Vector3(0.05f, 0.06f, 0.02f), 6, 4);
                }
            }

            // Lampy sceny: bryły opraw, słupy, poświaty i światło w shaderze.
            J lamps = layout["lampy"];
            var lampPos = new List<Vector4>();
            var lampCol = new List<Color>();
            for (int i = 0; i < lamps.Count; i++)
            {
                Vector3 p = new Vector3(lamps[i]["x"].F, lamps[i]["y"].F, -lamps[i]["z"].F);
                Color c = LampColor(lamps[i]["barwa"].S);
                float power = lamps[i]["moc"].F;
                lampPos.Add(new Vector4(p.x, p.y, p.z, lamps[i]["zasieg"].F * 1.6f));
                lampCol.Add(c * (power * 1.9f));
                bool onPole = lamps[i]["slup"].Exists && lamps[i]["slup"].Flag;
                if (onPole)
                {
                    float side = p.x >= 0f ? 1f : -1f;
                    Vector3 foot = new Vector3(p.x + side * 1.3f, 0f, p.z);
                    mb.Mat(L.Concrete, 0x8a857b);
                    mb.Cyl(foot, foot + new Vector3(0f, p.y + 0.35f, 0f), 0.12f, 0.07f, 10, false);
                    mb.Cyl(foot + new Vector3(0f, p.y + 0.35f, 0f), p + new Vector3(side * 0.15f, 0.12f, 0f), 0.045f, 0.035f, 8, true);
                    mb.Mat(L.Paint, 0x5b6058);
                    mb.Sphere(p + new Vector3(0f, 0.08f, 0f), new Vector3(0.34f, 0.1f, 0.2f), 10, 5);
                    mb.Mat(L.Smooth, Color.Lerp(c, Color.white, 0.4f), 2.6f);
                    mb.Sphere(p, new Vector3(0.24f, 0.07f, 0.14f), 10, 5, -1f, 0.2f);
                    Glow(p, c, 2.2f);
                }
                else if (i < 2)
                {
                    // Latarnie na słupach bramy.
                    mb.Mat(L.Steel, 0x35332f);
                    mb.Cyl(new Vector3(p.x, p.y + 0.25f, gateZ - pb * 0.5f), new Vector3(p.x, p.y + 0.25f, p.z), 0.015f, 0.015f, 6, true);
                    mb.Cyl(new Vector3(p.x, p.y + 0.25f, p.z), new Vector3(p.x, p.y + 0.14f, p.z), 0.012f, 0.012f, 6, false);
                    mb.Revolve(new Vector3(p.x, p.y + 0.16f, p.z), Vector3.down, new[] { 0f, 0.03f, 0.07f }, new[] { 0.03f, 0.12f, 0.15f }, 12, true, false, false);
                    mb.Mat(L.Smooth, Color.Lerp(c, Color.white, 0.35f), 2.6f);
                    mb.Sphere(new Vector3(p.x, p.y + 0.04f, p.z), new Vector3(0.06f, 0.075f, 0.06f), 10, 6);
                    Glow(new Vector3(p.x, p.y + 0.04f, p.z), c, 1.1f);
                }
                else if (lamps[i]["barwa"].S == "ciepla")
                {
                    // Lampa nad tablicami.
                    mb.Mat(L.Steel, 0x35332f);
                    mb.Cyl(new Vector3(p.x, p.y + 0.1f, oz), new Vector3(p.x, p.y + 0.1f, p.z), 0.014f, 0.014f, 6, true);
                    mb.Revolve(new Vector3(p.x, p.y + 0.12f, p.z), Vector3.down, new[] { 0f, 0.03f, 0.1f }, new[] { 0.03f, 0.14f, 0.19f }, 12, true, false, false);
                    mb.Mat(L.Smooth, Color.Lerp(c, Color.white, 0.35f), 2.6f);
                    mb.Sphere(new Vector3(p.x, p.y, p.z), new Vector3(0.055f, 0.07f, 0.055f), 10, 6);
                    Glow(p, c, 0.9f);
                }
                else if (lamps[i]["barwa"].S == "zarowki")
                {
                    Glow(gc + new Vector3(0f, 0f, -0.05f), c, 1.5f);
                }
            }
            Env.SetLamps(lampPos, lampCol);

            // Stocznia za bramą: droga, hale, sylwetki żurawi na tle łuny.
            Scene1.Hall(mb, new Vector3(-27f, 0f, 44f), 30f, 56f, 11f, 0f, 0x6f4f40, rng, true);
            Scene1.Hall(mb, new Vector3(31f, 0f, 52f), 34f, 60f, 12f, 0f, 0x76503d, rng, true);
            Scene1.Hall(mb, new Vector3(-4f, 0f, 118f), 60f, 40f, 14f, 90f, 0x6b4a3c, rng, true);
            mb.GroundAo(0, 0f, 0.9f, 0.3f);
            mb.ToChunks("Brama i zabudowa", Env.Surface, root.transform, false, 30f);

            var far = new Mb();
            Scene1.BuildOtherCrane(far, -34f, 108f, 150f, 28f, 0x4c5648);
            Scene1.BuildOtherCrane(far, 24f, 150f, 205f, 33f, 0x505848);
            Scene1.BuildOtherCrane(far, 70f, 104f, 240f, 24f, 0x4a5446);
            Scene1.BuildOtherCrane(far, -86f, 170f, 120f, 36f, 0x4c5648);
            far.Mat(L.Brick, 0x5a4a40);
            far.Cyl(new Vector3(52f, 0f, 190f), new Vector3(52f, 58f, 190f), 2.8f, 1.6f, 14, true);
            Scene1.Skyline(far, new Vector3(-220f, 0f, 260f), new Vector3(240f, 0f, 300f), 16, 10f, 30f, rng, true);

            // Miasto za plecami gracza: kamienice i bloki ze światłem w oknach.
            for (int i = 0; i < 9; i++)
            {
                float x = -96f + i * 24f + (float)rng.NextDouble() * 6f;
                float z = -52f - (float)rng.NextDouble() * 10f;
                float w = 17f + (float)rng.NextDouble() * 5f;
                float h = 11f + (float)rng.NextDouble() * 9f;
                int[] tones = { 0x7b7468, 0x6c675f, 0x857a6a, 0x66686a };
                far.Mat(L.Plaster, tones[rng.Next(tones.Length)]);
                far.BoxMM(new Vector3(x - w * 0.5f, 0f, z - 11f), new Vector3(x + w * 0.5f, h, z));
                far.Mat(L.Roof, 0x3c3a38);
                far.BoxMM(new Vector3(x - w * 0.5f - 0.3f, h, z - 11.3f), new Vector3(x + w * 0.5f + 0.3f, h + 0.5f, z + 0.3f), 0.05f);
                for (float wy = 2.2f; wy < h - 1.6f; wy += 3f)
                {
                    for (float wx = x - w * 0.5f + 1.4f; wx < x + w * 0.5f - 1.4f; wx += 2.3f)
                    {
                        bool lit = rng.NextDouble() < 0.3;
                        far.Mat(L.Smooth, lit ? (rng.NextDouble() < 0.5 ? 0xe2b566 : 0xd9c08a) : 0x1d2228, lit ? 0.9f : 0f);
                        far.Quad(new Vector3(wx + 1.1f, wy, z + 0.03f), new Vector3(wx + 1.1f, wy + 1.5f, z + 0.03f), new Vector3(wx, wy + 1.5f, z + 0.03f), new Vector3(wx, wy, z + 0.03f));
                    }
                }
            }
            far.Mat(L.Ground, 0x34322c);
            far.Quad(new Vector3(-900f, -0.04f, -900f), new Vector3(-900f, -0.04f, 900f), new Vector3(900f, -0.04f, 900f), new Vector3(900f, -0.04f, -900f));
            far.ToChunks("Dalsza zabudowa", Env.Surface, root.transform, false, 120f);
        }

        /// <summary>Miękkie ciemne plamy pod stojącymi postaciami (kontakt z nawierzchnią bez mapy cieni).</summary>
        void BuildContactShadows(List<Vector3> feet)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i < feet.Count; i++)
            {
                Vector3 c = feet[i];
                const float R = 0.42f;
                int s = verts.Count;
                verts.Add(new Vector3(c.x - R, 0.012f, c.z - R));
                verts.Add(new Vector3(c.x - R, 0.012f, c.z + R));
                verts.Add(new Vector3(c.x + R, 0.012f, c.z + R));
                verts.Add(new Vector3(c.x + R, 0.012f, c.z - R));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));
                for (int k = 0; k < 4; k++)
                {
                    cols.Add(Color.white);
                }
                tris.Add(s);
                tris.Add(s + 1);
                tris.Add(s + 2);
                tris.Add(s);
                tris.Add(s + 2);
                tris.Add(s + 3);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Cienie pod postaciami");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Env.Unlit(new Color(0f, 0f, 0f, 0.62f), false, 1, false, 2990);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
