// Napisy i plansze w scenie: tekst z czcionki Lato, łamanie wierszy, przyciski wskazywane promieniem.
// Zasada układu przycisków: gdy są co najmniej dwa, „Dalej” (albo jego odpowiednik) stoi zawsze po prawej.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public static class Ui
    {
        public const int FontPx = 72;
        public static Font Regular;
        public static Font Bold;
        public static Font Black;

        public static readonly Color Cream = Mb.Hex(0xf3ecdc);
        public static readonly Color Dim = Mb.Hex(0xb9b1a0);
        public static readonly Color Accent = Mb.Hex(0xf0b63f);
        public static readonly Color Ink = Mb.Hex(0x1a1814);
        public static readonly Color Back = new Color(0.012f, 0.011f, 0.01f, 0.93f);

        static readonly Dictionary<string, Material> textMats = new Dictionary<string, Material>();
        static readonly Transform[] beams = new Transform[2];
        static readonly Transform[] dots = new Transform[2];
        static readonly float[] beamLength = new float[2];
        static readonly bool[] beamWanted = new bool[2];

        public static void Init()
        {
            Regular = Resources.Load<Font>("Fonts/Lato-Regular");
            Bold = Resources.Load<Font>("Fonts/Lato-Bold");
            Black = Resources.Load<Font>("Fonts/Lato-Black");
            if (Regular == null)
            {
                Debug.LogError("Sierpień 80: brak czcionki Lato w Resources/Fonts");
                Regular = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            if (Bold == null)
            {
                Bold = Regular;
            }
            if (Black == null)
            {
                Black = Bold;
            }
            Material beamMat = Env.Unlit(new Color(1f, 0.86f, 0.5f, 0.55f), false, 0, false, 3050);
            Material dotMat = Env.Unlit(new Color(1f, 0.9f, 0.6f, 0.95f), false, 1, true, 3060);
            for (int i = 0; i < 2; i++)
            {
                var mb = new Mb();
                mb.Mat(L.Smooth, Color.white);
                mb.Cyl(Vector3.zero, Vector3.forward, 0.0016f, 0.0016f, 6, false);
                var beam = mb.ToObject("Promień", beamMat, null, false);
                UnityEngine.Object.DontDestroyOnLoad(beam);
                beams[i] = beam.transform;
                var dot = new GameObject("Punkt promienia");
                UnityEngine.Object.DontDestroyOnLoad(dot);
                dot.AddComponent<MeshFilter>().sharedMesh = QuadMesh(1f, 1f);
                dot.AddComponent<MeshRenderer>().sharedMaterial = dotMat;
                dots[i] = dot.transform;
                beam.SetActive(false);
                dot.SetActive(false);
            }
        }

        /// <summary>Scena prosi o pokazanie promienia dłoni w tej klatce (długość do trafionego miejsca).</summary>
        public static void ShowBeam(HandInput hand, float length)
        {
            int i = hand.Right ? 1 : 0;
            beamWanted[i] = true;
            beamLength[i] = Mathf.Min(beamLength[i] <= 0f ? length : Mathf.Min(beamLength[i], length), 12f);
        }

        /// <summary>Na końcu klatki: ustawia albo chowa promienie.</summary>
        public static void LateTick()
        {
            for (int i = 0; i < 2; i++)
            {
                HandInput h = i == 1 ? Rig.Right : Rig.Left;
                bool on = beamWanted[i] && h.Tracked;
                if (beams[i].gameObject.activeSelf != on)
                {
                    beams[i].gameObject.SetActive(on);
                    dots[i].gameObject.SetActive(on);
                }
                if (on)
                {
                    float len = Mathf.Max(beamLength[i], 0.05f);
                    Vector3 start = h.AimPos + h.AimDir * 0.03f;
                    beams[i].SetPositionAndRotation(start, Quaternion.LookRotation(h.AimDir));
                    beams[i].localScale = new Vector3(1f, 1f, Mathf.Max(len - 0.03f, 0.01f));
                    Vector3 end = h.AimPos + h.AimDir * len;
                    float size = 0.012f + len * 0.012f;
                    dots[i].SetPositionAndRotation(end, Quaternion.LookRotation(end - Rig.Head.position));
                    dots[i].localScale = new Vector3(size, size, size);
                }
                beamWanted[i] = false;
                beamLength[i] = 0f;
            }
        }

        public static Material TextMat(Font font, Color color, bool top)
        {
            string key = font.name + "|" + color + "|" + top;
            Material m;
            if (!textMats.TryGetValue(key, out m) || m == null)
            {
                m = Env.Text(font, color, top, top ? 4010 : 3010);
                textMats[key] = m;
            }
            return m;
        }

        public static float Measure(string s, Font font, float em)
        {
            font.RequestCharactersInTexture(s, FontPx, FontStyle.Normal);
            float px = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                CharacterInfo ci;
                if (font.GetCharacterInfo(s[i], out ci, FontPx, FontStyle.Normal))
                {
                    px += ci.advance;
                }
                else
                {
                    px += FontPx * 0.5f;
                }
            }
            return px * em / FontPx;
        }

        /// <summary>Dzieli tekst na wiersze nie szersze niż maxWidth (metry).</summary>
        public static List<string> Wrap(string text, Font font, float em, float maxWidth)
        {
            var lines = new List<string>();
            foreach (string para in text.Split('\n'))
            {
                string[] words = para.Split(' ');
                string line = "";
                for (int i = 0; i < words.Length; i++)
                {
                    string candidate = line.Length == 0 ? words[i] : line + " " + words[i];
                    if (line.Length > 0 && Measure(candidate, font, em) > maxWidth)
                    {
                        lines.Add(line);
                        line = words[i];
                    }
                    else
                    {
                        line = candidate;
                    }
                }
                lines.Add(line);
            }
            return lines;
        }

        public static Mesh QuadMesh(float w, float h)
        {
            var mesh = new Mesh();
            mesh.vertices = new[]
            {
                new Vector3(-w * 0.5f, -h * 0.5f, 0f), new Vector3(w * 0.5f, -h * 0.5f, 0f),
                new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(-w * 0.5f, h * 0.5f, 0f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Prostokąt z zaokrąglonymi rogami w płaszczyźnie XY.</summary>
        public static Mesh RoundedRect(float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            verts.Add(Vector3.zero);
            const int Steps = 6;
            for (int c = 0; c < 4; c++)
            {
                float cx = (c == 0 || c == 3) ? w * 0.5f - r : -(w * 0.5f - r);
                float cy = (c < 2) ? h * 0.5f - r : -(h * 0.5f - r);
                for (int s = 0; s <= Steps; s++)
                {
                    float a = (c * 90f + s * 90f / Steps) * Mathf.Deg2Rad;
                    verts.Add(new Vector3(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, 0f));
                }
            }
            for (int i = 0; i < verts.Count; i++)
            {
                cols.Add(Color.white);
                uvs.Add(new Vector2(verts[i].x / w + 0.5f, verts[i].y / h + 0.5f));
            }
            int n = verts.Count - 1;
            for (int i = 0; i < n; i++)
            {
                tris.Add(0);
                tris.Add(1 + (i + 1) % n);
                tris.Add(1 + i);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class Label
    {
        public readonly GameObject Go;
        public float Height;
        public float Width;
        readonly TextMesh tm;
        readonly Font font;
        readonly float em;
        readonly float lineHeight;

        public Label(Transform parent, Font font, float em, Color color, bool top, TextAnchor anchor)
        {
            this.font = font;
            this.em = em;
            Go = new GameObject("Napis");
            Go.transform.SetParent(parent, false);
            tm = Go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = Ui.FontPx;
            tm.characterSize = em * 10f / Ui.FontPx;
            tm.anchor = anchor;
            tm.alignment = (anchor == TextAnchor.UpperCenter || anchor == TextAnchor.MiddleCenter) ? TextAlignment.Center : TextAlignment.Left;
            tm.lineSpacing = 1.04f;
            tm.richText = false;
            tm.color = Color.white;
            Go.GetComponent<MeshRenderer>().sharedMaterial = Ui.TextMat(font, color, top);
            int fs = Mathf.Max(font.fontSize, 1);
            lineHeight = (float)font.lineHeight / fs * em * 1.04f;
            if (lineHeight < em)
            {
                lineHeight = em * 1.25f;
            }
        }

        public void Set(string text, float maxWidth)
        {
            List<string> lines = Ui.Wrap(text, font, em, maxWidth);
            tm.text = string.Join("\n", lines);
            Height = lines.Count * lineHeight;
            Width = 0f;
            for (int i = 0; i < lines.Count; i++)
            {
                Width = Mathf.Max(Width, Ui.Measure(lines[i], font, em));
            }
        }
    }

    /// <summary>Plansza: tło, wiersze tekstu od góry do dołu i wiersz przycisków.</summary>
    public sealed class Panel
    {
        public readonly Transform Root;
        public float Width;
        public float Height;
        readonly Transform content;
        readonly bool top;
        readonly float pad;
        float cursor;
        GameObject back;

        sealed class Btn
        {
            public Rect Rect;
            public Action Click;
            public Renderer Back;
            public Material Normal;
            public Material Hover;
            public bool Hot;
        }

        readonly List<Btn> buttons = new List<Btn>();

        public Panel(float width, bool alwaysOnTop = false, float pad = 0.045f)
        {
            Width = width;
            top = alwaysOnTop;
            this.pad = pad;
            Root = new GameObject("Plansza").transform;
            content = new GameObject("Treść").transform;
            content.SetParent(Root, false);
            cursor = pad;
        }

        public bool HasButtons
        {
            get { return buttons.Count > 0; }
        }

        public Label Text(string text, float em, Color color, Font font = null, bool centre = false)
        {
            var label = new Label(content, font ?? Ui.Regular, em, color, top, centre ? TextAnchor.UpperCenter : TextAnchor.UpperLeft);
            label.Set(text, Width - pad * 2f);
            label.Go.transform.localPosition = new Vector3(centre ? 0f : -Width * 0.5f + pad, -cursor, 0f);
            cursor += label.Height;
            return label;
        }

        public Label Title(string text, float em)
        {
            return Text(text, em, Ui.Accent, Ui.Bold);
        }

        public void Gap(float h)
        {
            cursor += h;
        }

        /// <summary>Wiersz przycisków w podanej kolejności od lewej do prawej.</summary>
        public void Buttons(float em, string[] labels, Action[] actions)
        {
            int n = labels.Length;
            float gap = 0.03f;
            float inner = Width - pad * 2f;
            float bw = Mathf.Min((inner - gap * (n - 1)) / n, 0.62f);
            float bh = em * 2.5f;
            float total = bw * n + gap * (n - 1);
            float x0 = -total * 0.5f;
            cursor += em * 0.4f;
            for (int i = 0; i < n; i++)
            {
                var b = new Btn();
                float cx = x0 + bw * 0.5f + i * (bw + gap);
                float cy = -cursor - bh * 0.5f;
                b.Rect = new Rect(cx - bw * 0.5f, cy - bh * 0.5f, bw, bh);
                b.Click = actions[i];
                var go = new GameObject("Przycisk");
                go.transform.SetParent(content, false);
                go.transform.localPosition = new Vector3(cx, cy, -0.004f);
                go.AddComponent<MeshFilter>().sharedMesh = Ui.RoundedRect(bw, bh, bh * 0.28f);
                b.Normal = Env.Unlit(new Color(Ui.Accent.r * 0.5f, Ui.Accent.g * 0.5f, Ui.Accent.b * 0.5f, 1f), false, 0, top, top ? 4005 : 3005);
                b.Hover = Env.Unlit(new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 1f), false, 0, top, top ? 4005 : 3005);
                b.Back = go.AddComponent<MeshRenderer>();
                b.Back.sharedMaterial = b.Normal;
                var label = new Label(go.transform, Ui.Bold, em, Ui.Ink, top, TextAnchor.MiddleCenter);
                label.Set(labels[i], bw - 0.02f);
                label.Go.transform.localPosition = new Vector3(0f, 0f, -0.002f);
                buttons.Add(b);
            }
            cursor += bh;
        }

        /// <summary>Zamyka układ: dodaje tło i środkuje planszę w pionie.</summary>
        public void Finish()
        {
            Height = cursor + pad;
            content.localPosition = new Vector3(0f, Height * 0.5f, 0f);
            back = new GameObject("Tło");
            back.transform.SetParent(Root, false);
            back.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            back.AddComponent<MeshFilter>().sharedMesh = Ui.RoundedRect(Width, Height, 0.03f);
            back.AddComponent<MeshRenderer>().sharedMaterial = Env.Unlit(Ui.Back, false, 0, top, top ? 4000 : 3000);
        }

        /// <summary>Stawia planszę w punkcie pos, zwróconą do patrzącego z punktu eye.</summary>
        public void Face(Vector3 pos, Vector3 eye, bool keepUpright = true)
        {
            Vector3 dir = pos - eye;
            if (keepUpright)
            {
                dir.y *= 0.35f;
            }
            if (dir.sqrMagnitude < 1e-6f)
            {
                dir = Vector3.forward;
            }
            Root.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.normalized, Vector3.up));
        }

        bool Hit(HandInput h, out Vector2 local, out float dist)
        {
            local = Vector2.zero;
            dist = 0f;
            if (!h.Tracked)
            {
                return false;
            }
            Vector3 o = Root.InverseTransformPoint(h.AimPos);
            Vector3 d = Root.InverseTransformDirection(h.AimDir);
            if (d.z < 0.01f || o.z > 0f)
            {
                return false;
            }
            float t = -o.z / d.z;
            Vector3 p = o + d * t;
            local = new Vector2(p.x, p.y - content.localPosition.y);
            dist = t;
            return Mathf.Abs(p.x) < Width * 0.5f + 0.05f && Mathf.Abs(p.y) < Height * 0.5f + 0.05f;
        }

        /// <summary>Obsługa wskazywania i wyboru przycisków. Zwraca prawdę, gdy coś wybrano.</summary>
        public bool Tick()
        {
            if (buttons.Count == 0)
            {
                return false;
            }
            Btn clicked = null;
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].Hot = false;
            }
            for (int hi = 0; hi < 2; hi++)
            {
                HandInput h = hi == 0 ? Rig.Right : Rig.Left;
                Vector2 local;
                float dist;
                if (!h.Tracked)
                {
                    continue;
                }
                if (Hit(h, out local, out dist))
                {
                    Ui.ShowBeam(h, dist);
                    for (int i = 0; i < buttons.Count; i++)
                    {
                        Btn b = buttons[i];
                        Rect r = b.Rect;
                        if (local.x > r.xMin - 0.012f && local.x < r.xMax + 0.012f && local.y > r.yMin - 0.012f && local.y < r.yMax + 0.012f)
                        {
                            if (!b.Hot && b.Back.sharedMaterial != b.Hover)
                            {
                                Rig.Pulse(h, 0.25f, 0.02f);
                            }
                            b.Hot = true;
                            if (h.TriggerDown)
                            {
                                clicked = b;
                                Rig.Pulse(h, 0.6f, 0.05f);
                            }
                        }
                    }
                }
                else
                {
                    Ui.ShowBeam(h, 2.5f);
                }
            }
            for (int i = 0; i < buttons.Count; i++)
            {
                Btn b = buttons[i];
                Material want = b.Hot ? b.Hover : b.Normal;
                if (b.Back.sharedMaterial != want)
                {
                    b.Back.sharedMaterial = want;
                }
            }
            if (clicked != null && clicked.Click != null)
            {
                clicked.Click();
                return true;
            }
            return false;
        }

        public void Destroy()
        {
            if (Root != null)
            {
                UnityEngine.Object.Destroy(Root.gameObject);
            }
        }
    }
}
