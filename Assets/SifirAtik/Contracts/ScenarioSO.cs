using UnityEngine;

namespace SifirAtik.Contracts
{
    /// <summary>Tek tıkla açılan hazır oyun; ayrı kayıt dosyasında oynanır.</summary>
    [CreateAssetMenu(menuName = "Sıfır Atık/Senaryo")]
    public class ScenarioSO : DefinitionSO { public TextAsset snapshot; }
}
