// Ratón y teclado del juego (29-12-2026). Todo el código de DeadFrequency que pone «Input.» pasa por aquí:
//  · Partida normal: se devuelve tal cual lo de UnityEngine.Input (no cambia nada).
//  · Probador (-dfprobador): el ratón y las teclas son virtuales. El probador juega como una persona (mueve el puntero, hace
//    clic, arrastra) y se detectan botones tapados o fuera de sitio, sin tocar el ratón ni el teclado reales del PC.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class Input
    {
        static int isVirtual = -1;
        /// <summary>True si juega el probador (-dfprobador). En ese modo tampoco se guarda la partida (ver Flow.Write).</summary>
        public static bool Virtual
        {
            get
            {
                if (isVirtual < 0) isVirtual = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfprobador") >= 0 ? 1 : 0;
                return isVirtual == 1 || ForceVirtual;
            }
        }
        /// <summary>Solo pruebas (AutoShot): clics virtuales sin ser el probador.</summary>
        public static bool ForceVirtual;

        // ------------------------------------------------------------------ Estado virtual (lo mueve el probador)
        static Vector3 vPos;
        static readonly bool[] vHeld = new bool[3];
        static readonly int[] vDown = { -1, -1, -1 }, vUp = { -1, -1, -1 };
        static float vWheel; static int vWheelFrame = -1;
        static readonly HashSet<KeyCode> kHeld = new HashSet<KeyCode>();
        static readonly Dictionary<KeyCode, int> kDown = new Dictionary<KeyCode, int>(), kUp = new Dictionary<KeyCode, int>();
        static readonly Dictionary<string, float> axes = new Dictionary<string, float>();

        public static void VMouse(Vector3 screen) { vPos = screen; }
        public static void VButton(int b, bool on)
        {
            if (vHeld[b] == on) return;
            vHeld[b] = on;
            (on ? vDown : vUp)[b] = Time.frameCount + 1;   // lo ven los Update del fotograma siguiente
        }
        public static void VWheel(float y) { vWheel = y; vWheelFrame = Time.frameCount + 1; }
        public static void VKey(KeyCode k, bool on)
        {
            if (on ? !kHeld.Add(k) : !kHeld.Remove(k)) return;
            (on ? kDown : kUp)[k] = Time.frameCount + 1;
        }
        public static void VAxis(string name, float v) { axes[name] = v; }
        public static void VReset()
        {
            for (int i = 0; i < 3; i++) VButton(i, false);
            foreach (var k in new List<KeyCode>(kHeld)) VKey(k, false);
            axes.Clear();
        }

        // ------------------------------------------------------------------ Lo que lee el juego
        public static Vector3 mousePosition => Virtual ? vPos : UnityEngine.Input.mousePosition;
        public static Vector2 mouseScrollDelta => Virtual ? new Vector2(0f, vWheelFrame == Time.frameCount ? vWheel : 0f) : UnityEngine.Input.mouseScrollDelta;
        public static string inputString => Virtual ? "" : UnityEngine.Input.inputString;
        public static bool GetMouseButton(int b) => Virtual ? vHeld[b] : UnityEngine.Input.GetMouseButton(b);
        public static bool GetMouseButtonDown(int b) => Virtual ? vDown[b] == Time.frameCount : UnityEngine.Input.GetMouseButtonDown(b);
        public static bool GetMouseButtonUp(int b) => Virtual ? vUp[b] == Time.frameCount : UnityEngine.Input.GetMouseButtonUp(b);
        public static bool GetKey(KeyCode k) => Virtual ? kHeld.Contains(k) : UnityEngine.Input.GetKey(k);
        public static bool GetKeyDown(KeyCode k) => Virtual ? kDown.TryGetValue(k, out int f) && f == Time.frameCount : UnityEngine.Input.GetKeyDown(k);
        public static bool GetKeyUp(KeyCode k) => Virtual ? kUp.TryGetValue(k, out int f) && f == Time.frameCount : UnityEngine.Input.GetKeyUp(k);
        public static float GetAxis(string n) => Virtual ? (axes.TryGetValue(n, out float v) ? v : 0f) : UnityEngine.Input.GetAxis(n);
        public static float GetAxisRaw(string n) => Virtual ? (axes.TryGetValue(n, out float v) ? v : 0f) : UnityEngine.Input.GetAxisRaw(n);
    }
}
