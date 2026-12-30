using UnityEngine;

namespace SifirAtik.Contracts
{
    [CreateAssetMenu(menuName = "Sıfır Atık/Takvim günü")]
    public class CalendarEventSO : DefinitionSO
    {
        [Range(1, 100)] public int day = 1; public int length = 1, noticeDays = 3, money, eventId = -1, monthDay; public float waste = 1;
        /// <summary>monthDay: ekranda yazan ayın günü (0: sıradan); irreversible: kararı geri alınamayan dönüm noktası.</summary>
        public bool holiday, irreversible; public ActionKind locks;
        public bool Covers(int yearDay) => yearDay >= day && yearDay < day + length;
        protected override void OnValidate() { base.OnValidate(); length = Mathf.Max(1, length); if (day + length > 101) Debug.LogWarning($"{name}: yıl sonunu aşıyor", this); }
    }
}
