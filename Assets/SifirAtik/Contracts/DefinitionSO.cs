using System;
using UnityEngine;

namespace SifirAtik.Contracts
{
    /// <summary>Bütün tanım dosyalarının tabanı. id kayıtta kullanılır, sonradan değişmez.</summary>
    public abstract class DefinitionSO : ScriptableObject
    {
        public string id, title; [TextArea] public string description;
        /// <summary>Kodla çizilen simge: UI Vec.Icon dili.</summary>
        public string icon; public int order;
        protected virtual void OnValidate() { if (string.IsNullOrWhiteSpace(id)) Debug.LogWarning($"{name}: id boş", this); }
    }

    /// <summary>Bir sonucun okula etkisi. Çarpanlar 1 ise o konuya dokunmaz.</summary>
    [Serializable]
    public class EffectSet { public int money, reputation, xp, days = 1; public float morale, waste = 1, research = 1; [TextArea] public string text; }
}
