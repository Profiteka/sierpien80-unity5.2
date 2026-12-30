// Tekstury proceduralne liczone przy starcie: szum, barwa z okluzją, mapa normalnych z chropowatością.
// Każda warstwa to inny materiał z lat 80.: odrapana farba, beton, cegła, blacha falista, asfalt, bruk itd.
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Sierpien80
{
    /// <summary>Numery warstw tekstur.</summary>
    public static class L
    {
        public const int Paint = 0;
        public const int Concrete = 1;
        public const int Brick = 2;
        public const int Corrugated = 3;
        public const int Asphalt = 4;
        public const int Wood = 5;
        public const int Fabric = 6;
        public const int Skin = 7;
        public const int Plaster = 8;
        public const int Hull = 9;
        public const int Cobble = 10;
        public const int Paper = 11;
        public const int Smooth = 12;
        public const int Roof = 13;
        public const int Ground = 14;
        public const int Steel = 15;
        public const int Count = 16;
    }

    public static class Tex
    {
        public const int Size = 256;

        /// <summary>Długość boku jednego powtórzenia tekstury w metrach.</summary>
        public static readonly float[] TileSize =
        {
            1.5f, 3f, 1f, 1f, 4f, 1f, 0.25f, 0.2f, 2.5f, 4f, 1.2f, 0.3f, 1f, 3f, 5f, 2f,
        };

        static readonly float[] NormalStrength =
        {
            2.2f, 3f, 4f, 2.2f, 3.2f, 3f, 1.6f, 0.9f, 2.4f, 2.6f, 4.5f, 1.4f, 0.4f, 2.4f, 3.4f, 2f,
        };

        public static Texture2DArray Albedo;
        public static Texture2DArray Normal;
        public static Texture2D Noise;

        struct Texel
        {
            public float H;
            public float R;
            public float G;
            public float B;
            public float Rough;
            public float Metal;
        }

        static uint Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        static float Hash01(int x, int y, int seed)
        {
            return (Hash(x, y, seed) & 0xFFFFFF) / 16777215f;
        }

        /// <summary>Szum wartości, powtarzalny co „period” oczek siatki.</summary>
        static float VNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period;
            int ya = ((y0 % period) + period) % period;
            int xb = (xa + 1) % period;
            int yb = (ya + 1) % period;
            float a = Hash01(xa, ya, seed);
            float b = Hash01(xb, ya, seed);
            float c = Hash01(xa, yb, seed);
            float d = Hash01(xb, yb, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        /// <summary>Suma oktaw szumu (fBm); u, v w zakresie 0–1, wynik około 0–1.</summary>
        static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int p = period;
            for (int o = 0; o < octaves; o++)
            {
                sum += VNoise(u * p, v * p, p, seed + o * 17) * amp;
                norm += amp;
                amp *= 0.5f;
                p *= 2;
            }
            return sum / norm;
        }

        /// <summary>Szum komórkowy: odległość do najbliższego punktu, różnica do drugiego i numer komórki.</summary>
        static void Cells(float u, float v, int period, int seed, out float f1, out float edge, out float id)
        {
            float x = u * period;
            float y = v * period;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float best = 9f;
            float second = 9f;
            id = 0f;
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int cx = x0 + i;
                    int cy = y0 + j;
                    int wx = ((cx % period) + period) % period;
                    int wy = ((cy % period) + period) % period;
                    float px = cx + 0.15f + 0.7f * Hash01(wx, wy, seed);
                    float py = cy + 0.15f + 0.7f * Hash01(wx, wy, seed + 5);
                    float dx = px - x;
                    float dy = py - y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < best)
                    {
                        second = best;
                        best = d;
                        id = Hash01(wx, wy, seed + 11);
                    }
                    else if (d < second)
                    {
                        second = d;
                    }
                }
            }
            f1 = best;
            edge = second - best;
        }

        static float Sat(float x)
        {
            return x < 0f ? 0f : (x > 1f ? 1f : x);
        }

        static float Step(float a, float b, float x)
        {
            float t = Sat((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static Texel Sample(int layer, float u, float v)
        {
            Texel t;
            t.H = 0.5f;
            t.R = 0.5f;
            t.G = 0.5f;
            t.B = 0.5f;
            t.Rough = 0.8f;
            t.Metal = 0f;
            float big = Fbm(u, v, 3, 4, layer * 31 + 1);
            float mid = Fbm(u, v, 12, 3, layer * 31 + 2);
            float fine = Fbm(u, v, 48, 2, layer * 31 + 3);
            switch (layer)
            {
                case L.Paint:
                {
                    // Farba olejna: zacieki, drobne rysy, odpryski do rdzy.
                    float chips = Step(0.6f, 0.68f, Fbm(u, v, 9, 4, 77));
                    float tone = 0.5f + (big - 0.5f) * 0.3f + (fine - 0.5f) * 0.1f;
                    t.R = Mathf.Lerp(tone, 0.34f, chips);
                    t.G = Mathf.Lerp(tone, 0.22f, chips);
                    t.B = Mathf.Lerp(tone, 0.16f, chips);
                    t.H = 0.6f + (fine - 0.5f) * 0.15f - chips * 0.35f;
                    t.Rough = Mathf.Lerp(0.42f + (mid - 0.5f) * 0.3f, 0.9f, chips);
                    t.Metal = chips * 0.35f;
                    break;
                }
                case L.Concrete:
                {
                    float joint = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float groove = 1f - Step(0.004f, 0.016f, joint);
                    float f1;
                    float edge;
                    float id;
                    Cells(u, v, 4, 5, out f1, out edge, out id);
                    float crack = (1f - Step(0.0f, 0.035f, edge)) * Step(0.45f, 0.6f, big);
                    float tone = 0.5f + (big - 0.5f) * 0.45f + (mid - 0.5f) * 0.2f + (fine - 0.5f) * 0.15f;
                    tone *= 1f - groove * 0.45f - crack * 0.4f;
                    t.R = tone * 1.02f;
                    t.G = tone;
                    t.B = tone * 0.96f;
                    t.H = 0.6f + (fine - 0.5f) * 0.3f + (mid - 0.5f) * 0.15f - groove * 0.5f - crack * 0.4f;
                    t.Rough = 0.88f;
                    break;
                }
                case L.Brick:
                {
                    float rows = 13f;
                    float row = Mathf.Floor(v * rows);
                    float bu = u * 4f + (row % 2f) * 0.5f;
                    float col = Mathf.Floor(bu);
                    float fu = bu - col;
                    float fv = v * rows - row;
                    float mortar = 1f - Step(0.03f, 0.07f, Mathf.Min(fu, 1f - fu)) * Step(0.08f, 0.18f, Mathf.Min(fv, 1f - fv));
                    float var = Hash01((int)col % 4, (int)row, 9);
                    float tone = 0.4f + var * 0.22f + (fine - 0.5f) * 0.18f + (big - 0.5f) * 0.15f;
                    t.R = Mathf.Lerp(tone * 1.05f, 0.62f, mortar);
                    t.G = Mathf.Lerp(tone * (0.92f + var * 0.1f), 0.7f, mortar);
                    t.B = Mathf.Lerp(tone * 0.9f, 0.74f, mortar);
                    float soot = Step(0.55f, 0.8f, Fbm(u, v, 2, 3, 41));
                    t.R *= 1f - soot * 0.35f;
                    t.G *= 1f - soot * 0.35f;
                    t.B *= 1f - soot * 0.3f;
                    t.H = Mathf.Lerp(0.7f + (fine - 0.5f) * 0.25f, 0.3f, mortar);
                    t.Rough = 0.9f;
                    break;
                }
                case L.Corrugated:
                {
                    float rib = Mathf.Sin(u * Mathf.PI * 2f * 12f);
                    float streak = Step(0.52f, 0.75f, Fbm(u, v * 0.25f, 16, 3, 53)) * Step(0.3f, 0.7f, big);
                    float tone = 0.5f + (big - 0.5f) * 0.25f + rib * 0.04f;
                    t.R = Mathf.Lerp(tone, 0.4f, streak);
                    t.G = Mathf.Lerp(tone, 0.25f, streak);
                    t.B = Mathf.Lerp(tone, 0.17f, streak);
                    t.H = 0.5f + rib * 0.42f;
                    t.Rough = Mathf.Lerp(0.5f, 0.88f, streak);
                    t.Metal = Mathf.Lerp(0.55f, 0.15f, streak);
                    break;
                }
                case L.Asphalt:
                {
                    float f1;
                    float edge;
                    float id;
                    Cells(u, v, 5, 3, out f1, out edge, out id);
                    float crack = (1f - Step(0f, 0.03f, edge)) * Step(0.4f, 0.55f, mid);
                    float patch = Step(0.58f, 0.62f, Fbm(u, v, 2, 2, 91));
                    float puddle = 1f - Step(0.3f, 0.38f, Fbm(u, v, 3, 3, 23));
                    float grain = Fbm(u, v, 96, 2, 7);
                    float tone = 0.5f + (grain - 0.5f) * 0.35f + (big - 0.5f) * 0.3f - patch * 0.12f - crack * 0.3f;
                    tone = Mathf.Lerp(tone, tone * 0.62f, puddle);
                    t.R = tone;
                    t.G = tone;
                    t.B = tone * 1.03f;
                    t.H = Mathf.Lerp(0.55f + (grain - 0.5f) * 0.5f - crack * 0.4f, 0.45f, puddle);
                    t.Rough = Mathf.Lerp(0.86f, 0.07f, puddle);
                    break;
                }
                case L.Wood:
                {
                    float planks = 6f;
                    float pi = Mathf.Floor(u * planks);
                    float pf = u * planks - pi;
                    float gap = 1f - Step(0.02f, 0.06f, Mathf.Min(pf, 1f - pf));
                    float grain = Fbm(u * 3f + pi * 0.37f, v * 0.2f, 32, 3, 13);
                    float tone = 0.42f + Hash01((int)pi, 0, 3) * 0.16f + (grain - 0.5f) * 0.35f;
                    tone *= 1f - gap * 0.6f;
                    t.R = tone * 1.04f;
                    t.G = tone;
                    t.B = tone * 0.94f;
                    t.H = 0.6f + (grain - 0.5f) * 0.3f - gap * 0.5f;
                    t.Rough = 0.8f;
                    break;
                }
                case L.Fabric:
                {
                    float weave = Mathf.Sin(u * Mathf.PI * 2f * 36f) * Mathf.Sin(v * Mathf.PI * 2f * 36f);
                    float tone = 0.5f + weave * 0.06f + (mid - 0.5f) * 0.18f + (big - 0.5f) * 0.12f;
                    t.R = tone;
                    t.G = tone;
                    t.B = tone;
                    t.H = 0.5f + weave * 0.35f + (fine - 0.5f) * 0.2f;
                    t.Rough = 0.96f;
                    break;
                }
                case L.Skin:
                {
                    float tone = 0.5f + (mid - 0.5f) * 0.08f + (fine - 0.5f) * 0.05f;
                    t.R = tone * 1.02f;
                    t.G = tone;
                    t.B = tone * 0.98f;
                    t.H = 0.5f + (fine - 0.5f) * 0.3f;
                    t.Rough = 0.58f;
                    break;
                }
                case L.Plaster:
                {
                    float peel = Step(0.63f, 0.66f, Fbm(u, v, 5, 4, 61));
                    float drip = Fbm(u, v * 0.2f, 24, 3, 67);
                    float tone = 0.5f + (big - 0.5f) * 0.4f + (drip - 0.5f) * 0.25f + (fine - 0.5f) * 0.1f;
                    t.R = Mathf.Lerp(tone * 1.02f, 0.36f, peel);
                    t.G = Mathf.Lerp(tone, 0.3f, peel);
                    t.B = Mathf.Lerp(tone * 0.96f, 0.27f, peel);
                    t.H = 0.6f + (fine - 0.5f) * 0.2f - peel * 0.35f;
                    t.Rough = 0.92f;
                    break;
                }
                case L.Hull:
                {
                    // Blachy poszycia: spoiny, zacieki rdzy spod spoin, nierówna farba podkładowa.
                    float cu = u * 2f;
                    float cv = v * 4f;
                    float fu = cu - Mathf.Floor(cu);
                    float fv = cv - Mathf.Floor(cv);
                    float seam = 1f - Step(0.006f, 0.02f, Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv)));
                    float rust = Step(0.5f, 0.72f, Fbm(u, v * 0.5f, 10, 4, 71)) * Step(0.35f, 0.6f, big);
                    float tone = 0.5f + (big - 0.5f) * 0.3f + (mid - 0.5f) * 0.15f;
                    t.R = Mathf.Lerp(tone * 1.03f, 0.5f, rust) + seam * 0.04f;
                    t.G = Mathf.Lerp(tone, 0.3f, rust);
                    t.B = Mathf.Lerp(tone * 0.97f, 0.2f, rust);
                    t.H = 0.5f + seam * 0.4f + (fine - 0.5f) * 0.08f - rust * 0.1f;
                    t.Rough = Mathf.Lerp(0.55f, 0.9f, rust);
                    t.Metal = Mathf.Lerp(0.3f, 0.1f, rust);
                    break;
                }
                case L.Cobble:
                {
                    float f1;
                    float edge;
                    float id;
                    Cells(u, v, 9, 29, out f1, out edge, out id);
                    float stone = Step(0.03f, 0.16f, edge);
                    float tone = (0.38f + id * 0.24f + (fine - 0.5f) * 0.15f) * Mathf.Lerp(0.45f, 1f, stone);
                    t.R = tone * 1.02f;
                    t.G = tone;
                    t.B = tone * 1.02f;
                    t.H = stone * (0.7f + (1f - Sat(f1 * 1.6f)) * 0.3f) + (fine - 0.5f) * 0.08f;
                    float wet = 1f - Step(0.35f, 0.6f, big);
                    t.Rough = Mathf.Lerp(Mathf.Lerp(0.9f, 0.5f, stone), 0.12f, wet * (0.4f + 0.6f * (1f - stone)));
                    break;
                }
                case L.Paper:
                {
                    float fibre = Fbm(u * 2f, v * 0.5f, 40, 3, 83);
                    float f1;
                    float edge;
                    float id;
                    Cells(u, v, 3, 87, out f1, out edge, out id);
                    float crease = 1f - Step(0f, 0.025f, edge);
                    float tone = 0.5f + (fibre - 0.5f) * 0.2f + (big - 0.5f) * 0.12f - crease * 0.12f;
                    t.R = tone;
                    t.G = tone;
                    t.B = tone;
                    t.H = 0.5f + (fibre - 0.5f) * 0.25f - crease * 0.4f;
                    t.Rough = 0.9f;
                    break;
                }
                case L.Smooth:
                {
                    float tone = 0.5f + (big - 0.5f) * 0.06f;
                    t.R = tone;
                    t.G = tone;
                    t.B = tone;
                    t.H = 0.5f + (mid - 0.5f) * 0.05f;
                    t.Rough = 0.2f + (mid - 0.5f) * 0.12f;
                    break;
                }
                case L.Roof:
                {
                    float sv = v * 3f;
                    float fv = sv - Mathf.Floor(sv);
                    float seam = 1f - Step(0.01f, 0.04f, fv);
                    float gravel = Fbm(u, v, 80, 2, 97);
                    float tone = 0.5f + (big - 0.5f) * 0.45f + (gravel - 0.5f) * 0.2f - seam * 0.2f;
                    t.R = tone;
                    t.G = tone;
                    t.B = tone * 1.02f;
                    t.H = 0.5f + (gravel - 0.5f) * 0.3f + fv * 0.15f - seam * 0.3f;
                    t.Rough = 0.9f;
                    break;
                }
                case L.Ground:
                {
                    float gravel = Fbm(u, v, 72, 2, 101);
                    float grass = Step(0.55f, 0.7f, Fbm(u, v, 6, 4, 103));
                    float tone = 0.5f + (big - 0.5f) * 0.35f + (gravel - 0.5f) * 0.3f;
                    t.R = Mathf.Lerp(tone * 1.03f, 0.36f, grass);
                    t.G = Mathf.Lerp(tone, 0.5f, grass);
                    t.B = Mathf.Lerp(tone * 0.92f, 0.25f, grass);
                    t.H = 0.5f + (gravel - 0.5f) * 0.5f + grass * 0.15f;
                    t.Rough = 0.95f;
                    break;
                }
                default:
                {
                    // Stal: zendra, naloty rdzy, rysy.
                    float rust = Step(0.55f, 0.75f, Fbm(u, v, 7, 4, 107));
                    float scratch = Fbm(u * 0.3f, v * 4f, 24, 2, 109);
                    float tone = 0.5f + (big - 0.5f) * 0.25f + (scratch - 0.5f) * 0.15f;
                    t.R = Mathf.Lerp(tone * 0.98f, 0.52f, rust);
                    t.G = Mathf.Lerp(tone, 0.32f, rust);
                    t.B = Mathf.Lerp(tone * 1.04f, 0.2f, rust);
                    t.H = 0.5f + (scratch - 0.5f) * 0.2f - rust * 0.12f + (fine - 0.5f) * 0.1f;
                    t.Rough = Mathf.Lerp(0.38f + (mid - 0.5f) * 0.2f, 0.88f, rust);
                    t.Metal = Mathf.Lerp(0.8f, 0.15f, rust);
                    break;
                }
            }
            return t;
        }

        static byte B(float x)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(x * 255f), 0, 255);
        }

        /// <summary>Liczy wszystkie tekstury i podaje je shaderom.</summary>
        public static void Build()
        {
            int size = Size;
            var albedo = new Color32[L.Count][];
            var normal = new Color32[L.Count][];
            Parallel.For(0, L.Count, layer =>
            {
                var tex = new Texel[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        tex[y * size + x] = Sample(layer, (x + 0.5f) / size, (y + 0.5f) / size);
                    }
                }
                var a = new Color32[size * size];
                var n = new Color32[size * size];
                float strength = NormalStrength[layer];
                for (int y = 0; y < size; y++)
                {
                    int yu = (y + 1) % size;
                    int yd = (y + size - 1) % size;
                    for (int x = 0; x < size; x++)
                    {
                        int xr = (x + 1) % size;
                        int xl = (x + size - 1) % size;
                        Texel t = tex[y * size + x];
                        float hx = tex[y * size + xl].H - tex[y * size + xr].H;
                        float hy = tex[yd * size + x].H - tex[yu * size + x].H;
                        float cavity = Mathf.Clamp01(0.55f + t.H * 0.75f);
                        a[y * size + x] = new Color32(B(t.R), B(t.G), B(t.B), B(cavity));
                        n[y * size + x] = new Color32(B(0.5f + hx * strength), B(0.5f + hy * strength), B(t.Rough), B(t.Metal));
                    }
                }
                albedo[layer] = a;
                normal[layer] = n;
            });

            Albedo = new Texture2DArray(size, size, L.Count, TextureFormat.RGBA32, true, true);
            Normal = new Texture2DArray(size, size, L.Count, TextureFormat.RGBA32, true, true);
            for (int i = 0; i < L.Count; i++)
            {
                Albedo.SetPixels32(albedo[i], i, 0);
                Normal.SetPixels32(normal[i], i, 0);
            }
            Albedo.wrapMode = TextureWrapMode.Repeat;
            Normal.wrapMode = TextureWrapMode.Repeat;
            Albedo.filterMode = FilterMode.Trilinear;
            Normal.filterMode = FilterMode.Trilinear;
            Albedo.anisoLevel = 4;
            Normal.anisoLevel = 4;
            Albedo.Apply(true, true);
            Normal.Apply(true, true);

            var noise = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float r = Fbm(u, v, 4, 6, 201);
                    float g = Fbm(u, v, 8, 5, 211);
                    float b = Fbm(u, v, 16, 4, 223);
                    float a = Fbm(u, v, 2, 6, 227);
                    noise[y * size + x] = new Color32(B(0.5f + (r - 0.5f) * 1.9f), B(0.5f + (g - 0.5f) * 1.9f), B(0.5f + (b - 0.5f) * 1.9f), B(0.5f + (a - 0.5f) * 1.9f));
                }
            });
            Noise = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            Noise.SetPixels32(noise);
            Noise.wrapMode = TextureWrapMode.Repeat;
            Noise.filterMode = FilterMode.Trilinear;
            Noise.anisoLevel = 2;
            Noise.Apply(true, true);

            Shader.SetGlobalTexture("_S80Albedo", Albedo);
            Shader.SetGlobalTexture("_S80Normal", Normal);
            Shader.SetGlobalTexture("_S80Noise", Noise);
        }
    }
}
