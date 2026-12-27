using UnityEngine;

public enum TraitTargetLayer
{
    Janitor = 0,
    Teacher = 1,
    Student = 2,
    Inspector = 3
}

public enum TraitPolarity
{
    Positive = 0,
    Negative = 1,
    TradeOff = 2
}

[CreateAssetMenu(fileName = "NewTrait", menuName = "Sifir Atik/Trait Definition")]
public class TraitDefinitionSO : ScriptableObject
{
    [Header("Kimlik")]
    public string traitId;
    public string displayName;
    [TextArea(2, 4)]
    public string description;

    [Header("Sınıflandırma")]
    public TraitTargetLayer targetLayer = TraitTargetLayer.Janitor;
    public TraitPolarity polarity = TraitPolarity.TradeOff;
    public bool isDynamicAcquirable = false;

    [Header("Hademe / Saha Etkileri")]
    public float moveSpeedMultiplier = 1f;
    public float workSpeedMultiplier = 1f;
    public float repairSpeedMultiplier = 1f;
    public int dailyWageModifier = 0;
    public bool hatesRobots = false;
    public bool prefersWorkshops = false;
    public bool hatesSweeping = false;
    public float severanceMultiplier = 1f;

    [Header("Sınıf / Kat / Öğrenci Auraları")]
    public float moraleAuraPerHour = 0f;
    public float awarenessAuraPerHour = 0f;
    public float wasteRateMultiplier = 1f;
    public float contaminationChanceOffset = 0f;

    [Header("Müfettiş Eğilimleri")]
    public float inspectorScoreWeightBonus = 0f;
    public string inspectorCategoryTag = "";
}

[CreateAssetMenu(fileName = "NewStatusEffect", menuName = "Sifir Atik/Status Effect (Okul Ruhu)")]
public class StatusEffectSO : ScriptableObject
{
    [Header("Kimlik")]
    public string effectId;
    public string displayName;
    [TextArea(2, 4)]
    public string description;

    [Header("Tür")]
    public bool isNegative = false;
    public bool isPermanentUntilCleared = true;

    [Header("Makro Etkiler")]
    public int startingBudgetBonus = 0;
    public int dailyBudgetDelta = 0;
    public float moraleCapOffset = 0f;
    public float wasteRateMultiplier = 1f;
    public float awarenessGainMultiplier = 1f;
    public float workshopSpeedMultiplier = 1f;
    public float janitorWageMultiplier = 1f;
    public float tensionDriftPerDay = 0f;
}
