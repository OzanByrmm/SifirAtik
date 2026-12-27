using UnityEngine;

public enum NotificationTier
{
    SilentTicker = 0,
    DeskBadgeTimed = 1,
    MajorModalAutoPause = 2
}

public enum EventSourceType
{
    Teacher = 0,
    StudentCouncil = 1,
    Canteen = 2,
    VicePrincipal = 3,
    JanitorStaff = 4,
    DistrictInspectorLeak = 5,
    SocialMediaItiraf = 6
}

[System.Serializable]
public class EventChoiceData
{
    public string choiceLabel;
    [TextArea(1, 3)]
    public string outcomeSummary;

    [Header("Anlık Etkiler")]
    public int budgetDelta = 0;
    public int scoreDelta = 0;
    public float adminPowerDelta = 0f;
    public float moraleDelta = 0f;
    public float academicDelta = 0f;
    public float awarenessDelta = 0f;
    public float tensionDelta = 0f;

    [Header("Durum Etkileri & Sosyal Medya")]
    public string grantStatusEffectId = "";
    public string removeStatusEffectId = "";
    public string spawnSocialPostText = "";

    [Header("Yeşil Badana (Riskli Kolpa Seçenek)")]
    public bool isGreenwashingChoice = false;
    [Range(0f, 1f)]
    public float scandalRiskChance = 0f;
}

[CreateAssetMenu(fileName = "NewSchoolEvent", menuName = "Sifir Atik/School Event Card")]
public class SchoolEventSO : ScriptableObject
{
    [Header("Kimlik")]
    public string eventId;
    public string title;
    public string senderName;
    [TextArea(2, 5)]
    public string bodyText;

    [Header("Akış & Kaynak")]
    public NotificationTier tier = NotificationTier.DeskBadgeTimed;
    public EventSourceType sourceType = EventSourceType.Teacher;
    public int expiryGameDays = 2;
    public int minSchoolDay = 1;
    public int maxSchoolDay = 36;
    [Range(-1, 3)]
    public int targetFloorIndex = -1;

    [Header("Seçenekler")]
    public EventChoiceData[] choices;

    [Header("Zaman Aşımı (Görmezden Gelinirse)")]
    [TextArea(1, 3)]
    public string timeoutOutcomeText;
    public float timeoutMoraleDelta = 0f;
    public float timeoutTensionDelta = 0f;
}
