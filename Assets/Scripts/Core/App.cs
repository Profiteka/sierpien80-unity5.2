// Start aplikacji i pętla główna: ekran startowy, przejścia między scenami przez wygaszenie obrazu,
// przerwanie sceny przyciskiem B albo Y, pomiar płynności do raportu.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public interface IScreen
    {
        void Enter();
        void Tick(float dt);
        void Exit();
    }

    /// <summary>Pomiar płynności jednej sceny: średnia i 1% najgorszych klatek.</summary>
    public sealed class FrameStats
    {
        readonly List<float> times = new List<float>(32768);

        public void Reset()
        {
            times.Clear();
        }

        public void Add(float dt)
        {
            if (times.Count < 200000 && dt > 0f)
            {
                times.Add(dt);
            }
        }

        public bool Result(out float average, out float low)
        {
            average = 0f;
            low = 0f;
            if (times.Count < 100)
            {
                return false;
            }
            double sum = 0.0;
            for (int i = 0; i < times.Count; i++)
            {
                sum += times[i];
            }
            average = (float)(times.Count / sum);
            var sorted = new List<float>(times);
            sorted.Sort();
            int n = Mathf.Max(sorted.Count / 100, 1);
            double worst = 0.0;
            for (int i = sorted.Count - n; i < sorted.Count; i++)
            {
                worst += sorted[i];
            }
            low = (float)(n / worst);
            return true;
        }
    }

    public sealed class App : MonoBehaviour
    {
        public const string Version = "0.8.0";
        public static App I;
        public static J UiText;
        public static readonly FrameStats Stats = new FrameStats();

        IScreen screen;
        Material fadeMat;
        float fade = 1f;
        float fadeTarget;
        Action onBlack;
        float holdAbort;
        Panel abortPanel;
        bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null)
            {
                return;
            }
            var go = new GameObject("Sierpień 80");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.logMessageReceived += OnLog;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            // Każdy krok startu osobno: usterka jednego (na przykład dźwięku) nie zatrzymuje pozostałych.
            Step(Rig.Init);
            Step(Env.Init);
            Step(Ui.Init);
            Step(Hands.Init);
            Step(Sfx.Init);
            UiText = J.Load("Content/interfejs");

            var fadeGo = new GameObject("Wygaszenie");
            fadeGo.transform.SetParent(Rig.Head, false);
            fadeGo.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            fadeGo.AddComponent<MeshFilter>().sharedMesh = Ui.QuadMesh(5f, 5f);
            fadeMat = Env.Unlit(new Color(0f, 0f, 0f, 1f), false, 0, true, 4900);
            fadeGo.AddComponent<MeshRenderer>().sharedMaterial = fadeMat;
            Application.onBeforeRender += OnBeforeRender;
        }

        static void Step(Action init)
        {
            try
            {
                init();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= OnBeforeRender;
            Application.logMessageReceived -= OnLog;
        }

        // Błędy programu są pokazywane w goglach. Bez tego usterka wygląda jak czarny ekran albo zatrzymana scena.
        static readonly List<string> errors = new List<string>();
        static bool errorsDirty;
        Panel errorPanel;
        bool errorPanelBroken;
        int tickErrors;

        static void OnLog(string condition, string stack, LogType type)
        {
            bool own = type == LogType.Error && condition != null && condition.StartsWith("Sierpień 80:");
            if ((type != LogType.Exception && !own) || errors.Count >= 3)
            {
                return;
            }
            string line = condition ?? "";
            if (line.Length > 150)
            {
                line = line.Substring(0, 150);
            }
            string where = "";
            if (!string.IsNullOrEmpty(stack))
            {
                string[] rows = stack.Split('\n');
                for (int i = 0; i < rows.Length; i++)
                {
                    if (rows[i].Contains("Sierpien80"))
                    {
                        where = rows[i].Trim();
                        break;
                    }
                }
                if (where.Length > 110)
                {
                    where = where.Substring(0, 110);
                }
            }
            string text = where.Length > 0 ? line + " · " + where : line;
            if (!errors.Contains(text))
            {
                errors.Add(text);
                errorsDirty = true;
            }
        }

        void ShowErrors()
        {
            errorsDirty = false;
            try
            {
                if (errorPanel != null)
                {
                    errorPanel.Destroy();
                    errorPanel = null;
                }
                var p = new Panel(1.05f, true);
                p.Text("Błąd programu (przepisz albo zrób zdjęcie)", 0.03f, Ui.Accent, Ui.Bold);
                for (int i = 0; i < errors.Count; i++)
                {
                    p.Gap(0.012f);
                    p.Text(errors[i], 0.021f, Ui.Cream);
                }
                p.Finish();
                Vector3 pos = Rig.Head.position + Rig.FlatForward() * 1.25f - Vector3.up * 0.5f;
                p.Face(pos, Rig.Head.position);
                p.Root.SetParent(Rig.Root, true);
                errorPanel = p;
            }
            catch (Exception)
            {
                // Sam opis błędu nie może wywołać kolejnych błędów.
                errorPanelBroken = true;
            }
        }

        static void OnBeforeRender()
        {
            if (Hands.L != null)
            {
                Hands.L.Late(Rig.Left);
                Hands.R.Late(Rig.Right);
            }
        }

        /// <summary>Przejście do innego ekranu przez wygaszenie obrazu (0,4 s w każdą stronę).</summary>
        public void Go(Func<IScreen> next)
        {
            FadeThrough(() =>
            {
                try
                {
                    if (screen != null)
                    {
                        screen.Exit();
                    }
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
                CloseAbort();
                Narrator.Clear();
                Narrator.PlaceFn = null;
                Sfx.StopLoops(0.3f);
                Env.SetLamps(null, null);
                Rig.Root.SetParent(null, false);
                tickErrors = 0;
                Stats.Reset();
                try
                {
                    screen = next();
                    screen.Enter();
                }
                catch (Exception error)
                {
                    // Usterka przy budowie sceny nie może zostawić czarnego ekranu: obraz wraca, a opis błędu jest widoczny.
                    Debug.LogException(error);
                }
            });
        }

        /// <summary>Wygasza obraz, wykonuje czynność przy czarnym ekranie i rozjaśnia.</summary>
        public void FadeThrough(Action atBlack)
        {
            if (onBlack != null)
            {
                Action first = onBlack;
                onBlack = () =>
                {
                    first();
                    atBlack();
                };
            }
            else
            {
                onBlack = atBlack;
            }
            fadeTarget = 1f;
        }

        public bool Fading
        {
            get { return onBlack != null || fade > 0.02f; }
        }

        void CloseAbort()
        {
            if (abortPanel != null)
            {
                abortPanel.Destroy();
                abortPanel = null;
            }
            holdAbort = 0f;
        }

        void TickAbort(float dt)
        {
            if (screen is StartScreen)
            {
                return;
            }
            if (abortPanel != null)
            {
                abortPanel.Tick();
                return;
            }
            bool held = Rig.Left.Secondary || Rig.Right.Secondary;
            holdAbort = held ? holdAbort + dt : 0f;
            if (holdAbort >= 1f)
            {
                holdAbort = 0f;
                J t = UiText["przerwanie"];
                abortPanel = new Panel(0.9f, true);
                abortPanel.Text(t["pytanie"].S, 0.05f, Ui.Cream, Ui.Bold, true);
                abortPanel.Gap(0.02f);
                // Powrót do ekranu startowego prowadzi dalej, więc stoi po prawej.
                abortPanel.Buttons(0.03f, new[] { t["nie"].S, t["tak"].S }, new Action[]
                {
                    CloseAbort,
                    () => Go(() => new StartScreen()),
                });
                abortPanel.Finish();
                Vector3 pos = Rig.Head.position + Rig.FlatForward() * 1.1f - Vector3.up * 0.12f;
                abortPanel.Face(pos, Rig.Head.position);
            }
        }

        // Płynność jest ważniejsza od szczegółów: gdy gogle nie nadążają z rysowaniem,
        // jakość obrazu schodzi stopniami (zasięg i kaskady cienia, rozdzielczość, wygładzanie krawędzi).
        int qualityStep;

        /// <summary>Ile razy aplikacja obniżyła jakość obrazu, żeby utrzymać płynność (0–5).</summary>
        public int QualityStep
        {
            get { return qualityStep; }
        }

        int qualityFrames;
        int qualitySlow;
        float qualityTime;
        float qualityWait = 6f;

        void TickQuality(float raw)
        {
            if (Application.isEditor || qualityStep >= 5)
            {
                return;
            }
            if (fade > 0.5f || raw <= 0f)
            {
                qualityTime = 0f;
                qualityFrames = 0;
                qualitySlow = 0;
                qualityWait = Mathf.Max(qualityWait, 1.5f);
                return;
            }
            if (qualityWait > 0f)
            {
                qualityWait -= raw;
                return;
            }
            float hz = Rig.RefreshRate();
            if (hz < 50f)
            {
                hz = 72f;
            }
            qualityTime += raw;
            qualityFrames += 1;
            if (raw > 1.3f / hz)
            {
                qualitySlow += 1;
            }
            if (qualityTime < 3f)
            {
                return;
            }
            bool slow = qualitySlow > qualityFrames * 0.3f;
            qualityTime = 0f;
            qualityFrames = 0;
            qualitySlow = 0;
            if (!slow)
            {
                return;
            }
            var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (asset == null)
            {
                return;
            }
            qualityStep += 1;
            switch (qualityStep)
            {
                case 1:
                    asset.shadowCascadeCount = 2;
                    asset.shadowDistance = 110f;
                    break;
                case 2:
                    asset.renderScale = 0.86f;
                    break;
                case 3:
                    asset.msaaSampleCount = 2;
                    break;
                case 4:
                    asset.renderScale = 0.74f;
                    asset.shadowDistance = 70f;
                    break;
                default:
                    if (Env.Sun != null)
                    {
                        Env.Sun.shadows = LightShadows.None;
                    }
                    break;
            }
            qualityWait = 2f;
            Debug.Log("Sierpień 80: jakość obrazu obniżona do stopnia " + qualityStep + ".");
        }

        void Update()
        {
            float raw = Time.unscaledDeltaTime;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!started)
            {
                started = true;
                screen = new StartScreen();
                screen.Enter();
            }
            Rig.Tick();
            Env.Tick(dt);
            Hands.DefaultPose(Hands.L, Rig.Left);
            Hands.DefaultPose(Hands.R, Rig.Right);
            if (fade < 0.5f)
            {
                Stats.Add(raw);
            }
            TickQuality(raw);
            if (screen != null)
            {
                try
                {
                    screen.Tick(dt);
                }
                catch (Exception error)
                {
                    tickErrors += 1;
                    if (tickErrors <= 3)
                    {
                        Debug.LogException(error);
                    }
                }
            }
            if (errorsDirty && !errorPanelBroken)
            {
                ShowErrors();
            }
            TickAbort(dt);
            Narrator.Tick(dt);
            Sfx.Tick(dt);
            Hands.Tick(dt);
            Ui.LateTick();

            // Wygaszenie i rozjaśnienie obrazu: 0,4 s w każdą stronę.
            fade = Mathf.MoveTowards(fade, fadeTarget, dt / 0.4f);
            if (fade >= 1f && onBlack != null)
            {
                Action a = onBlack;
                onBlack = null;
                fadeTarget = 0f;
                try
                {
                    a();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
            }
            else if (fade >= 1f && onBlack == null)
            {
                fadeTarget = 0f;
            }
            fadeMat.SetColor("_Color", new Color(0f, 0f, 0f, fade));
        }
    }

    /// <summary>Wspólne elementy scen: plansza „Zanim zaczniesz”, podpowiedzi, plansza końcowa.</summary>
    public static class SceneKit
    {
        public const float ReadyTimeout = 30f;

        /// <summary>Plansza gotowości: kroki i uwaga o samoczynnym starcie.</summary>
        public static Panel ReadyPanel(J ready, Vector3 pos, Transform parent)
        {
            var p = new Panel(1.0f, false);
            p.Title(ready["tytul"].S, 0.05f);
            p.Gap(0.02f);
            J steps = ready["kroki"];
            for (int i = 0; i < steps.Count; i++)
            {
                p.Text((i + 1) + ". " + steps[i].S, 0.034f, Ui.Cream);
                p.Gap(0.012f);
            }
            p.Gap(0.015f);
            p.Text(App.UiText["gotowosc_uwaga"].S.Replace("{s}", ((int)ReadyTimeout).ToString()), 0.026f, Ui.Dim);
            p.Finish();
            p.Root.SetParent(parent, true);
            p.Face(pos, Rig.Head.position);
            return p;
        }

        /// <summary>Ramka podpowiedzi: tytuł i jedno zdanie.</summary>
        public static Panel Hint(string title, string text, float width = 0.74f, bool top = false)
        {
            var p = new Panel(width, top, 0.03f);
            p.Text(title, 0.04f, Ui.Accent, Ui.Bold);
            p.Gap(0.008f);
            p.Text(text, 0.03f, Ui.Cream);
            p.Finish();
            return p;
        }

        /// <summary>
        /// Plansza końcowa sceny. Przyciski: „Jeszcze raz” po lewej, „Dalej” albo „Zakończ” po prawej.
        /// </summary>
        public static Panel EndBoard(J scene, string measureTemplate, Action again, Action forward)
        {
            J board = scene["plansza"];
            var p = new Panel(1.5f, false, 0.05f);
            p.Text(scene["tytul"].S, 0.03f, Ui.Dim);
            p.Gap(0.012f);
            J sections = board["sekcje"];
            for (int s = 0; s < sections.Count; s++)
            {
                p.Title(sections[s]["naglowek"].S, 0.044f);
                p.Gap(0.01f);
                J points = sections[s]["punkty"];
                for (int i = 0; i < points.Count; i++)
                {
                    p.Text("•  " + points[i].S, 0.0305f, Ui.Cream);
                    p.Gap(0.01f);
                }
                p.Gap(0.012f);
            }
            p.Text(board["zobacz"]["etykieta"].S + " " + board["zobacz"]["tekst"].S, 0.0305f, Ui.Accent);
            p.Gap(0.016f);
            float avg;
            float low;
            if (App.Stats.Result(out avg, out low))
            {
                float hz = Rig.RefreshRate();
                string line = measureTemplate
                    .Replace("{srednio}", avg.ToString("0.0").Replace('.', ','))
                    .Replace("{najgorsze}", low.ToString("0.0").Replace('.', ','))
                    .Replace("{hz}", hz > 1f ? Mathf.RoundToInt(hz) + " Hz" : App.UiText["odswiezanie"]["nieznane"].S)
                    .Replace("{rysowanie}", Mathf.RoundToInt(Rig.Cam.farClipPlane) + " m · obniżenia jakości: " + App.I.QualityStep);
                p.Text(line, 0.024f, Ui.Dim);
            }
            string forwardLabel = "Dalej";
            string againLabel = "Jeszcze raz";
            J buttons = board["przyciski"];
            for (int i = 0; i < buttons.Count; i++)
            {
                string label = buttons[i]["napis"].S;
                if (buttons[i]["zdarzenie"].S.Contains("Jeszcze raz"))
                {
                    againLabel = label;
                }
                else
                {
                    forwardLabel = label;
                }
            }
            p.Gap(0.01f);
            p.Buttons(0.034f, new[] { againLabel, forwardLabel }, new[] { again, forward });
            p.Finish();
            return p;
        }
    }

    /// <summary>Ekran startowy w goglach: wybór sceny i opis sterowania.</summary>
    public sealed class StartScreen : IScreen
    {
        GameObject root;
        Panel panel;

        public void Enter()
        {
            Env.Neutral();
            Hands.SetSleeves(0x4a5a6b);
            root = new GameObject("Ekran startowy");
            var mb = new Mb();
            mb.Mat(L.Concrete, 0x6a665e);
            mb.Quad(new Vector3(-9f, 0f, -9f), new Vector3(-9f, 0f, 9f), new Vector3(9f, 0f, 9f), new Vector3(9f, 0f, -9f), 6, 6);
            mb.ToObject("Podłoga", Env.Surface, root.transform, false);
            Rig.Place(null, new Vector3(0f, 1.6f, 0f), 0f);

            J ui = App.UiText["start"];
            J s1 = J.Load("Content/scena1");
            J s2 = J.Load("Content/scena2");
            panel = new Panel(1.5f, false, 0.06f);
            panel.Text("Sierpień 80 – demo", 0.085f, Ui.Cream, Ui.Black);
            panel.Gap(0.012f);
            panel.Text(ui["wprowadzenie"].S, 0.034f, Ui.Dim);
            panel.Gap(0.04f);
            panel.Title(ui["naglowek_scen"].S, 0.046f);
            panel.Gap(0.012f);
            panel.Text(Describe(ui, s1, "scena1"), 0.032f, Ui.Cream);
            panel.Gap(0.008f);
            panel.Text(Describe(ui, s2, "scena2"), 0.032f, Ui.Cream);
            panel.Gap(0.012f);
            panel.Buttons(0.036f, new[] { ui["etykiety_scen"]["scena1"].S, ui["etykiety_scen"]["scena2"].S }, new Action[]
            {
                () => App.I.Go(() => new Scene1()),
                () => App.I.Go(() => new Scene2()),
            });
            panel.Gap(0.04f);
            panel.Title(ui["naglowek_sterowania"].S, 0.04f);
            panel.Gap(0.01f);
            J controls = ui["sterowanie"];
            for (int i = 0; i < controls.Count; i++)
            {
                panel.Text("•  " + controls[i].S, 0.028f, Ui.Cream);
                panel.Gap(0.008f);
            }
            panel.Gap(0.02f);
            panel.Text(ui["stopka"].S.Replace("{wydanie}", App.Version).Replace("{commit}", "Unity"), 0.022f, Ui.Dim);
            panel.Finish();
            panel.Root.SetParent(root.transform, true);
            panel.Root.SetPositionAndRotation(new Vector3(0f, 1.5f, 2.1f), Quaternion.identity);
        }

        static string Describe(J ui, J scene, string key)
        {
            string about = ui["opis_sceny"].S.Replace("{min}", scene["czas_orientacyjny_min"].I.ToString()).Replace("{postawa}", scene["postawa"].S);
            return ui["etykiety_scen"][key].S + ": " + scene["tytul"].S + " (" + about + ")";
        }

        public void Tick(float dt)
        {
            if (Rig.Recentered)
            {
                Rig.Place(null, new Vector3(0f, 1.6f, 0f), 0f);
            }
            if (!App.I.Fading)
            {
                panel.Tick();
            }
        }

        public void Exit()
        {
            UnityEngine.Object.Destroy(root);
        }
    }
}
