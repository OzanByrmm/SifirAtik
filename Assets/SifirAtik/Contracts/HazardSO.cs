using UnityEngine;

namespace SifirAtik.Contracts
{
    [CreateAssetMenu(menuName = "Sıfır Atık/Hava olayı")]
    public class HazardSO : DefinitionSO
    {
        /// <summary>Eylül'den Haziran'a her ay için ağırlık.</summary>
        public float[] monthWeight = new float[10]; public Vector2Int durationMinutes = new(120, 240); public int cooldownDays, skyId = -1;
        /// <summary>severe: organizasyonları kilitler. hidden: hiçbir listede ve günlükte görünmez.</summary>
        public bool severe, hidden;
        protected override void OnValidate() { base.OnValidate(); if (monthWeight == null || monthWeight.Length != 10) System.Array.Resize(ref monthWeight, 10); if (durationMinutes.y < durationMinutes.x) durationMinutes.y = durationMinutes.x; }
    }
}
