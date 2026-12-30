using UnityEngine;

namespace SifirAtik.Contracts
{
    /// <summary>TÜBİTAK, TEKNOFEST, FRC, gezi, gala gibi bütçe isteyen hedef.</summary>
    [CreateAssetMenu(menuName = "Sıfır Atık/Kulüp hedefi")]
    public class ClubGoalSO : DefinitionSO
    {
        public int openDay = 1, dueDay = 5, resultDay = 10, cost = 1000, minRank; [Range(0, 1)] public float baseChance = .5f;
        /// <summary>travel: gezi kilitliyken onaylanamaz. needsRobot: çalışan robot şansı artırır.</summary>
        public bool travel, needsRobot; public EffectSet success = new(), failure = new();
        protected override void OnValidate() { base.OnValidate(); if (!(openDay <= dueDay && dueDay <= resultDay)) Debug.LogWarning($"{name}: gün sırası açılış, son başvuru, sonuç olmalı", this); cost = Mathf.Max(0, cost); }
    }
}
