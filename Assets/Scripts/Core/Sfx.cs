// Dźwięk: nagrania mowy, pętle tła z nagrań, dźwięki pracy i syrena wytwarzane w kodzie,
// efekt megafonu nakładany w aplikacji.
using System.Collections.Generic;
using UnityEngine;

namespace Sierpien80
{
    public static class Sfx
    {
        const int Rate = 44100;
        static GameObject root;
        static AudioSource speech;
        static AudioSource megaphone;
        static readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        static readonly Dictionary<string, float> loopTarget = new Dictionary<string, float>();
        static readonly Dictionary<string, float> loopRate = new Dictionary<string, float>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly List<AudioSource> shots = new List<AudioSource>();
        static float duck = 1f;
        static float duckTarget = 1f;

        public static void Init()
        {
            root = new GameObject("Dźwięk");
            Object.DontDestroyOnLoad(root);
            speech = NewSource("Mowa", null);
            var mg = new GameObject("Megafon");
            mg.transform.SetParent(root.transform, false);
            megaphone = mg.AddComponent<AudioSource>();
            megaphone.playOnAwake = false;
            megaphone.spatialBlend = 0.7f;
            megaphone.rolloffMode = AudioRolloffMode.Linear;
            megaphone.minDistance = 4f;
            megaphone.maxDistance = 60f;
            var hp = mg.AddComponent<AudioHighPassFilter>();
            hp.cutoffFrequency = 480f;
            var lp = mg.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 2700f;
            var dist = mg.AddComponent<AudioDistortionFilter>();
            dist.distortionLevel = 0.45f;
            var echo = mg.AddComponent<AudioEchoFilter>();
            echo.delay = 130f;
            echo.decayRatio = 0.3f;
            echo.wetMix = 0.35f;
            echo.dryMix = 1f;
            for (int i = 0; i < 6; i++)
            {
                AudioSource s = NewSource("Zdarzenie" + i, null);
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 8f;
                s.maxDistance = 220f;
                shots.Add(s);
            }
        }

