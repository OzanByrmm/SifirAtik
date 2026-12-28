using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Gelir paneli: üstte üç bölüm (satış, sipariş ve atölye, kiralama).</summary>
    public partial class UI
    {
        int incomeTab;
        void Income()
        {
            var g = Game.I; string[] n = { "Satış", g.deals.Count > 0 ? $"Sipariş ({g.deals.Count})" : "Sipariş", "Kiralama" }; var top = Row(44, new Color(0, 0, 0, .06f));
            for (int i = 0; i < 3; i++) { int k = i; bool on = incomeTab == i; var b = Btn(top, n[i], on ? Dark : Clear, on ? Color.white : Soft, () => { incomeTab = k; content.anchoredPosition = Vector2.zero; g.version++; }, 17); At((RectTransform)b.transform, new Vector2(0, .5f), new Vector2(4 + i * 148, 0), new Vector2(148, 36)); }
            if (incomeTab == 0) Depot(); else if (incomeTab == 1) Deals(); else Rents();
        }
        void Deals()
        {
            var g = Game.I; Head("Siparişler", "Normal satıştan daha çok öder"); if (g.deals.Count == 0) Item("Bekleyen sipariş yok", "Yarın yenisi gelir");
            foreach (var x in g.deals)
            {
                var d = x; var r = Row(92); int left = d.due - g.day; At(Box(r, Data.WasteColor[d.waste], "Renk", false), new Vector2(0, 1), new Vector2(18, -15), new Vector2(18, 18)); Fill(Txt(r, d.who, 18, Ink, TextAnchor.UpperLeft).rectTransform, 46, 0, 140, 11);
                Fill(Txt(r, left <= 0 ? "Son gün" : $"{left} gün kaldı", 15, left <= 0 ? Red : Soft, TextAnchor.UpperLeft).rectTransform, 46, 0, 140, 36);
                var o = Bar(r, Data.WasteColor[d.waste], () => (float)g.stock[d.waste] / d.kg); At(o, Vector2.zero, new Vector2(18, 16), new Vector2(150, 8)); At(Live(r, () => $"{Mathf.Min(g.stock[d.waste], d.kg)} / {d.kg} kg", 15, Ink, TextAnchor.MiddleLeft).rectTransform, Vector2.zero, new Vector2(180, 8), new Vector2(130, 24));
                var b = Btn(r, Data.TL(d.pay), Good, Color.white, () => g.Deliver(d), 18); At((RectTransform)b.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(BtnW, 46)); Bind(() => b.interactable = g.stock[d.waste] >= d.kg);
            }
            Head("Öğrenci atölyesi", "Ders saatlerinde çalışır"); var w = Row(124); At(Picker(w, () => g.craft < 0 ? "Üretim yok" : Game.Crafts[g.craft].name, CraftDrop), new Vector2(0, 1), new Vector2(14, -12), new Vector2(424, 42));
            Live(w, () => { if (g.craftNow >= 0) { var c = Game.Crafts[g.craftNow]; return $"{c.name}: +{Data.TL(g.CraftPay(c))}, kalan {Hours(c.minutes - g.craftTime)}"; } if (g.craft < 0) return "Bir ürün seç, atölye durmadan üretsin"; var n = Game.Crafts[g.craft]; return g.stock[n.waste] < n.kg ? $"Depoda {n.kg} kg {Data.WasteName[n.waste].ToLower(Tr)} bekliyor" : g.WorkshopOpen ? "Başlıyor" : "Atölye 08:40'ta açılır"; }, 16, Soft, TextAnchor.LowerLeft, 18, 32);
            At(Bar(w, Good, () => g.craftNow < 0 ? 0 : g.craftTime / Game.Crafts[g.craftNow].minutes), Vector2.zero, new Vector2(18, 15), new Vector2(416, 8));
        }
        static readonly System.Globalization.CultureInfo Tr = new("tr-TR");
        void CraftDrop(RectTransform from)
        {
            var g = Game.I; var l = new System.Collections.Generic.List<Choice> { new() { text = "Üretim yok", note = "", on = g.craft < 0, pick = () => { g.craft = -1; g.version++; } } };
            for (int i = 0; i < Game.Crafts.Length; i++) { int k = i; var c = Game.Crafts[i]; l.Add(new Choice { text = c.name, note = $"{c.kg} kg {Data.WasteName[c.waste].ToLower(Tr)}, +{Data.TL(g.CraftPay(c))}", on = g.craft == i, pick = () => { g.craft = k; g.version++; } }); }
            Drop(from, 440, "Atölye ne üretsin?", l);
        }
        void Rents()
        {
            var g = Game.I; Head("Bu akşam", "Sabaha çöp kalır");
            for (int i = 0; i < 2; i++)
            {
                int k = i; if (g.hallOn[i]) Item(Game.HallName[i], g.HallGuest(i) + ", bu akşam"); else if (g.hallPay[i] == 0 || g.night) Item(Game.HallName[i], g.night ? "Yarın yeni teklifler gelir" : "Bugün isteyen yok");
                else Item(Game.HallName[i], g.HallGuest(i), "+" + Data.TL(g.hallPay[i]), () => g.RentHall(k));
            }
            Head("Sürekli"); var o = g.RobotOut;
            if (g.Robots == 0) Item("Robot kiralama", "Önce bir robotun olmalı"); else if (o) Item("Robot kiralama", $"{o.title} belediyede, sabah dönecek"); else Item("Robot kiralama", "Bir robot sabaha kadar belediyede çalışır", "+" + Data.TL(Game.RobotRent), g.RentRobot, () => !g.night);
            Item("Reklam panosu", $"Her gün +{Data.TL(Game.AdPay)}, alışkanlık günde %1,5 azalır", g.ads ? "Kaldır" : "Kirala", g.ToggleAds, null, g.ads ? Red : Good);
        }
    }
}
