using UnityEngine;

namespace SifirAtik.Contracts
{
    public enum RobotSlot { Sasi, Agiz, Batarya, Sensor }

    [CreateAssetMenu(menuName = "Sıfır Atık/Robot parçası")]
    public class RobotPartSO : DefinitionSO
    {
        public RobotSlot slot; public int cost, capacity; public float speed = 1, energy = 1, wear = 1, sort;
        /// <summary>Gereken araştırmanın numarası; -1 ise baştan açık.</summary>
        public int tech = -1;
        protected override void OnValidate() { base.OnValidate(); speed = Mathf.Max(.1f, speed); energy = Mathf.Max(.1f, energy); wear = Mathf.Max(0, wear); }
    }
}
