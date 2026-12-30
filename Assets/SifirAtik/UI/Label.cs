using TMPro;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>TextMeshPro yazısı. Hizalama ve satır aralığı Unity'nin eski yazı ayarlarıyla verilir; arayüz kodu kısa kalır.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class Label : TextMeshProUGUI
    {
        static TMP_FontAsset face;
        /// <summary>Windows'ta Segoe UI Semibold, yoksa pakette gelen yazı tipi. Harfler ilk kullanımda çizilir.</summary>
        public static TMP_FontAsset Face
        {
            get
            {
                if (face) return face; foreach (var (f, s) in new[] { ("Segoe UI", "Semibold"), ("Segoe UI", "Regular"), ("Helvetica Neue", "Medium"), ("Noto Sans", "Regular"), ("Arial", "Regular") }) { face = TMP_FontAsset.CreateFontAsset(f, s, 72); if (face) break; }
                if (!face) return face = TMP_Settings.defaultFontAsset; face.name = "Arayüz yazısı"; if (TMP_Settings.defaultFontAsset) (face.fallbackFontAssetTable ??= new()).Add(TMP_Settings.defaultFontAsset); return face;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => face = null;
        protected override void Awake() { base.Awake(); characterSpacing = -2.5f; }
        public TextAnchor Anchor
        {
            set => alignment = value switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft, TextAnchor.UpperCenter => TextAlignmentOptions.Top, TextAnchor.UpperRight => TextAlignmentOptions.TopRight, TextAnchor.MiddleLeft => TextAlignmentOptions.Left, TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right, TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft, TextAnchor.LowerCenter => TextAlignmentOptions.Bottom, _ => TextAlignmentOptions.BottomRight
            };
        }
        /// <summary>Satır aralığı çarpanı: 1 normal.</summary>
        public float Leading { set => lineSpacing = (value - 1) * 133; }
        public bool Bold { set => fontStyle = value ? FontStyles.Bold : FontStyles.Normal; }
        public bool Wrap { set => textWrappingMode = value ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; }
        public float Tall(float width) => GetPreferredValues(text, width, 0).y;
    }

    /// <summary>Pencere açılırken kısa belirme.</summary>
    public class Fade : MonoBehaviour
    {
        CanvasGroup g; float t; public float time = .12f;
        void Awake() { g = gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; }
        void Update() { t += Mathf.Min(.05f, Time.unscaledDeltaTime); g.alpha = Mathf.Clamp01(t / time); if (t >= time) { Destroy(this); Destroy(g); } }
    }
}
