// Postacie: stylizowane sylwetki bez rysów twarzy, o zaokrąglonych kształtach. Siatka jest wspólna,
// a każda osoba ma własne barwy ubrania, odcień skóry i włosów oraz własny ruch (liczony w shaderze).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sierpien80
{
    public static class FigureKind
    {
        public const int Man = 0;
        public const int ManCap = 1;
        public const int Woman = 2;
        public const int WomanScarf = 3;
        public const int WorkerYellow = 4;
        public const int WorkerWhite = 5;
        public const int Count = 6;
    }

    public static class Figures
    {
        static readonly Mesh[] near = new Mesh[FigureKind.Count];
        static readonly Mesh[] far = new Mesh[FigureKind.Count];
        static readonly Mesh[] distant = new Mesh[FigureKind.Count];

        public static Mesh Get(int kind, bool lowDetail)
        {
            Mesh[] set = lowDetail ? far : near;
            if (set[kind] == null)
            {
                set[kind] = Build(kind, lowDetail ? 1 : 0);
            }
            return set[kind];
        }

        /// <summary>Sylwetka z około stu trójkątów: dla postaci tak dalekich, że zajmują kilkanaście pikseli.</summary>
        public static Mesh GetDistant(int kind)
        {
            if (distant[kind] == null)
            {
                distant[kind] = Build(kind, 2);
            }
            return distant[kind];
        }

        /// <summary>Buduje z góry wszystkie siatki postaci, żeby nie powstawały w trakcie sceny.</summary>
        public static void Prewarm()
        {
            for (int kind = 0; kind < FigureKind.Count; kind++)
            {
                Get(kind, false);
                Get(kind, true);
                GetDistant(kind);
            }
        }

        static void Limb(Mb mb, float id, float along, float slot)
        {
            mb.Limb = new Vector4(id, along, slot, 0f);
        }

        static Mesh Build(int kind, int detail)
        {
            bool low = detail > 0;
            bool sil = detail > 1;
            var mb = new Mb();
            mb.Figure = true;
            int seg = low ? 5 : 8;
            int cap = low ? 1 : 2;
            bool woman = kind == FigureKind.Woman || kind == FigureKind.WomanScarf;
            bool worker = kind == FigureKind.WorkerYellow || kind == FigureKind.WorkerWhite;
            Color white = Color.white;
            Color shade = new Color(0.82f, 0.82f, 0.82f, 1f);

            // Nogi i buty.
            for (int side = -1; side <= 1; side += 2)
            {
                float id = side < 0 ? 3f : 4f;
                float x = side * 0.09f;
                mb.Mat(L.Fabric, white);
                if (sil)
                {
                    // Sylwetka: noga jako jeden graniastosłup.
                    Limb(mb, id, 0.25f, 2f);
                    mb.Cyl(new Vector3(x, 0.95f, 0f), new Vector3(x, 0.02f, 0.01f), 0.08f, 0.055f, 4, false);
                    continue;
                }
                Limb(mb, id, 0.25f, 2f);
                mb.Capsule(new Vector3(x, 0.93f, 0f), new Vector3(x, 0.5f, 0f), 0.078f, 0.06f, seg, cap);
                Limb(mb, id, 0.75f, 2f);
                mb.Capsule(new Vector3(x, 0.5f, 0f), new Vector3(x, 0.09f, 0f), 0.058f, 0.046f, seg, cap);
                mb.Mat(L.Smooth, new Color(0.035f, 0.03f, 0.028f, 1f));
                Limb(mb, id, 0.9f, 0f);
                if (low)
                {
                    mb.Box(new Vector3(x, 0.04f, 0.04f), new Vector3(0.1f, 0.08f, 0.26f));
                }
                else
                {
                    mb.Sphere(new Vector3(x, 0.045f, 0.045f), new Vector3(0.052f, 0.05f, 0.135f), 8, 4);
                }
            }

            // Tułów: powłoka o eliptycznych przekrojach. Kobiety noszą płaszcz albo sukienkę za kolana.
            mb.Mat(L.Fabric, white);
            Limb(mb, 0f, 0f, 1f);
            var rings = new List<Vector3[]>();
            int rs = sil ? 4 : (low ? 6 : 10);
            if (woman)
            {
                rings.Add(Mb.Ellipse(new Vector3(0f, 0.5f, 0f), 0.19f, 0.15f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 0.9f, 0f), 0.175f, 0.125f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.1f, 0f), 0.14f, 0.1f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.3f, 0.01f), 0.17f, 0.12f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.42f, 0f), 0.18f, 0.105f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.485f, 0f), 0.075f, 0.065f, rs));
            }
            else
            {
                rings.Add(Mb.Ellipse(new Vector3(0f, 0.86f, 0f), 0.17f, 0.115f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.08f, 0f), 0.16f, 0.108f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.3f, 0.005f), 0.19f, 0.125f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.43f, 0f), 0.205f, 0.115f, rs));
                rings.Add(Mb.Ellipse(new Vector3(0f, 1.49f, 0f), 0.085f, 0.07f, rs));
            }
            float[] ao = new float[rings.Count];
            for (int i = 0; i < ao.Length; i++)
            {
                ao[i] = Mathf.Lerp(0.72f, 1f, (float)i / (ao.Length - 1));
            }
            mb.Loft(rings, true, true, false, ao);

            // Ręce: ramię, przedramię, dłoń.
            for (int side = -1; side <= 1; side += 2)
            {
                float id = side < 0 ? 1f : 2f;
                mb.Mat(L.Fabric, white);
                if (sil)
                {
                    Limb(mb, id, 0.25f, 1f);
                    mb.Cyl(new Vector3(side * 0.215f, 1.45f, 0f), new Vector3(side * 0.24f, 0.86f, 0.02f), 0.055f, 0.04f, 4, false);
                    continue;
                }
                Limb(mb, id, 0.25f, 1f);
                mb.Capsule(new Vector3(side * 0.215f, 1.43f, 0f), new Vector3(side * 0.235f, 1.16f, 0f), 0.056f, 0.046f, seg, cap);
                Limb(mb, id, 0.75f, 1f);
                mb.Capsule(new Vector3(side * 0.235f, 1.16f, 0f), new Vector3(side * 0.24f, 0.93f, 0.02f), 0.044f, 0.036f, seg, cap);
                mb.Mat(L.Skin, white);
                Limb(mb, id, 0.9f, 3f);
                mb.Sphere(new Vector3(side * 0.24f, 0.865f, 0.025f), new Vector3(0.03f, 0.052f, 0.04f), low ? 5 : 8, low ? 3 : 4);
            }

            // Szyja i głowa bez rysów twarzy.
            mb.Mat(L.Skin, shade);
            Limb(mb, 0f, 0f, 3f);
            if (!sil)
            {
                mb.Cyl(new Vector3(0f, 1.46f, 0f), new Vector3(0f, 1.57f, 0.005f), 0.05f, 0.048f, low ? 5 : 8, false);
            }
            mb.Mat(L.Skin, white);
            Vector3 head = new Vector3(0f, 1.665f, 0.012f);
            mb.Sphere(head, new Vector3(0.086f, sil ? 0.13f : 0.112f, 0.1f), sil ? 5 : (low ? 6 : 12), sil ? 3 : (low ? 4 : 7));
            if (sil)
            {
                // Sylwetka: nakrycie głowy albo włosy jako jedna czasza.
                if (worker)
                {
                    mb.Mat(L.Smooth, kind == FigureKind.WorkerYellow ? Mb.Hex(0xc9a227) : Mb.Hex(0xd8d4c8));
                    Limb(mb, 0f, 0f, 0f);
                    mb.Sphere(head + new Vector3(0f, 0.03f, -0.004f), new Vector3(0.11f, 0.1f, 0.12f), 5, 2, 0f, 1f);
                }
                else if (kind == FigureKind.ManCap)
                {
                    mb.Mat(L.Fabric, Mb.Hex(0x3b3833));
                    Limb(mb, 0f, 0f, 0f);
                    mb.Sphere(head + new Vector3(0f, 0.04f, 0f), new Vector3(0.105f, 0.07f, 0.118f), 5, 2, -0.2f, 1f);
                }
                else
                {
                    mb.Mat(L.Fabric, white);
                    Limb(mb, 0f, 0f, kind == FigureKind.WomanScarf ? 2f : 4f);
                    mb.Sphere(head + new Vector3(0f, 0.01f, -0.018f), new Vector3(0.096f, 0.118f, 0.106f), 5, 3, woman ? -0.7f : -0.25f, 1f);
                }
                return mb.ToMesh("Postać " + kind + " (sylwetka)");
            }

            if (worker)
            {
                // Kask stoczniowca.
                mb.Mat(L.Smooth, kind == FigureKind.WorkerYellow ? Mb.Hex(0xc9a227) : Mb.Hex(0xd8d4c8));
                Limb(mb, 0f, 0f, 0f);
                mb.Sphere(head + new Vector3(0f, 0.03f, -0.004f), new Vector3(0.105f, 0.1f, 0.118f), low ? 6 : 12, low ? 3 : 5, 0f, 1f);
                mb.Cyl(head + new Vector3(0f, 0.03f, 0f), head + new Vector3(0f, 0.04f, 0.012f), 0.125f, 0.108f, low ? 6 : 12, true);
            }
            else if (kind == FigureKind.ManCap)
            {
                mb.Mat(L.Fabric, Mb.Hex(0x3b3833));
                Limb(mb, 0f, 0f, 0f);
                mb.Sphere(head + new Vector3(0f, 0.045f, -0.006f), new Vector3(0.1f, 0.06f, 0.112f), low ? 6 : 10, low ? 3 : 4, -0.2f, 1f);
                mb.Box(head + new Vector3(0f, 0.045f, 0.11f), new Vector3(0.13f, 0.012f, 0.07f), low ? 0f : 0.005f);
                mb.Mat(L.Fabric, white);
                Limb(mb, 0f, 0f, 4f);
                mb.Sphere(head + new Vector3(0f, -0.005f, -0.018f), new Vector3(0.09f, 0.1f, 0.096f), low ? 6 : 10, low ? 3 : 4, -0.5f, 0.55f);
            }
            else if (kind == FigureKind.WomanScarf)
            {
                // Chustka zawiązana pod brodą (barwa jak spódnica: druga barwa ubrania).
                mb.Mat(L.Fabric, white);
                Limb(mb, 0f, 0f, 2f);
                mb.Sphere(head + new Vector3(0f, 0.004f, -0.014f), new Vector3(0.096f, 0.12f, 0.106f), low ? 6 : 12, low ? 4 : 6, -0.75f, 1f);
            }
            else
            {
                // Włosy: czapa na czubku i z tyłu głowy; u kobiet dłuższe.
                mb.Mat(L.Fabric, white);
                Limb(mb, 0f, 0f, 4f);
                float down = woman ? -0.7f : -0.25f;
                mb.Sphere(head + new Vector3(0f, 0.012f, -0.02f), new Vector3(0.093f, 0.112f, woman ? 0.108f : 0.1f), low ? 6 : 12, low ? 4 : 6, down, 1f);
            }
            return mb.ToMesh("Postać " + kind + (low ? " (prosta)" : ""));
        }
    }

    /// <summary>Grupa postaci rysowana instancjami: jedno wywołanie rysowania na rodzaj sylwetki.</summary>
    public sealed class Crowd
    {
        public readonly int Capacity;
        public int Count;
        public readonly Vector3[] Pos;
        public readonly float[] Yaw;
        public readonly float[] Height;
        public readonly int[] Kind;
        public readonly bool[] Hidden;
        public readonly Vector4[] ColA;
        public readonly Vector4[] ColB;
        public readonly Vector4[] Anim;
        public bool LowDetail;
        public bool Shadows = true;

        /// <summary>Odległość od patrzącego, za którą postać jest rysowana jako sylwetka (0: nigdy).</summary>
        public float DistantFrom;

        static readonly Matrix4x4[] matrices = new Matrix4x4[1023];
        static readonly Vector4[] bufA = new Vector4[1023];
        static readonly Vector4[] bufB = new Vector4[1023];
        static readonly Vector4[] bufAnim = new Vector4[1023];
        static readonly int IdA = Shader.PropertyToID("_ColA");
        static readonly int IdB = Shader.PropertyToID("_ColB");
        static readonly int IdAnim = Shader.PropertyToID("_Anim");
        static MaterialPropertyBlock block;

        public Crowd(int capacity, bool lowDetail)
        {
            Capacity = capacity;
            LowDetail = lowDetail;
            Pos = new Vector3[capacity];
            Yaw = new float[capacity];
            Height = new float[capacity];
            Kind = new int[capacity];
            Hidden = new bool[capacity];
            ColA = new Vector4[capacity];
            ColB = new Vector4[capacity];
            Anim = new Vector4[capacity];
        }

        public int Add(Vector3 pos, float yaw, int kind, System.Random rng)
        {
            int i = Count++;
            Pos[i] = pos;
            Yaw[i] = yaw;
            Kind[i] = kind;
            Height[i] = 0.94f + (float)rng.NextDouble() * 0.1f;
            Dress(i, rng);
            Anim[i] = new Vector4((float)rng.NextDouble() * 6.28f, 0f, 0f, 0f);
            return i;
        }

        /// <summary>Losuje ubranie w stonowanych barwach z epoki: szarości, brązy, granaty, zgaszona zieleń.</summary>
        public void Dress(int i, System.Random rng)
        {
            int kind = Kind[i];
            bool worker = kind == FigureKind.WorkerYellow || kind == FigureKind.WorkerWhite;
            bool woman = kind == FigureKind.Woman || kind == FigureKind.WomanScarf;
            int[] jackets = worker
                ? new[] { 0x3d4a5c, 0x46536a, 0x4b4f45, 0x5a5a50, 0x38445a, 0x595348 }
                : (woman
                    ? new[] { 0x7a4a45, 0x566078, 0x6b6250, 0x85735a, 0x4f5d4e, 0x8a8172, 0x5e4a5c, 0x9a8a70, 0x44506a }
                    : new[] { 0x4a4640, 0x5b5348, 0x3c4658, 0x6a6456, 0x54584a, 0x3a3a3e, 0x70604c, 0x485060 });
            int[] trousers = worker
                ? new[] { 0x333d4d, 0x3a3f38, 0x2f3540 }
                : (woman ? new[] { 0x3a3438, 0x5a5048, 0x44484f, 0x6a5a52, 0x2f3340 } : new[] { 0x2e2c2a, 0x3a3832, 0x2b3038, 0x45403a });
            Color a = Mb.Hex(jackets[rng.Next(jackets.Length)]);
            Color b = Mb.Hex(trousers[rng.Next(trousers.Length)]);
            float v = 0.85f + (float)rng.NextDouble() * 0.3f;
            ColA[i] = new Vector4(a.r * v, a.g * v, a.b * v, (float)rng.NextDouble());
            ColB[i] = new Vector4(b.r, b.g, b.b, (float)(rng.NextDouble() * rng.NextDouble()));
        }

        public void Draw()
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }
            Vector3 eye = Rig.Head != null ? Rig.Head.position : Vector3.zero;
            float limit = DistantFrom > 0f ? DistantFrom * DistantFrom : float.MaxValue;
            int passes = DistantFrom > 0f ? 2 : 1;
            for (int step = 0; step < FigureKind.Count * passes; step++)
            {
                int kind = step % FigureKind.Count;
                bool distantPass = step >= FigureKind.Count;
                int n = 0;
                Mesh mesh = null;
                for (int i = 0; i < Count; i++)
                {
                    if (Kind[i] != kind || Hidden[i])
                    {
                        continue;
                    }
                    if (passes == 2 && ((Pos[i] - eye).sqrMagnitude > limit) != distantPass)
                    {
                        continue;
                    }
                    if (mesh == null)
                    {
                        mesh = distantPass ? Figures.GetDistant(kind) : Figures.Get(kind, LowDetail);
                    }
                    float h = Height[i];
                    matrices[n] = Matrix4x4.TRS(Pos[i], Quaternion.Euler(0f, Yaw[i], 0f), new Vector3(h, h, h));
                    bufA[n] = ColA[i];
                    bufB[n] = ColB[i];
                    bufAnim[n] = Anim[i];
                    n++;
                    if (n == 1023)
                    {
                        Flush(mesh, n);
                        n = 0;
                    }
                }
                if (n > 0)
                {
                    Flush(mesh, n);
                }
            }
        }

        void Flush(Mesh mesh, int n)
        {
            block.SetVectorArray(IdA, bufA);
            block.SetVectorArray(IdB, bufB);
            block.SetVectorArray(IdAnim, bufAnim);
            Graphics.DrawMeshInstanced(mesh, 0, Env.Figure, matrices, n, block,
                Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, true, 0, null, LightProbeUsage.Off);
        }
    }
}
