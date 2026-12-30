// Otoczenie: materiały, światło słońca z cieniem, niebo, mgła i lampy przekazywane shaderom.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sierpien80
{
    public static class Env
    {
        public static Material Surface;       // zwykłe powierzchnie, zabrudzone
        public static Material SurfaceClean;  // powierzchnie bez plam (dłonie, drobne przedmioty)
        public static Material SurfaceWater;  // ściany przy wodzie: z kaustyką
        public static Material Figure;        // postacie rysowane instancjami
        public static Material Water;
        public static Material Mirror;
        public static Material Glass;
        public static Material Sky;
        public static Light Sun;

        static Shader unlitShader;
        static Shader textShader;
        static float time;

        static readonly int IdSunDir = Shader.PropertyToID("_S80SunDir");
        static readonly int IdLightDir = Shader.PropertyToID("_S80LightDir");
        static readonly int IdSunColor = Shader.PropertyToID("_S80SunColor");
        static readonly int IdZenith = Shader.PropertyToID("_S80SkyZenith");
        static readonly int IdHorizon = Shader.PropertyToID("_S80SkyHorizon");
        static readonly int IdGround = Shader.PropertyToID("_S80SkyGround");
        static readonly int IdAmbSky = Shader.PropertyToID("_S80AmbientSky");
        static readonly int IdAmbGround = Shader.PropertyToID("_S80AmbientGround");
        static readonly int IdFogColor = Shader.PropertyToID("_S80FogColor");
        static readonly int IdFogParams = Shader.PropertyToID("_S80FogParams");
        static readonly int IdWater = Shader.PropertyToID("_S80Water");
        static readonly int IdCloud = Shader.PropertyToID("_S80Cloud");
        static readonly int IdGrade = Shader.PropertyToID("_S80Grade");
        static readonly int IdRim = Shader.PropertyToID("_S80Rim");
        static readonly int IdShadow = Shader.PropertyToID("_S80Shadow");
        static readonly int IdLampPos = Shader.PropertyToID("_S80LampPos");
        static readonly int IdLampCol = Shader.PropertyToID("_S80LampCol");
        static readonly int IdLampInfo = Shader.PropertyToID("_S80LampInfo");

        static Vector4 water = new Vector4(-1000f, 0f, 0f, 0f);
        static readonly Vector4[] lampPos = new Vector4[12];
        static readonly Vector4[] lampCol = new Vector4[12];

        static Shader Find(string name)
        {
            Shader s = Shader.Find(name);
            if (s == null)
            {
                Debug.LogError("Sierpień 80: brak shadera " + name);
                s = Shader.Find("Universal Render Pipeline/Unlit");
            }
            return s;
        }

        public static void Init()
        {
            Tex.Build();
            Shader surface = Find("S80/Surface");
            Surface = new Material(surface);
            Surface.SetVector("_Params", new Vector4(1f, 1f, 1f, 0f));
            SurfaceClean = new Material(surface);
            SurfaceClean.SetVector("_Params", new Vector4(0.8f, 1f, 0.15f, 0f));
            SurfaceWater = new Material(surface);
            SurfaceWater.SetVector("_Params", new Vector4(1f, 1f, 1f, 1f));
            Figure = new Material(Find("S80/Figure"));
            Figure.SetVector("_Params", new Vector4(0.9f, 0.7f, 0.5f, 0f));
            Figure.enableInstancing = true;
            Water = new Material(Find("S80/Water"));
            Mirror = new Material(Find("S80/Mirror"));
            Glass = new Material(Find("S80/Glass"));
            Sky = new Material(Find("S80/Sky"));
            unlitShader = Find("S80/Unlit");
            textShader = Find("S80/Text");

            var go = new GameObject("Słońce");
            Object.DontDestroyOnLoad(go);
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 1f;
            Sun.shadowBias = 0.6f;
            Sun.shadowNormalBias = 0.6f;
            Sun.intensity = 1f;
            RenderSettings.sun = Sun;
            RenderSettings.skybox = Sky;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            SetLamps(null, null);
            Neutral();
        }

        /// <summary>Materiał bez światła: tła plansz, promienie, poświaty.</summary>
        public static Material Unlit(Color linear, bool additive = false, int shape = 0, bool alwaysOnTop = false, int queue = 3000)
        {
            var m = new Material(unlitShader);
            m.SetColor("_Color", linear);
            m.SetFloat("_Shape", shape);
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.SrcAlpha : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZTest", (float)(alwaysOnTop ? CompareFunction.Always : CompareFunction.LessEqual));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.renderQueue = queue;
            return m;
        }

        public static Material Text(Font font, Color linear, bool alwaysOnTop, int queue = 3010)
        {
            var m = new Material(textShader);
            m.mainTexture = font.material.mainTexture;
            m.SetColor("_Color", linear);
            m.SetFloat("_ZTest", (float)(alwaysOnTop ? CompareFunction.Always : CompareFunction.LessEqual));
            m.renderQueue = queue;
            return m;
        }

        static Vector3 Dir(float azimuthDeg, float elevationDeg)
        {
            float a = azimuthDeg * Mathf.Deg2Rad;
            float e = elevationDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }

        static Vector4 Rgb(float r, float g, float b, float a = 1f)
        {
            return new Vector4(r, g, b, a);
        }

        static void SetLight(Vector3 toLight, bool shadows)
        {
            Shader.SetGlobalVector(IdLightDir, new Vector4(toLight.x, toLight.y, toLight.z, 0f));
            Sun.transform.rotation = Quaternion.LookRotation(-toLight, Vector3.up);
            Sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            Shader.SetGlobalVector(IdShadow, new Vector4(shadows ? 1f : 0f, 0f, 0f, 0f));
        }

        /// <summary>Spokojne, ciemne otoczenie ekranu startowego.</summary>
        public static void Neutral()
        {
            Vector3 sun = Dir(40f, 35f);
            Shader.SetGlobalVector(IdSunDir, new Vector4(sun.x, sun.y, sun.z, 0f));
            SetLight(sun, false);
            Shader.SetGlobalVector(IdSunColor, Rgb(0.9f, 0.8f, 0.7f));
            Shader.SetGlobalVector(IdZenith, Rgb(0.012f, 0.016f, 0.03f));
            Shader.SetGlobalVector(IdHorizon, Rgb(0.07f, 0.06f, 0.06f));
            Shader.SetGlobalVector(IdGround, Rgb(0.02f, 0.018f, 0.017f));
            Shader.SetGlobalVector(IdAmbSky, Rgb(0.22f, 0.22f, 0.24f));
            Shader.SetGlobalVector(IdAmbGround, Rgb(0.08f, 0.07f, 0.06f));
            Shader.SetGlobalVector(IdFogColor, Rgb(0.05f, 0.045f, 0.045f, 0.02f));
            Shader.SetGlobalVector(IdFogParams, new Vector4(0.08f, 0f, 0f, 0.9f));
            Shader.SetGlobalVector(IdCloud, new Vector4(0f, 0.2f, 0f, 1f));
            Shader.SetGlobalVector(IdGrade, new Vector4(0.9f, 1.05f, 1f, 0.02f));
            Shader.SetGlobalVector(IdRim, Rgb(0.5f, 0.5f, 0.6f, 0.5f));
            water = new Vector4(-1000f, 0f, 0f, 0f);
        }

        /// <summary>Świt nad stocznią: niskie słońce nad morzem, długie cienie, poranna mgła.</summary>
        public static void Dawn(float sunAzimuth, float waterLevel, float quayX)
        {
            Vector3 sun = Dir(sunAzimuth, 6.5f);
            Shader.SetGlobalVector(IdSunDir, new Vector4(sun.x, sun.y, sun.z, 1f));
            SetLight(Dir(sunAzimuth, 17f), true);
            Shader.SetGlobalVector(IdSunColor, Rgb(2.5f, 1.55f, 0.95f));
            Shader.SetGlobalVector(IdZenith, Rgb(0.13f, 0.26f, 0.5f));
            Shader.SetGlobalVector(IdHorizon, Rgb(0.95f, 0.6f, 0.4f));
            Shader.SetGlobalVector(IdGround, Rgb(0.2f, 0.17f, 0.16f));
            Shader.SetGlobalVector(IdAmbSky, Rgb(0.3f, 0.36f, 0.5f));
            Shader.SetGlobalVector(IdAmbGround, Rgb(0.16f, 0.13f, 0.11f));
            Shader.SetGlobalVector(IdFogColor, Rgb(0.78f, 0.6f, 0.5f, 0.0026f));
            Shader.SetGlobalVector(IdFogParams, new Vector4(0.022f, 0f, 0.5f, 0.93f));
            Shader.SetGlobalVector(IdCloud, new Vector4(0.52f, 0.2f, 0.0035f, 1f));
            Shader.SetGlobalVector(IdGrade, new Vector4(0.86f, 1.06f, 0.95f, 0.035f));
            Shader.SetGlobalVector(IdRim, Rgb(1f, 0.7f, 0.5f, 0.55f));
            water = new Vector4(waterLevel, 1f, quayX, 0f);
        }

        /// <summary>Zmierzch pod bramą: łuna po zachodzie za stocznią, światło lamp, mgła przy ziemi.</summary>
        public static void Dusk(float glowAzimuth)
        {
            Vector3 sun = Dir(glowAzimuth, -5f);
            Shader.SetGlobalVector(IdSunDir, new Vector4(sun.x, sun.y, sun.z, 0.45f));
            SetLight(Dir(glowAzimuth + 20f, 55f), false);
            Shader.SetGlobalVector(IdSunColor, Rgb(0.11f, 0.13f, 0.2f));
            Shader.SetGlobalVector(IdZenith, Rgb(0.018f, 0.03f, 0.075f));
            Shader.SetGlobalVector(IdHorizon, Rgb(0.42f, 0.2f, 0.13f));
            Shader.SetGlobalVector(IdGround, Rgb(0.03f, 0.028f, 0.03f));
            Shader.SetGlobalVector(IdAmbSky, Rgb(0.075f, 0.09f, 0.15f));
            Shader.SetGlobalVector(IdAmbGround, Rgb(0.035f, 0.03f, 0.028f));
            Shader.SetGlobalVector(IdFogColor, Rgb(0.085f, 0.075f, 0.09f, 0.011f));
            Shader.SetGlobalVector(IdFogParams, new Vector4(0.09f, 0f, 2.2f, 0.9f));
            Shader.SetGlobalVector(IdCloud, new Vector4(0.5f, 0.25f, 0.002f, 0.75f));
            Shader.SetGlobalVector(IdGrade, new Vector4(0.9f, 1.04f, 1.5f, 0.03f));
            Shader.SetGlobalVector(IdRim, Rgb(0.3f, 0.36f, 0.6f, 0.9f));
            water = new Vector4(-1000f, 0f, 0f, 0f);
        }

        /// <summary>Lampy sceny: położenie z zasięgiem (w) i barwa. Najwyżej 12.</summary>
        public static void SetLamps(List<Vector4> positions, List<Color> colors)
        {
            int n = positions == null ? 0 : Mathf.Min(positions.Count, lampPos.Length);
            for (int i = 0; i < lampPos.Length; i++)
            {
                lampPos[i] = i < n ? positions[i] : new Vector4(0f, -1000f, 0f, 1f);
                lampCol[i] = i < n ? (Vector4)colors[i] : Vector4.zero;
            }
            Shader.SetGlobalVectorArray(IdLampPos, lampPos);
            Shader.SetGlobalVectorArray(IdLampCol, lampCol);
            Shader.SetGlobalVector(IdLampInfo, new Vector4(n, 0f, 0f, 0f));
        }

        public static void Tick(float dt)
        {
            time += dt;
            water.w = time;
            Shader.SetGlobalVector(IdWater, water);
        }
    }
}
