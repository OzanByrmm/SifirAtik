using UnityEngine;
using UnityEngine.InputSystem;

namespace SifirAtik
{
    /// <summary>Tıklayarak seçme, çalışana görev verme ve kutu yerleştirme.</summary>
    public class Interaction : MonoBehaviour
    {
        public static Interaction I; public object selected; BinKind? placing; GameObject ghost, ring; Material okMat, badMat; float ghostYaw = 180; bool valid; int ghostZone; bool? tint;
        public bool Placing => placing != null; static CameraRig Rig => Camera.main.GetComponent<CameraRig>();
        void Awake() => I = this;

        public void StartPlacing(BinKind k)
        {
            Cancel(); placing = k; ghost = Art.Bin(null, k); okMat ??= Art.Mat(Data.Hex("63D66B"), .3f); badMat ??= Art.Mat(Data.Hex("E0483E"), .3f); tint = null;
            Game.I.Toast("Yer seç: sol tık yerleştirir, R döndürür, sağ tık bitirir.");
        }
        public void Cancel() { placing = null; if (ghost) Destroy(ghost); }
        public void Select(object o) { selected = o; Game.I.version++; }
        public Transform SelT => selected switch { Component c => c ? c.transform : null, _ => null };

        void Update()
        {
            var g = Game.I; var m = Mouse.current; var k = Keyboard.current; if (m == null || !Camera.main) return;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) UI.I.Escape(); if (k.tKey.wasPressedThisFrame && (UI.I.TreeOpen || !UI.I.Blocking)) UI.I.ToggleTree(!UI.I.TreeOpen);
                if (UI.I.Blocking) return;
                if (k.spaceKey.wasPressedThisFrame) g.SetSpeed(Time.timeScale == 0 ? 1 : 0);
                if (k.digit1Key.wasPressedThisFrame) Rig.UserView(0); if (k.digit2Key.wasPressedThisFrame) Rig.UserView(1);
                if (k.digit3Key.wasPressedThisFrame) Rig.UserView(2); if (k.digit4Key.wasPressedThisFrame) Rig.UserView(-1);
            }
            if (selected is Component sc && !sc) Select(null);
            if (!ring) { ring = Art.Ring(null); }
            var st = SelT; ring.SetActive(st); if (st) ring.transform.SetPositionAndRotation(st.position + Vector3.up * .06f, Quaternion.Euler(0, Time.unscaledTime * 40, 0));

            var ray = Camera.main.ScreenPointToRay(m.position.ReadValue()); bool over = UI.PointerOver;
            if (placing != null) { Place(ray, over, m, k); return; }
            if (m.rightButton.wasReleasedThisFrame && !Camera.main.GetComponent<CameraRig>().Dragged && !over) Select(null);
            if (over || !m.leftButton.wasPressedThisFrame) return;
            Click(ray);
        }

        public void Click(Ray ray)
        {
            var g = Game.I; object best = null; float bd = 1.1f;
            void Try(object o, Vector3 p, int zone, float r)
            {
                if (!g.map.Visible(zone)) return; float d = Vector3.Cross(ray.direction, p - ray.origin).magnitude / r; if (d < bd) { bd = d; best = o; }
            }
            foreach (var c in g.collectors) if (c.gameObject.activeSelf) Try(c, c.transform.position + Vector3.up * .8f, c.zone, 1.1f);
            foreach (var c in g.sorters) if (c.gameObject.activeSelf) Try(c, c.transform.position + Vector3.up * .8f, c.zone, 1f);
            foreach (var b in g.bins) Try(b, b.transform.position + Vector3.up * .6f, b.zone, b.kind == BinKind.GeriDonusum ? 1.2f : .8f);
            foreach (var s in g.students) if (s.gameObject.activeSelf) Try(s, s.transform.position + Vector3.up * .9f, s.zone, .6f);
            foreach (var l in g.litter) if (!l.flying) Try(l, l.pos, l.zone, .6f);
            if (selected is Collector w && w && (best is Litter || best is Bin))
            {
                if (!w.CanReach(best is Litter bl ? bl.zone : ((Bin)best).zone)) { g.Toast("Robotlar merdiven çıkamıyor. Önce Merdiven Paleti araştırılmalı.", true); return; }
                w.Order(best); g.Toast($"{w.title}: görev alındı."); Sfx.Play(false); return;
            }
            if (best is Litter) { g.Toast("Önce bir temizlik görevlisi seç, sonra çöpe tıkla."); return; }
            Select(best); if (best != null) Sfx.Play(false);
        }

        void Place(Ray ray, bool over, Mouse m, Keyboard k)
        {
            var g = Game.I; int v = g.map.View; float y = Mathf.Max(0, v) * SchoolMap.FloorH;
            if (k != null && k.rKey.wasPressedThisFrame) ghostYaw += 90;
            if (new Plane(Vector3.up, new Vector3(0, y, 0)).Raycast(ray, out float t)) ghost.transform.SetPositionAndRotation(ray.GetPoint(t), Quaternion.Euler(0, ghostYaw, 0));
            var p = ghost.transform.position; ghostZone = g.map.ZoneAt(p, v, .3f);
            valid = ghostZone >= 0 && g.map.zones[ghostZone].kind != ZoneKind.Merdiven && !g.bins.Exists(b => (b.transform.position - p).sqrMagnitude < (placing == BinKind.GeriDonusum || b.kind == BinKind.GeriDonusum ? 3.2f : .8f));
            if (tint != valid) { tint = valid; var r = ghost.GetComponent<Renderer>(); var a = new Material[r.sharedMaterials.Length]; System.Array.Fill(a, valid ? okMat : badMat); r.sharedMaterials = a; }
            ghost.SetActive(!over);
            if (m.rightButton.wasReleasedThisFrame && !Camera.main.GetComponent<CameraRig>().Dragged) { Cancel(); return; }
            if (over || !m.leftButton.wasPressedThisFrame) return;
            if (!valid) { g.Toast("Buraya konulamaz.", true); return; }
            g.PlaceBin(placing.Value, ghostZone, p, ghostYaw);
        }
    }
}
