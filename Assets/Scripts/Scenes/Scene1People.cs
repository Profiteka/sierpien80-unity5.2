// Scena 1, ludzie: praca (S1-1, S1-2), zbieranie się w grupach (S1-3), pochód i tłum na placu (S1-4).
// Dane z Content/scena1-ludzie.json (układ webowy: −Z wskazuje bramę, więc współrzędna Z zmienia tu znak).
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public sealed partial class Scene1
    {
        const int StWork = 0;
        const int StLoop = 1;
        const int StWait = 2;
        const int StToGroup = 3;
        const int StInGroup = 4;
        const int StToRoad = 5;
        const int StMarch = 6;
        const int StFree = 7;
        const int StSignal = 8;
        const int StSpawn = 9;

        sealed class Group
        {
            public Vector3 Centre;
            public int Taken;
            public readonly List<Vector3> Path = new List<Vector3>();
        }

        sealed class Source
        {
            public Vector3 Pos;
            public Vector2 Spread;
            public float Every;
            public float Timer;
            public readonly List<Vector3> Path = new List<Vector3>();
        }

        static readonly List<Vector3> NoPath = new List<Vector3>();

        Crowd people;
        Crowd farCrowd;
        int[] pState;
        float[] pTimer;
        Vector3[] pFrom;
        Vector3[] pTo;
        Group[] pGroup;
        List<Vector3>[] pPath;
        int[] pStep;
        float[] pLane;
        float[] pSpeed;
        readonly Dictionary<string, Group> groups = new Dictionary<string, Group>();
        readonly List<Source> sources = new List<Source>();
        readonly Stack<int> freeSlots = new Stack<int>();
        bool stopped;
        bool marching;
        float marchTime;
        float marchEnd = 203f;
        int gathered;
        int marchers;
        bool crowdSound;
        readonly System.Random prng = new System.Random(1408);

        float Rnd(float a, float b)
        {
            return a + (float)prng.NextDouble() * (b - a);
        }

        static Vector3 P2(J pair)
        {
            return new Vector3(pair[0].F, 0f, -pair[1].F);
        }

        int WorkerKind()
        {
            double r = prng.NextDouble();
            return r < 0.45 ? FigureKind.WorkerYellow : (r < 0.7 ? FigureKind.WorkerWhite : (r < 0.9 ? FigureKind.ManCap : FigureKind.Man));
        }

        int Spawn(Vector3 pos, float yaw, int kind, int state)
        {
            int i;
            if (freeSlots.Count > 0)
            {
                i = freeSlots.Pop();
                people.Pos[i] = pos;
                people.Yaw[i] = yaw;
                people.Kind[i] = kind;
                people.Dress(i, prng);
                people.Anim[i] = new Vector4(Rnd(0f, 6.28f), 0f, 0f, 0f);
            }
            else if (people.Count < people.Capacity)
            {
                i = people.Add(pos, yaw, kind, prng);
            }
            else
            {
                return -1;
            }
            people.Hidden[i] = false;
            pState[i] = state;
            pTimer[i] = 0f;
            pGroup[i] = null;
            pPath[i] = NoPath;
            pStep[i] = 0;
            pLane[i] = (prng.Next(7) - 3) * 1.3f + Rnd(-0.3f, 0.3f);
            pSpeed[i] = 1.25f + Rnd(-0.1f, 0.1f);
            return i;
        }

        Vector3 Seat(Group g)
        {
            int k = g.Taken++;
            float r = 0.6f * Mathf.Sqrt(k + 0.6f);
            float a = k * 2.39996f;
            return g.Centre + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }

        void BuildPeople()
        {
            int cap = (int)peopleData["limit_postaci"].Or(520f);
            people = new Crowd(cap, true);
            people.DistantFrom = 55f;
            pState = new int[cap];
            pTimer = new float[cap];
            pFrom = new Vector3[cap];
            pTo = new Vector3[cap];
            pGroup = new Group[cap];
            pPath = new List<Vector3>[cap];
            pStep = new int[cap];
            pLane = new float[cap];
            pSpeed = new float[cap];

            J gs = peopleData["grupy"]["miejsca"];
            for (int i = 0; i < gs.Count; i++)
            {
                var g = new Group { Centre = new Vector3(gs[i]["x"].F, 0f, -gs[i]["z"].F) };
                J path = gs[i]["do_pochodu"];
                for (int k = 0; k < path.Count; k++)
                {
                    g.Path.Add(P2(path[k]));
                }
                groups[gs[i]["id"].S] = g;
            }

            J sites = peopleData["praca"]["miejsca"];
            for (int s = 0; s < sites.Count; s++)
            {
                Vector3 c = new Vector3(sites[s]["x"].F, 0f, -sites[s]["z"].F);
                Vector3 look = P2(sites[s]["patrzy_na"]);
                float r = sites[s]["promien"].F;
                int n = sites[s]["ile"].I;
                for (int k = 0; k < n; k++)
                {
                    float a = (k + Rnd(0f, 0.6f)) / n * Mathf.PI * 2f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * Rnd(0.55f, 1f);
                    Vector3 d = look - p;
                    int i = Spawn(p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Rnd(-12f, 12f), WorkerKind(), StWork);
                    pGroup[i] = groups[sites[s]["grupa"].S];
                }
            }
            J walks = peopleData["praca"]["spacery"];
            for (int s = 0; s < walks.Count; s++)
            {
                Vector3 a = P2(walks[s]["od"]);
                Vector3 b = P2(walks[s]["do"]);
                int n = walks[s]["ile"].I;
                for (int k = 0; k < n; k++)
                {
                    Vector3 side = new Vector3(0f, 0f, (k - (n - 1) * 0.5f) * 0.8f);
                    int i = Spawn(Vector3.Lerp(a, b, Rnd(0.1f, 0.9f)) + side, 0f, WorkerKind(), StLoop);
                    pFrom[i] = a + side;
                    pTo[i] = b + side;
                    pGroup[i] = groups[walks[s]["grupa"].S];
                }
            }

            // Sygnalista stoi przy początku śladu strzałek i wskazuje ręką kierunek.
            J sg = layout["prowadzenie"]["sygnalista"];
            int si = Spawn(Polar(sg["kierunek"].F, sg["odleglosc"].F), layout["prowadzenie"]["slad"][0]["kierunek"].F + 90f, FigureKind.WorkerWhite, StSignal);
            people.ColA[si] = new Vector4(0.75f, 0.32f, 0.04f, 0.5f);
            pGroup[si] = groups["plac"];

            // Tłum na placu przed bramą: nieruchome sylwetki, których przybywa w etapie S1-4.
            J sq = peopleData["plac"];
            int far = sq["ile"].I;
            farCrowd = new Crowd(far, true);
            farCrowd.Shadows = false;
            farCrowd.DistantFrom = 1f;
            float x0 = sq["x0"].F;
            float x1 = sq["x1"].F;
            float z0 = -sq["z1"].F;
            float z1 = -sq["z0"].F;
            J free = sq["wolne"][0];
            var entrances = new List<Vector3>();
            for (int i = 0; i < sq["wejscia"].Count; i++)
            {
                entrances.Add(P2(sq["wejscia"][i]));
            }
            var spots = new List<Vector3>();
            var keys = new List<float>();
            int guard = 0;
            while (spots.Count < far && guard++ < far * 4)
            {
                var p = new Vector3(Rnd(x0, x1), 0f, Rnd(z0, z1));
                if (p.x > free["x0"].F && p.x < free["x1"].F && p.z > -free["z1"].F && p.z < -free["z0"].F)
                {
                    continue;
                }
                float key = 1e9f;
                for (int e = 0; e < entrances.Count; e++)
                {
                    key = Mathf.Min(key, (entrances[e] - p).magnitude);
                }
                spots.Add(p);
                keys.Add(key + Rnd(0f, 14f));
            }
            var order = new int[spots.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }
            System.Array.Sort(keys.ToArray(), order);
            for (int i = 0; i < order.Length; i++)
            {
                double r = prng.NextDouble();
                int kind = r < 0.3 ? FigureKind.WorkerYellow : (r < 0.45 ? FigureKind.WorkerWhite : (r < 0.7 ? FigureKind.ManCap : (r < 0.9 ? FigureKind.Man : FigureKind.Woman)));
                int k = farCrowd.Add(spots[order[i]], Rnd(-35f, 35f), kind, prng);
                farCrowd.Hidden[k] = true;
            }

            J march = peopleData["pochod"];
            marchEnd = -march["koniec"].F;
            J src = march["zrodla"];
            for (int i = 0; i < src.Count; i++)
            {
                var s = new Source
                {
                    Pos = new Vector3(src[i]["x"].F, 0f, -src[i]["z"].F),
                    Spread = new Vector2(src[i]["rozrzut"][0].F, src[i]["rozrzut"][1].F),
                    Every = src[i]["co_s"].F,
                };
                s.Timer = Rnd(0f, s.Every);
                J via = src[i]["przez"];
                for (int k = 0; k < via.Count; k++)
                {
                    s.Path.Add(P2(via[k]));
                }
                sources.Add(s);
            }
        }

        /// <summary>Etap S1-3: praca ustaje, ludzie odkładają narzędzia i schodzą się w grupy.</summary>
        void StopWork()
        {
            if (stopped)
            {
                return;
            }
            stopped = true;
            J delay = peopleData["grupy"]["zwloka_s"];
            for (int i = 0; i < people.Count; i++)
            {
                if (pState[i] == StWork || pState[i] == StLoop)
                {
                    pState[i] = StWait;
                    pTimer[i] = Rnd(delay[0].F, delay[1].F);
                    pTo[i] = Seat(pGroup[i]);
                    Stand(i);
                }
            }
            J arrivals = peopleData["grupy"]["przybysze"]["miejsca"];
            for (int a = 0; a < arrivals.Count; a++)
            {
                Group g = groups[arrivals[a]["grupa"].S];
                Vector3 at = new Vector3(arrivals[a]["x"].F, 0f, -arrivals[a]["z"].F);
                int n = arrivals[a]["ile"].I;
                for (int k = 0; k < n; k++)
                {
                    int i = Spawn(at + new Vector3(Rnd(-0.6f, 0.6f), 0f, Rnd(-0.6f, 0.6f)), 0f, WorkerKind(), StSpawn);
                    if (i < 0)
                    {
                        continue;
                    }
                    people.Hidden[i] = true;
                    pTimer[i] = Rnd(arrivals[a]["od_s"].F, arrivals[a]["do_s"].F);
                    pGroup[i] = g;
                    pTo[i] = Seat(g);
                }
            }
        }

        /// <summary>Etap S1-4: grupy ruszają na drogę, z hal wychodzą następni, plac przed bramą się zapełnia.</summary>
        void StartMarch()
        {
            marching = true;
            marchTime = 0f;
            StopWork();
            J p = peopleData["pochod"];
            J delay = p["zwloka_grup_s"];
            for (int i = 0; i < people.Count; i++)
            {
                int s = pState[i];
                if (s == StFree || s == StMarch)
                {
                    continue;
                }
                people.Hidden[i] = false;
                if (s == StWait || s == StToGroup || s == StSpawn)
                {
                    // Kto nie zdążył dojść do grupy przed wygaszeniem, stoi już w niej po rozjaśnieniu.
                    people.Pos[i] = pTo[i];
                }
                pState[i] = StToRoad;
                pTimer[i] = Rnd(delay[0].F, delay[1].F);
                pPath[i] = pGroup[i] != null ? pGroup[i].Path : NoPath;
                pStep[i] = 0;
                Stand(i);
            }
            float head = -p["czolo_na_starcie"].F;
            float tail = -p["ogon_na_starcie"].F;
            int already = p["na_starcie_w_drodze"].I;
            for (int k = 0; k < already; k++)
            {
                int i = Spawn(new Vector3(0f, 0f, Rnd(tail, head)), 0f, WorkerKind(), StMarch);
                if (i >= 0)
                {
                    people.Pos[i].x = pLane[i];
                }
            }
            float part = peopleData["plac"]["na_starcie"].F;
            for (int i = 0; i < farCrowd.Count; i++)
            {
                farCrowd.Hidden[i] = i > farCrowd.Count * part;
            }
        }

        void Stand(int i)
        {
            Vector4 a = people.Anim[i];
            a.y = 0f;
            a.z = 0f;
            a.w = 0f;
            people.Anim[i] = a;
        }

        bool Move(int i, Vector3 target, float speed, float dt)
        {
            Vector3 p = people.Pos[i];
            Vector3 d = target - p;
            d.y = 0f;
            float dist = d.magnitude;
            float step = speed * dt;
            if (dist <= step)
            {
                people.Pos[i] = new Vector3(target.x, 0f, target.z);
                Stand(i);
                return true;
            }
            p += d / dist * step;
            people.Pos[i] = p;
            people.Yaw[i] = Mathf.MoveTowardsAngle(people.Yaw[i], Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 400f);
            Vector4 a = people.Anim[i];
            a.x += dt * (2.6f + 2.4f * speed);
            if (a.x > 628f)
            {
                a.x -= 628.3185f;
            }
            a.y = 1f;
            a.z = 0f;
            a.w = 0f;
            people.Anim[i] = a;
            return false;
        }

        void TickPeople(float dt)
        {
            float t = Time.time;
            float join = peopleData["pochod"]["predkosc_dojscia"].Or(1.9f);
            gathered = 0;
            marchers = 0;
            for (int i = 0; i < people.Count; i++)
            {
                switch (pState[i])
                {
                    case StWork:
                    {
                        // Praca: ręce przy blasze, raz jedna, raz druga.
                        Vector4 a = people.Anim[i];
                        a.y = 0f;
                        a.z = 0.95f + 0.35f * Mathf.Sin(t * 2.1f + a.x * 5f);
                        a.w = 0.7f + 0.3f * Mathf.Sin(t * 1.3f + a.x * 3f);
                        people.Anim[i] = a;
                        break;
                    }
                    case StLoop:
                        if (Move(i, pTo[i], 1.2f, dt))
                        {
                            Vector3 tmp = pFrom[i];
                            pFrom[i] = pTo[i];
                            pTo[i] = tmp;
                        }
                        break;
                    case StSpawn:
                        pTimer[i] -= dt;
                        if (pTimer[i] <= 0f)
                        {
                            people.Hidden[i] = false;
                            pState[i] = StToGroup;
                        }
                        break;
                    case StWait:
                        pTimer[i] -= dt;
                        if (pTimer[i] <= 0f)
                        {
                            pState[i] = StToGroup;
                        }
                        break;
                    case StToGroup:
                        if (Move(i, pTo[i], 1.3f, dt))
                        {
                            pState[i] = StInGroup;
                            Vector3 d = pGroup[i].Centre - people.Pos[i];
                            people.Yaw[i] = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Rnd(-25f, 25f);
                        }
                        break;
                    case StInGroup:
                        gathered++;
                        break;
                    case StSignal:
                    {
                        Vector4 a = people.Anim[i];
                        a.z = 1.45f + 0.12f * Mathf.Sin(t * 2.4f);
                        people.Anim[i] = a;
                        break;
                    }
                    case StToRoad:
                    {
                        if (pTimer[i] > 0f)
                        {
                            pTimer[i] -= dt;
                            break;
                        }
                        List<Vector3> path = pPath[i];
                        if (pStep[i] < path.Count)
                        {
                            if (Move(i, path[pStep[i]] + new Vector3(pLane[i] * 0.4f, 0f, pLane[i] * 0.2f), join, dt))
                            {
                                pStep[i]++;
                            }
                        }
                        else
                        {
                            Vector3 p = people.Pos[i];
                            float ahead = Mathf.Abs(p.x - pLane[i]) * 0.7f + 0.5f;
                            if (Move(i, new Vector3(pLane[i], 0f, p.z + Mathf.Min(ahead, join * dt * 3f + 0.2f)), join, dt) || Mathf.Abs(people.Pos[i].x - pLane[i]) < 0.15f)
                            {
                                pState[i] = StMarch;
                            }
                        }
                        break;
                    }
                    case StMarch:
                    {
                        marchers++;
                        Vector3 p = people.Pos[i];
                        Move(i, new Vector3(Mathf.MoveTowards(p.x, pLane[i], dt * 0.4f), 0f, p.z + 5f), pSpeed[i], dt);
                        if (people.Pos[i].z >= marchEnd)
                        {
                            people.Hidden[i] = true;
                            pState[i] = StFree;
                            freeSlots.Push(i);
                        }
                        break;
                    }
                }
            }

            if (marching)
            {
                marchTime += dt;
                for (int s = 0; s < sources.Count; s++)
                {
                    Source src = sources[s];
                    src.Timer -= dt;
                    if (src.Timer <= 0f)
                    {
                        src.Timer += src.Every * Rnd(0.7f, 1.3f);
                        Vector3 at = src.Pos + new Vector3(Rnd(-src.Spread.x, src.Spread.x), 0f, Rnd(-src.Spread.y, src.Spread.y));
                        int i = Spawn(at, 0f, WorkerKind(), StToRoad);
                        if (i >= 0)
                        {
                            pPath[i] = src.Path;
                        }
                    }
                }
                J sq = peopleData["plac"];
                float part = Mathf.Lerp(sq["na_starcie"].F, 1f, Mathf.Clamp01(marchTime / sq["narastanie_s"].F));
                int visible = (int)(farCrowd.Count * part);
                for (int i = 0; i < farCrowd.Count; i++)
                {
                    farCrowd.Hidden[i] = i > visible;
                }
            }

            // Gwar i kroki: narastają z liczbą zebranych, a potem idących.
            J snd = layout["dzwieki"];
            float murmur = 0f;
            float steps = 0f;
            if (marching)
            {
                float level = Mathf.Lerp(snd["pochod_od"].Or(0.4f), 1f, Mathf.Clamp01(marchers / snd["pelny_pochod"].Or(420f)));
                murmur = 0.8f * level;
                steps = 0.75f * level;
            }
            else if (stopped)
            {
                murmur = 0.8f * snd["zbieranie"].Or(0.55f) * Mathf.Clamp01(gathered / 45f);
            }
            if (!crowdSound && murmur > 0f)
            {
                crowdSound = true;
                Sfx.Loop("gwar", Sfx.Amplified("Audio/Tlo/gwar-tlumu", 6f), 0f, 1f, new Vector3(0f, 2f, 62f), 460f);
                Sfx.Loop("kroki", Sfx.Amplified("Audio/Tlo/kroki-tlumu", 2.5f), 0f, 1f, new Vector3(0f, 1f, 70f), 460f);
            }
            if (crowdSound)
            {
                float rise = snd["narastanie_s"].Or(3f);
                Sfx.LoopVolume("gwar", murmur, rise);
                Sfx.LoopVolume("kroki", steps, rise);
            }

            people.Draw();
            farCrowd.Draw();
        }
    }
}
