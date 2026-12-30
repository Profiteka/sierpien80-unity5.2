// Modele dłoni zamiast kontrolerów. Palce zginają się według spustu i chwytu; scena może
// przejąć dłoń (zaciśnięcie na gałce dźwigni, trzymanie paczki).
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed class HandModel
    {
        public readonly Transform Root;
        public readonly bool Right;
        readonly Transform[][] joints = new Transform[5][];   // kciuk, wskazujący, środkowy, serdeczny, mały
        readonly float[] curl = { 0.3f, 0.25f, 0.4f, 0.4f, 0.4f };
        readonly float[] target = { 0.3f, 0.25f, 0.4f, 0.4f, 0.4f };
        readonly GameObject sleeve;
        readonly MeshFilter sleeveFilter;

        /// <summary>Gdy ustawione, dłoń stoi w tym miejscu zamiast przy kontrolerze (do końca klatki).</summary>
        public bool Held;
        public Vector3 HeldPos;
        public Quaternion HeldRot;

        static readonly float[] KnuckleY = { 0f, 0.031f, 0.0095f, -0.012f, -0.0325f };
        static readonly float[] Splay = { 0f, -5f, -1f, 3f, 8f };
        static readonly float[][] Lengths =
        {
            new[] { 0.036f, 0.03f, 0.027f },
            new[] { 0.042f, 0.025f, 0.022f },
            new[] { 0.046f, 0.029f, 0.023f },
            new[] { 0.042f, 0.027f, 0.022f },
            new[] { 0.033f, 0.02f, 0.02f },
        };
        static readonly float[] Radius = { 0.0118f, 0.0095f, 0.0098f, 0.0092f, 0.0082f };

        public HandModel(bool right)
        {
            Right = right;
            var go = new GameObject(right ? "Dłoń prawa" : "Dłoń lewa");
            Object.DontDestroyOnLoad(go);
            Root = go.transform;
            Root.localScale = new Vector3(right ? 1f : -1f, 1f, 1f);
            Color skin = Mb.Hex(0xd9a98a);
            Color nail = Mb.Hex(0xe8c4b4);

            // Śródręcze: powłoka o eliptycznych przekrojach, od nadgarstka do kostek.
            var mb = new Mb();
            mb.Mat(L.Skin, skin);
            var rings = new List<Vector3[]>();
            float[] zs = { -0.058f, -0.05f, -0.03f, -0.005f, 0.025f, 0.043f, 0.05f };
            float[] wx = { 0.008f, 0.0155f, 0.0165f, 0.0155f, 0.014f, 0.0125f, 0.006f };
            float[] wy = { 0.014f, 0.027f, 0.034f, 0.041f, 0.044f, 0.043f, 0.036f };
            for (int i = 0; i < zs.Length; i++)
            {
                var ring = new Vector3[14];
                for (int k = 0; k < 14; k++)
                {
                    float th = (float)k / 14 * Mathf.PI * 2f;
                    float cs = Mathf.Cos(th);
                    float sn = Mathf.Sin(th);
                    float sq = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.75f);
                    ring[k] = new Vector3(cs * wx[i], sq * wy[i] - 0.0005f, zs[i]);
                }
                rings.Add(ring);
            }
            mb.Loft(rings, true, true, true);
            // Kłąb kciuka i poduszka dłoni po stronie wewnętrznej.
            mb.Sphere(new Vector3(-0.008f, 0.024f, -0.022f), new Vector3(0.013f, 0.02f, 0.03f), 10, 6);
            mb.Sphere(new Vector3(-0.007f, -0.024f, -0.018f), new Vector3(0.011f, 0.016f, 0.03f), 10, 6);
            mb.ToObject("Śródręcze", Env.SurfaceClean, Root);

            for (int f = 0; f < 5; f++)
            {
                joints[f] = new Transform[3];
                Transform parent = Root;
                for (int j = 0; j < 3; j++)
                {
                    var jg = new GameObject("Palec" + f + "-" + j);
                    Transform jt = jg.transform;
                    jt.SetParent(parent, false);
                    if (j == 0)
                    {
                        if (f == 0)
                        {
                            Vector3 z = new Vector3(-0.3f, 0.62f, 0.72f).normalized;
                            Vector3 flex = new Vector3(-0.75f, -0.55f, 0.1f);
                            Vector3 x = (flex - z * Vector3.Dot(flex, z)).normalized;
                            Vector3 y = Vector3.Cross(z, x);
                            jt.localPosition = new Vector3(-0.004f, 0.03f, -0.034f);
                            jt.localRotation = Quaternion.LookRotation(z, y);
                        }
                        else
                        {
                            jt.localPosition = new Vector3(0.0015f, KnuckleY[f], 0.046f);
                            jt.localRotation = Quaternion.Euler(Splay[f], 0f, 0f);
                        }
                    }
                    else
                    {
                        jt.localPosition = new Vector3(0f, 0f, Lengths[f][j - 1]);
                    }
                    joints[f][j] = jt;
                    float len = Lengths[f][j];
                    float r0 = Radius[f] * (1f - j * 0.09f);
                    float r1 = Radius[f] * (1f - (j + 1) * 0.09f);
                    mb.Clear();
                    mb.Mat(L.Skin, skin);
                    mb.Capsule(Vector3.zero, new Vector3(0f, 0f, len), r0, r1, 10, 3);
                    if (j == 2)
                    {
                        mb.Mat(L.Smooth, nail);
                        float side = f == 0 ? -1f : 1f;
                        mb.Sphere(new Vector3(side * r1 * 0.72f, 0f, len * 0.62f), new Vector3(r1 * 0.45f, r1 * 0.8f, len * 0.33f), 8, 4);
                    }
                    var part = mb.ToObject("Człon", Env.SurfaceClean, jt);
                    parent = jt;
                }
            }

            sleeve = new GameObject("Rękaw");
            sleeve.transform.SetParent(Root, false);
            sleeveFilter = sleeve.AddComponent<MeshFilter>();
            var mr = sleeve.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Env.SurfaceClean;
            SetSleeve(0x4a5a6b);
            Apply();
        }

        /// <summary>Barwa rękawa (kurtka robocza w scenie 1, płaszcz w scenie 2).</summary>
        public void SetSleeve(int rgb)
        {
            var mb = new Mb();
            mb.Mat(L.Skin, Mb.Hex(0xd9a98a));
            mb.Capsule(new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, -0.1f), 0.024f, 0.026f, 12, 2);
            mb.Mat(L.Fabric, rgb);
            mb.Revolve(new Vector3(0f, 0f, -0.075f), Vector3.back,
                new[] { 0f, 0.004f, 0.012f, 0.03f, 0.1f, 0.22f, 0.3f },
                new[] { 0.026f, 0.034f, 0.037f, 0.036f, 0.04f, 0.048f, 0.05f }, 14, true, false, true);
            sleeveFilter.sharedMesh = mb.ToMesh("Rękaw");
        }

        /// <summary>Zgięcie palców: kciuk, wskazujący, pozostałe (0 otwarta dłoń, 1 pięść).</summary>
        public void Pose(float thumb, float index, float others)
        {
            target[0] = thumb;
            target[1] = index;
            target[2] = others;
            target[3] = others;
            target[4] = Mathf.Min(1f, others * 1.05f);
        }

        // Kąty zgięcia stawów (otwarta dłoń i pięść) trzymane na stałe, żeby ruch palców nie zużywał pamięci w każdej klatce.
        static readonly float[] ThumbOpen = { 4f, 8f, 6f };
        static readonly float[] ThumbFist = { 34f, 38f, 46f };
        static readonly float[] FingerOpen = { 10f, 14f, 9f };
        static readonly float[] FingerFist = { 78f, 96f, 58f };

        void Apply()
        {
            for (int f = 0; f < 5; f++)
            {
                float c = curl[f];
                for (int j = 0; j < 3; j++)
                {
                    Transform t = joints[f][j];
                    if (f == 0)
                    {
                        float a = Mathf.Lerp(ThumbOpen[j], ThumbFist[j], c);
                        Quaternion flex = Quaternion.Euler(0f, a, 0f);
                        if (j == 0)
                        {
                            Vector3 z = new Vector3(-0.3f, 0.62f, 0.72f).normalized;
                            Vector3 fl = new Vector3(-0.75f, -0.55f, 0.1f);
                            Vector3 x = (fl - z * Vector3.Dot(fl, z)).normalized;
                            Vector3 y = Vector3.Cross(z, x);
                            t.localRotation = Quaternion.LookRotation(z, y) * flex;
                        }
                        else
                        {
                            t.localRotation = flex;
                        }
                    }
                    else
                    {
                        float a = Mathf.Lerp(FingerOpen[j], FingerFist[j], c);
                        Quaternion flex = Quaternion.Euler(0f, -a, 0f);
                        t.localRotation = j == 0 ? Quaternion.Euler(Splay[f], 0f, 0f) * flex : flex;
                    }
                }
            }
        }

        public void Tick(HandInput input, float dt)
        {
            bool visible = input.Tracked || Held;
            if (Root.gameObject.activeSelf != visible)
            {
                Root.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                return;
            }
            float k = 1f - Mathf.Exp(-dt * 18f);
            bool changed = false;
            for (int i = 0; i < 5; i++)
            {
                float n = Mathf.Lerp(curl[i], target[i], k);
                if (Mathf.Abs(n - curl[i]) > 0.0005f)
                {
                    changed = true;
                }
                curl[i] = n;
            }
            if (changed)
            {
                Apply();
            }
            if (Held)
            {
                Root.SetPositionAndRotation(HeldPos, HeldRot);
            }
            else
            {
                Quaternion rot = input.Rot * Quaternion.Euler(-8f, 0f, Right ? 24f : -24f);
                Vector3 pos = input.GripPos + rot * new Vector3(Right ? 0.022f : -0.022f, 0f, -0.012f);
                Root.SetPositionAndRotation(pos, rot);
            }
            wasHeld = Held;
            Held = false;
        }

        bool wasHeld;

        /// <summary>Tuż przed rysowaniem: dłoń dostaje najświeższe położenie kontrolera.</summary>
        public void Late(HandInput input)
        {
            if (wasHeld || !input.Tracked || !Root.gameObject.activeSelf)
            {
                return;
            }
            Quaternion rot = input.Rot * Quaternion.Euler(-8f, 0f, Right ? 24f : -24f);
            Vector3 pos = input.GripPos + rot * new Vector3(Right ? 0.022f : -0.022f, 0f, -0.012f);
            Root.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Obrót dłoni wynikający z kontrolera (bez przejęcia przez scenę).</summary>
        public Quaternion FreeRotation(HandInput input)
        {
            return input.Rot * Quaternion.Euler(-8f, 0f, Right ? 24f : -24f);
        }

        /// <summary>Stawia dłoń tak, żeby jej wnętrze obejmowało kulę o podanym środku i promieniu.</summary>
        public void HoldBall(Vector3 centre, float radius, Quaternion rot)
        {
            Held = true;
            HeldRot = rot;
            HeldPos = centre + rot * new Vector3((Right ? 1f : -1f) * (radius + 0.013f), 0f, -0.012f);
        }
    }

    public static class Hands
    {
        public static HandModel L;
        public static HandModel R;

        public static void Init()
        {
            L = new HandModel(false);
            R = new HandModel(true);
        }

        public static void SetSleeves(int rgb)
        {
            L.SetSleeve(rgb);
            R.SetSleeve(rgb);
        }

        /// <summary>Domyślna poza: dłoń na kontrolerze, palce według spustu i chwytu.</summary>
        public static void DefaultPose(HandModel m, HandInput i)
        {
            m.Pose(0.3f + 0.3f * Mathf.Max(i.Grip, i.Trigger), 0.2f + 0.65f * i.Trigger, 0.42f + 0.5f * i.Grip);
        }

        public static void Tick(float dt)
        {
            L.Tick(Rig.Left, dt);
            R.Tick(Rig.Right, dt);
        }
    }
}
