using System.Collections.Generic;
using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    public static List<RecyclingBin> AllBins = new List<RecyclingBin>();
    public static int TotalRecyclingScore = 0;
    public static int SchoolBudget = 250; // Başlangıç Okul Bütçesi (TL)

    public static RecyclingBin SelectedBinForInspection = null;

    [Header("Kutu Ayarları")]
    public bool isGeneralDumpster = false;
    public WasteType acceptedType = WasteType.Plastic;
    public int maxCapacity = 5;
    public int currentCount = 0;

    [HideInInspector]
    public float lastReportedPercentage = 0f;
    [HideInInspector]
    public bool isReportedFull = false;

    [HideInInspector]
    public SelectableUnit emptyingWorker = null;

    public bool IsFull => !isGeneralDumpster && (currentCount >= maxCapacity);
    public float ActualPercentage => (maxCapacity > 0) ? ((float)currentCount / maxCapacity) * 100f : 0f;

    void OnEnable()
    {
        if (!AllBins.Contains(this))
            AllBins.Add(this);
    }

    void OnDisable()
    {
        AllBins.Remove(this);
        if (SelectedBinForInspection == this)
            SelectedBinForInspection = null;
    }

    public void InspectAndUpdateStatus()
    {
        if (isGeneralDumpster) return;

        lastReportedPercentage = ActualPercentage;
        if (!IsFull)
        {
            isReportedFull = false;
        }
    }

    // ÖĞRENCİ (NPC) KUTUYA ÇÖP ATTIĞINDA ÇAĞRILIR:
    // Kutuyu doldurur ama oyuncuya "vahiy" gitmez (lastReportedPercentage güncellenmez, çalışan gelince anlaşılır!)
    public bool TryStudentDepositSilent()
    {
        if (isGeneralDumpster || IsFull) return false;

        currentCount++;
        return true;
    }

    // ÇALIŞAN (WORKER) ELİNDEKİ ATIĞI KUTUYA BIRAKTIĞINDA:
    public bool TryDepositWaste(WasteItem waste)
    {
        if (waste == null) return false;

        if (isGeneralDumpster)
        {
            TotalRecyclingScore -= 10;
            Debug.LogWarning($"[GENEL ÇÖP CEZASI] {waste.wasteType} genel çöpe atıldı! (-10 Puan)");
            Destroy(waste.gameObject);
            return true;
        }

        if (IsFull)
        {
            lastReportedPercentage = 100f;
            if (!isReportedFull)
            {
                isReportedFull = true;
                Debug.LogWarning($"[RAPOR] Çalışan {name} kutusuna çöp atamadı, kutu tamamen DOLU!");
            }
            return false;
        }

        currentCount++;
        InspectAndUpdateStatus();

        if (waste.wasteType == acceptedType)
        {
            TotalRecyclingScore += 10;
            Debug.Log($"[DOĞRU AYRIŞTIRMA] +10 Puan! | Toplam Puan: {TotalRecyclingScore}");
        }
        else
        {
            TotalRecyclingScore -= 5;
            Debug.LogWarning($"[YANLIŞ KUTU!] {waste.wasteType} atığı {acceptedType} kutusuna atıldı! -5 Puan Ceza!");
        }

        Destroy(waste.gameObject);
        return true;
    }

    // ÇALIŞAN DOLU KUTUYU BOŞALTTIĞINDA (Bütçe ve Puan Kazandırır!):
    public void EmptyBin()
    {
        if (isGeneralDumpster || currentCount <= 0) return;

        int bonusScore = currentCount * 5;
        int earnedMoney = currentCount * 15; // Her atık 15 TL geri dönüşüm geliri sağlar

        TotalRecyclingScore += bonusScore;
        SchoolBudget += earnedMoney;

        Debug.Log($"[KUTU BOŞALTILDI] {name} geri dönüşüme gönderildi! +{earnedMoney} TL Bütçe, +{bonusScore} Puan!");

        currentCount = 0;
        emptyingWorker = null;
        isReportedFull = false;
        InspectAndUpdateStatus();
    }

    public static bool HasAnyBinOfType(WasteType type)
    {
        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type)
                return true;
        }
        return false;
    }

    public static RecyclingBin FindNearestUncheckedBin(Vector3 fromPos, WasteType type, List<RecyclingBin> checkedFullBins)
    {
        RecyclingBin nearest = null;
        float minDist = Mathf.Infinity;

        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type && !checkedFullBins.Contains(bin))
            {
                float dist = Vector3.Distance(fromPos, bin.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    public static RecyclingBin FindAnyActuallyAvailableBin(Vector3 fromPos, WasteType type)
    {
        return FindNearestAvailableBin(fromPos, type);
    }

    public static RecyclingBin FindNearestAvailableBin(Vector3 fromPos, WasteType type)
    {
        RecyclingBin nearest = null;
        float minDist = Mathf.Infinity;

        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type && !bin.IsFull)
            {
                float dist = Vector3.Distance(fromPos, bin.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    // Öğrencinin belirli bir mesafe (maxRadius) içindeki uygun ve boş kutuyu bulması için:
    public static RecyclingBin FindBinForStudentWithinRadius(Vector3 studentPos, WasteType type, float maxRadius)
    {
        RecyclingBin nearest = null;
        float minDist = maxRadius;

        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type && !bin.IsFull)
            {
                float dist = Vector3.Distance(studentPos, bin.transform.position);
                if (dist <= minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    void OnGUI()
    {
        if (Camera.main == null) return;

        if (isGeneralDumpster)
        {
            Vector3 dumpPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.8f);
            if (dumpPos.z > 0)
            {
                float guiY = Screen.height - dumpPos.y;
                GUI.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);
                GUI.contentColor = new Color(1f, 0.75f, 0.75f);
                GUI.Box(new Rect(dumpPos.x - 80f, guiY - 14f, 160f, 24f), "Genel Çöp (-10 Puan)");
                GUI.backgroundColor = Color.white;
                GUI.contentColor = Color.white;
            }
            return;
        }

        if (isReportedFull)
        {
            Vector3 worldPos = transform.position + Vector3.up * 1.5f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                float guiY = Screen.height - screenPos.y;
                GUI.backgroundColor = new Color(0.95f, 0.1f, 0.1f, 0.95f);
                GUI.contentColor = Color.yellow;
                GUI.Box(new Rect(screenPos.x - 20f, guiY - 14f, 40f, 26f), "[ ! ]");
                GUI.backgroundColor = Color.white;
                GUI.contentColor = Color.white;
            }
        }

        if (SelectedBinForInspection == this)
        {
            float boxW = 250f;
            float boxH = 85f;
            float boxX = 15f;
            float boxY = Screen.height - boxH - 15f;

            GUI.backgroundColor = new Color(0.1f, 0.15f, 0.22f, 0.95f);
            GUI.Box(new Rect(boxX, boxY, boxW, boxH), $"Kutu Bilgisi: {name}");

            string statusText = isReportedFull
                ? $"Son Bilinen Doluluk: %{lastReportedPercentage:F0} (DOLU!)"
                : $"Son Bilinen Doluluk: %{lastReportedPercentage:F0}";

            GUI.Label(new Rect(boxX + 12f, boxY + 28f, boxW - 24f, 22f), statusText);
            GUI.Label(new Rect(boxX + 12f, boxY + 50f, boxW - 24f, 25f), "(Yüzde, çalışan uğradığında güncellenir)");
            GUI.backgroundColor = Color.white;
        }
    }
}