        static AudioSource NewSource(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = clip;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        public static AudioClip Clip(string resourcePath)
        {
            AudioClip c;
            if (!clips.TryGetValue(resourcePath, out c))
            {
                c = Resources.Load<AudioClip>(resourcePath);
                if (c == null)
                {
                    Debug.LogWarning("Sierpień 80: brak nagrania " + resourcePath);
                }
                clips[resourcePath] = c;
            }
            return c;
        }

        /// <summary>Kopia nagrania ze wzmocnieniem (ciche nagrania tła), z miękkim ograniczeniem szczytów.</summary>
        public static AudioClip Amplified(string resourcePath, float gain)
        {
            string key = resourcePath + "*" + gain;
            AudioClip c;
            if (clips.TryGetValue(key, out c))
            {
                return c;
            }
            AudioClip src = Clip(resourcePath);
            c = src;
            if (src != null && src.loadType == AudioClipLoadType.DecompressOnLoad)
            {
                var data = new float[src.samples * src.channels];
                if (src.GetData(data, 0))
                {
                    for (int i = 0; i < data.Length; i++)
                    {
                        float v = data[i] * gain;
                        data[i] = v / (1f + Mathf.Abs(v) * 0.35f) * 1.2f;
                    }
                    c = AudioClip.Create(src.name + "-wzm", src.samples, src.channels, src.frequency, false);
                    c.SetData(data, 0);
                }
            }
            clips[key] = c;
            return c;
        }

        /// <summary>Odtwarza kwestię. Zwraca jej długość w sekundach.</summary>
        public static float Speak(string id, Vector3? worldPos, bool viaMegaphone, float volume = 1f)
        {
            AudioClip c = Clip("Audio/Mowa/" + id);
            if (c == null)
            {
                return 3f;
            }
            AudioSource s = viaMegaphone ? megaphone : speech;
            s.Stop();
            if (worldPos.HasValue)
            {
                s.transform.position = worldPos.Value;
                if (!viaMegaphone)
                {
                    s.spatialBlend = 0.6f;
                    s.rolloffMode = AudioRolloffMode.Linear;
                    s.minDistance = 2f;
                    s.maxDistance = 30f;
                }
            }
            else if (!viaMegaphone)
            {
                s.spatialBlend = 0f;
            }
            s.clip = c;
            s.volume = volume;
            s.Play();
            return c.length;
        }

        public static void StopSpeech()
        {
            speech.Stop();
            megaphone.Stop();
        }

        /// <summary>Uruchamia pętlę tła (albo zmienia jej głośność docelową).</summary>
        public static void Loop(string name, AudioClip clip, float volume, float fadeSeconds, Vector3? worldPos = null, float maxDistance = 200f)
        {
            AudioSource s;
            if (!loops.TryGetValue(name, out s))
            {
                s = NewSource("Pętla " + name, clip);
                s.loop = true;
                s.volume = 0f;
                loops[name] = s;
            }
            if (clip != null && s.clip != clip)
            {
                s.clip = clip;
            }
            if (worldPos.HasValue)
            {
                s.transform.position = worldPos.Value;
                s.spatialBlend = 0.85f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 10f;
                s.maxDistance = maxDistance;
            }
            else
            {
                s.spatialBlend = 0f;
            }
            if (!s.isPlaying && s.clip != null)
            {
                s.time = Random.value * Mathf.Max(s.clip.length - 0.1f, 0f);
                s.Play();
            }
            loopTarget[name] = volume;
            loopRate[name] = fadeSeconds <= 0f ? 1000f : 1f / fadeSeconds;
        }

        public static void LoopVolume(string name, float volume, float fadeSeconds)
        {
            if (loops.ContainsKey(name))
            {
                loopTarget[name] = volume;
                loopRate[name] = fadeSeconds <= 0f ? 1000f : 1f / fadeSeconds;
            }
        }

        public static void StopLoops(float fadeSeconds)
        {
            foreach (string name in new List<string>(loops.Keys))
            {
                LoopVolume(name, 0f, fadeSeconds);
            }
        }

        /// <summary>Jednorazowy dźwięk w miejscu sceny.</summary>
        public static void Shot(AudioClip clip, Vector3 worldPos, float volume, float pitch = 1f, bool flat = false)
        {
            if (clip == null)
            {
                return;
            }
            for (int i = 0; i < shots.Count; i++)
            {
                AudioSource s = shots[i];
                if (!s.isPlaying)
                {
                    s.transform.position = worldPos;
                    s.spatialBlend = flat ? 0f : 1f;
                    s.pitch = pitch;
                    s.volume = volume;
                    s.clip = clip;
                    s.Play();
                    return;
                }
            }
        }

        /// <summary>Ściszenie tła pod mową (1 = bez ściszenia).</summary>
        public static void Duck(float level)
        {
            duckTarget = level;
        }

        public static void Tick(float dt)
        {
            duck = Mathf.MoveTowards(duck, duckTarget, dt * 1.5f);
            foreach (var kv in loops)
            {
                AudioSource s = kv.Value;
                float target = loopTarget[kv.Key] * duck;
                s.volume = Mathf.MoveTowards(s.volume, target, dt * loopRate[kv.Key] * Mathf.Max(loopTarget[kv.Key], 0.3f));
                if (s.volume <= 0.0005f && loopTarget[kv.Key] <= 0f && s.isPlaying)
                {
                    s.Stop();
                }
            }
        }

        // ---------- dźwięki wytwarzane w kodzie ----------

        static float Noise(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 8) & 0xFFFF) / 32768f - 1f;
        }

        static AudioClip Make(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>Syrena dźwigowa: ton narasta, trwa i opada. Długość w sekundach.</summary>
        public static AudioClip Siren(float seconds)
        {
            AudioClip c;
            if (clips.TryGetValue("syrena", out c))
            {
                return c;
            }
            int n = (int)(seconds * Rate);
            var d = new float[n];
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float up = Mathf.Clamp01(t / 1.6f);
                float down = Mathf.Clamp01((seconds - t) / 1.8f);
                float f = 150f + 290f * Mathf.Min(up * up * (3f - 2f * up), down);
                phase += f / Rate;
                float p = (float)(phase - System.Math.Floor(phase));
                float saw = p * 2f - 1f;
                float tone = Mathf.Sin(p * Mathf.PI * 2f) * 0.6f + saw * 0.25f + Mathf.Sin(p * Mathf.PI * 4f) * 0.18f;
                float env = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((seconds - t) / 0.9f);
                d[i] = tone * env * 0.8f;
            }
            c = Make("syrena", d);
            clips["syrena"] = c;
            return c;
        }

