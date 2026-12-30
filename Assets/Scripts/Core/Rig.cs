// Zestaw gracza: głowa i dłonie śledzone przez gogle. Wysokość oczu na starcie każdej sceny
// jest stała (podana przez scenę), niezależnie od tego, czy gracz naprawdę siedzi, czy stoi.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Sierpien80
{
    /// <summary>Stan jednej dłoni z kontrolerem.</summary>
    public sealed class HandInput
    {
        public bool Right;
        public bool Tracked;
        public Vector3 GripPos;        // środek dłoni, w układzie świata
        public Quaternion Rot;         // obrót dłoni (kierunek wskazywania), w układzie świata
        public Vector3 AimPos;         // początek promienia
        public Vector3 AimDir;         // kierunek promienia
        public float Trigger;
        public float Grip;
        public bool TriggerDown;       // naciśnięto w tej klatce
        public bool TriggerHeld;
        public bool GripHeld;
        public bool GrabDown;          // chwyt albo spust naciśnięty w tej klatce
        public bool GrabHeld;
        public bool Secondary;         // przycisk B albo Y
        public Vector3 LocalGrip;
        public Quaternion LocalRot = Quaternion.identity;
        public Vector3 LocalAim;

        internal InputAction gripPos;
        internal InputAction gripRot;
        internal InputAction aimPos;
        internal InputAction aimRot;
        internal InputAction trigger;
        internal InputAction grip;
        internal InputAction secondary;
        internal InputAction tracked;
        internal bool lastTrigger;
        internal bool lastGrab;
    }

    public static class Rig
    {
        public static Transform Root;
        public static Transform Head;
        public static Camera Cam;
        public static readonly HandInput Left = new HandInput { Right = false };
        public static readonly HandInput Right = new HandInput { Right = true };

        /// <summary>Wysokość oczu nad prawdziwą podłogą, zmierzona przez gogle (do raportu).</summary>
        public static float RealEyeHeight;

        /// <summary>Ustawiane, gdy gogle zmieniły punkt odniesienia (ponowne wyśrodkowanie).</summary>
        public static bool Recentered;

        static InputAction headPos;
        static InputAction headRot;
        static readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        static readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        static bool originSet;
        static bool headSeen;
        static bool firstPose;
        static Vector3 lastHeadLocal;

        static InputAction Act(string name, string binding, string type)
        {
            var a = new InputAction(name, InputActionType.PassThrough, binding, null, null, type);
            a.Enable();
            return a;
        }

        public static void Init()
        {
            var rootGo = new GameObject("Gracz");
            Object.DontDestroyOnLoad(rootGo);
            Root = rootGo.transform;
            var headGo = new GameObject("Głowa");
            headGo.tag = "MainCamera";
            Head = headGo.transform;
            Head.SetParent(Root, false);
            Head.localPosition = new Vector3(0f, 1.6f, 0f);
            Cam = headGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.04f;
            Cam.farClipPlane = 6000f;
            Cam.clearFlags = CameraClearFlags.Skybox;
            Cam.allowHDR = false;
            Cam.allowMSAA = true;
            headGo.AddComponent<AudioListener>();

            headPos = Act("glowa-polozenie", "<XRHMD>/centerEyePosition", "Vector3");
            headRot = Act("glowa-obrot", "<XRHMD>/centerEyeRotation", "Quaternion");
            Bind(Left, "{LeftHand}");
            Bind(Right, "{RightHand}");
            InputSystem.onAfterUpdate += ReadPoses;
        }

        static void Bind(HandInput h, string hand)
        {
            string p = "<XRController>" + hand + "/";
            h.gripPos = Act("dlon-polozenie", p + "devicePosition", "Vector3");
            h.gripRot = Act("dlon-obrot", p + "deviceRotation", "Quaternion");
            h.aimPos = Act("promien-polozenie", p + "pointerPosition", "Vector3");
            h.aimRot = Act("promien-obrot", p + "pointerRotation", "Quaternion");
            h.trigger = Act("spust", p + "trigger", "Axis");
            h.grip = Act("chwyt", p + "grip", "Axis");
            h.secondary = Act("przycisk-b-y", p + "secondaryButton", "Button");
            h.tracked = Act("sledzenie", p + "isTracked", "Button");
        }

        static bool Valid(Quaternion q)
        {
            return q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.5f;
        }

        static void ReadPoses()
        {
            if (Head == null)
            {
                return;
            }
            Quaternion hr = headRot.ReadValue<Quaternion>();
            Vector3 hp = headPos.ReadValue<Vector3>();
            if (Valid(hr))
            {
                Head.localRotation = hr;
                Head.localPosition = hp;
                headSeen = true;
            }
            ReadHand(Left);
            ReadHand(Right);
        }

        static void ReadHand(HandInput h)
        {
            Quaternion gr = h.gripRot.ReadValue<Quaternion>();
            Vector3 gp = h.gripPos.ReadValue<Vector3>();
            Quaternion ar = h.aimRot.ReadValue<Quaternion>();
            Vector3 ap = h.aimPos.ReadValue<Vector3>();
            bool valid = Valid(gr) && (h.tracked.ReadValue<float>() > 0.5f || gp.sqrMagnitude > 0.0001f);
            h.Tracked = valid;
            if (!valid)
            {
                return;
            }
            h.LocalGrip = gp;
            if (Valid(ar))
            {
                h.LocalRot = ar;
                h.LocalAim = ap;
            }
            else
            {
                // Bez osobnej pozy wskazywania: uchwyt pochylony o typowy kąt rękojeści.
                h.LocalRot = gr * Quaternion.Euler(-35f, 0f, 0f);
                h.LocalAim = gp;
            }
            h.GripPos = Root.TransformPoint(h.LocalGrip);
            h.Rot = Root.rotation * h.LocalRot;
            h.AimPos = Root.TransformPoint(h.LocalAim);
            h.AimDir = h.Rot * Vector3.forward;
        }

        static void ReadButtons(HandInput h)
        {
            h.Trigger = h.trigger.ReadValue<float>();
            h.Grip = h.grip.ReadValue<float>();
            bool trig = h.Trigger > 0.55f;
            bool grab = trig || h.Grip > 0.5f;
            h.TriggerDown = trig && !h.lastTrigger;
            h.TriggerHeld = trig;
            h.GripHeld = h.Grip > 0.5f;
            h.GrabDown = grab && !h.lastGrab;
            h.GrabHeld = grab;
            h.lastTrigger = trig;
            h.lastGrab = grab;
            h.Secondary = h.secondary.ReadValue<float>() > 0.5f;
        }

        /// <summary>Raz na klatkę: przyciski, tryb podłogi, wykrycie ponownego wyśrodkowania.</summary>
        public static void Tick()
        {
            ReadButtons(Left);
            ReadButtons(Right);
            if (!originSet)
            {
                SubsystemManager.GetSubsystems(subsystems);
                for (int i = 0; i < subsystems.Count; i++)
                {
                    if (subsystems[i].TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                    {
                        originSet = true;
                    }
                    subsystems[i].trackingOriginUpdated += OnOriginUpdated;
                }
                if (subsystems.Count > 0)
                {
                    originSet = true;
                }
            }
            RealEyeHeight = Head.localPosition.y;
            if (headSeen)
            {
                if (!firstPose)
                {
                    // Pierwsza poza z gogli: scena ustawia gracza od nowa, bo start liczył z wartości domyślnych.
                    firstPose = true;
                    Recentered = true;
                }
                else if ((Head.localPosition - lastHeadLocal).sqrMagnitude > 0.25f)
                {
                    // Skok położenia głowy o ponad pół metra w jednej klatce to zmiana punktu odniesienia.
                    Recentered = true;
                }
            }
            lastHeadLocal = Head.localPosition;
        }

        static void OnOriginUpdated(XRInputSubsystem s)
        {
            Recentered = true;
        }

        /// <summary>
        /// Stawia gracza tak, żeby jego oczy były w punkcie eye (w układzie parent) i patrzyły w kierunku yawDeg.
        /// Wysokość oczu jest więc stała na starcie sceny; dalsze ruchy głowy działają normalnie.
        /// </summary>
        public static void Place(Transform parent, Vector3 eye, float yawDeg)
        {
            if (Root.parent != parent)
            {
                Root.SetParent(parent, false);
            }
            Vector3 f = Head.localRotation * Vector3.forward;
            float headYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, yawDeg - headYaw, 0f);
            Root.localRotation = rot;
            Root.localPosition = eye - rot * Head.localPosition;
            Root.localScale = Vector3.one;
            lastHeadLocal = Head.localPosition;
            Recentered = false;
            ReadPoses();
        }

        /// <summary>Kierunek patrzenia w poziomie, w układzie świata.</summary>
        public static Vector3 FlatForward()
        {
            Vector3 f = Head.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f)
            {
                f = Head.up;
                f.y = 0f;
            }
            return f.normalized;
        }

        /// <summary>Krótki impuls wibracji kontrolera.</summary>
        public static void Pulse(HandInput h, float amplitude, float seconds)
        {
            var dev = InputDevices.GetDeviceAtXRNode(h.Right ? XRNode.RightHand : XRNode.LeftHand);
            if (dev.isValid)
            {
                dev.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), seconds);
            }
        }

        /// <summary>Częstotliwość odświeżania podana przez gogle albo 0.</summary>
        public static float RefreshRate()
        {
            SubsystemManager.GetSubsystems(displays);
            for (int i = 0; i < displays.Count; i++)
            {
                float hz;
                if (displays[i].TryGetDisplayRefreshRate(out hz) && hz > 1f)
                {
                    return hz;
                }
            }
            return 0f;
        }
    }
}
