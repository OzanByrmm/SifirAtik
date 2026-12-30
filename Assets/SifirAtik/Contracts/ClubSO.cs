using System;
using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik.Contracts
{
    public enum ClubPerk { Yok, BahceTemizligi, Aliskanlik, Arastirma, RobotBakimi, Moral, Itibar }

    [CreateAssetMenu(menuName = "Sıfır Atık/Kulüp")]
    public class ClubSO : DefinitionSO
    {
        public int startMembers = 12, passiveAfterDays = 15; public int[] rankXp = { 0, 20, 50, 90 };
        /// <summary>Aktif kulübün her gün verdiği katkı; güç rütbeyle artar.</summary>
        public ClubPerk perk; public float perkPower; public string perkText, zoneName; public Color color = Color.white;
        public List<ClubSO> rivals = new(); public List<ClubGoalSO> goals = new();
        protected override void OnValidate()
        {
            base.OnValidate(); if (rankXp == null || rankXp.Length == 0) rankXp = new[] { 0 }; if (rivals.Contains(this)) Debug.LogWarning($"{name}: kulüp kendi rakibi olamaz", this);
            for (int i = 1; i < rankXp.Length; i++) if (rankXp[i] <= rankXp[i - 1]) Debug.LogWarning($"{name}: rütbe puanları artmalı", this);
        }
    }
}
