using System;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Tam ekran, soldan sağa açılan araştırma ağacı. Açıkken oyun durur.</summary>
    public partial class UI
    {
        RectTransform tree, treeArea, detail; TreeGraphic trunk; readonly NodeGraphic[] nodes = new NodeGraphic[Tech.All.Length]; readonly Text[] nodeCost = new Text[Tech.All.Length], branchTxt = new Text[5]; Text treeMoney, treeCount; int picked = Tech.Robot, hovered = -1, shownNode = -1, treeSeen = -1;
        static readonly Color Good = Data.Hex("2E7D4F"), Paper = Data.Hex("F4EFE1"); static readonly Color[] TeamColor = { Data.Hex("B3202C"), Data.Hex("1F5FBF") };
        public bool TreeOpen => tree && tree.gameObject.activeSelf;

        public void ToggleTree(bool on)
        {
            if (on == TreeOpen) return; CloseDrop(); if (!tree) BuildTree(); if (on) { Open(-1); Interaction.I.Cancel(); }
            tree.gameObject.SetActive(on); tree.SetAsLastSibling(); toasts.SetAsLastSibling(); Game.I.blocked = on; treeSeen = -1; hovered = -1; TabLook(5, on);
            if (on && Game.I.State(picked) == TechState.Tamam) { int f = Array.FindIndex(Tech.All, n => Game.I.State(Array.IndexOf(Tech.All, n)) == TechState.Acik); if (f >= 0) picked = f; }
        }
        void BuildTree()
        {
            var g = Game.I; tree = Fill(Box(root, Paper, "Arastirma agaci"), 0, 0, 0, 0); tree.GetComponent<Image>().sprite = null; tree.gameObject.SetActive(false);
            var head = Box(tree, Dark, "Baslik"); head.GetComponent<Image>().sprite = null; head.anchorMin = new Vector2(0, 1); head.anchorMax = Vector2.one; head.pivot = new Vector2(.5f, 1); head.sizeDelta = new Vector2(0, 64); head.anchoredPosition = Vector2.zero;
            At(Txt(head, "Araştırma", 28, Color.white).rectTransform, new Vector2(0, .5f), new Vector2(28, 0), new Vector2(170, 60)); treeCount = Txt(head, "", 18, new Color(1, 1, 1, .6f)); At(treeCount.rectTransform, new Vector2(0, .5f), new Vector2(200, -2), new Vector2(260, 60));
            treeMoney = Txt(head, "", 25, Lime, TextAnchor.MiddleRight); At(treeMoney.rectTransform, new Vector2(1, .5f), new Vector2(-86, 0), new Vector2(280, 60)); At((RectTransform)Btn(head, "X", Mid, Color.white, () => ToggleTree(false), 20).transform, new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(46, 44));

            treeArea = At(New("Agac", tree), Vector2.zero, Vector2.zero, TreeGraphic.Size); trunk = treeArea.gameObject.AddComponent<TreeGraphic>(); trunk.raycastTarget = false;
            for (int b = 0; b < 5; b++) { branchTxt[b] = Txt(treeArea, "", 20, Color.Lerp(Tech.BranchColor[b], Color.black, .28f)); branchTxt[b].fontStyle = FontStyle.Bold; Place(branchTxt[b].rectTransform, new Vector2(332, TreeGraphic.LaneY(b) + 60), new Vector2(300, 30)); }
            var disc = New("Kok", treeArea); Place(disc, TreeGraphic.Root, Vector2.one * 100); disc.gameObject.AddComponent<RootGraphic>().raycastTarget = false; Txt(disc, "Okul", 19, Color.white, TextAnchor.MiddleCenter);
            for (int i = 0; i < Tech.All.Length; i++)
            {
                int k = i; var n = Tech.All[i]; var r = New(n.name, treeArea); Place(r, n.pos, new Vector2(84, 84)); var ng = r.gameObject.AddComponent<NodeGraphic>(); ng.id = i; ng.State = g.State(i); nodes[i] = ng; r.gameObject.AddComponent<Hover>().On = on => { if (on) hovered = k; else if (hovered == k) hovered = -1; };
                var bt = r.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None; bt.navigation = new Navigation { mode = Navigation.Mode.None }; bt.onClick.AddListener(() => { picked = k; Sfx.Play(false); });
                // Ad ve durum yuvarlağın sağında durur, çizgi yazıdan sonra devam eder
                var tag = New("Etiket", treeArea); var t = Txt(tag, n.name, 17, Ink, TextAnchor.LowerLeft); t.fontStyle = FontStyle.Bold; t.lineSpacing = .85f; float w = Mathf.Min(144, t.preferredWidth + 2); bool two = t.preferredWidth > 142;
                tag.anchorMin = tag.anchorMax = Vector2.zero; tag.pivot = new Vector2(0, .5f); tag.anchoredPosition = n.pos + new Vector2(42, 0); tag.sizeDelta = new Vector2(w, two ? 66 : 46); Fill(t.rectTransform, 0, 21);
                nodeCost[i] = Txt(tag, "", 16, Soft, TextAnchor.LowerLeft); nodeCost[i].horizontalOverflow = HorizontalWrapMode.Overflow; Fill(nodeCost[i].rectTransform, 0, 1); trunk.outX[i] = n.pos.x + 42 + Mathf.Max(w, 62) + 8;
            }
            for (int i = 0; i < nodes.Length; i++) nodes[i].transform.SetAsLastSibling();

            detail = Box(tree, Card, "Ayrinti"); detail.anchorMin = new Vector2(1, 0); detail.anchorMax = Vector2.one; detail.pivot = new Vector2(1, .5f); detail.offsetMin = new Vector2(-384, 16); detail.offsetMax = new Vector2(-16, -80); Stack(detail, 22, 14);
        }
        static RectTransform New(string n, Transform p) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); return r; }
        static void Place(RectTransform r, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = Vector2.one * .5f; r.anchoredPosition = pos; r.sizeDelta = size; }
        static void Stack(RectTransform r, int pad, float gap) { var v = r.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(pad, pad, pad, pad); v.spacing = gap; v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false; }

        void UpdateTree()
        {
            var g = Game.I; var full = tree.rect.size; float s = Mathf.Min((full.x - 392) / TreeGraphic.Size.x, (full.y - 72) / TreeGraphic.Size.y); treeArea.localScale = Vector3.one * s; treeArea.anchoredPosition = new Vector2(Mathf.Max(0, (full.x - 388 - TreeGraphic.Size.x * s) / 2), Mathf.Max(0, (full.y - 64 - TreeGraphic.Size.y * s) / 2));
            int show = hovered >= 0 ? hovered : picked;
            foreach (var n in nodes) { var tm = Array.Find(g.teams, x => x.project == n.id); n.Set(n.id == picked, tm != null ? tm.progress / tm.need : 0, !Tech.IsEndless(n.id) && g.hint[n.id]); }
            if (treeSeen == g.version && shownNode == show) return;
            if (treeSeen != g.version)
            {
                treeMoney.text = Data.TL(g.money); int done = 0; for (int i = 0; i < g.tech.Length; i++) if (g.tech[i]) done++; treeCount.text = $"{done} / 26"; for (int b = 0; b < 5; b++) branchTxt[b].text = Tech.BranchName[b];
                for (int i = 0; i < nodes.Length; i++)
                {
                    var st = nodes[i].State = g.State(i); var c = nodeCost[i]; c.color = Data.Hex("56635C"); int lv = Tech.IsEndless(i) ? g.Ard(i) : 0;
                    c.text = st switch { TechState.Tamam => "Tamam", TechState.Suruyor => "Sürüyor", TechState.Sirada => $"Sırada {g.queue.IndexOf(i) + 1}.", TechState.Kapandi => "Kapandı", _ => Data.TL(g.Cost(i)) + (lv > 0 ? $"  Sv {lv}" : "") };
                    if (st == TechState.Tamam) c.color = Good; else if (st == TechState.Kapandi || st == TechState.Acik && g.money < g.Cost(i)) c.color = Data.Hex("B23A2E"); else if (st is TechState.Acik or TechState.Suruyor) c.color = Ink;
                }
                trunk.SetVerticesDirty();
            }
            treeSeen = g.version; shownNode = show; BuildDetail(show);
        }
        Text Line(Transform p, string s, int size, Color c) => Txt(p, s, size, c, TextAnchor.UpperLeft);
        /// <summary>Canlı olmayan ince çubuk.</summary>
        void Meter(Transform p, Color c, float v)
        {
            var b = Box(p, new Color(0, 0, 0, .1f), "Cubuk", false); var l = b.gameObject.AddComponent<LayoutElement>(); l.minHeight = l.preferredHeight = 8; v = Mathf.Clamp01(v); if (v < .02f) return;
            var f = Box(b, c, "Dolgu", false); f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(v, 1); f.offsetMin = f.offsetMax = Vector2.zero;
        }
        RectTransform Group(Transform p, float gap) { var r = New("Grup", p); Stack(r, 0, gap); return r; }
        void BuildDetail(int i)
        {
            for (int c = detail.childCount - 1; c >= 0; c--) { var o = detail.GetChild(c).gameObject; o.SetActive(false); Destroy(o); }
            var g = Game.I; var n = Tech.All[i]; var st = g.State(i); var col = Tech.BranchColor[n.branch]; bool endless = Tech.IsEndless(i), open = st is TechState.Acik or TechState.Kilitli or TechState.Sirada;
            var top = New("Ust", detail); top.gameObject.AddComponent<LayoutElement>().minHeight = 72; var ic = New("Ikon", top); At(ic, new Vector2(0, .5f), Vector2.zero, new Vector2(70, 70)); var ng = ic.gameObject.AddComponent<NodeGraphic>(); ng.id = i; ng.small = true; ng.State = st; ng.raycastTarget = false;
            var nm = Txt(top, n.name, 24, Ink); nm.fontStyle = FontStyle.Bold; nm.lineSpacing = .85f; Fill(nm.rectTransform, 84);
            Line(detail, n.effect + (endless && g.Ard(i) > 0 ? $" (şu an {g.Ard(i)}. seviye)" : ""), 20, Ink); Line(detail, n.desc, 16, Soft);
            if (st == TechState.Kilitli)
            {
                string req = ""; foreach (int p in n.all) if (!g.Has(p)) req += (req == "" ? "" : ", ") + Tech.All[p].name; if (n.any.Length > 0 && !Array.Exists(n.any, x => g.Has(x))) req = $"{Tech.All[n.any[0]].name} ya da {Tech.All[n.any[1]].name}";
                Line(detail, "Önce: " + req, 17, Red);
            }
            if (n.excl >= 0 && st != TechState.Tamam) Line(detail, st == TechState.Kapandi ? $"{Tech.All[n.excl].name} seçildiği için kapandı." : $"Seçersen {Tech.All[n.excl].name} kapanır.", 17, Red);
            if (!endless && st is not (TechState.Tamam or TechState.Kapandi))
            {
                var b = Box(detail, Data.Hex("FFF3D0"), "Ipucu", false); Stack(b, 14, 7); var h = g.Hint(i);
                if (g.hint[i]) Line(b, "İpucu bulundu: %40 daha kısa sürer", 17, Data.Hex("7A5600")); else { Line(b, "İpucu: " + h.text, 17, Data.Hex("7A5600")); if (h.need > 1) { Meter(b, Amber, h.cur / h.need); Line(b, $"{Mathf.Min(h.cur, h.need):#,0} / {h.need:#,0}".Replace(',', '.'), 15, Data.Hex("7A5600")); } }
            }
            void Action(string s, Color c, Action a, bool can) { var b = Btn(detail, s, c, Color.white, a, 18); b.interactable = can; b.gameObject.AddComponent<LayoutElement>().minHeight = 48; }
            if (st == TechState.Suruyor) { var t = Array.Find(g.teams, x => x.project == i); Meter(detail, col, t.progress / t.need); Line(detail, $"{t.name}, kalan {Hours(t.need - t.progress)}", 17, Soft); }
            if (open) Line(detail, Data.TL(g.Cost(i)), 24, g.money < g.Cost(i) ? Red : Ink).fontStyle = FontStyle.Bold;
            if (st == TechState.Acik) for (int k = 0; k < 2; k++) { int tm = k; if (!g.teams[k].Busy) Action($"{g.teams[k].name}, {Hours(g.Minutes(k, i))}", TeamColor[k], () => g.Research(tm, i), g.money >= g.Cost(i)); }
            if (st == TechState.Sirada) Action("Sıradan çıkar", Red, () => g.Dequeue(i), true); else if (g.CanQueue(i)) Action("Sıraya ekle", Mid, () => g.Enqueue(i), true);

            New("Bosluk", detail).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            for (int k = 0; k < 2; k++)
            {
                var t = g.teams[k]; var r = Group(detail, 5); Line(r, $"{t.name}  <color=#6B7A72>{t.Level}. seviye</color>", 17, Ink);
                Line(r, t.Busy ? t.building ? "Robot üretiyor" : Tech.All[t.project].name : "Boşta", 16, t.Busy ? Soft : Good); if (t.Busy) Meter(r, TeamColor[k], t.progress / t.need);
            }
            if (g.queue.Count > 0) { string q = "Sırada: "; for (int k = 0; k < g.queue.Count; k++) q += (k > 0 ? ", " : "") + Tech.All[g.queue[k]].name; Line(detail, q, 16, Soft); }
        }
        static string Hours(float m) => m < 60 ? $"{Mathf.CeilToInt(m)} dk" : $"{m / 60:0.#} saat".Replace('.', ',');
    }
}
