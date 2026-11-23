using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class SelectableUnit : MonoBehaviour
{
    public static List<SelectableUnit> AllUnits = new List<SelectableUnit>();

    [Header("Seçim Görseli")]
    public GameObject selectionVisual;

    [Header("Görev ve Süre Ayarları")]
    public float interactDistance = 1.8f;
    public float collectDuration = 1.5f;
    public float emptyBinDuration = 3.0f;
    public bool returnToStartPosition = true;

    private NavMeshAgent agent;

    private Queue<WasteItem> wasteQueue = new Queue<WasteItem>();
    private Vector3 taskOriginPosition;
    private bool hasOriginPosition = false;

    private ActiveCleaningArea assignedArea = null;

    private WasteItem targetWaste;
    private WasteItem carriedWaste;
    private RecyclingBin targetBin;
    private bool isGoingToEmptyBin = false;

    private List<RecyclingBin> checkedFullBins = new List<RecyclingBin>();
    private bool allBinsCheckedAndFull = false;

    // Geçici uyarı mesajı (Örn: "Hiç Plastik Kutusu Yok, Geri Bıraktım!")
    private string temporaryAlertText = "";
    private float temporaryAlertTimer = 0f;

    private bool isWorking = false;
    private float workTimer = 0f;
    private float currentTaskDuration = 1f;
    private Texture2D barTex;

    public bool IsCarryingWaste => carriedWaste != null;
    public bool HasActiveAreaTask => assignedArea != null && !assignedArea.IsExpired;
    public int TotalWorkload => wasteQueue.Count + (targetWaste != null ? 1 : 0) + (carriedWaste != null ? 1 : 0);

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        SetSelected(false);

        barTex = new Texture2D(1, 1);
        barTex.SetPixel(0, 0, Color.white);
        barTex.Apply();
    }

    void OnEnable()
    {
        if (!AllUnits.Contains(this))
            AllUnits.Add(this);
    }

    void OnDisable()
    {
        AllUnits.Remove(this);
    }

    void Update()
    {
        if (temporaryAlertTimer > 0f)
        {
            temporaryAlertTimer -= Time.deltaTime;
        }

        // Tüm kutuları gezip dolu olduğunu gördüysek ve kenarda bekliyorsak -> Bir kutu boşaldığı anda git at!
        if (carriedWaste != null && allBinsCheckedAndFull && targetBin == null)
        {
            RecyclingBin freedBin = RecyclingBin.FindAnyActuallyAvailableBin(transform.position, carriedWaste.wasteType);
            if (freedBin != null)
            {
                allBinsCheckedAndFull = false;
                checkedFullBins.Clear();
                CommandInteractWithBin(freedBin);
            }
        }

        // EĞER BİR ALAN GÖREVİNDEYSEK:
        if (assignedArea != null)
        {
            if (assignedArea.IsExpired)
            {
                assignedArea = null;
                if (targetWaste == null && carriedWaste == null && targetBin == null)
                {
                    ReturnToOriginIfNeeded();
                }
            }
            else if (targetWaste == null && carriedWaste == null && targetBin == null)
            {
                WasteItem areaWaste = assignedArea.FindAvailableWasteInArea(transform.position);
                if (areaWaste != null)
                {
                    areaWaste.isBeingCollected = true;
                    targetWaste = areaWaste;
                    agent.SetDestination(targetWaste.transform.position);
                }
                else
                {
                    if (Vector3.Distance(transform.position, assignedArea.transform.position) > assignedArea.areaSize * 0.45f)
                    {
                        agent.SetDestination(assignedArea.transform.position);
                    }
                }
            }
        }

        // 1. Hedefimizde yerdeki bir atık varsa:
        if (targetWaste != null)
        {
            if (targetWaste.isPickedUp)
            {
                targetWaste = null;
                isWorking = false;
                workTimer = 0f;
                StartNextQueuedTask();
                return;
            }

            float dist = Vector3.Distance(transform.position, targetWaste.transform.position);
            if (dist <= interactDistance)
            {
                agent.ResetPath();
                isWorking = true;
                currentTaskDuration = collectDuration;
                workTimer += Time.deltaTime;

                if (workTimer >= collectDuration)
                {
                    FinishCollectingWaste();
                }
            }
            else
            {
                isWorking = false;
                workTimer = 0f;
            }
        }
        // 2. Hedefimizde bir Geri Dönüşüm Kutusu (veya Genel Çöp) varsa:
        else if (targetBin != null)
        {
            if (isGoingToEmptyBin && (targetBin.currentCount <= 0 || (targetBin.emptyingWorker != null && targetBin.emptyingWorker != this)))
            {
                ReleaseBinReservation();
                targetBin = null;
                isGoingToEmptyBin = false;
                isWorking = false;
                workTimer = 0f;
                StartNextQueuedTask();
                return;
            }

            float dist = Vector3.Distance(transform.position, targetBin.transform.position);
            if (dist <= interactDistance + 0.5f)
            {
                agent.ResetPath();

                if (carriedWaste != null && !isGoingToEmptyBin)
                {
                    if (targetBin.TryDepositWaste(carriedWaste))
                    {
                        carriedWaste = null;
                        targetBin = null;
                        checkedFullBins.Clear();
                        allBinsCheckedAndFull = false;
                        StartNextQueuedTask();
                    }
                    else
                    {
                        RecyclingBin fullBin = targetBin;
                        if (!checkedFullBins.Contains(fullBin))
                            checkedFullBins.Add(fullBin);

                        targetBin = null;
                        TryGoToNextUncheckedBin(fullBin.transform.position);
                    }
                }
                else if (isGoingToEmptyBin)
                {
                    targetBin.InspectAndUpdateStatus();
                    isWorking = true;
                    currentTaskDuration = emptyBinDuration;
                    workTimer += Time.deltaTime;

                    if (workTimer >= emptyBinDuration)
                    {
                        targetBin.EmptyBin();
                        targetBin = null;
                        isGoingToEmptyBin = false;
                        isWorking = false;
                        workTimer = 0f;
                        StartNextQueuedTask();
                    }
                }
                else
                {
                    targetBin.InspectAndUpdateStatus();
                    targetBin = null;
                    StartNextQueuedTask();
                }
            }
        }
    }

    void TryGoToNextUncheckedBin(Vector3 lastBinPosition)
    {
        if (carriedWaste == null) return;

        RecyclingBin nextBin = RecyclingBin.FindNearestUncheckedBin(transform.position, carriedWaste.wasteType, checkedFullBins);
        if (nextBin != null)
        {
            CommandInteractWithBin(nextBin);
        }
        else
        {
            allBinsCheckedAndFull = true;

            Vector3 dirAwayFromBin = (transform.position - lastBinPosition).normalized;
            if (dirAwayFromBin.sqrMagnitude < 0.01f)
                dirAwayFromBin = Vector3.right;

            Vector3 waitSpot = lastBinPosition + dirAwayFromBin * 2.8f;
            agent.SetDestination(waitSpot);
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (selectionVisual != null)
            selectionVisual.SetActive(isSelected);
    }

    public void MoveTo(Vector3 destination)
    {
        ClearAllTasks();
        hasOriginPosition = false;
        agent.SetDestination(destination);
    }

    public void EnqueueWasteTask(WasteItem waste)
    {
        if (waste == null || waste.isPickedUp) return;

        assignedArea = null;

        if (!hasOriginPosition && targetWaste == null && carriedWaste == null && wasteQueue.Count == 0)
        {
            taskOriginPosition = transform.position;
            hasOriginPosition = true;
        }

        if (targetWaste == waste || wasteQueue.Contains(waste)) return;

        waste.isBeingCollected = true;
        wasteQueue.Enqueue(waste);

        if (targetWaste == null && carriedWaste == null && targetBin == null)
        {
            StartNextQueuedTask();
        }
    }

    public void AssignToCleaningArea(ActiveCleaningArea area, Vector3 standOffset)
    {
        ClearAllTasks();
        taskOriginPosition = transform.position;
        hasOriginPosition = true;

        assignedArea = area;
        agent.SetDestination(area.transform.position + standOffset);
    }

    void StartNextQueuedTask()
    {
        isWorking = false;
        workTimer = 0f;

        while (wasteQueue.Count > 0)
        {
            WasteItem next = wasteQueue.Dequeue();
            if (next != null && !next.isPickedUp)
            {
                targetWaste = next;
                agent.SetDestination(targetWaste.transform.position);
                return;
            }
        }

        if (assignedArea != null && !assignedArea.IsExpired)
        {
            return;
        }

        ReturnToOriginIfNeeded();
    }

    void ReturnToOriginIfNeeded()
    {
        if (returnToStartPosition && hasOriginPosition)
        {
            hasOriginPosition = false;
            agent.SetDestination(taskOriginPosition);
        }
    }

    // Çalışanın elindeki çöpü olduğu yere geri bırakması (Kilitlenmeyi önlemek için)
    public void DropCarriedWasteOnGround()
    {
        if (carriedWaste == null) return;

        Vector3 dropPos = transform.position + transform.forward * 0.7f;
        carriedWaste.DropOnGround(dropPos);
        carriedWaste = null;
        checkedFullBins.Clear();
        allBinsCheckedAndFull = false;
    }

    public void CommandInteractWithBin(RecyclingBin bin)
    {
        ReleaseBinReservation();
        targetWaste = null;
        isWorking = false;
        workTimer = 0f;
        targetBin = bin;

        // Eğer çalışanın elinde çöp varsa AMA oyuncu zaten DOLU olduğunu bildiğimiz bir kutuya sağ tıkladıysa:
        // Çalışan elindeki çöpü yere bırakıp o dolu kutuyu BOŞALTMAYA gider! (Hibrit Çözüm)
        if (carriedWaste != null && !bin.isGeneralDumpster && bin.isReportedFull)
        {
            ShowTemporaryAlert("Elimdekini bırakıp kutuyu boşaltıyorum!", 2.5f);
            DropCarriedWasteOnGround();
        }

        if (carriedWaste != null)
        {
            allBinsCheckedAndFull = false;
            isGoingToEmptyBin = false;
            agent.SetDestination(bin.transform.position);
        }
        else if (!bin.isGeneralDumpster && bin.currentCount > 0 && (bin.emptyingWorker == null || bin.emptyingWorker == this))
        {
            if (!hasOriginPosition)
            {
                taskOriginPosition = transform.position;
                hasOriginPosition = true;
            }
            bin.emptyingWorker = this;
            isGoingToEmptyBin = true;
            agent.SetDestination(bin.transform.position);
        }
        else
        {
            isGoingToEmptyBin = false;
            agent.SetDestination(bin.transform.position);
        }
    }

    void FinishCollectingWaste()
    {
        if (targetWaste == null) return;

        carriedWaste = targetWaste;
        carriedWaste.PickUp(transform);
        targetWaste = null;
        isWorking = false;
        workTimer = 0f;

        checkedFullBins.Clear();
        allBinsCheckedAndFull = false;

        // 1. KONTROL: Sahnede bu atık türü için HİÇ KUTU VAR MI?
        // Hiç kutu yoksa çalışan çöpü yere geri bırakır ve uyarır!
        if (!RecyclingBin.HasAnyBinOfType(carriedWaste.wasteType))
        {
            string wName = GetTurkishWasteName(carriedWaste.wasteType);
            ShowTemporaryAlert($"! Hiç {wName} Kutusu Yok (Bıraktı) !", 3.0f);
            DropCarriedWasteOnGround();
            StartNextQueuedTask();
            return;
        }

        // 2. Kutu varsa en yakınından başlayarak tek tek kontrol etmeye git:
        TryGoToNextUncheckedBin(transform.position);
    }

    void ShowTemporaryAlert(string msg, float duration)
    {
        temporaryAlertText = msg;
        temporaryAlertTimer = duration;
    }

    void ReleaseBinReservation()
    {
        if (targetBin != null && targetBin.emptyingWorker == this)
        {
            targetBin.emptyingWorker = null;
        }
    }

    void ClearAllTasks()
    {
        ReleaseBinReservation();
        assignedArea = null;

        foreach (WasteItem w in wasteQueue)
        {
            if (w != null) w.isBeingCollected = false;
        }
        wasteQueue.Clear();

        if (targetWaste != null) targetWaste.isBeingCollected = false;
        targetWaste = null;
        targetBin = null;
        isGoingToEmptyBin = false;
        isWorking = false;
        workTimer = 0f;

        if (agent != null && agent.isOnNavMesh)
            agent.ResetPath();
    }

    string GetTurkishWasteName(WasteType type)
    {
        switch (type)
        {
            case WasteType.Plastic: return "Plastik";
            case WasteType.Paper:   return "Kağıt";
            case WasteType.Glass:   return "Cam";
            case WasteType.Organic: return "Organik";
            default: return "Atık";
        }
    }

    void OnGUI()
    {
        if (Camera.main == null) return;

        if (isWorking)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.2f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                float width = 60f;
                float height = 10f;
                float x = screenPos.x - width / 2f;
                float y = Screen.height - screenPos.y - height / 2f;

                GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
                GUI.DrawTexture(new Rect(x - 1, y - 1, width + 2, height + 2), barTex);

                float progress = Mathf.Clamp01(workTimer / currentTaskDuration);
                GUI.color = new Color(0.2f, 0.9f, 0.3f, 1f);
                GUI.DrawTexture(new Rect(x, y, width * progress, height), barTex);
                GUI.color = Color.white;
            }
        }
        else if (temporaryAlertTimer > 0f)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.4f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                GUI.backgroundColor = new Color(0.95f, 0.45f, 0.1f, 0.95f);
                GUI.contentColor = Color.white;
                GUI.Box(new Rect(screenPos.x - 110f, y - 14f, 220f, 26f), temporaryAlertText);
                GUI.backgroundColor = Color.white;
            }
        }
        else if (allBinsCheckedAndFull && carriedWaste != null)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.4f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                string wName = GetTurkishWasteName(carriedWaste.wasteType);

                GUI.backgroundColor = new Color(0.95f, 0.15f, 0.15f, 0.95f);
                GUI.contentColor = Color.yellow;
                GUI.Box(new Rect(screenPos.x - 95f, y - 14f, 190f, 26f), $"! Tüm {wName} Kutuları Dolu !");
                GUI.backgroundColor = Color.white;
                GUI.contentColor = Color.white;
            }
        }
        else if (wasteQueue.Count > 0)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.2f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                GUI.backgroundColor = new Color(0f, 0f, 0f, 0.7f);
                GUI.Box(new Rect(screenPos.x - 35f, y - 10f, 70f, 22f), $"+{wasteQueue.Count} Görev");
                GUI.backgroundColor = Color.white;
            }
        }
    }
}