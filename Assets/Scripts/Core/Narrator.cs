// Lektor i kwestie postaci: kolejka wypowiedzi, napisy zakotwiczone w scenie.
// Między kwestiami jest pół sekundy przerwy; napis znika 0,8 s po głosie.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public struct SubtitlePlace
    {
        public Vector3 Pos;
        public Transform Parent;
        public bool OnTop;
        public float Width;
        public float Em;
        public bool Follow;      // napis staje na nowo, gdy gracz odwróci się od niego
    }

    public static class Narrator
    {
        sealed class Line
        {
            public string Id;
            public string Text;
            public string Who;
            public Vector3? Pos;
            public bool Megaphone;
            public Action Done;
            public float Delay;
        }

        static readonly Queue<Line> queue = new Queue<Line>();
        static Line current;
        static float left;
        static float gap;
        static float hideIn;
        static float lookAway;
        static Panel sub;
        static SubtitlePlace place;

        /// <summary>Scena podaje, gdzie mają stanąć napisy.</summary>
        public static Func<SubtitlePlace> PlaceFn;

        /// <summary>Czas od końca ostatniej wypowiedzi.</summary>
        public static float Silence;

        public static string LastFinished;

        public static bool Busy
        {
            get { return current != null || queue.Count > 0; }
        }

        public static string CurrentId
        {
            get { return current != null ? current.Id : null; }
        }

        public static void Say(J texts, string id, Action done = null, Vector3? pos = null, bool megaphone = false, float delay = 0f)
        {
            J t = texts[id];
            var line = new Line();
            line.Id = id;
            line.Text = t["tekst"].S;
            line.Who = t["kto"].S;
            line.Pos = pos;
            line.Megaphone = megaphone;
            line.Done = done;
            line.Delay = delay;
            queue.Enqueue(line);
        }

        public static void Clear()
        {
            queue.Clear();
            current = null;
            Sfx.StopSpeech();
            Sfx.Duck(1f);
            HideSub();
            gap = 0f;
            Silence = 0f;
            LastFinished = null;
        }

        static void HideSub()
        {
            if (sub != null)
            {
                sub.Destroy();
                sub = null;
            }
        }

        static void PlaceSub()
        {
            if (sub == null)
            {
                return;
            }
            sub.Root.SetParent(place.Parent, true);
            sub.Face(place.Pos, Rig.Head.position);
            lookAway = 0f;
        }

        static void ShowSub(Line line)
        {
            HideSub();
            place = PlaceFn != null ? PlaceFn() : new SubtitlePlace { Pos = Rig.Head.position + Rig.FlatForward() * 1.5f - Vector3.up * 0.42f, Width = 0.9f, Em = 0.04f };
            sub = new Panel(place.Width, place.OnTop, 0.03f);
            if (line.Who != "lektor" && line.Who.Length > 0)
            {
                string who = char.ToUpper(line.Who[0]) + line.Who.Substring(1);
                sub.Text(who, place.Em * 0.72f, Ui.Accent, Ui.Bold);
                sub.Gap(place.Em * 0.2f);
            }
            sub.Text(line.Text, place.Em, Ui.Cream);
            sub.Finish();
            PlaceSub();
        }

        public static void Tick(float dt)
        {
            if (current != null)
            {
                left -= dt;
                if (left <= 0f)
                {
                    Line done = current;
                    current = null;
                    gap = 0.5f;
                    hideIn = 0.8f;
                    Silence = 0f;
                    LastFinished = done.Id;
                    Sfx.Duck(1f);
                    if (done.Done != null)
                    {
                        done.Done();
                    }
                }
            }
            else
            {
                Silence += dt;
                if (hideIn > 0f)
                {
                    hideIn -= dt;
                    if (hideIn <= 0f && current == null)
                    {
                        HideSub();
                    }
                }
                if (gap > 0f)
                {
                    gap -= dt;
                }
                if (gap <= 0f && queue.Count > 0)
                {
                    Line next = queue.Peek();
                    if (next.Delay > 0f)
                    {
                        next.Delay -= dt;
                    }
                    else
                    {
                        queue.Dequeue();
                        current = next;
                        left = Sfx.Speak(next.Id, next.Pos, next.Megaphone) + 0.05f;
                        hideIn = 0f;
                        Sfx.Duck(0.55f);
                        ShowSub(next);
                    }
                }
            }

            // Napis, od którego gracz się odwrócił, staje na nowo przed nim.
            if (sub != null && place.Follow && PlaceFn != null)
            {
                Vector3 to = sub.Root.position - Rig.Head.position;
                to.y = 0f;
                float angle = Vector3.Angle(Rig.FlatForward(), to);
                lookAway = angle > 45f ? lookAway + dt : 0f;
                if (lookAway > 1f)
                {
                    place = PlaceFn();
                    PlaceSub();
                }
            }
        }
    }
}
