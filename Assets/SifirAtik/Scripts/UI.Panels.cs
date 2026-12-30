using System;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Sağdaki yan panel ve seçim kartı.</summary>
    public partial class UI
    {
        RobotSpec design = RobotSpec.Default;

        public void Open(int t)
        {
            if (t == 5) { ToggleTree(true); return; } CloseDrop(); open = t; side.gameObject.SetActive(t >= 0); for (int i = 0; i < 7; i++) TabLook(i, i == t);
            if (t >= 0) { content.anchoredPosition = Vector2.zero; Build(); }
        }
        RectTransform Row(float h, Color? c = null) { var r = Box(content, c ?? Card, "Satir"); var l = r.gameObject.AddComponent<LayoutElement>(); l.preferredHeight = h; l.minHeight = h; return r; }
        void Head(string s, string right = "") { var r = Row(34, Clear); Fill(Txt(r, s, 18, Good, TextAnchor.LowerLeft).rectTransform, 6, 2); if (right != "") Fill(Txt(r, right, 15, Soft, TextAnchor.LowerRight).rectTransform, 0, 3, 8); }
        Label Live(RectTransform r, Func<string> f, int size, Color c, TextAnchor a, float l = 18, float b = 0, float rr = 14, float t = 0) { var x = Txt(r, "", size, c, a); Fill(x.rectTransform, l, b, rr, t); Bind(() => x.text = f()); return x; }
        const float BtnW = 116;
        /// <summary>Ad, tek cümle açıklama ve sağda tek düğme. Yükseklik yazıya göre ayarlanır.</summary>
        RectTransform Item(string title, string desc, string btn = null, Action act = null, Func<bool> can = null, Color? bc = null)
        {
            float right = btn == null ? 16 : BtnW + 26, w = 452 - 18 - right; var r = Row(60); var a = Txt(r, title, 19, Ink, TextAnchor.UpperLeft); var b = Txt(r, desc, 15, Soft, TextAnchor.UpperLeft);
            float ha = Tall(a, w), hb = desc == "" ? 0 : Tall(b, w), h = Mathf.Max(60, ha + hb + 22); var l = r.GetComponent<LayoutElement>(); l.preferredHeight = l.minHeight = h; float top = (h - ha - hb) / 2; Fill(a.rectTransform, 18, 0, right, top); Fill(b.rectTransform, 18, 0, right, top + ha);
            if (btn != null) { var x = Btn(r, btn, bc ?? Good, Color.white, act, 17); At((RectTransform)x.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(BtnW, 42)); if (can != null) Bind(() => x.interactable = can()); }
            return r;
        }
        static float Tall(Label t, float w) => t.Tall(w);
        /// <summary>Ad, değer ve altında ince çubuk.</summary>
        void Gauge(RectTransform r, float x, float y, float w, string name, Func<string> v, Color c, Func<float> f, int size = 16)
        {
            var o = At(New("Olcer", r), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, 34)); Txt(o, name, size, Ink, TextAnchor.UpperLeft); Live(o, v, size, Ink, TextAnchor.UpperRight, 0, 0, 0); var b = Bar(o, c, f); b.anchorMin = Vector2.zero; b.anchorMax = new Vector2(1, 0); b.pivot = Vector2.zero; b.anchoredPosition = Vector2.zero; b.sizeDelta = new Vector2(0, 7); b.GetComponent<Image>().color = new Color(0, 0, 0, .1f);
        }

        void Build()
        {
            for (int i = content.childCount - 1; i >= 0; i--) { var c = content.GetChild(i); c.gameObject.SetActive(false); Destroy(c.gameObject); }
            panel.Clear(); target = panel; sideTitle.text = Tabs[open];
            switch (open) { case 0: Shop(); break; case 1: Staff(); break; case 2: Income(); break; case 3: School(); break; case 4: Robots(); break; case 6: Goals(); break; }
        }
        void Shop()
        {
            var g = Game.I;
            for (int i = 0; i < 3; i++) { var k = (BinKind)i; int cost = Data.BinCost[i]; Item(Data.BinName[i], Data.BinDesc[i], Data.TL(cost), () => Interaction.I.StartPlacing(k), () => g.money >= cost); }
            Item($"Çöp poşeti: {g.bags}", g.autoBags ? "Azalınca kendiliğinden alınıyor" : "20 poşet alır", Data.TL(150), () => g.BuyBags(), () => g.money >= 150);
            { var r = Row(44, Clear); var b = Btn(r, g.autoBags ? "Otomatik poşet alımı açık" : "Otomatik poşet alımı kapalı", g.autoBags ? Data.Hex("CFE6B8") : Data.Hex("E4DFCF"), Ink, () => { g.autoBags = !g.autoBags; g.version++; }, 16); Fill((RectTransform)b.transform, 0, 2, 0, 2); }
            Item("Depo genişletme", "+300 kg yer", Data.TL(4000), g.BuyStorage, () => g.money >= 4000);
            if (g.posters < 3) Item($"Afiş ({g.posters}/3)", "Bilinci artırır, unutmayı yavaşlatır", Data.TL(1500), g.BuyPosters, () => g.money >= 1500);
        }
        void Staff()
        {
            var g = Game.I; Head("Temizlik", $"Günlük gider {Data.TL(g.Wages)}"); foreach (var c in g.collectors) if (!c.robot && !c.temp) Worker(c);
            Head("Ayrıştırma"); foreach (var s in g.sorters) { var x = s; var r = Item(s.title, $"Beceri {Num(x.skill)}, {Data.TL(x.salary)}/gün"); Small(r, "Çıkar", -8, Red, () => g.Fire(x)); }
            Head("İş başvuruları"); foreach (var c in g.candidates) { var x = c; Item(c.name, $"{(c.sorter ? "Ayrıştırıcı" : "Temizlik görevlisi")}\nBeceri {Num(c.skill)}, {Data.TL(c.salary)}/gün", "İşe al", () => g.Hire(x), () => g.money >= x.salary); }
        }
        static string Num(float v) => v.ToString("0.0#", new System.Globalization.CultureInfo("tr-TR"));
        void Depot()
        {
            var g = Game.I;
            {
                var r = Row(64, Clear); var b = Btn(r, "", Good, Color.white, () => g.Sell(-1), 21); Fill((RectTransform)b.transform, 0, 4, 0, 4); var bt = b.GetComponentInChildren<Label>();
                Bind(() => { float s = 0; for (int i = 0; i < Data.WasteCount; i++) s += g.stock[i] * g.UnitPrice(i); bt.text = g.StockTotal > 0 ? $"Hepsini sat ({Data.TL(s)})" : "Satacak bir şey yok"; b.interactable = g.StockTotal > 0; });
            }
            for (int i = 0; i < Data.WasteCount; i++)
            {
                int k = i; var r = Row(52); At(Box(r, Data.WasteColor[i], "Renk", false), new Vector2(0, .5f), new Vector2(16, 0), new Vector2(22, 22)); Fill(Txt(r, Data.WasteName[i], 18, Ink).rectTransform, 50);
                Live(r, () => $"{g.stock[k]} kg", 18, Ink, TextAnchor.MiddleRight, 0, 0, 212); string tr = g.price[k] > g.lastPrice[k] + .05f ? " <color=#2E7D4F>▲</color>" : g.price[k] < g.lastPrice[k] - .05f ? " <color=#B23A2E>▼</color>" : "";
                Live(r, () => $"{g.UnitPrice(k):0.#} ₺{tr}" + (k == 6 || g.stock[k] == 0 || g.quality[k] is >= .9f and < 1.1f ? "" : g.quality[k] >= 1.1f ? "\n<color=#2E7D4F>temiz</color>" : "\n<color=#B23A2E>kirli</color>"), 15, Soft, TextAnchor.MiddleRight, 0, 0, 122);
                var b = Btn(r, i == 6 ? "Bertaraf" : "Sat", i == 6 ? Mid : Good, Color.white, () => g.Sell(k), 16); At((RectTransform)b.transform, new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(96, 36)); Bind(() => b.interactable = g.stock[k] > 0);
            }
            {
                var r = Row(92); Live(r, () => $"Ayrıştırılmayı bekleyen {g.MixedTotal} kg", 17, Ink, TextAnchor.UpperLeft, 18, 0, 14, 12); Live(r, () => $"Bugün atılan: <color=#2E7D4F>{g.rightToday} doğru</color>, <color=#A9720A>{g.wrongToday} yanlış</color>, <color=#B23A2E>{g.litterToday} yere</color>", 15, Soft, TextAnchor.UpperLeft, 18, 0, 14, 37);
                var bg = Box(r, new Color(0, 0, 0, .1f), "Cubuk", false); bg.anchorMin = Vector2.zero; bg.anchorMax = new Vector2(1, 0); bg.pivot = Vector2.zero; bg.offsetMin = new Vector2(18, 14); bg.offsetMax = new Vector2(-18, 24); Color[] cs = { Data.Hex("4FA83D"), Amber, Red }; var part = new RectTransform[3]; for (int i = 0; i < 3; i++) { part[i] = Box(bg, cs[i], "Pay", false); part[i].GetComponent<Image>().sprite = null; }
                Bind(() => { float[] v = { g.rightToday, g.wrongToday, g.litterToday }; float t = Mathf.Max(1, v[0] + v[1] + v[2]), x = 0; for (int i = 0; i < 3; i++) { part[i].anchorMin = new Vector2(x, 0); x += v[i] / t; part[i].anchorMax = new Vector2(x, 1); part[i].offsetMin = part[i].offsetMax = Vector2.zero; } });
            }
            if (g.batchLog.Count > 0) { Head("Son partiler"); int n = Mathf.Min(3, g.batchLog.Count); var r = Row(18 + n * 40); Live(r, () => string.Join("\n", g.batchLog.GetRange(0, Mathf.Min(n, g.batchLog.Count))), 15, Ink, TextAnchor.MiddleLeft); }
        }
        void Teaching()
        {
            var g = Game.I;
            { var r = Row(112); Gauge(r, 18, 12, 416, "Bilgi: doğru kutuyu tanır", () => $"%{g.Know * 100:0}", Data.Hex("2F78C4"), () => g.Know); Gauge(r, 18, 60, 416, "Alışkanlık: kutuya kadar yürür", () => $"%{g.Habit * 100:0}", Data.Hex("4FA83D"), () => g.Habit); }
            if (g.educator) { var r = Row(44, Data.Hex("E3EFDC")); Live(r, () => g.educator ? g.educator.Status : "", 16, Ink, TextAnchor.MiddleLeft); }
            for (int i = 0; i < 3; i++) { int k = i; var t = Data.Trainings[i]; Item(t.name, $"+%{t.gain * 100 * Pace.Learn * g.LearnBoost * g.TrainBoost * (g.Has(Tech.Kultur) ? 1.5f : 1):0} bilgi, 7 sınıf, {t.minutes} dk", Data.TL(g.TrainingCost(k)), () => g.CallTraining(k), () => g.money >= g.TrainingCost(k) && !g.educator); }

            int all = 0; foreach (int x in g.lgAll) all += x; Head("Sınıf ligi", g.champion >= 0 ? $"Kupa {g.ClassName(g.champion)} sınıfında" : $"Ödüle {g.LeagueLeft} gün");
            var l = Row(all < 60 ? 60 : 196); if (all < 60) { Fill(Txt(l, "Haftanın ligi yeni başladı. Atığını en doğru ayıran sınıf kazanır.", 15, Soft).rectTransform, 18, 0, 16); return; }
            for (int i = 0; i < 5; i++)
            {   // İlk dört ve sonuncu
                int k = i; var o = At(New("Sira", l), new Vector2(0, 1), new Vector2(18, -10 - i * 36), new Vector2(416, 32)); int C() { var rk = g.Ranking(); return rk[k < 4 ? k : rk.Count - 1]; } int c = C(); Bind(() => c = C());
                Live(o, () => k < 4 ? $"{k + 1}." : "21.", 16, Soft, TextAnchor.MiddleLeft, 0); Live(o, () => g.ClassName(c), 17, Ink, TextAnchor.MiddleLeft, 36); Live(o, () => $"%{g.Score(c) * 100:0}", 16, Ink, TextAnchor.MiddleRight, 0, 0, 0);
                var b = Bar(o, k == 0 ? Amber : k == 4 ? Red : Data.Hex("8FC97A"), () => g.Score(c)); b.anchorMin = new Vector2(0, .5f); b.anchorMax = new Vector2(1, .5f); b.pivot = new Vector2(.5f, .5f); b.offsetMin = new Vector2(140, -4); b.offsetMax = new Vector2(-56, 4); b.GetComponent<Image>().color = new Color(0, 0, 0, .1f);
            }
        }
        void Robots()
        {
            var g = Game.I;
            for (int i = 0; i < 2; i++)
            {
                var t = g.teams[i]; var r = Row(76); Gauge(r, 18, 12, 416, t.name, () => $"{t.Level}. seviye", TeamColor[i], () => t.Busy ? t.progress / t.need : 0, 17);
                Live(r, () => !t.Busy ? "Boşta" : $"{(t.building ? "Robot üretiyor" : Tech.All[t.project].name)}, kalan {Hours(t.need - t.progress)}", 15, Soft, TextAnchor.LowerLeft, 18, 8);
            }
            if (!g.Has(Tech.Robot)) { Item("Henüz robot yok", "Önce Temizlik Robotu Prototipi araştırılmalı", "Araştır", () => { picked = Tech.Robot; ToggleTree(true); }); return; }
            Head("Yeni robot", $"Bakım {Data.TL(g.Upkeep)}/gün"); var d = Row(436); int free = g.teams[0].Busy && !g.teams[1].Busy ? 1 : 0;
            var im = At(New("Onizleme", d), new Vector2(0, 1), new Vector2(12, -12), new Vector2(214, 170)); im.gameObject.AddComponent<RawImage>().texture = RobotPreview.Show(free, design);
            Gauge(d, 244, 22, 190, "Taşıma", () => $"{design.Cap}", Data.Hex("4FA83D"), () => design.Cap / 55f); Gauge(d, 244, 72, 190, "Hız", () => $"%{design.Speed * 100:0}", Data.Hex("2F78C4"), () => design.Speed / 1.25f); Gauge(d, 244, 122, 190, "Şarj", () => $"%{design.Charge * 100:0}", Amber, () => design.Charge / 1.8f);
            for (int p = 0; p < 4; p++)
            {
                int k = p; At(Txt(d, RobotSpec.SlotName[p], 15, Soft).rectTransform, new Vector2(0, 1), new Vector2(18 + p % 2 * 212, -188 - p / 2 * 68), new Vector2(200, 22)); var b = Picker(d, () => RobotSpec.Part(k, design[k]).title, x => PartDrop(x, k)); At(b, new Vector2(0, 1), new Vector2(16 + p % 2 * 212, -211 - p / 2 * 68), new Vector2(208, 40));
            }
            At(Live(d, () => $"{Data.TL(g.RobotPrice(design))}  <color=#6B7A72>ve depodan {g.RobotKg} kg metal, {g.RobotKg} kg plastik</color>", 16, Ink, TextAnchor.MiddleLeft).rectTransform, new Vector2(0, 1), new Vector2(18, -332), new Vector2(420, 30));
            for (int i = 0; i < 2; i++) { int k = i; var b = Btn(d, (i == 0 ? "Borusan" : "Ay Yıldız") + " üretsin", TeamColor[i], Color.white, () => g.BuildRobot(k, design), 17); At((RectTransform)b.transform, new Vector2(0, 1), new Vector2(16 + i * 212, -376), new Vector2(208, 46)); Bind(() => b.interactable = !g.teams[k].Busy && g.money >= g.RobotPrice(design)); }
            if (g.Robots > 0) { Head("Robotlar", $"{g.Robots} / {g.MaxRobots}"); foreach (var c in g.collectors) if (c.robot) Worker(c); }
        }
        void PartDrop(RectTransform from, int p)
        {
            var l = new System.Collections.Generic.List<Choice>();
            for (int i = 0; i < 3; i++) { int k = i; var s = design; s[p] = i; int diff = Game.I.RobotPrice(s) - Game.I.RobotPrice(design); bool ok = RobotSpec.Unlocked(p, i); l.Add(new Choice { text = RobotSpec.Part(p, i).title, note = ok ? RobotSpec.Part(p, i).description + (diff == 0 ? "" : $"  {(diff > 0 ? "+" : "")}{Data.TL(diff)}") : RobotSpec.Need(p, i), on = design[p] == i, can = ok, pick = () => { design[p] = k; Game.I.version++; } }); }
            Drop(from, 520, RobotSpec.SlotName[p], l);
        }
        void Goals()
        {
            var g = Game.I;
            for (int i = 0; i < Data.Certs.Length; i++)
            {
                var c = Data.Certs[i]; if (i != g.cert) { var o = Row(46, i < g.cert ? Data.Hex("DDF0C8") : Card); Fill(Txt(o, c.name, 18, i < g.cert ? Good : Soft).rectTransform, 18); Fill(Txt(o, i < g.cert ? "Alındı" : Data.TL(c.reward), 15, i < g.cert ? Good : Soft, TextAnchor.MiddleRight).rectTransform, 0, 0, 18); continue; }
                int n = 2 + (c.robots > 0 ? 1 : 0) + (c.clean > 0 ? 1 : 0); var r = Row(54 + n * 44); Fill(Txt(r, c.name + " Sıfır Atık Belgesi", 19, Ink, TextAnchor.UpperLeft).rectTransform, 18, 0, 0, 12); Fill(Txt(r, "Ödül " + Data.TL(c.reward), 16, Good, TextAnchor.UpperRight).rectTransform, 0, 0, 18, 15); int y = 0;
                void G(string s, Func<string> v, Func<float> f) => Gauge(r, 18, 48 + 44 * y++, 416, s, v, Good, f, 15); G("Geri kazanım", () => $"{g.recycledKg:0} / {c.kg} kg", () => g.recycledKg / c.kg); G("Bilinç", () => $"%{g.Awareness * 100:0} / {c.aware * 100:0}", () => g.Awareness / c.aware);
                if (c.robots > 0) G("Robot", () => $"{g.Robots} / {c.robots}", () => (float)g.Robots / c.robots); if (c.clean > 0) G("Temizlik", () => $"%{g.Clean:0} / {c.clean:0}", () => g.Clean / c.clean);
            }
            Head("Takvim", $"{Game.SeasonName[g.Season]}, {g.Term}. dönem"); { var r = Row(18 + 4 * 28); Live(r, () => { string s = "Yarın"; for (int i = 0; i < 3; i++) { var n = g.NextSpecial(i).d; s += "\n" + (n ? n.title : ""); } return s; }, 17, Ink, TextAnchor.MiddleLeft).Leading = 1.15f; Live(r, () => { string s = g.Forecast(true); for (int i = 0; i < 3; i++) s += "\n" + Days(g.NextSpecial(i).left); return s; }, 17, Soft, TextAnchor.MiddleRight, 0, 0, 18).Leading = 1.15f; }
            { var r = Row(44, Clear); var b = Btn(r, "Yıl takvimini aç", Data.Hex("E4DFCF"), Ink, ToggleCalendar, 16); Fill((RectTransform)b.transform, 0, 2, 0, 2); }
            Head("Bugüne kadar"); { var r = Row(18 + 4 * 28); Txt(r, "Kurtarılan ağaç\nToplam satış\nYerden toplanan\nTemiz parti", 17, Ink).rectTransform.offsetMin = new Vector2(18, 0); r.GetComponentInChildren<Label>().Leading = 1.15f; Live(r, () => $"{g.Trees:0.#}\n{Data.TL(g.totalSales)}\n{g.stat.picked}\n{g.stat.clean}", 17, Soft, TextAnchor.MiddleRight, 0, 0, 18).Leading = 1.15f; }
        }
        /// <summary>Satırın sağ üstünde zeminsiz küçük düğme.</summary>
        void Small(RectTransform r, string s, float x, Color tc, Action a, Func<bool> can = null) { var b = Btn(r, s, Clear, tc, a, 16); At((RectTransform)b.transform, Vector2.one, new Vector2(x, -6), new Vector2(74, 30)); if (can != null) Bind(() => b.interactable = can()); }
        void Worker(Collector c)
        {
            var g = Game.I; var r = Row(112); Fill(Txt(r, c.title, 19, Ink, TextAnchor.UpperLeft).rectTransform, 18, 0, 170, 10);
            Live(r, () => (c.robot ? $"Şarj %{c.battery * 100:0}, yıpranma %{c.wear * 100:0}" : Data.TL(c.salary)) + ", " + c.StateText, 15, Soft, TextAnchor.UpperLeft, 18, 0, 14, 35);
            if (!c.robot) Small(r, "Çıkar", -8, Red, () => g.Fire(c)); Small(r, "Göster", c.robot ? -8 : -84, Good, () => Show(c), () => c.gameObject.activeSelf); if (c.robot) { var cb = Btn(r, "", Clear, Red, () => c.Service(), 16); At((RectTransform)cb.transform, Vector2.one, new Vector2(-84, -6), new Vector2(150, 30)); var ct = cb.GetComponentInChildren<Label>(); Bind(() => { bool on = c.NeedsCare; cb.gameObject.SetActive(on); if (!on) return; bool bad = c.state == Collector.S.Arizali; ct.text = (bad ? "Tamir " : "Bakım ") + Data.TL(c.CarePrice); ct.color = bad ? Red : Good; cb.interactable = g.money >= c.CarePrice; }); }
            var p = Picker(r, () => Data.AreaName[(int)c.area], x => AreaDrop(x, c)); At(p, Vector2.zero, new Vector2(14, 12), new Vector2(208, 38)); var q = Picker(r, () => Data.DutyName[(int)c.duty], x => DutyDrop(x, c)); At(q, Vector2.zero, new Vector2(230, 12), new Vector2(208, 38));
        }
        void Show(Agent a) { int f = Game.I.map.zones[a.zone].floor; if (f >= 0) Game.I.map.SetView(f); var cam = Camera.main.GetComponent<CameraRig>(); cam.follow = a.transform; cam.dist = Mathf.Min(cam.dist, 32); Interaction.I.Select(a); }

        // ---------- Seçim kartı ----------
        void BuildInfo()
        {
            foreach (Transform t in info) Destroy(t.gameObject); infoB.Clear(); target = infoB; var o = Interaction.I.selected; info.gameObject.SetActive(o != null && Interaction.I.SelT); if (!info.gameObject.activeSelf) return;
            const float w = 268; float h = 0; void Lines(string s, Func<string> f, float tall) { h = tall; Fill(Txt(info, s, 19, Ink, TextAnchor.UpperLeft).rectTransform, 18, 0, 12, 12); Live(info, f, 16, Soft, TextAnchor.UpperLeft, 18, 0, 12, 40); }
            var g = Game.I;
            switch (o)
            {
                case Collector c:
                    Lines(c.title, () => $"{c.StateText}\nTaşıdığı {c.Load} / {c.Cap}" + (c.robot ? $", şarj %{c.battery * 100:0}\nYıpranma %{c.wear * 100:0}" : ""), c.robot ? 214 : 190); var p = Picker(info, () => Data.AreaName[(int)c.area], x => AreaDrop(x, c)); At(p, Vector2.zero, new Vector2(14, 56), new Vector2(w - 28, 38)); var q = Picker(info, () => Data.DutyName[(int)c.duty], x => DutyDrop(x, c)); At(q, Vector2.zero, new Vector2(14, 12), new Vector2(w - 28, 38));
                    var cam = Camera.main.GetComponent<CameraRig>(); var fb = Btn(info, "", Clear, Good, () => { if (cam.follow == c.transform) cam.follow = null; else Show(c); }, 16); At((RectTransform)fb.transform, Vector2.one, new Vector2(-8, -8), new Vector2(66, 30)); var ft = fb.GetComponentInChildren<Label>(); Bind(() => ft.text = cam.follow == c.transform ? "Bırak" : "İzle"); break;
                case Sorter s: Lines(s.title, () => $"Ayrıştırıcı, {Data.TL(s.salary)}/gün\nBugüne kadar {s.sortedCount} kg ayırdı", 92); break;
                case Bin b:
                    Lines(Data.BinName[(int)b.kind], () => $"{b.Count} / {b.Cap} dolu" + (b.kind == BinKind.Cop ? "" : $"\nYanlış atık %{b.Dirt * 100:0} ({Bin.DirtText(b.Dirt)})" + (b.Dirt > Data.CleanBatch ? $"\nEn çok {Data.WasteName[(int)b.WorstWaste].ToLower(new System.Globalization.CultureInfo("tr-TR"))}" : "")), b.kind == BinKind.Cop ? 134 : 176);
                    At(Bar(info, Amber, () => b.Fill), Vector2.zero, new Vector2(18, 60), new Vector2(w - 36, 8)); var x = Btn(info, $"Kaldır, +{Data.TL(Data.BinCost[(int)b.kind] * .5f)}", Clear, Red, () => g.RemoveBin(b), 16); At((RectTransform)x.transform, Vector2.zero, new Vector2(14, 10), new Vector2(w - 28, 38)); break;
                case Student s: Lines($"{Data.FirstNames[s.index % 16]}, {g.ClassName(s.classNo)}", () => $"Bilgi %{s.know * 100:0}, alışkanlık %{s.habit * 100:0}\n{(s.habit < .4f ? s.know < .5f ? "Çöpünü yere atabilir" : "Kutu yakınsa doğru atar" : s.know < .5f ? "Kutuya atar ama karıştırır" : "Atığını doğru kutuya atar")}", 112); At(Bar(info, Data.Hex("4FA83D"), () => s.awareness), Vector2.zero, new Vector2(18, 16), new Vector2(w - 36, 8)); break;
            }
            info.sizeDelta = new Vector2(w, h);
        }
    }

    /// <summary>Robotik panelindeki dönen robot. Kendi kamerasıyla küçük bir resme çizilir, panel kapanınca durur.</summary>
    public class RobotPreview : MonoBehaviour
    {
        static RobotPreview I; Camera cam; RenderTexture rt; Transform model; int key = -1;
        public static Texture Show(int team, RobotSpec s)
        {
            if (!I) { I = new GameObject("Robot önizleme").AddComponent<RobotPreview>(); I.Make(); }
            int k = team * 100 + s.Code; if (I.key != k) { float a = I.model ? I.model.localEulerAngles.y : 25; if (I.model) Destroy(I.model.gameObject); I.model = Art.Robot(I.transform, team, s); I.model.localEulerAngles = new Vector3(0, a, 0); I.key = k; }
            return I.rt;
        }
        void Make()
        {
            transform.position = new Vector3(0, 600, 0); rt = new RenderTexture(428, 340, 16) { antiAliasing = 4 }; cam = new GameObject("Kamera").AddComponent<Camera>(); cam.transform.SetParent(transform, false); cam.transform.localPosition = new Vector3(0, 2.3f, 4.3f); cam.transform.LookAt(transform.position + new Vector3(0, .72f, 0));
            cam.fieldOfView = 27; cam.targetTexture = rt; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Data.Hex("E9EFE2"); cam.farClipPlane = 12; cam.nearClipPlane = .3f; cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderShadows = false;
        }
        void Update() { bool on = UI.I.TabOpen == 4; if (cam.enabled != on) cam.enabled = on; if (on && model) model.Rotate(0, 24 * Time.unscaledDeltaTime, 0); }
        void OnDestroy() { if (rt) rt.Release(); }
    }
}