        /// <summary>Pętla tła pracy stoczni: niski pomruk maszyn i szum powietrza.</summary>
        public static AudioClip WorkHum()
        {
            AudioClip c;
            if (clips.TryGetValue("pomruk", out c))
            {
                return c;
            }
            float seconds = 8f;
            int n = (int)(seconds * Rate);
            var d = new float[n];
            uint st = 12345u;
            float lp = 0f;
            float lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(ref st);
                lp += (w - lp) * 0.012f;
                lp2 += (w - lp2) * 0.12f;
                float hum = Mathf.Sin(t * Mathf.PI * 2f * 50f) * 0.1f + Mathf.Sin(t * Mathf.PI * 2f * 100f) * 0.05f + Mathf.Sin(t * Mathf.PI * 2f * 87.5f) * 0.04f;
                float wobble = 0.8f + 0.2f * Mathf.Sin(t * Mathf.PI * 2f * 0.25f);
                d[i] = (lp * 1.4f + (lp2 - lp) * 0.1f + hum * wobble) * 0.7f;
            }
            // Łagodne przejście końca w początek, żeby pętla nie stukała.
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                d[i] = d[i] * k + d[n - fade + i] * (1f - k);
            }
            var trimmed = new float[n - fade];
            System.Array.Copy(d, trimmed, n - fade);
            c = Make("pomruk", trimmed);
            clips["pomruk"] = c;
            return c;
        }

        /// <summary>Uderzenie młota w blachę: kilka tłumionych tonów nieharmonicznych.</summary>
        public static AudioClip Clang(int variant)
        {
            string key = "uderzenie" + variant;
            AudioClip c;
            if (clips.TryGetValue(key, out c))
            {
                return c;
            }
            float seconds = 1.1f;
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float[] freq = { 310f + variant * 47f, 742f + variant * 91f, 1210f + variant * 133f, 2130f + variant * 77f, 3370f };
            float[] amp = { 0.5f, 0.4f, 0.3f, 0.2f, 0.12f };
            float[] decay = { 5f, 7f, 9f, 13f, 18f };
            uint st = (uint)(99 + variant);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float v = 0f;
                for (int k = 0; k < freq.Length; k++)
                {
                    v += Mathf.Sin(t * Mathf.PI * 2f * freq[k]) * amp[k] * Mathf.Exp(-t * decay[k]);
                }
                v += Noise(ref st) * Mathf.Exp(-t * 60f) * 0.6f;
                d[i] = v * 0.6f;
            }
            c = Make(key, d);
            clips[key] = c;
            return c;
        }

        /// <summary>Syk szlifierki albo spawania: szum w wąskim paśmie z nierównym natężeniem.</summary>
        public static AudioClip Grind()
        {
            AudioClip c;
            if (clips.TryGetValue("szlifierka", out c))
            {
                return c;
            }
            float seconds = 2.2f;
            int n = (int)(seconds * Rate);
            var d = new float[n];
            uint st = 4242u;
            float bp = 0f;
            float bp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(ref st);
                bp += (w - bp) * 0.55f;
                bp2 += (bp - bp2) * 0.2f;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((seconds - t) / 0.4f) * (0.7f + 0.3f * Mathf.Sin(t * 37f));
                d[i] = (bp - bp2) * env * 0.5f + Mathf.Sin(t * Mathf.PI * 2f * 2900f) * env * 0.04f;
            }
            c = Make("szlifierka", d);
            clips["szlifierka"] = c;
            return c;
        }

        /// <summary>Krótki stuk potwierdzenia (wybór przycisku, zatrzaśnięcie dźwigni).</summary>
        public static AudioClip Click()
        {
            AudioClip c;
            if (clips.TryGetValue("stuk", out c))
            {
                return c;
            }
            int n = Rate / 12;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sin(t * Mathf.PI * 2f * 660f) * Mathf.Exp(-t * 55f) * 0.5f;
            }
            c = Make("stuk", d);
            clips["stuk"] = c;
            return c;
        }
    }
}
