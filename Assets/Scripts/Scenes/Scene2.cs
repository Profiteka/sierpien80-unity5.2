// Scena 2: wieczór 27 sierpnia 1980 r., plac pod bramą nr 2. Przebieg etapów S2-1…S2-5 według 03_SCENY.md.
// Gracz stoi w tłumie (wysokość oczu stała, niezależna od tego, czy naprawdę stoi, czy siedzi).
// W lewej dłoni trzyma paczkę, prawą wskazuje rozmówców.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed partial class Scene2 : IScreen
    {
        const float Eye = 1.65f;
        const float FigureTop = 1.76f;

        sealed class Talker
        {
            public Crowd Crowd;
            public int Index;
            public bool Woman;
            public bool Gate;
            public bool Asked;
            public float BaseYaw;
            public Transform Marker;
            public Renderer Back;
            public Renderer Tail;
        }

        sealed class Sheet
        {
            public Transform T;
            public List<int> Holders;
            public float Start;
        }

        J scene;
        J layout;
        J ui;
        GameObject root;
        Crowd near;
        Crowd farCrowd;
        Crowd workers;
        readonly List<Talker> talkers = new List<Talker>();
        readonly List<Sheet> sheets = new List<Sheet>();
        readonly List<int> sheetPeople = new List<int>();
        Talker gateTalker;
        Talker speaking;
        Material markerMat;
        Material markerHot;
        int brother;
        Vector3 brotherTo;
        bool brotherOn;
        float brotherArrived;
        Transform parcel;
        bool handed;
        bool parcelWithBrother;
        float flight;
        Vector3 flightFrom;
        Quaternion flightFromRot;
        GameObject indicator;

        string stage = "gotowosc";
        float stageTime;
        float readyTime;
        float idle;
        Vector3 spot;
        float spotYaw;
        Vector3 spotGate;
        float spotGateYaw;
        Vector3 spotBars;
        Panel readyPanel;
        Panel hintPanel;
        string hintKey;
        Panel board;
        bool said;
        bool toNext;
        bool markersOn;
        bool gateMarker;
        bool gateAsked;
        bool heard;
        bool canHint;
        bool sheetsOn;
        float sheetTime;
        float[] arms;
        float callEnd = -1f;
        float megTimer;
        Vector3 megPos;
        AudioClip megClip;
        readonly System.Random rnd = new System.Random(27);

        float Rnd(float a, float b)
        {
            return a + (float)rnd.NextDouble() * (b - a);
        }

        public void Enter()
        {
            scene = J.Load("Content/scena2");
            layout = J.Load("Content/scena2-uklad");
            ui = App.UiText["scena2"];
            root = new GameObject("Scena 2");
            Env.Dusk(-28f);
            Hands.SetSleeves(0x4b4338);
            BuildWorld();
            BuildCrowd();
            BuildMarkers();
            BuildSheets();
            BuildParcel();

            J g = layout["gracz"];
            spotGate = new Vector3(g["pod_brama"]["x"].F, 0f, -g["pod_brama"]["z"].F);
            spotGateYaw = g["pod_brama"]["patrzy_w_prawo"].F;
            spotBars = new Vector3(g["przy_kracie"]["x"].F, 0f, -g["przy_kracie"]["z"].F);
            PlaceAt(Vector3.zero, 0f);
            Narrator.PlaceFn = PlaceOnSquare;
            readyPanel = SceneKit.ReadyPanel(ui["gotowosc"], new Vector3(0f, Eye - 0.12f, 1.45f), null);

            J snd = layout["dzwieki"];
            Sfx.Loop("gwar", Sfx.Amplified("Audio/Tlo/gwar-tlumu", 6f), 0.9f, 2f);
            Sfx.Loop("kroki", Sfx.Amplified("Audio/Tlo/kroki-tlumu", 2.5f), 0.8f, 2f);
            megClip = Sfx.Amplified("Audio/Tlo/megafon-bez-slow", 0.65f);
            megPos = new Vector3(snd["megafon_w_tle_skad"]["x"].F, 5f, -snd["megafon_w_tle_skad"]["z"].F);
            megTimer = Rnd(snd["megafon_w_tle_pierwszy_po_s"][0].F, snd["megafon_w_tle_pierwszy_po_s"][1].F);
            // Siatki postaci powstają przy wygaszonym obrazie, nie w pierwszej widocznej klatce.
            Figures.Prewarm();
        }

        public void Exit()
        {
            DestroyPanel(ref readyPanel);
            DestroyPanel(ref hintPanel);
            DestroyPanel(ref board);
            if (parcel != null)
            {
                UnityEngine.Object.Destroy(parcel.gameObject);
            }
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

        void PlaceAt(Vector3 s, float yaw)
        {
            spot = s;
            spotYaw = yaw;
            Rig.Place(null, new Vector3(s.x, Eye, s.z), yaw);
        }

        // ---------- ludzie ----------

        void BuildCrowd()
        {
            J t = layout["tlum"];
            var rng = new System.Random(t["ziarno"].I);
            int total = t["liczba"].I;
            near = new Crowd(total + 16, false);
            near.Shadows = false;
            farCrowd = new Crowd(total + 16, true);
            farCrowd.Shadows = false;
            farCrowd.DistantFrom = 24f;
            var all = new List<Vector3>();
            float women = t["udzial_kobiet"].F;
            Func<bool, int> pick = w => w
                ? (rng.NextDouble() < 0.55 ? FigureKind.Woman : FigureKind.WomanScarf)
                : (rng.NextDouble() < 0.6 ? FigureKind.Man : FigureKind.ManCap);

            J talk = t["rozmowcy"];
            for (int i = 0; i < talk.Count; i++)
            {
                var p = new Vector3(talk[i]["x"].F, 0f, -talk[i]["z"].F);
                bool w = talk[i]["rodzaj"].S == "kobieta";
                int idx = near.Add(p, talk[i]["kierunek"].F, pick(w), rng);
                all.Add(p);
                talkers.Add(new Talker { Crowd = near, Index = idx, Woman = w, BaseYaw = talk[i]["kierunek"].F });
            }

            // Ludzie, przez których ręce przechodzą kartki, stoją dokładnie w punktach dróg kartek.
            J routes = layout["kartki"]["drogi"];
            for (int r = 0; r < routes.Count; r++)
            {
                var holders = new List<int>();
                for (int k = 0; k < routes[r].Count; k++)
                {
                    var p = new Vector3(routes[r][k]["x"].F, 0f, -routes[r][k]["z"].F);
                    int found = -1;
                    for (int j = 0; j < near.Count; j++)
                    {
                        if ((near.Pos[j] - p).sqrMagnitude < 0.09f)
                        {
                            found = j;
                        }
                    }
                    if (found < 0)
                    {
                        float yaw = Mathf.Atan2(-p.x, gateZ + 3f - p.z) * Mathf.Rad2Deg * 0.7f + ((float)rng.NextDouble() - 0.5f) * 30f;
                        found = near.Add(p, yaw, pick(rng.NextDouble() < women), rng);
                        all.Add(p);
                    }
                    holders.Add(found);
                    if (!sheetPeople.Contains(found))
                    {
                        sheetPeople.Add(found);
                    }
                }
                sheets.Add(new Sheet { Holders = holders, Start = r * layout["kartki"]["odstep_startu_s"].Or(1.6f) });
            }

            J area = t["obszar"];
            float x0 = area["x_od"].F;
            float x1 = area["x_do"].F;
            float z0 = -area["z_do"].F;
            float z1 = -area["z_od"].F;
            float spacing = t["odstep"].F;
            float dense = -t["gesto_do_z"].F;
            float halfW = t["polowa_szerokosci"].F;
            J g = layout["gracz"];
            float r0 = g["wolne_miejsce"].F;
            var s1 = new Vector3(g["pod_brama"]["x"].F, 0f, -g["pod_brama"]["z"].F);
            float r1 = g["pod_brama"]["wolne_miejsce"].F;
            var s2 = new Vector3(g["przy_kracie"]["x"].F, 0f, -g["przy_kracie"]["z"].F);
            float r2 = g["przy_kracie"]["wolne_miejsce"].F;
            float corridor = g["przejscie_do_bramy"]["polowa_szerokosci"].F;
            int guard = 0;
            while (all.Count < total && guard++ < 60000)
            {
                var p = new Vector3(Mathf.Lerp(x0, x1, (float)rng.NextDouble()), 0f, Mathf.Lerp(z0, z1, (float)rng.NextDouble()));
                bool isDense = p.z > dense && Mathf.Abs(p.x) < halfW;
                if (!isDense && rng.NextDouble() > 0.3)
                {
                    continue;
                }
                if (p.magnitude < r0 || (p - s1).magnitude < r1 || (p - s2).magnitude < r2)
                {
                    continue;
                }
                if (Mathf.Abs(p.x - 0.2f) < corridor && p.z > -0.5f)
                {
                    continue;
                }
                bool ok = true;
                for (int j = 0; j < all.Count; j++)
                {
                    if ((all[j] - p).sqrMagnitude < spacing * spacing)
                    {
                        ok = false;
                        break;
                    }
                }
                if (!ok)
                {
                    continue;
                }
                all.Add(p);
                float yaw = Mathf.Atan2(-p.x, gateZ + 3f - p.z) * Mathf.Rad2Deg * 0.7f + ((float)rng.NextDouble() - 0.5f) * 44f;
                Crowd c = (p - new Vector3(0.2f, 0f, 2.5f)).magnitude < 6.5f ? near : farCrowd;
                c.Add(p, yaw, pick(rng.NextDouble() < women), rng);
            }

            // Stoczniowcy za bramą i brat, który przyjdzie z głębi stoczni.
            J w2 = layout["stoczniowcy"];
            var wr = new System.Random(w2["ziarno"].I);
            int wn = w2["liczba"].I;
            workers = new Crowd(wn + 4, false);
            workers.Shadows = false;
            J bro = layout["brat"];
            var brotherFrom = new Vector3(bro["od"]["x"].F, 0f, -bro["od"]["z"].F);
            brotherTo = new Vector3(bro["do"]["x"].F, 0f, -bro["do"]["z"].F);
            float lane = bro["wolny_pas"].F;
            J atBars = w2["przy_kracie"];
            for (int i = 0; i < atBars.Count; i++)
            {
                var p = new Vector3(atBars[i]["x"].F, 0f, -atBars[i]["z"].F);
                bool tk = atBars[i]["rozmowca"].Exists && atBars[i]["rozmowca"].Flag;
                int kind = tk ? FigureKind.WorkerWhite : (wr.NextDouble() < 0.5 ? FigureKind.WorkerYellow : FigureKind.ManCap);
                float yaw = 180f + atBars[i]["kierunek"].F;
                int idx = workers.Add(p, yaw, kind, wr);
                all.Add(p);
                if (tk)
                {
                    gateTalker = new Talker { Crowd = workers, Index = idx, Gate = true, BaseYaw = yaw };
                    talkers.Add(gateTalker);
                }
            }
            J wa = w2["obszar"];
            float ws = w2["odstep"].F;
            guard = 0;
            while (workers.Count < wn && guard++ < 4000)
            {
                var p = new Vector3(Mathf.Lerp(wa["x_od"].F, wa["x_do"].F, (float)wr.NextDouble()), 0f, Mathf.Lerp(-wa["z_od"].F, -wa["z_do"].F, (float)wr.NextDouble()));
                if (Mathf.Abs(p.x - brotherTo.x) < lane)
                {
                    continue;
                }
                bool ok = true;
                for (int j = 0; j < workers.Count; j++)
                {
                    if ((workers.Pos[j] - p).sqrMagnitude < ws * ws)
                    {
                        ok = false;
                    }
                }
                if (!ok)
                {
                    continue;
                }
                double k = wr.NextDouble();
                workers.Add(p, 180f + ((float)wr.NextDouble() - 0.5f) * 50f, k < 0.4 ? FigureKind.WorkerYellow : (k < 0.65 ? FigureKind.WorkerWhite : FigureKind.ManCap), wr);
                all.Add(p);
            }
            brother = workers.Add(brotherFrom, 180f, FigureKind.ManCap, wr);
            workers.Hidden[brother] = true;
            workers.Height[brother] = 1.0f;
            workers.ColA[brother] = new Vector4(0.09f, 0.13f, 0.22f, 0.45f);
            workers.ColB[brother] = new Vector4(0.07f, 0.09f, 0.14f, 0.3f);

            BuildContactShadows(all);
        }

        void BuildMarkers()
        {
            markerMat = Env.Unlit(new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b, 0.96f), false, 0, true, 3100);
            markerHot = Env.Unlit(Ui.Accent, false, 0, true, 3100);
            Material dotMat = Env.Unlit(Ui.Ink, false, 0, true, 3101);
            Mesh back = Ui.RoundedRect(0.3f, 0.2f, 0.075f);
            Mesh dot = Ui.RoundedRect(0.036f, 0.036f, 0.018f);
            Mesh tail = Ui.RoundedRect(0.075f, 0.075f, 0.01f);
            for (int i = 0; i < talkers.Count; i++)
            {
                Talker t = talkers[i];
                var go = new GameObject("Dymek");
                go.transform.SetParent(root.transform, false);
                t.Marker = go.transform;
                t.Back = Part(go.transform, back, markerMat, Vector3.zero, 0f);
                t.Tail = Part(go.transform, tail, markerMat, new Vector3(-0.055f, -0.092f, 0f), 45f);
                for (int k = -1; k <= 1; k++)
                {
                    Part(go.transform, dot, dotMat, new Vector3(k * 0.072f, 0f, -0.002f), 0f);
                }
                go.SetActive(false);
            }
        }

        static Renderer Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, float roll)
        {
            var go = new GameObject("Część dymka");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return mr;
        }

        bool MarkerOn(Talker t)
        {
            if (stage != "S2-2" || !markersOn || gateAsked)
            {
                return false;
            }
            return t.Gate ? gateMarker : !t.Asked;
        }

        Vector3 Mouth(Talker t)
        {
            return t.Crowd.Pos[t.Index] + new Vector3(0f, 1.6f * t.Crowd.Height[t.Index], 0f);
        }

        void TickMarkers(Talker hot)
        {
            Vector3 head = Rig.Head.position;
            for (int i = 0; i < talkers.Count; i++)
            {
                Talker t = talkers[i];
                bool on = MarkerOn(t);
                if (t.Marker.gameObject.activeSelf != on)
                {
                    t.Marker.gameObject.SetActive(on);
                }
                if (!on)
                {
                    continue;
                }
                Vector3 pos = t.Crowd.Pos[t.Index] + new Vector3(0f, FigureTop * t.Crowd.Height[t.Index] + 0.3f, 0f);
                float d = Vector3.Distance(head, pos);
                float s = 1f + 0.26f * Mathf.Max(d - 1f, 0f);
                pos.y += 0.1f * (s - 1f);
                t.Marker.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - head));
                t.Marker.localScale = new Vector3(s, s, s);
                Material m = t == hot ? markerHot : markerMat;
                if (t.Back.sharedMaterial != m)
                {
                    t.Back.sharedMaterial = m;
                    t.Tail.sharedMaterial = m;
                }
            }
        }

        /// <summary>Rozmówca wskazany promieniem dłoni (obszar rośnie z odległością, żeby daleką postać trafić równie łatwo).</summary>
        Talker Pointed(HandInput h, out float dist)
        {
            dist = 7f;
            Talker best = null;
            float bestScore = 1e9f;
            J wsk = layout["wskazywanie"];
            float w0 = wsk["szerokosc"].F;
            float wm = wsk["szerokosc_na_metr"].F;
            float top = wsk["wysokosc"].F;
            for (int i = 0; i < talkers.Count; i++)
            {
                Talker t = talkers[i];
                if (!MarkerOn(t))
                {
                    continue;
                }
                Vector3 c = t.Crowd.Pos[t.Index];
                Vector3 n = c - h.AimPos;
                n.y = 0f;
                float dn = n.magnitude;
                if (dn < 0.2f)
                {
                    continue;
                }
                n /= dn;
                float denom = Vector3.Dot(h.AimDir, n);
                if (denom < 0.1f)
                {
                    continue;
                }
                float tt = dn / denom;
                Vector3 p = h.AimPos + h.AimDir * tt;
                float width = w0 + wm * dn + 0.12f;
                float side = Mathf.Abs(Vector3.Dot(p - c, Vector3.Cross(Vector3.up, n)));
                if (side < width * 0.5f && p.y > 0.05f && p.y < top + 0.5f + 0.2f * dn)
                {
                    float score = side / width + tt * 0.02f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = t;
                        dist = tt;
                    }
                }
            }
            return best;
        }

        void Ask(Talker t, HandInput h)
        {
            speaking = t;
            idle = 0f;
            ShowHint(null);
            if (h != null)
            {
                Rig.Pulse(h, 0.35f, 0.04f);
            }
            if (t.Gate)
            {
                gateAsked = true;
                Narrator.Say(scene["teksty"], "N2-03", null, Mouth(t));
                Narrator.Say(scene["teksty"], "N2-04", () =>
                {
                    speaking = null;
                    toNext = true;
                }, Mouth(t), false, layout["wskazywanie"]["przerwa_na_odpowiedz_s"].Or(1.3f));
            }
            else
            {
                t.Asked = true;
                Narrator.Say(scene["teksty"], t.Woman ? "N2-01" : "N2-02", () =>
                {
                    speaking = null;
                    heard = true;
                    gateMarker = true;
                    idle = 0f;
                }, Mouth(t));
            }
        }

        void TickPeople(float dt)
        {
            Vector3 head = Rig.Head.position;
            float time = Time.time;
            for (int i = 0; i < talkers.Count; i++)
            {
                Talker t = talkers[i];
                Vector3 p = t.Crowd.Pos[t.Index];
                bool talks = speaking == t;
                float want = talks || (t.Gate && stage == "S2-2") ? Mathf.Atan2(head.x - p.x, head.z - p.z) * Mathf.Rad2Deg : t.BaseYaw;
                t.Crowd.Yaw[t.Index] = Mathf.MoveTowardsAngle(t.Crowd.Yaw[t.Index], want, dt * 150f);
                Vector4 a = t.Crowd.Anim[t.Index];
                bool gesture = talks && Narrator.CurrentId != null && Narrator.CurrentId.StartsWith("N2");
                a.z = Mathf.MoveTowards(a.z, gesture ? 0.7f + 0.25f * Mathf.Sin(time * 5.5f) : (sheetPeople.Contains(t.Index) && t.Crowd == near ? a.z : 0f), dt * 4f);
                t.Crowd.Anim[t.Index] = a;
            }
        }

        // ---------- kartki ----------

        void BuildSheets()
        {
            J k = layout["kartki"];
            float w = k["wymiary"][0].F;
            float h = k["wymiary"][1].F;
            for (int i = 0; i < sheets.Count; i++)
            {
                var mb = new Mb();
                mb.Mat(L.Paper, 0xe9e3d3);
                mb.Quad(new Vector3(-w * 0.5f, -h * 0.5f, 0f), new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(w * 0.5f, -h * 0.5f, 0f));
                mb.Quad(new Vector3(w * 0.5f, -h * 0.5f, 0.001f), new Vector3(w * 0.5f, h * 0.5f, 0.001f), new Vector3(-w * 0.5f, h * 0.5f, 0.001f), new Vector3(-w * 0.5f, -h * 0.5f, 0.001f));
                GameObject go = mb.ToObject("Kartka", Env.SurfaceClean, root.transform, false);
                go.SetActive(false);
                sheets[i].T = go.transform;
            }
        }

        void HoldPose(int person, out Vector3 pos, out Quaternion rot)
        {
            Vector3 p = near.Pos[person];
            Quaternion yaw = Quaternion.Euler(0f, near.Yaw[person], 0f);
            pos = p + yaw * new Vector3(0.1f, 1.36f * near.Height[person], 0.3f);
            rot = yaw * Quaternion.Euler(-38f, 0f, 0f);
        }

        void TickSheets(float dt)
        {
            if (!sheetsOn)
            {
                return;
            }
            sheetTime += dt;
            J k = layout["kartki"];
            float hold = k["postoj_s"].Or(1.6f);
            float fly = k["przelot_s"].Or(1.2f);
            if (arms == null || arms.Length != near.Count)
            {
                arms = new float[near.Count];
            }
            System.Array.Clear(arms, 0, arms.Length);
            for (int i = 0; i < sheets.Count; i++)
            {
                Sheet s = sheets[i];
                float tt = sheetTime - s.Start;
                if (tt < 0f)
                {
                    continue;
                }
                if (!s.T.gameObject.activeSelf)
                {
                    s.T.gameObject.SetActive(true);
                }
                int n = s.Holders.Count;
                int leg = Mathf.Min((int)(tt / (hold + fly)), n - 1);
                float u = tt - leg * (hold + fly);
                Vector3 a;
                Quaternion ra;
                HoldPose(s.Holders[leg], out a, out ra);
                if (leg >= n - 1 || u < hold)
                {
                    s.T.SetPositionAndRotation(a, ra);
                    arms[s.Holders[leg]] = 1.15f;
                }
                else
                {
                    Vector3 b;
                    Quaternion rb;
                    HoldPose(s.Holders[leg + 1], out b, out rb);
                    float f = Mathf.SmoothStep(0f, 1f, (u - hold) / fly);
                    s.T.SetPositionAndRotation(Vector3.Lerp(a, b, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * 0.08f), Quaternion.Slerp(ra, rb, f));
                    arms[s.Holders[leg]] = Mathf.Max(arms[s.Holders[leg]], 1.3f * (1f - f));
                    arms[s.Holders[leg + 1]] = Mathf.Max(arms[s.Holders[leg + 1]], 1.3f * f);
                }
            }
            for (int i = 0; i < sheetPeople.Count; i++)
            {
                int p = sheetPeople[i];
                Vector4 an = near.Anim[p];
                an.z = Mathf.MoveTowards(an.z, arms[p], dt * 3.5f);
                near.Anim[p] = an;
            }
        }

        // ---------- brat i paczka ----------

        void StartBrother()
        {
            brotherOn = true;
            workers.Hidden[brother] = false;
        }

        void TickBrother(float dt)
        {
            if (!brotherOn)
            {
                return;
            }
            J bro = layout["brat"];
            float speed = bro["predkosc"].Or(1.25f);
            Vector3 p = workers.Pos[brother];
            float left = p.z - brotherTo.z;
            Vector4 a = workers.Anim[brother];
            if (left > 0.005f)
            {
                p.z = Mathf.Max(brotherTo.z, p.z - speed * dt);
                a.x += dt * (2.6f + 2.4f * speed);
                a.y = 1f;
            }
            else
            {
                a.y = Mathf.MoveTowards(a.y, 0f, dt * 5f);
                brotherArrived += dt;
            }
            bool wave = left < bro["macha_od_odleglosci"].Or(2.5f) && brotherArrived < 3f && !handed;
            float right = wave ? 2.45f + 0.3f * Mathf.Sin(Time.time * 9f) : (parcelWithBrother ? 1.05f : 0f);
            a.z = Mathf.MoveTowards(a.z, right, dt * 7f);
            a.w = Mathf.MoveTowards(a.w, parcelWithBrother ? 1.05f : 0f, dt * 5f);
            workers.Pos[brother] = p;
            workers.Anim[brother] = a;
        }

        void BuildParcel()
        {
            J pj = layout["paczka"];
            float px = pj["wymiary"][1].F;
            float py = pj["wymiary"][0].F;
            float pz = pj["wymiary"][2].F;
            var mb = new Mb();
            mb.Mat(L.Paper, 0xb3976a);
            mb.Box(Vector3.zero, new Vector3(px, py, pz), 0.008f);
            mb.Mat(L.Fabric, 0x4a3a28);
            mb.Box(Vector3.zero, new Vector3(px + 0.004f, py + 0.004f, 0.006f));
            mb.Box(Vector3.zero, new Vector3(px + 0.004f, 0.006f, pz + 0.004f));
            parcel = mb.ToObject("Paczka", Env.SurfaceClean, Hands.L.Root, false).transform;
            // W układzie dłoni: wnętrze dłoni jest po stronie −X, palce wskazują +Z.
            parcel.localPosition = new Vector3(-(px * 0.5f + 0.018f), 0f, 0.03f);
            parcel.localRotation = Quaternion.identity;

            // Ramka na kracie: miejsce, w które trzeba wsunąć dłoń z paczką.
            J ind = pj["wskaznik"];
            float t = ind["grubosc"].F;
            float z = gateZ - ind["przed_pretami"].F;
            var fb = new Mb();
            fb.Mat(L.Paint, 0xf2c230, 1.6f);
            fb.BoxMM(new Vector3(ind["x_od"].F, ind["y_do"].F - t, z - t), new Vector3(ind["x_do"].F, ind["y_do"].F, z));
            fb.BoxMM(new Vector3(ind["x_od"].F, ind["y_od"].F, z - t), new Vector3(ind["x_do"].F, ind["y_od"].F + t, z));
            fb.BoxMM(new Vector3(ind["x_od"].F, ind["y_od"].F + t, z - t), new Vector3(ind["x_od"].F + t, ind["y_do"].F - t, z));
            fb.BoxMM(new Vector3(ind["x_do"].F - t, ind["y_od"].F + t, z - t), new Vector3(ind["x_do"].F, ind["y_do"].F - t, z));
            indicator = fb.ToObject("Ramka podania paczki", Env.SurfaceClean, root.transform, false);
            indicator.SetActive(false);
        }

        bool ParcelAtBars()
        {
            if (!parcel.gameObject.activeInHierarchy || workers.Pos[brother].z - brotherTo.z > 1.5f)
            {
                return false;
            }
            J pb = layout["paczka"]["przy_bracie"];
            float reach = Mathf.Max(pb["w_lewo"].F, pb["w_prawo"].F);
            Vector3 front = parcel.TransformPoint(new Vector3(0f, 0f, layout["paczka"]["wymiary"][2].F * 0.5f));
            return front.z >= gateZ - 0.03f && Mathf.Abs(front.x - brotherTo.x) < reach && front.y > pb["y_od"].F && front.y < pb["y_do"].F;
        }

        void HandOver()
        {
            handed = true;
            flight = 0f;
            indicator.SetActive(false);
            ShowHint(null);
            if (!parcel.gameObject.activeInHierarchy)
            {
                // Bez kontrolera w lewej dłoni paczka rusza sprzed gracza.
                parcel.SetParent(root.transform, false);
                parcel.position = Rig.Head.position + Rig.FlatForward() * 0.36f + new Vector3(-0.2f, -0.42f, 0f);
            }
            else
            {
                parcel.SetParent(root.transform, true);
            }
            flightFrom = parcel.position;
            flightFromRot = parcel.rotation;
            Rig.Pulse(Rig.Left, 0.6f, 0.1f);
            if (workers.Pos[brother].z - brotherTo.z > 0.2f)
            {
                StartBrother();
                workers.Pos[brother] = brotherTo;
            }
        }

        void TickParcel(float dt)
        {
            if (!handed)
            {
                Hands.L.Pose(0.12f, 0.05f, 0.09f);
                return;
            }
            if (flight >= 1f)
            {
                return;
            }
            J pj = layout["paczka"];
            flight = Mathf.Min(1f, flight + dt / pj["przelot_s"].Or(0.7f));
            Vector3 to = brotherTo + new Vector3(0f, pj["u_brata"]["wysokosc"].F, -pj["u_brata"]["przed_nim"].F - 0.06f);
            float f = Mathf.SmoothStep(0f, 1f, flight);
            parcel.SetPositionAndRotation(Vector3.Lerp(flightFrom, to, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * 0.05f), Quaternion.Slerp(flightFromRot, Quaternion.Euler(0f, 90f, 0f), f));
            if (flight >= 1f)
            {
                parcelWithBrother = true;
                Narrator.Say(scene["teksty"], "N2-05", null, workers.Pos[brother] + new Vector3(0f, 1.6f, 0f));
                Narrator.Say(scene["teksty"], "L2-06", () => { toNext = true; });
            }
        }

        // ---------- napisy, podpowiedzi, dźwięk ----------

        SubtitlePlace PlaceOnSquare()
        {
            J n = layout["gracz"]["napisy"]["na_placu"];
            return new SubtitlePlace
            {
                Pos = Rig.Head.position + Rig.FlatForward() * n["odleglosc"].Or(1.5f) - Vector3.up * n["ponizej_oczu"].Or(0.42f),
                Width = 0.9f,
                Em = 0.04f,
                Follow = true,
            };
        }

        SubtitlePlace PlaceUnderGate()
        {
            J n = layout["gracz"]["napisy"]["pod_brama"];
            return new SubtitlePlace
            {
                Pos = Rig.Head.position + Rig.FlatForward() * n["odleglosc"].Or(0.9f) - Vector3.up * n["ponizej_oczu"].Or(0.36f),
                Width = 0.56f,
                Em = 0.025f,
                Follow = true,
            };
        }

        SubtitlePlace PlaceAtBars()
        {
            // Przy kracie napis stoi na płaszczyźnie prętów, po prawej stronie brata.
            return new SubtitlePlace
            {
                Pos = new Vector3(spotBars.x + 0.62f, Eye - 0.36f, gateZ - 0.06f),
                Width = 0.5f,
                Em = 0.021f,
                OnTop = true,
            };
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
            J h = ui["podpowiedzi"][key];
            bool close = stage == "S2-4";
            float em = close ? 0.02f : 0.03f;
            hintPanel = new Panel(close ? 0.46f : 0.62f, close, 0.025f);
            hintPanel.Text(h["tytul"].S, em * 1.3f, Ui.Accent, Ui.Bold);
            hintPanel.Gap(em * 0.25f);
            hintPanel.Text(h["opis"].S, em, Ui.Cream);
            hintPanel.Finish();
            Vector3 head = Rig.Head.position;
            if (close)
            {
                hintPanel.Face(new Vector3(spotBars.x - 0.78f, Eye - 0.2f, gateZ - 0.06f), head);
            }
            else
            {
                Vector3 dir = Quaternion.Euler(0f, -30f, 0f) * Rig.FlatForward();
                hintPanel.Face(head + dir * 1.25f - Vector3.up * 0.15f, head);
            }
        }

        void TickAmbient(float dt)
        {
            Vector3 head = Rig.Head.position;
            for (int i = 0; i < glows.Count; i++)
            {
                Vector3 d = glows[i].position - head;
                if (d.sqrMagnitude > 0.01f)
                {
                    glows[i].rotation = Quaternion.LookRotation(d);
                }
            }
            // Odległy megafon bez słów: nigdy w etapie wywołania i tylko w ciszy między wypowiedziami.
            megTimer -= dt;
            J snd = layout["dzwieki"];
            if (megTimer <= 0f && stage != "S2-3" && stage != "gotowosc" && !Narrator.Busy && Narrator.Silence >= snd["megafon_w_tle_po_ciszy_s"].Or(1.5f))
            {
                Sfx.Shot(megClip, megPos, 1f);
                megTimer = Rnd(snd["megafon_w_tle_co_s"][0].F, snd["megafon_w_tle_co_s"][1].F);
            }
        }

        // ---------- przebieg etapów ----------

        void GoStage(string next, Vector3 where, float yaw, Action atBlack)
        {
            stage = "przejscie";
            ShowHint(null);
            App.I.FadeThrough(() =>
            {
                PlaceAt(where, yaw);
                stage = next;
                stageTime = 0f;
                idle = 0f;
                said = false;
                toNext = false;
                if (atBlack != null)
                {
                    atBlack();
                }
            });
        }

        public void Tick(float dt)
        {
            stageTime += dt;
            if (Rig.Recentered)
            {
                Rig.Place(null, new Vector3(spot.x, Eye, spot.z), spotYaw);
            }
            TickPeople(dt);
            TickSheets(dt);
            TickBrother(dt);
            TickParcel(dt);
            TickAmbient(dt);
            Talker hot = null;
            float after = scene["pomoc"]["podpowiedz_po_s"].Or(15f);
            float repeat = scene["pomoc"]["powtorka_lektora_po_s"].Or(15f);

            switch (stage)
            {
                case "gotowosc":
                    readyTime += dt;
                    if (!App.I.Fading && (readyTime > SceneKit.ReadyTimeout || (readyTime > 0.8f && (Rig.Left.TriggerDown || Rig.Right.TriggerDown))))
                    {
                        // Wysokość oczu ustawiana jest na nowo w chwili startu: gracz stoi w tłumie, także gdy naprawdę siedzi.
                        GoStage("S2-1", Vector3.zero, 0f, () => { DestroyPanel(ref readyPanel); });
                    }
                    break;

                case "S2-1":
                    if (!said && stageTime > 1.2f)
                    {
                        said = true;
                        Narrator.Say(scene["teksty"], "L2-01");
                        Narrator.Say(scene["teksty"], "L2-02", () => { toNext = true; });
                    }
                    if (toNext && !Narrator.Busy)
                    {
                        GoStage("S2-2", Vector3.zero, 0f, () =>
                        {
                            Narrator.Say(scene["teksty"], "L2-03", () => { markersOn = true; }, null, false, 0.5f);
                        });
                    }
                    break;

                case "S2-2":
                {
                    if (markersOn && !gateAsked && !App.I.Fading)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            HandInput h = i == 0 ? Rig.Right : Rig.Left;
                            if (!h.Tracked)
                            {
                                continue;
                            }
                            float dist;
                            Talker t = Pointed(h, out dist);
                            if (i == 0 || t != null || !Rig.Right.Tracked)
                            {
                                Ui.ShowBeam(h, dist);
                            }
                            if (t != null)
                            {
                                hot = t;
                                if (h.TriggerDown && !Narrator.Busy)
                                {
                                    Ask(t, h);
                                    break;
                                }
                            }
                        }
                    }
                    if (markersOn && !gateAsked && !Narrator.Busy)
                    {
                        idle += dt;
                        if (idle > after && hintKey == null)
                        {
                            ShowHint(heard ? "do_bramy" : "pytaj");
                        }
                        if (idle > after + repeat)
                        {
                            Narrator.Say(scene["teksty"], "L2-03");
                            idle = after;
                        }
                    }
                    if (!gateMarker && stageTime > 30f)
                    {
                        gateMarker = true;
                    }
                    if (stageTime > 75f && !gateAsked && !Narrator.Busy && gateTalker != null)
                    {
                        // Pomoc sceny: stoczniowiec przy bramie odzywa się sam.
                        gateMarker = true;
                        Ask(gateTalker, null);
                    }
                    if (toNext && !Narrator.Busy)
                    {
                        GoStage("S2-3", spotGate, spotGateYaw, () => { Narrator.PlaceFn = PlaceUnderGate; });
                    }
                    break;
                }

                case "S2-3":
                    if (!said && stageTime > 3f)
                    {
                        said = true;
                        Narrator.Say(scene["teksty"], "M2-01", () => { callEnd = stageTime; }, hornPos, true);
                        Narrator.Say(scene["teksty"], "L2-04", () => { toNext = true; }, null, false, 0.6f);
                    }
                    if (!sheetsOn && Narrator.CurrentId == "L2-04")
                    {
                        sheetsOn = true;
                    }
                    if (!brotherOn && callEnd >= 0f && stageTime > callEnd + 8f)
                    {
                        StartBrother();
                    }
                    if (toNext && !Narrator.Busy)
                    {
                        GoStage("S2-4", spotBars, 0f, () =>
                        {
                            Narrator.PlaceFn = PlaceAtBars;
                            if (!brotherOn)
                            {
                                StartBrother();
                            }
                            Vector3 p = workers.Pos[brother];
                            p.z = Mathf.Min(p.z, brotherTo.z + 2.4f);
                            workers.Pos[brother] = p;
                        });
                    }
                    break;

                case "S2-4":
                    if (!said && stageTime > 2.4f)
                    {
                        said = true;
                        indicator.SetActive(true);
                        Narrator.Say(scene["teksty"], "L2-05", () =>
                        {
                            canHint = true;
                            idle = 0f;
                        });
                    }
                    if (!handed)
                    {
                        if (said && ParcelAtBars())
                        {
                            HandOver();
                        }
                        else if (stageTime > 45f && !Narrator.Busy)
                        {
                            // Pomoc sceny: paczka trafia do brata sama.
                            HandOver();
                        }
                        else if (canHint && !Narrator.Busy)
                        {
                            idle += dt;
                            if (idle > after && hintKey == null)
                            {
                                ShowHint("paczka");
                            }
                            if (idle > after + repeat)
                            {
                                Narrator.Say(scene["teksty"], "L2-05");
                                idle = after;
                            }
                        }
                    }
                    if (toNext && !Narrator.Busy)
                    {
                        GoStage("S2-5", Vector3.zero, 0f, () =>
                        {
                            Narrator.PlaceFn = PlaceOnSquare;
                            // Ostatni napis lektora znika przy wygaszonym obrazie, zanim pojawi się plansza końcowa.
                            Narrator.Clear();
                            board = SceneKit.EndBoard(scene, ui["pomiar"].S,
                                () => App.I.Go(() => new Scene2()),
                                () => App.I.Go(() => new StartScreen()));
                            J pl = layout["gracz"]["plansza"];
                            float y = Mathf.Max(Eye - pl["ponizej_oczu"].Or(0.05f), pl["najnizej"].Or(0.3f) + board.Height * 0.5f);
                            board.Face(new Vector3(0f, y, pl["odleglosc"].Or(1.6f)), Rig.Head.position);
                        });
                    }
                    break;

                case "S2-5":
                    if (board != null && !App.I.Fading)
                    {
                        board.Tick();
                    }
                    break;
            }

            TickMarkers(hot);
            near.Draw();
            farCrowd.Draw();
            workers.Draw();
        }
    }
}
