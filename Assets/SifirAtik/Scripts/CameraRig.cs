using UnityEngine;
using UnityEngine.InputSystem;

namespace SifirAtik
{
    /// <summary>Şehir kurma oyunu kamerası: WASD/orta tuş kaydır, tekerlek kat değiştir, Ctrl+tekerlek veya Z/X yakınlaş, sağ tuş veya Q/E döndür.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Vector3 focus = new(0, 0, 0); public float yaw = 0, pitch = 52, dist = 75;
        Vector3 f; float y, p, d; Vector2 rmbStart; public bool Dragged { get; private set; }
        public Transform follow;
        public static bool WheelZooms => PlayerPrefs.GetInt("teker", 0) == 1;
        Agent tracked; int trackedFloor; float wheelWait;
        /// <summary>Oyuncu katı kendisi değiştirdi: izleme bırakılır.</summary>
        public void UserView(int v) { if (follow) focus = follow.position; follow = null; if (Game.I.map.View != v) Game.I.map.SetView(v); }
        /// <summary>Sıra: zemin, 1, 2, dış görünüm.</summary>
        public void StepFloor(int d) { int v = Game.I.map.View, i = Mathf.Clamp((v < 0 ? 3 : v) + d, 0, 3); UserView(i == 3 ? -1 : i); }
        /// <summary>Kamerayı bir bölgeye götürür: paylaşımdaki yere tıklayınca.</summary>
        public void LookAt(int zone) { var z = Game.I.map.zones[zone]; follow = null; if (!z.Outdoor) UserView(z.floor); else if (Game.I.map.View > 0) UserView(0); focus = z.Center; dist = Mathf.Clamp(Mathf.Max(z.x1 - z.x0, z.z1 - z.z0) * 1.3f, 24, 60); }
        void Zoom(float s) => dist = Mathf.Clamp(dist * Mathf.Pow(.86f, s), 9, 150);
        /// <summary>İzlenen ya da seçili çalışan kat değiştirince görünen kat da değişir.</summary>
        void TrackFloor()
        {
            if (follow && !follow.gameObject.activeInHierarchy) follow = null; var map = Game.I.map; var a = follow ? follow.GetComponent<Agent>() : Interaction.I.selected as Agent;
            if (!a) { tracked = null; return; } int fl = map.zones[a.zone].floor; if (a != tracked) { tracked = a; trackedFloor = fl; if (!follow || fl < 0 || map.View == fl) return; trackedFloor = -9; }
            if (fl == trackedFloor) return; if (fl >= 0 && map.View != fl && (follow || map.View == trackedFloor)) map.SetView(fl); trackedFloor = fl;
        }
        void Start() { f = focus; y = yaw; p = pitch; d = dist; Apply(); }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; var k = Keyboard.current; var m = Mouse.current; if (!InputRouter.MapFree) { k = null; m = null; } Vector2 mv = Vector2.zero;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) mv.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) mv.y--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) mv.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) mv.x--;
                if (k.qKey.isPressed) yaw += 90 * dt; if (k.eKey.isPressed) yaw -= 90 * dt; if (k.zKey.isPressed) Zoom(7 * dt); if (k.xKey.isPressed) Zoom(-7 * dt);
            }
            mv *= dist * dt;
            if (m != null && Application.isFocused)
            {
                var delta = m.delta.ReadValue();
                if (m.rightButton.wasPressedThisFrame) { rmbStart = m.position.ReadValue(); Dragged = false; }
                if (m.rightButton.isPressed)
                {
                    if ((m.position.ReadValue() - rmbStart).magnitude > 6) Dragged = true;
                    if (Dragged) { yaw += delta.x * .22f; pitch = Mathf.Clamp(pitch - delta.y * .18f, 4, 85); }
                }
                if (m.middleButton.isPressed) mv -= delta * dist * .0014f;
                if (!UI.PointerOver) { float s = m.scroll.ReadValue().y; bool ctrl = k != null && k.ctrlKey.isPressed; wheelWait -= dt;
                    if (Mathf.Abs(s) > .01f) { if (ctrl != WheelZooms) Zoom(Mathf.Clamp(s, -3, 3)); else if (wheelWait <= 0) { wheelWait = .16f; StepFloor(s > 0 ? 1 : -1); } } }
            }
            if (mv.sqrMagnitude > 0) follow = null; TrackFloor();
            var q = Quaternion.Euler(0, yaw, 0); focus += q * new Vector3(mv.x, 0, mv.y);
            if (follow) focus = follow.position;
            focus.x = Mathf.Clamp(focus.x, -85, 85); focus.z = Mathf.Clamp(focus.z, -70, 65); focus.y = Mathf.Max(0, follow && tracked ? trackedFloor : Game.I.map.View) * SchoolMap.FloorH;
            float e = 1 - Mathf.Exp(-12 * dt); f = Vector3.Lerp(f, focus, e); y = Mathf.Lerp(y, yaw, e); p = Mathf.Lerp(p, pitch, e); d = Mathf.Lerp(d, dist, e); Apply();
        }
        public void Snap() { f = focus; y = yaw; p = pitch; d = dist; Apply(); }
        void Apply() { var r = Quaternion.Euler(p, y, 0); var at = f - r * Vector3.forward * d; at.y = Mathf.Max(at.y, 1.6f); if (Game.I && Game.I.quake is { Active: true } qk && Quake.ShakeOn) { float t = Time.unscaledTime * 21, s = qk.Power * Mathf.Clamp(d * .006f, .08f, .5f); at += new Vector3(Mathf.PerlinNoise(t, 0) - .5f, Mathf.PerlinNoise(0, t) - .5f, Mathf.PerlinNoise(t, t) - .5f) * s; } transform.SetPositionAndRotation(at, r); }
    }
}
