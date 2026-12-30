using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Üstte çıkan kısa haberler: yazıya göre daralan açık renk kart, yumuşak giriş ve çıkış.</summary>
    public partial class UI
    {
        const string IconOk = "l -5 0 -1.5 -4 5.5 4.5", IconWarn = "l 0 6.5 0 -1;c 0 -5.6 1.3";
        static void Lift(RectTransform r, float a = .16f, float d = 3) { var s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(.02f, .1f, .06f, a); s.effectDistance = new Vector2(0, -d); }
        void Toast(string s, bool warn)
        {
            while (toasts.childCount >= 3) DestroyImmediate(toasts.GetChild(0).gameObject);
            var slot = New("Bildirim", toasts); var le = slot.gameObject.AddComponent<LayoutElement>(); var card = Box(slot, Cream, "Kart", false); Lift(card, .22f, 4);
            var t = Txt(card, s, 18, Ink); float w = Mathf.Min(t.GetPreferredValues(s, 9999, 0).x + 4, 500), h = Tall(t, w); Fill(t.rectTransform, 52, 0, 0); At(card, new Vector2(.5f, 1), Vector2.zero, new Vector2(w + 74, Mathf.Max(46, h + 22))); t.rectTransform.offsetMax = new Vector2(-18, 0);
            var dot = Icon(card, "c 0 0 11", 26, warn ? Red : Good); At(dot.rectTransform, new Vector2(0, .5f), new Vector2(14, 0), Vector2.one * 26); Icon(dot.transform, warn ? IconWarn : IconOk, 17, Color.white);
            var c = slot.gameObject.AddComponent<ToastCard>(); c.card = card; c.slot = le; c.height = card.sizeDelta.y; c.life = 3.2f + s.Length * .025f; c.Step(0);
        }
    }
    public class ToastCard : MonoBehaviour
    {
        public RectTransform card; public LayoutElement slot; public float height, life; float t; CanvasGroup g;
        void Update() => Step(Mathf.Min(.05f, Time.unscaledDeltaTime));
        public void Step(float dt)
        {
            if (!g) g = gameObject.AddComponent<CanvasGroup>(); t += dt; if (t > life + .3f) { Destroy(gameObject); return; }
            float k = t < life ? Mathf.Clamp01(t / .25f) : 1 - Mathf.Clamp01((t - life) / .3f); k = 1 - (1 - k) * (1 - k) * (1 - k); g.alpha = k; g.blocksRaycasts = false;
            slot.minHeight = slot.preferredHeight = height * k; card.anchoredPosition = new Vector2(0, (1 - k) * 22);
        }
    }
}
