using System;
using UnityEngine;

namespace SifirAtik.Contracts
{
    [CreateAssetMenu(menuName = "Sıfır Atık/Paylaşım")]
    public class SocialPostSO : DefinitionSO
    {
        /// <summary>{yer} ve {konu} paylaşılırken doldurulur.</summary>
        public string account, trigger; public int weight = 1, cooldownDays = 2; public float reputation; public bool official; [TextArea] public string[] variants = Array.Empty<string>();
        protected override void OnValidate() { base.OnValidate(); if (variants == null || variants.Length == 0) Debug.LogWarning($"{name}: yazı yok", this); }
    }
}
