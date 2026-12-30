// Scena 1: świt 14 sierpnia 1980 r., kabina żurawia. Przebieg etapów S1-1…S1-5 według 03_SCENY.md.
// Gracz siedzi w kabinie (wysokość oczu stała na starcie), dłońmi chwyta gałki trzech dźwigni.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed partial class Scene1 : IScreen
    {
        const float FloorY = 31.2f;
        const float SeatedEye = 1.2f;
        const float KnobRadius = 0.028f;

        J scene;
        J layout;
        J peopleData;
        J ui;
        GameObject root;
        GameObject trailObject;
        Vector3 otherCraneTop;
        Transform craneTop;
        Transform cabin;
        Transform consoles;
        Transform boom;
        Transform rope;
        Transform luffRope;
        Transform hookBlock;
        Transform load;
        GameObject slings;

        // Stan żurawia.
        float slew;
        float reach;
        float hook;
        float vSlew;
        float vReach;
        float vHook;
        float slewMaxSpeed;
        float slewAccel;
        float slewBrake;
        float reachMin;
        float reachMax;
        float reachSpeed;
        float reachAccel;
        float hookMin;
        float hookMax;
        float hookSpeed;
        float hookAccel;
        bool placed;
        float settle;
        float settleFrom;
        bool assist;
        bool watch;

        sealed class Lever
        {
            public string Key;
            public Transform Pivot;
            public Transform Stick;
            public int Mode;            // 0 obrót (w bok), 1 wysięg (przód–tył), 2 hak (góra–dół)
            public float Length;
            public float Angle;
            public float Value;
            public HandModel Hand;
            public HandInput Input;
            public float UsedTime;
            public Panel Label;
        }

        readonly Lever[] levers = new Lever[3];

        // Etapy.
        string stage = "gotowosc";
        float stageTime;
        float readyTime;
        float idleTime;
        int helpLevel;
        Panel readyPanel;
        Panel learnPanel;
        Label learnProgress;
        Panel hintPanel;
        string hintKey;
        Panel board;
        float noteTime;
        float learnDone = -1f;
        bool sirenStarted;
        bool s13Spoken;
        float workLevel = 1f;
        float nextClang;
        float sirenAt = -1f;
        float line7At = -1f;
        System.Random rng = new System.Random(14);

        public void Enter()
        {
            scene = J.Load("Content/scena1");
            layout = J.Load("Content/scena1-uklad");
            peopleData = J.Load("Content/scena1-ludzie");
            ui = App.UiText["scena1"];
            root = new GameObject("Scena 1");
            Env.Dawn(72f, WaterLevel, layout["otoczenie"]["nabrzeze_po_prawej"].Or(170f));
            Hands.SetSleeves(0x47566a);

            J z = layout["zuraw"];
            slewMaxSpeed = z["obrot"]["predkosc"].F;
            slewAccel = z["obrot"]["przyspieszenie"].F;
            slewBrake = z["obrot"]["hamowanie"].F;
            reachMin = z["wysieg"]["min"].F;
            reachMax = z["wysieg"]["max"].F;
            reachSpeed = z["wysieg"]["predkosc"].F;
            reachAccel = z["wysieg"]["przyspieszenie"].F;
            hookMin = z["hak"]["min"].F;
            hookMax = z["hak"]["max"].F;
            hookSpeed = z["hak"]["predkosc"].F;
            hookAccel = z["hak"]["przyspieszenie"].F;
            slew = z["start"]["obrot"].F;
            reach = z["start"]["wysieg"].F;
            hook = z["start"]["hak"].F;

            BuildWorld();
            BuildCrane();
            BuildCabin();
            BuildPeople();
            UpdateCrane(0f);

            Rig.Place(cabin, new Vector3(0f, SeatedEye, 0f), 0f);
            Narrator.PlaceFn = () => new SubtitlePlace { Pos = cabin.TransformPoint(new Vector3(0f, 0.8f, 1.2f)), Parent = cabin, Width = 0.9f, Em = 0.036f };
            readyPanel = SceneKit.ReadyPanel(ui["gotowosc"], cabin.TransformPoint(new Vector3(0f, 1.12f, 1.15f)), cabin);

            Sfx.Loop("pomruk", Sfx.WorkHum(), 0.5f, 2f);

            // Dźwięki i siatki postaci potrzebne dopiero w trakcie sceny powstają już teraz, przy wygaszonym obrazie.
            // Inaczej ich przygotowanie zatrzymałoby obraz na chwilę w momencie syreny i wyjścia ludzi.
            Sfx.Amplified("Audio/Tlo/gwar-tlumu", 6f);
            Sfx.Amplified("Audio/Tlo/kroki-tlumu", 2.5f);
            Sfx.Siren(7f);
            Sfx.Grind();
            for (int i = 0; i < 3; i++)
            {
                Sfx.Clang(i);
            }
            Figures.Prewarm();
        }

        public void Exit()
        {
            Rig.Root.SetParent(null, false);
            DestroyPanel(ref readyPanel);
            DestroyPanel(ref learnPanel);
            DestroyPanel(ref hintPanel);
            DestroyPanel(ref board);
            UnityEngine.Object.Destroy(root);
        }

        static void DestroyPanel(ref Panel p)
        {
            if (p != null)
            {
                p.Destroy();
                p = null;
            }
        }

        // ---------- budowa żurawia i kabiny ----------

        static Transform UnitRope(Transform parent, Material mat, float radius)
        {
            var mb = new Mb();
            mb.Mat(L.Steel, 0x2a2927);
            mb.Cyl(Vector3.zero, Vector3.forward, radius, radius, 6, false);
            return mb.ToObject("Lina", mat, parent, true).transform;
        }

        void BuildCrane()
        {
            craneTop = new GameObject("Żuraw: część obrotowa").transform;
            craneTop.SetParent(root.transform, false);
            var mb = new Mb();
            CraneTop(mb, FloorY, 0x71805f, false);
            mb.ToObject("Maszynownia", Env.Surface, craneTop, true);

            boom = new GameObject("Wysięgnik").transform;
            boom.SetParent(craneTop, false);
            boom.localPosition = new Vector3(0f, FloorY + 0.9f, 1.1f);
            mb = new Mb();
            Boom(mb, 44f, 0x71805f);
            mb.ToObject("Kratownica", Env.Surface, boom, true);

            rope = UnitRope(root.transform, Env.SurfaceClean, 0.03f);
            luffRope = UnitRope(craneTop, Env.SurfaceClean, 0.035f);

            hookBlock = new GameObject("Zblocze").transform;
            hookBlock.SetParent(root.transform, false);
            mb = new Mb();
            mb.Mat(L.Paint, 0xd0a020);
            mb.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 1.1f, 0.5f), 0.12f);
            mb.Mat(L.Steel, 0x3b3a37);
            mb.Cyl(new Vector3(0f, -0.35f, 0f), new Vector3(0f, -0.9f, 0f), 0.09f, 0.09f, 8, true);
            mb.Revolve(new Vector3(0f, -1.05f, 0f), Vector3.forward, new[] { -0.06f, 0f, 0.06f }, new[] { 0.2f, 0.26f, 0.2f }, 12, true, true, true);
            mb.ToObject("Hak", Env.Surface, hookBlock, true);

            load = new GameObject("Sekcja kadłuba").transform;
            load.SetParent(root.transform, false);
            float w = layout["ladunek"]["szerokosc"].F;
            float len = layout["ladunek"]["dlugosc"].F;
            float h = layout["ladunek"]["wysokosc"].F;
            mb = new Mb();
            Section(mb, w, len, h, 0x8a4632);
            mb.ToObject("Sekcja", Env.Surface, load, true);
            mb = new Mb();
            mb.Mat(L.Steel, 0x2c2b29);
            Vector3 apex = new Vector3(0f, h + 3f, 0f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    mb.Cyl(new Vector3(sx * (w * 0.5f - 0.6f), h + 0.2f, sz * (len * 0.5f - 0.6f)), apex, 0.03f, 0.03f, 5, false);
                }
            }
            slings = mb.ToObject("Zawiesia", Env.SurfaceClean, load, true);
        }

        void BuildCabin()
        {
            cabin = new GameObject("Kabina").transform;
            cabin.SetParent(craneTop, false);
            cabin.localPosition = new Vector3(-1.75f, FloorY, 3.6f);
            var mb = new Mb();
            int wall = 0x8d9a80;
            int frame = 0x5d6a58;
            const float HalfW = 0.85f;
            const float Front = 1.3f;
            const float Back = -0.9f;
            const float Top = 2.2f;

            // Podłoga: z tyłu blacha ryflowana i mata, z przodu okno dolne w stalowej ramie.
            mb.Mat(L.Steel, 0x55534e);
            mb.BoxMM(new Vector3(-HalfW, -0.06f, Back), new Vector3(HalfW, 0f, 0.45f));
            mb.BoxMM(new Vector3(-HalfW, -0.06f, 0.45f), new Vector3(-0.58f, 0f, Front));
            mb.BoxMM(new Vector3(0.58f, -0.06f, 0.45f), new Vector3(HalfW, 0f, Front));
            mb.Mat(L.Asphalt, 0x2c2b2a);
            mb.BoxMM(new Vector3(-0.42f, 0f, -0.75f), new Vector3(0.42f, 0.012f, 0.4f), 0.004f);
            mb.Mat(L.Paint, frame);
            mb.BoxMM(new Vector3(-0.6f, -0.05f, 0.43f), new Vector3(0.6f, 0.02f, 0.47f), 0.008f);
            mb.BoxMM(new Vector3(-0.6f, -0.05f, 0.86f), new Vector3(0.6f, 0.012f, 0.885f), 0.006f);

            // Ściany boczne i tylna: dół z blachy, wyżej okna w ramach.
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Mat(L.Paint, wall);
                mb.BoxMM(new Vector3(s * HalfW, 0f, Back), new Vector3(s * (HalfW + 0.04f), 0.75f, Front));
                mb.Mat(L.Paint, frame);
                mb.BoxMM(new Vector3(s * (HalfW - 0.01f), 0.73f, Back), new Vector3(s * (HalfW + 0.05f), 0.79f, Front), 0.012f);
                mb.BoxMM(new Vector3(s * (HalfW - 0.01f), 0.75f, 0.18f), new Vector3(s * (HalfW + 0.05f), Top, 0.23f), 0.012f);
                // Słupki narożne.
                mb.BoxMM(new Vector3(s * (HalfW - 0.02f), 0f, Front - 0.03f), new Vector3(s * (HalfW + 0.05f), Top, Front + 0.04f), 0.015f);
                mb.BoxMM(new Vector3(s * (HalfW - 0.02f), 0f, Back - 0.04f), new Vector3(s * (HalfW + 0.05f), Top, Back + 0.03f), 0.015f);
            }
            mb.Mat(L.Paint, wall);
            mb.BoxMM(new Vector3(-HalfW, 0f, Back - 0.04f), new Vector3(HalfW, Top, Back));
            mb.Mat(L.Paint, frame);
            mb.BoxMM(new Vector3(-0.4f, 0.02f, Back), new Vector3(0.38f, 1.95f, Back + 0.025f), 0.01f);
            mb.Mat(L.Smooth, 0x1d262b);
            mb.BoxMM(new Vector3(-0.25f, 1.25f, Back + 0.02f), new Vector3(0.23f, 1.8f, Back + 0.035f), 0.006f);
            // Dach i belka nad szybą z zegarami (bez czytelnych napisów).
            mb.Mat(L.Paint, 0xb9b59f);
            mb.BoxMM(new Vector3(-HalfW - 0.05f, Top, Back - 0.05f), new Vector3(HalfW + 0.05f, Top + 0.06f, Front + 0.05f));
            mb.Mat(L.Paint, frame);
            mb.BoxMM(new Vector3(-HalfW, 2.06f, Front - 0.03f), new Vector3(HalfW, Top, Front + 0.04f), 0.012f);
            mb.BoxMM(new Vector3(-HalfW, 0.44f, Front - 0.02f), new Vector3(HalfW, 0.5f, Front + 0.04f), 0.012f);
            mb.BoxMM(new Vector3(-HalfW, -0.05f, Front - 0.02f), new Vector3(HalfW, 0.03f, Front + 0.04f), 0.012f);
            mb.Mat(L.Paint, 0x4a4f48);
            mb.BoxMM(new Vector3(-0.5f, 1.9f, 1.02f), new Vector3(0.5f, 2.06f, 1.24f), 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.36f + i * 0.24f;
                mb.Mat(L.Smooth, 0xd8d0b8);
                mb.Cyl(new Vector3(x, 1.975f, 1.015f), new Vector3(x, 1.975f, 1.02f), 0.055f, 0.055f, 16, true);
                mb.Mat(L.Smooth, 0x1a1a1a);
                mb.Push(new Vector3(x, 1.975f, 1.012f), Quaternion.Euler(0f, 0f, -50f + i * 37f));
                mb.Box(new Vector3(0f, 0.018f, 0f), new Vector3(0.006f, 0.042f, 0.004f));
                mb.Pop();
            }
            // Lampa sufitowa, kable, wieszak z kurtką, gaśnica, termos i kubek na półce.
            mb.Mat(L.Smooth, 0xe8dfc0, 0.35f);
            mb.Sphere(new Vector3(0f, 2.17f, 0.2f), new Vector3(0.09f, 0.04f, 0.09f), 12, 5);
            mb.Mat(L.Smooth, 0x1c1c1c);
            mb.Tube(new List<Vector3> { new Vector3(0.6f, 2.18f, 1.0f), new Vector3(0.75f, 2.16f, 0.4f), new Vector3(0.8f, 2.17f, -0.5f), new Vector3(0.8f, 1.5f, -0.86f) }, 0.008f, 5);
            mb.Mat(L.Fabric, 0x3f4a5a);
            mb.Sphere(new Vector3(-0.62f, 1.45f, -0.83f), new Vector3(0.16f, 0.36f, 0.06f), 10, 6);
            mb.Mat(L.Steel, 0x8a8478);
            mb.Cyl(new Vector3(-0.62f, 1.82f, -0.9f), new Vector3(-0.62f, 1.82f, -0.82f), 0.012f, 0.012f, 6, true);
            mb.Mat(L.Paint, 0xa0281f);
            mb.Capsule(new Vector3(-0.78f, 0.22f, -0.7f), new Vector3(-0.78f, 0.6f, -0.7f), 0.06f, 0.06f, 12, 3);
            mb.Mat(L.Wood, 0x7a654a);
            mb.BoxMM(new Vector3(0.55f, 0.74f, -0.88f), new Vector3(0.84f, 0.77f, -0.55f), 0.008f);
            mb.Mat(L.Paint, 0x3d6a4c);
            mb.Revolve(new Vector3(0.7f, 0.77f, -0.72f), Vector3.up, new[] { 0f, 0.01f, 0.2f, 0.23f, 0.27f, 0.28f }, new[] { 0.038f, 0.04f, 0.04f, 0.03f, 0.03f, 0.0f }, 14, true, true, false);
            mb.Mat(L.Smooth, 0xd8d4c4);
            mb.Revolve(new Vector3(0.62f, 0.77f, -0.62f), Vector3.up, new[] { 0f, 0.005f, 0.08f, 0.085f }, new[] { 0.03f, 0.034f, 0.036f, 0.033f }, 12, true, true, false);

            // Fotel operatora.
            mb.Mat(L.Steel, 0x3a3936);
            mb.Cyl(new Vector3(0f, 0f, -0.14f), new Vector3(0f, 0.42f, -0.14f), 0.05f, 0.04f, 10, true);
            mb.Cyl(new Vector3(0f, 0f, -0.14f), new Vector3(0f, 0.03f, -0.14f), 0.2f, 0.2f, 14, true);
            mb.Mat(L.Fabric, 0x5a4636);
            mb.Box(new Vector3(0f, 0.47f, -0.12f), new Vector3(0.5f, 0.1f, 0.48f), 0.04f);
            mb.Box(new Vector3(0f, 0.86f, -0.4f), new Vector3(0.46f, 0.72f, 0.1f), 0.045f);
            mb.GroundAo(0, cabin.position.y, 0.5f, 0.3f);
            mb.ToObject("Wnętrze kabiny", Env.Surface, cabin, true);

            // Szyby: brudne, z zaciekami.
            var glass = new Mb();
            glass.Mat(L.Smooth, Color.white);
            glass.Quad(new Vector3(-HalfW, 0.5f, Front), new Vector3(HalfW, 0.5f, Front), new Vector3(HalfW, 2.06f, Front), new Vector3(-HalfW, 2.06f, Front));
            glass.Quad(new Vector3(-HalfW, 0.03f, Front), new Vector3(HalfW, 0.03f, Front), new Vector3(HalfW, 0.44f, Front), new Vector3(-HalfW, 0.44f, Front));
            glass.Quad(new Vector3(-0.58f, -0.03f, 0.47f), new Vector3(0.58f, -0.03f, 0.47f), new Vector3(0.58f, -0.03f, Front), new Vector3(-0.58f, -0.03f, Front));
            for (int s = -1; s <= 1; s += 2)
            {
                glass.Quad(new Vector3(s * HalfW, 0.79f, Back), new Vector3(s * HalfW, 0.79f, Front), new Vector3(s * HalfW, Top, Front), new Vector3(s * HalfW, Top, Back));
            }
            glass.ToObject("Szyby", Env.Glass, cabin, false);

            // Pulpity z dźwigniami: osobny obiekt, bo staje tam, gdzie gracz trzyma dłonie.
            consoles = new GameObject("Pulpity").transform;
            consoles.SetParent(cabin, false);
            consoles.localPosition = new Vector3(0f, 0.61f, 0.33f);
            mb = new Mb();
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Mat(L.Paint, 0x6f7a68);
                mb.BoxMM(new Vector3(s * 0.31f - 0.1f, -0.75f, -0.13f), new Vector3(s * 0.31f + 0.1f, -0.02f, 0.13f), 0.02f);
                mb.Mat(L.Paint, 0x3c403a);
                mb.BoxMM(new Vector3(s * 0.31f - 0.11f, -0.02f, -0.14f), new Vector3(s * 0.31f + 0.11f, 0f, 0.14f), 0.006f);
                mb.Mat(L.Fabric, 0x1c1c1c);
                mb.Revolve(new Vector3(s * 0.31f, 0f, 0f), Vector3.up, new[] { 0f, 0.012f, 0.03f, 0.045f }, new[] { 0.05f, 0.046f, 0.03f, 0.014f }, 14, true, false, false);
                // Lampki kontrolne i przełączniki bez opisów.
                for (int k = 0; k < 3; k++)
                {
                    mb.Mat(L.Smooth, k == 0 ? 0x9a2a20 : (k == 1 ? 0x2a7a3a : 0xc8a030), 0.3f);
                    mb.Sphere(new Vector3(s * 0.31f - 0.06f + k * 0.06f, 0.004f, 0.105f), new Vector3(0.011f, 0.008f, 0.011f), 8, 4);
                }
            }
            // Pulpit haka po prawej, z dźwignią skierowaną do operatora.
            mb.Mat(L.Paint, 0x6f7a68);
            mb.BoxMM(new Vector3(0.44f, -0.75f, 0.2f), new Vector3(0.62f, 0.32f, 0.36f), 0.02f);
            mb.Mat(L.Fabric, 0x1c1c1c);
            mb.Revolve(new Vector3(0.53f, 0.19f, 0.2f), Vector3.back, new[] { 0f, 0.012f, 0.03f, 0.045f }, new[] { 0.05f, 0.046f, 0.03f, 0.014f }, 14, true, false, false);
            mb.ToObject("Pulpity", Env.Surface, consoles, true);

            J names = ui["dzwignie"];
            levers[0] = MakeLever("obrot", 0, new Vector3(-0.31f, 0f, 0f), 0.17f, names["obrot"], new Vector3(-0.31f, 0.02f, 0.2f));
            levers[1] = MakeLever("wysieg", 1, new Vector3(0.31f, 0f, 0f), 0.17f, names["wysieg"], new Vector3(0.31f, 0.02f, 0.2f));
            levers[2] = MakeLever("hak", 2, new Vector3(0.53f, 0.19f, 0.19f), 0.2f, names["hak"], new Vector3(0.53f, 0.36f, 0.3f));
        }

        Lever MakeLever(string key, int mode, Vector3 pivot, float length, J text, Vector3 labelPos)
        {
            var lv = new Lever();
            lv.Key = key;
            lv.Mode = mode;
            lv.Length = length;
            lv.Pivot = new GameObject("Dźwignia " + key).transform;
            lv.Pivot.SetParent(consoles, false);
            lv.Pivot.localPosition = pivot;
            var mb = new Mb();
            mb.Mat(L.Steel, 0x9a968c);
            mb.Cyl(Vector3.zero, new Vector3(0f, length - 0.02f, 0f), 0.008f, 0.007f, 10, false);
            mb.Mat(L.Smooth, 0xe0b020);
            mb.Sphere(new Vector3(0f, length, 0f), new Vector3(KnobRadius, KnobRadius, KnobRadius), 16, 10);
            lv.Stick = mb.ToObject("Drążek", Env.SurfaceClean, lv.Pivot, true).transform;

            var p = new Panel(0.2f, false, 0.012f);
            p.Text(text["nazwa"].S, 0.017f, Ui.Accent, Ui.Bold);
            J lines = text["opis"];
            for (int i = 0; i < lines.Count; i++)
            {
                p.Text(lines[i].S, 0.0115f, Ui.Cream);
            }
            p.Finish();
            p.Root.SetParent(consoles, false);
            p.Root.localPosition = labelPos;
            p.Root.localRotation = Quaternion.Euler(55f, 0f, 0f);
            lv.Label = p;
            return lv;
        }

        Vector3 Knob(Lever lv)
        {
            return lv.Stick.TransformPoint(new Vector3(0f, lv.Length, 0f));
        }

        // ---------- dźwignie ----------

        void TickLevers(float dt, bool enabled)
        {
            for (int hi = 0; hi < 2; hi++)
            {
                HandInput input = hi == 0 ? Rig.Left : Rig.Right;
                HandModel model = hi == 0 ? Hands.L : Hands.R;
                Lever held = null;
                for (int i = 0; i < 3; i++)
                {
                    if (levers[i].Input == input)
                    {
                        held = levers[i];
                    }
                }
                if (held == null && enabled && input.Tracked && input.GrabDown)
                {
                    float best = 0.16f;
                    for (int i = 0; i < 3; i++)
                    {
                        float d = Vector3.Distance(input.GripPos, Knob(levers[i]));
                        if (levers[i].Input == null && d < best)
                        {
                            best = d;
                            held = levers[i];
                        }
                    }
                    if (held != null)
                    {
                        held.Input = input;
                        held.Hand = model;
                        Rig.Pulse(input, 0.4f, 0.03f);
                    }
                }
                if (held != null)
                {
                    bool keep = enabled && input.Tracked && input.GrabHeld && Vector3.Distance(input.GripPos, held.Pivot.position) < 0.45f + held.Length;
                    if (!keep)
                    {
                        held.Input = null;
                        held.Hand = null;
                        continue;
                    }
                    Vector3 local = consoles.InverseTransformPoint(input.GripPos) - held.Pivot.localPosition;
                    float a;
                    if (held.Mode == 0)
                    {
                        a = Mathf.Atan2(local.x, Mathf.Max(local.y, 0.02f)) * Mathf.Rad2Deg;
                    }
                    else if (held.Mode == 1)
                    {
                        a = Mathf.Atan2(local.z, Mathf.Max(local.y, 0.02f)) * Mathf.Rad2Deg;
                    }
                    else
                    {
                        a = Mathf.Atan2(local.y, Mathf.Max(-local.z, 0.02f)) * Mathf.Rad2Deg;
                    }
                    float before = held.Value;
                    held.Angle = Mathf.Clamp(a, -30f, 30f);
                    if (before == 0f && Mathf.Abs(held.Angle) / 30f > 0.08f)
                    {
                        Rig.Pulse(input, 0.25f, 0.02f);
                    }
                    model.Pose(0.65f, 0.86f, 0.9f);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                Lever lv = levers[i];
                if (lv.Input == null)
                {
                    lv.Angle = Mathf.MoveTowards(lv.Angle, 0f, dt * 200f);
                }
                float n = Mathf.Abs(lv.Angle) / 30f;
                lv.Value = n <= 0.08f ? 0f : Mathf.Sign(lv.Angle) * (n - 0.08f) / 0.92f;
                float r = lv.Angle * Mathf.Deg2Rad;
                Vector3 dir = lv.Mode == 0 ? new Vector3(Mathf.Sin(r), Mathf.Cos(r), 0f)
                    : (lv.Mode == 1 ? new Vector3(0f, Mathf.Cos(r), Mathf.Sin(r)) : new Vector3(0f, Mathf.Sin(r), -Mathf.Cos(r)));
                lv.Stick.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                if (lv.Input != null)
                {
                    lv.Hand.HoldBall(Knob(lv), KnobRadius, lv.Hand.FreeRotation(lv.Input));
                    if (Mathf.Abs(lv.Value) > 0.3f)
                    {
                        lv.UsedTime += dt;
                    }
                }
            }
        }

        // ---------- ruch żurawia ----------

        Vector3 LoadTarget()
        {
            Vector3 t = TargetPos();
            t.y = SupportTop;
            return t;
        }

        void UpdateCrane(float dt)
        {
            float inSlew = levers[0] != null ? levers[0].Value : 0f;
            float inReach = levers[1] != null ? levers[1].Value : 0f;
            float inHook = levers[2] != null ? levers[2].Value : 0f;
            float targetSlew = layout["ladunek"]["cel"]["kierunek"].F;
            float targetReach = layout["ladunek"]["cel"]["odleglosc"].F;
            if (watch)
            {
                // Etap S1-4: żuraw stoi zwrócony w stronę drogi do bramy.
                inSlew = Mathf.Clamp((10f - slew) / 6f, -1f, 1f);
                inReach = Mathf.Clamp((36f - reach) / 2f, -1f, 1f);
                inHook = Mathf.Clamp((hookMax - hook) / 2f, -1f, 1f);
            }
            else if (assist && !placed)
            {
                // Pomoc sceny po limicie czasu: żuraw sam donosi sekcję nad ramę.
                inSlew = Mathf.Clamp((targetSlew - slew) / 5f, -1f, 1f);
                inReach = Mathf.Clamp((targetReach - reach) / 1.5f, -1f, 1f);
                bool over = Mathf.Abs(targetSlew - slew) < 1.2f && Mathf.Abs(targetReach - reach) < 0.5f;
                inHook = over ? -1f : Mathf.Clamp((8f - hook) / 2f, -1f, 1f);
            }
            if (placed && !watch)
            {
                inSlew = 0f;
                inReach = 0f;
                inHook = 0f;
            }
            float ws = inSlew * slewMaxSpeed;
            vSlew = Mathf.MoveTowards(vSlew, ws, dt * (Mathf.Abs(ws) > Mathf.Abs(vSlew) ? slewAccel : slewBrake));
            vReach = Mathf.MoveTowards(vReach, inReach * reachSpeed, dt * reachAccel);
            vHook = Mathf.MoveTowards(vHook, inHook * hookSpeed, dt * hookAccel);
            slew += vSlew * dt;
            reach += vReach * dt;
            hook += vHook * dt;
            if (slew < -75f || slew > 75f)
            {
                slew = Mathf.Clamp(slew, -75f, 75f);
                vSlew = 0f;
            }
            if (reach < reachMin || reach > reachMax)
            {
                reach = Mathf.Clamp(reach, reachMin, reachMax);
                vReach = 0f;
            }
            float lowest = hookMin;
            if (hook < lowest || hook > hookMax)
            {
                hook = Mathf.Clamp(hook, lowest, hookMax);
                vHook = 0f;
            }

            craneTop.localRotation = Quaternion.Euler(0f, slew, 0f);
            float phi = Mathf.Acos(Mathf.Clamp((reach - 1.1f) / 44f, 0f, 1f));
            boom.localRotation = Quaternion.Euler(-phi * Mathf.Rad2Deg, 0f, 0f);
            Vector3 tipLocal = new Vector3(0f, FloorY + 0.9f + Mathf.Sin(phi) * 44f, 1.1f + Mathf.Cos(phi) * 44f);
            Vector3 tip = craneTop.TransformPoint(tipLocal);
            Vector3 mast = new Vector3(0f, FloorY + 13.5f, -2.6f);
            luffRope.localPosition = mast;
            luffRope.localRotation = Quaternion.LookRotation(tipLocal - mast);
            luffRope.localScale = new Vector3(1f, 1f, (tipLocal - mast).magnitude);

            float h = layout["ladunek"]["wysokosc"].F;
            Vector3 hang = new Vector3(tip.x, 0f, tip.z);
            float hookY;
            if (!placed)
            {
                load.position = new Vector3(hang.x, hook, hang.z);
                load.rotation = Quaternion.Euler(0f, slew, 0f);
                hookY = hook + h + 3f + 1.05f;
            }
            else
            {
                // Po odłożeniu: sekcja siada na podporach, zawiesia zdjęte, hak idzie w górę razem z liną.
                Vector3 lp = load.position;
                load.position = new Vector3(lp.x, Mathf.Lerp(settleFrom, SupportTop, Mathf.SmoothStep(0f, 1f, settle * 2.5f)), lp.z);
                hookY = Mathf.Max(hook + h + 3f + 1.05f, SupportTop + h + 1.5f + settle * 4f);
            }
            hookBlock.position = new Vector3(hang.x, hookY, hang.z);
            hookBlock.rotation = Quaternion.Euler(0f, slew, 0f);
            Vector3 ropeTop = tip;
            Vector3 ropeBottom = hookBlock.position + new Vector3(0f, 0.7f, 0f);
            rope.position = ropeBottom;
            rope.rotation = Quaternion.LookRotation(ropeTop - ropeBottom);
            rope.localScale = new Vector3(1f, 1f, (ropeTop - ropeBottom).magnitude);
        }

        float LoadError(out float dSlew, out float dReach)
        {
            float targetSlew = layout["ladunek"]["cel"]["kierunek"].F;
            float targetReach = layout["ladunek"]["cel"]["odleglosc"].F;
            dSlew = targetSlew - slew;
            dReach = targetReach - reach;
            Vector3 t = TargetPos();
            Vector3 p = load.position;
            return new Vector2(t.x - p.x, t.z - p.z).magnitude;
        }

        void CheckPlaced(float dt)
        {
            if (placed)
            {
                settle = Mathf.MoveTowards(settle, 1f, dt * 0.7f);
                return;
            }
            float ds;
            float dr;
            float err = LoadError(out ds, out dr);
            float tol = layout["ladunek"]["tolerancja_polozenia"].Or(1.5f);
            bool still = Mathf.Abs(vSlew) < 0.25f && Mathf.Abs(vReach) < 0.12f && Mathf.Abs(vHook) < 0.15f;
            bool released = assist || (levers[0].Value == 0f && levers[1].Value == 0f && levers[2].Value == 0f);
            if (err <= tol && hook <= SupportTop + 1.6f && still && released)
            {
                placed = true;
                settleFrom = hook;
                slings.SetActive(false);
                Sfx.Shot(Sfx.Clang(2), load.position, 0.9f, 0.6f);
                Rig.Pulse(Rig.Left, 0.7f, 0.12f);
                Rig.Pulse(Rig.Right, 0.7f, 0.12f);
                ShowHint(null);
                hintPanel = new Panel(0.56f, false, 0.03f);
                hintPanel.Text(ui["odlozono"].S, 0.036f, Ui.Accent, Ui.Bold);
                hintPanel.Finish();
                PlaceHint();
                noteTime = 2.5f;
            }
        }

        // ---------- podpowiedzi ----------

        void PlaceHint()
        {
            hintPanel.Root.SetParent(cabin, false);
            // Wysokość dobrana tak, żeby dolna krawędź planszy nie zachodziła na napisy lektora.
            hintPanel.Root.localPosition = new Vector3(-0.42f, 1.06f, 1.12f);
            hintPanel.Root.localRotation = Quaternion.Euler(8f, -20f, 0f);
        }

        void ShowHint(string key)
        {
            if (key == hintKey)
            {
                return;
            }
            hintKey = key;
            DestroyPanel(ref hintPanel);
            if (key == null)
            {
                return;
            }
            J h = ui["pomoc"][key];
            hintPanel = SceneKit.Hint(h["tytul"].S, h["opis"].S, 0.56f);
            PlaceHint();
        }

        string DirectionHint()
        {
            float ds;
            float dr;
            float err = LoadError(out ds, out dr);
            float tol = layout["ladunek"]["tolerancja_polozenia"].Or(1.5f);
            if (Mathf.Abs(ds) > 2.2f)
            {
                return ds > 0f ? "obrot_w_prawo" : "obrot_w_lewo";
            }
            if (Mathf.Abs(dr) > 0.9f)
            {
                return dr > 0f ? "wysieg_od_siebie" : "wysieg_do_siebie";
            }
            if (err <= tol && hook > SupportTop + 1.6f)
            {
                return "hak_w_dol";
            }
            if (err <= tol)
            {
                return "stop";
            }
            return ds > 0f ? "obrot_w_prawo" : "obrot_w_lewo";
        }

        // ---------- przebieg etapów ----------

        void SetStage(string s)
        {
            stage = s;
            stageTime = 0f;
            idleTime = 0f;
            helpLevel = 0;
        }

        void StartScene()
        {
            DestroyPanel(ref readyPanel);
            // Pulpity stają tam, gdzie gracz trzyma dłonie (w rozsądnych granicach wokół fotela).
            Vector3 l = cabin.InverseTransformPoint(Rig.Left.GripPos);
            Vector3 r = cabin.InverseTransformPoint(Rig.Right.GripPos);
            Vector3 eye = cabin.InverseTransformPoint(Rig.Head.position);
            float y = eye.y - 0.42f;
            float z = eye.z + 0.36f;
            if (Rig.Left.Tracked && Rig.Right.Tracked)
            {
                y = Mathf.Clamp((l.y + r.y) * 0.5f, eye.y - 0.62f, eye.y - 0.24f);
                z = Mathf.Clamp((l.z + r.z) * 0.5f, eye.z + 0.24f, eye.z + 0.52f);
            }
            consoles.localPosition = new Vector3(eye.x, y - 0.17f, z);

            SetStage("S1-1");
            Narrator.Say(scene["teksty"], "L1-01");
            J n = ui["nauka"];
            learnPanel = new Panel(0.56f, false, 0.03f);
            learnPanel.Text(n["tytul"].S, 0.036f, Ui.Accent, Ui.Bold);
            learnPanel.Gap(0.008f);
            learnPanel.Text(n["jak"].S, 0.027f, Ui.Cream);
            learnPanel.Gap(0.012f);
            learnProgress = learnPanel.Text(n["postep"].S.Replace("{ile}", "0"), 0.03f, Ui.Cream, Ui.Bold);
            learnPanel.Finish();
            learnPanel.Root.SetParent(cabin, false);
            learnPanel.Root.localPosition = new Vector3(-0.42f, 1.06f, 1.12f);
            learnPanel.Root.localRotation = Quaternion.Euler(8f, -20f, 0f);
        }

        public void Tick(float dt)
        {
            stageTime += dt;
            if (Rig.Recentered)
            {
                // Po ponownym wyśrodkowaniu gogli gracz wraca na fotel, na tę samą wysokość.
                Rig.Place(cabin, new Vector3(0f, SeatedEye, 0f), 0f);
            }
            bool play = stage == "S1-1" || stage == "S1-2" || stage == "S1-3";
            TickLevers(dt, play && !watch);
            UpdateCrane(dt);
            TickPeople(dt);
            TickSound(dt);

            switch (stage)
            {
                case "gotowosc":
                    readyTime += dt;
                    if (!App.I.Fading && (readyTime > SceneKit.ReadyTimeout || (readyTime > 0.8f && (Rig.Left.TriggerDown || Rig.Right.TriggerDown))))
                    {
                        // Gracz potwierdził, że siedzi wygodnie: przez wygaszenie trafia dokładnie na fotel.
                        SetStage("start");
                        App.I.FadeThrough(() =>
                        {
                            Rig.Place(cabin, new Vector3(0f, SeatedEye, 0f), 0f);
                            StartScene();
                        });
                    }
                    break;

                case "S1-1":
                {
                    int used = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        if (levers[i].UsedTime > 0.35f)
                        {
                            used++;
                        }
                    }
                    if (learnProgress != null)
                    {
                        string want = used == 3 ? ui["nauka"]["gotowe"].S : ui["nauka"]["postep"].S.Replace("{ile}", used.ToString());
                        if (learnProgressText != want)
                        {
                            learnProgressText = want;
                            learnProgress.Set(want, 0.5f);
                        }
                    }
                    if (used == 3 && learnDone < 0f)
                    {
                        learnDone = stageTime;
                    }
                    bool enough = (learnDone >= 0f && stageTime - learnDone > 1.5f) || stageTime > 40f;
                    if (enough && !Narrator.Busy)
                    {
                        DestroyPanel(ref learnPanel);
                        learnProgress = null;
                        App.I.FadeThrough(() => { });
                        SetStage("S1-2");
                        Narrator.Say(scene["teksty"], "L1-02", null, null, false, 0.6f);
                    }
                    break;
                }

                case "S1-2":
                {
                    CheckPlaced(dt);
                    if (!placed)
                    {
                        TickHelp(dt, "L1-02");
                    }
                    float half = (layout["ladunek"]["start"]["kierunek"].F + layout["ladunek"]["cel"]["kierunek"].F) * 0.5f;
                    if ((slew >= half || stageTime > 60f || placed) && !Narrator.Busy)
                    {
                        // Przejście S1-2 → S1-3 bez wygaszenia: stocznia staje na oczach gracza.
                        SetStage("S1-3");
                        StopWork();
                    }
                    break;
                }

                case "S1-3":
                {
                    CheckPlaced(dt);
                    workLevel = Mathf.MoveTowards(workLevel, 0f, dt / 9f);
                    if (!s13Spoken && stageTime > 3f)
                    {
                        s13Spoken = true;
                        Narrator.Say(scene["teksty"], "L1-03", () => { sirenAt = stageTime; });
                    }
                    if (sirenAt >= 0f && !sirenStarted)
                    {
                        sirenStarted = true;
                        Sfx.Shot(Sfx.Siren(7f), otherCraneTop, 1f);
                        Narrator.Say(scene["teksty"], "L1-04", null, null, false, 3.6f);
                        Narrator.Say(scene["teksty"], "L1-05");
                    }
                    bool spoken = sirenStarted && !Narrator.Busy;
                    if (spoken && !placed)
                    {
                        TickHelp(dt, "L1-05");
                    }
                    if (stageTime > 75f && !placed)
                    {
                        assist = true;
                    }
                    if (placed)
                    {
                        noteTime -= dt;
                        if (noteTime <= 0f && spoken)
                        {
                            SetStage("S1-4-przejscie");
                            App.I.FadeThrough(() =>
                            {
                                DestroyPanel(ref hintPanel);
                                hintKey = null;
                                trailObject.SetActive(false);
                                watch = true;
                                slew = 10f;
                                reach = 36f;
                                hook = hookMax;
                                vSlew = 0f;
                                vReach = 0f;
                                vHook = 0f;
                                settle = 1f;
                                StartMarch();
                                SetStage("S1-4");
                            });
                        }
                    }
                    break;
                }

                case "S1-4":
                    if (line7At < 0f && stageTime > 3f)
                    {
                        line7At = 0f;
                        Narrator.Say(scene["teksty"], "L1-06");
                        Narrator.Say(scene["teksty"], "L1-07", () => { line7At = 1f; }, null, false, 12f);
                    }
                    if (line7At >= 1f && !Narrator.Busy)
                    {
                        SetStage("S1-5-przejscie");
                        App.I.FadeThrough(() =>
                        {
                            SetStage("S1-5");
                            // Ostatni napis lektora znika przy wygaszonym obrazie, zanim pojawi się plansza końcowa.
                            Narrator.Clear();
                            board = SceneKit.EndBoard(scene, ui["pomiar"].S,
                                () => App.I.Go(() => new Scene1()),
                                () => App.I.Go(() => new Scene2()));
                            board.Root.SetParent(cabin, false);
                            board.Root.localPosition = new Vector3(0f, SeatedEye - 0.1f, 1.62f);
                            board.Root.localRotation = Quaternion.identity;
                        });
                    }
                    break;

                case "S1-5":
                    if (board != null && !App.I.Fading)
                    {
                        board.Tick();
                    }
                    break;
            }
        }

        string learnProgressText;

        /// <summary>Podpowiedź po 15 s bez postępu, po kolejnych 15 s powtórka lektora.</summary>
        void TickHelp(float dt, string repeatLine)
        {
            bool moving = Mathf.Abs(vSlew) > 0.5f || Mathf.Abs(vReach) > 0.2f || Mathf.Abs(vHook) > 0.3f;
            idleTime = moving ? 0f : idleTime + dt;
            float after = scene["pomoc"]["podpowiedz_po_s"].Or(15f);
            float repeat = scene["pomoc"]["powtorka_lektora_po_s"].Or(15f);
            if (moving && helpLevel > 0 && stageTime > 4f)
            {
                // Podpowiedź kierunku zostaje i zmienia się razem z położeniem sekcji.
                ShowHint(DirectionHint());
            }
            if (idleTime > after && helpLevel == 0)
            {
                helpLevel = 1;
                ShowHint(DirectionHint());
            }
            if (idleTime > after + repeat && helpLevel == 1 && !Narrator.Busy)
            {
                helpLevel = 2;
                Narrator.Say(scene["teksty"], repeatLine);
                idleTime = after;
                helpLevel = 1;
                stageHelpRepeats++;
            }
            if (helpLevel > 0 && hintKey != null && !placed)
            {
                ShowHint(DirectionHint());
            }
        }

        int stageHelpRepeats;

        void TickSound(float dt)
        {
            Sfx.LoopVolume("pomruk", 0.15f + 0.4f * workLevel, 1f);
            if (workLevel > 0.02f)
            {
                nextClang -= dt;
                if (nextClang <= 0f)
                {
                    nextClang = 0.5f + (float)rng.NextDouble() * 2.2f / Mathf.Max(workLevel, 0.2f);
                    J sites = peopleData["praca"]["miejsca"];
                    J s = sites[rng.Next(sites.Count)];
                    Vector3 p = new Vector3(s["x"].F, 1f, -s["z"].F);
                    if (rng.NextDouble() < 0.75)
                    {
                        Sfx.Shot(Sfx.Clang(rng.Next(3)), p, 0.75f * workLevel, 0.85f + (float)rng.NextDouble() * 0.3f);
                    }
                    else
                    {
                        Sfx.Shot(Sfx.Grind(), p, 0.6f * workLevel, 0.9f + (float)rng.NextDouble() * 0.2f);
                    }
                }
            }
        }
    }
}
