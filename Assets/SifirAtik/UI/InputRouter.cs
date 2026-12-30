using UnityEngine;
using UnityEngine.InputSystem;

namespace SifirAtik
{
    public enum InputLayer { Harita, Sosyal, Pencere, Yonetici }

    /// <summary>Tuşlar tek yerden okunur. En üstte açık olan katman girdiyi alır: yönetici, pencere, paylaşımlar, harita.</summary>
    public static class InputRouter
    {
        static InputAction pause, faster, slower, tree, back, admin, calendar, layer, rotate; static readonly InputAction[] floor = new InputAction[4]; static bool ready;
        public static InputLayer Top => !UI.I ? InputLayer.Harita : UI.I.AdminOpen ? InputLayer.Yonetici : UI.I.Blocking ? InputLayer.Pencere : UI.I.FeedOpen ? InputLayer.Sosyal : InputLayer.Harita;
        /// <summary>Harita ve kamera tuşları: pencere açıkken çalışmaz, paylaşımlar ve yönetici paneli açıkken çalışır.</summary>
        public static bool MapFree => !UI.I || !UI.I.Blocking;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => ready = false;
        static InputAction Get(string name, string key)
        {   // Proje dosyasında "Okul" eşlemesi varsa o kullanılır, yoksa aynı tuş koddan bağlanır
            var a = InputSystem.actions ? InputSystem.actions.FindAction("Okul/" + name) : null; if (a == null) a = new InputAction(name, InputActionType.Button, "<Keyboard>/" + key); a.Enable(); return a;
        }
        static void Ready()
        {
            if (ready) return; ready = true; pause = Get("Duraklat", "space"); faster = Get("Hizlan", "period"); slower = Get("Yavasla", "comma"); tree = Get("Arastirma", "t"); back = Get("Geri", "escape"); admin = Get("Yonetici", "f1"); calendar = Get("Takvim", "c"); layer = Get("Katman", "v"); rotate = Get("Dondur", "r"); for (int i = 0; i < 4; i++) floor[i] = Get("Kat" + (i + 1), (i + 1).ToString());
        }
        public static bool Rotate { get { Ready(); return rotate.WasPressedThisFrame(); } }
        public static void Update(CameraRig rig)
        {
            Ready(); var u = UI.I; var g = Game.I; if (!u) return; if (admin.WasPressedThisFrame()) u.ToggleAdmin(); if (back.WasPressedThisFrame()) u.Escape();
            if (tree.WasPressedThisFrame() && (u.TreeOpen || !u.Blocking)) u.ToggleTree(!u.TreeOpen); if (calendar.WasPressedThisFrame() && (u.CalendarOpen || !u.Blocking)) u.ToggleCalendar(); if (!MapFree) return;
            if (pause.WasPressedThisFrame()) g.SetSpeed(g.clock.Chosen == 0 ? 1 : 0); if (faster.WasPressedThisFrame()) Step(1); if (slower.WasPressedThisFrame()) Step(-1); if (layer.WasPressedThisFrame()) u.StepMap();
            for (int i = 0; i < 4; i++) if (floor[i].WasPressedThisFrame()) rig.UserView(i == 3 ? -1 : i);
            void Step(int d) { int i = System.Array.IndexOf(SimClock.Speeds, g.clock.Chosen); g.SetSpeed(SimClock.Speeds[Mathf.Clamp((i < 0 ? 1 : i) + d, 0, SimClock.Speeds.Length - 1)]); }
        }
    }
}
