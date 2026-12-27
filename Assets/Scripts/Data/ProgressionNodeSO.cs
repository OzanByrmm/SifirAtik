using UnityEngine;

[CreateAssetMenu(fileName = "NewProgressionNode", menuName = "Sifir Atik/Progression Node")]
public class ProgressionNodeSO : ScriptableObject
{
    [Header("Kimlik & Yerleşim (PoE Radial)")]
    public string nodeId;
    public string displayName;
    public string branchTag = "Core";
    public Vector2 graphPosition = Vector2.zero;
    public bool isCenterCoreNode = false;
    public bool isOuterKeystone = false;

    [Header("Karşılıklı Kilit (HOI4 Mutually Exclusive)")]
    public string[] mutuallyExclusiveNodeIds;

    [Header("Maliyet & Süre")]
    public int costTL = 0;
    public int costAdminPower = 0;
    public int costProgressPoints = 1;
    public float researchDays = 2f;

    [Header("Çoklu Açılım Şartları")]
    public string[] prerequisiteNodeIds;
    public string[] requiredStatusEffectIds;
    public string[] requiredResearchedPartIds;
    public string requiredQuestId = "";
    public string requiredQuestDescription = "";

    [Header("Çıktılar & Ödünleşimler")]
    public string[] grantedStatusEffectIds;
    public string[] removedStatusEffectIds;
    public string[] unlockedPartIds;
    [TextArea(2, 4)]
    public string effectSummary;
    [TextArea(1, 3)]
    public string tradeOffSummary;
}
