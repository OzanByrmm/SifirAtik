using UnityEngine;

namespace SifirAtik
{
    /// <summary>Hazır senaryolar: jüriye gösterim ya da deneme için tek tıkla açılan oyunlar.</summary>
    public partial class UI
    {
        static ScenarioRef last; class ScenarioRef { public Contracts.ScenarioSO s; }
        void Scenarios()
        {
            var l = Catalog.Scenarios; var g = Game.I; bool inside = Game.Slot != null; int n = l.Length; var b = Modal(680, 196 + n * 76 + (inside ? 0 : 0), "Senaryolar"); Fill(Txt(b, "Ayrı dosyada oynanır, asıl kaydın değişmez.", 17, Soft, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 78);
            for (int i = 0; i < n; i++)
            {
                var s = l[i]; var r = At(Box(b, Card, "Satir"), new Vector2(.5f, 1), new Vector2(0, -112 - i * 76), new Vector2(600, 68)); Fill(Txt(r, s.title, 19, Ink, TextAnchor.UpperLeft).rectTransform, 18, 0, 140, 9); Fill(Txt(r, s.description, 15, Soft, TextAnchor.LowerLeft).rectTransform, 18, 10, 140);
                At((RectTransform)Btn(r, last?.s == s && inside ? "Sıfırla" : "Oyna", Good, Color.white, () => { last = new ScenarioRef { s = s }; CloseMenu(); g.PlayScenario(s); }, 17).transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(110, 42));
            }
            At((RectTransform)Btn(b, "Geri", Mid, Color.white, Menu, 20).transform, new Vector2(1, 0), new Vector2(-40, 24), new Vector2(150, 50));
        }
        /// <summary>Senaryodan ya da denemeden asıl oyuna döner.</summary>
        public void LeaveSlot() { Game.Slot = null; CloseMenu(); if (Game.HasSave) { Game.I.Load(); Game.I.SetSpeed(1); } else Game.I.Restart(); }
    }
}
