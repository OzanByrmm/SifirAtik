using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>F1 ile açılan deneme paneli. Yalnızca editörde ve geliştirme sürümünde vardır.</summary>
    public partial class UI
    {
        RectTransform admin; public bool AdminOpen => admin;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        AdminBus adminBus; GameAdmin adminCmds; readonly System.Collections.Generic.List<(string id, Image im)> adminToggles = new();
        public void ToggleAdmin()
        {
            if (admin) { Destroy(admin.gameObject); admin = null; return; } var g = Game.I; if (adminBus == null) { adminBus = new AdminBus(); adminBus.Register(adminCmds = new GameAdmin(g)); }
            admin = Box(root, Dark, "Yonetici"); admin.anchorMin = Vector2.zero; admin.anchorMax = new Vector2(0, 1); admin.pivot = new Vector2(0, .5f); admin.offsetMin = new Vector2(14, 14); admin.offsetMax = new Vector2(474, -80); Lift(admin); Fill(Txt(admin, "Deneme paneli", 21, Color.white, TextAnchor.UpperLeft).rectTransform, 20, 0, 60, 14); At((RectTransform)Btn(admin, "X", Clear, Dim, ToggleAdmin).transform, Vector2.one, new Vector2(-8, -8), new Vector2(44, 40));
            var view = Fill(Box(admin, new Color(1, 1, 1, .004f), "Gorunum"), 12, 12, 12, 54); view.gameObject.AddComponent<RectMask2D>(); var c = New("Icerik", view); c.anchorMin = new Vector2(0, 1); c.anchorMax = Vector2.one; c.pivot = new Vector2(.5f, 1); var sr = admin.gameObject.AddComponent<ScrollRect>(); sr.content = c; sr.viewport = view; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            float y = 0; string group = null; int col = 0; const float w = 216, h = 34; adminToggles.Clear();
            foreach (var s in adminBus.Systems) foreach (var o in s.Options())
                {
                    if (o.Group != group) { if (col > 0) { y += h + 4; col = 0; } group = o.Group; At(Txt(c, group, 15, Dim, TextAnchor.LowerLeft).rectTransform, new Vector2(0, 1), new Vector2(4, -y), new Vector2(400, 28)); y += 32; }
                    var cmd = o.Command; var b = Btn(c, o.Label, Mid, Color.white, () => { adminBus.Send(cmd, out var m); if (m != "") g.Toast(m); AdminLook(); }, 15); b.GetComponentInChildren<Label>().Wrap = false; At((RectTransform)b.transform, new Vector2(0, 1), new Vector2(col * (w + 4), -y), new Vector2(w, h)); if (adminCmds.On(cmd.Id) != null) adminToggles.Add((cmd.Id, b.GetComponent<Image>())); if (++col == 2) { col = 0; y += h + 4; }
                }
            c.sizeDelta = new Vector2(0, y + h + 8); AdminLook();
        }
        void AdminLook() { if (!admin) return; foreach (var (id, im) in adminToggles) { bool on = adminCmds.On(id) == true; im.color = on ? Lime : Mid; im.GetComponentInChildren<Label>().color = on ? Dark : Color.white; } }
#else
        public void ToggleAdmin() { }
#endif
    }
}
