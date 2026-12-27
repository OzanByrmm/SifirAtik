using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum UnitRole
{
    Janitor = 0,         // Maaşlı Hademe
    EcoClubStudent = 1,  // Çevre Kulübü Öğrencisi
    TechClubStudent = 2  // Teknik/Robotik Kulübü Öğrencisi
}

[RequireComponent(typeof(NavMeshAgent))]
public class SelectableUnit : MonoBehaviour
{
    public static List<SelectableUnit> AllUnits = new List<SelectableUnit>();

    [Header("Birim Sınıfı ve Otonom Vardiya")]
    public UnitRole unitRole = UnitRole.Janitor;
    public bool roleAutoAssigned = false;
    public JanitorProfile janitorProfile;
    [Tooltip("Açık olduğunda birim oyuncu tıklamasa bile sorumlu olduğu katı kendi kendine temizler ve kutuları boşaltır")]
    public bool isAutonomous = true;
    [Range(0, 3)]
    public int assignedFloorIndex = 0;

    [Header("Seçim Görseli")]
    public GameObject selectionVisual;

    [Header("Görev ve Süre Ayarları")]
    public float interactDistance = 2.1f;
    public float collectDuration = 1.2f;
    public float emptyBinDuration = 2.5f;
    public bool returnToStartPosition = true;

    private NavMeshAgent agent;
    private float baseMoveSpeed = 6.2f;
    private const float FLOOR_STEP_Y = 5.5f;

    // 4 Kat Arası Merdiven Kapısı (Portal) Navigasyonu
    private bool isUsingStairPortal = false;
    private int stairTargetFloor = 0;
    private Vector3 finalWorldDestination;

    // Manuel Kuyruk ve Çoklu Taşıma Çantası (Skill Tree: 1 -> 3 -> 5 kapasite)
    private readonly Queue<WasteItem> wasteQueue = new Queue<WasteItem>();
    private readonly List<WasteItem> carriedItems = new List<WasteItem>();

    private Vector3 taskOriginPosition;
    private bool hasOriginPosition = false;
    private bool manualWalkInProgress = false;

    private ActiveCleaningArea assignedArea = null;

    private WasteItem targetWaste;
    private RecyclingBin targetBin;
    private bool isGoingToEmptyBin = false;

    // Fiziksel Atık Çuvalı Taşıma
    private bool isCarryingSack = false;
    private WasteType carriedSackType;
    private int carriedSackAmount = 0;
    private bool carriedSackContaminated = false;
    private GameObject sackVisualObj;
    private WasteChute targetChute;
    private WasteStorageDepot targetDepot;
    private bool isPurifyingAtDepot = false;

    // Atölye Operatörlüğü ve Tamir Görevi
    private WorkshopStation targetWorkshop;

    private readonly List<RecyclingBin> checkedFullBins = new List<RecyclingBin>();
    private bool allBinsCheckedAndFull = false;

    private string temporaryAlertText = "";
    private float temporaryAlertTimer = 0f;

    private float autoDutyCheckTimer = 0f;
    private float radarTimer = 0f;
    private float patrolInspectTimer = 2f;

    private bool isWorking = false;
    private float workTimer = 0f;
    private float currentTaskDuration = 1f;
    private static Texture2D sharedBarTex;

    public bool IsCarryingWaste => carriedItems.Count > 0;
    public bool IsCarryingSack => isCarryingSack;
    public bool HasActiveAreaTask => assignedArea != null && !assignedArea.IsExpired;
    public int TotalWorkload => wasteQueue.Count + (targetWaste != null ? 1 : 0) + carriedItems.Count + (isCarryingSack ? 1 : 0);

    public int MaxCarryCapacity
    {
        get
        {
            if (SchoolSkillTree.IsUnlocked(SkillId.FactoryMassLine)) return 6;
            if (SchoolSkillTree.IsUnlocked(SkillId.MultiCarryBag)) return 3;
            return 1;
        }
    }

    public int CurrentFloor => GetFloorFromY(transform.position.y);

    public static int GetFloorFromY(float y)
    {
        return Mathf.Clamp(Mathf.RoundToInt(y / FLOOR_STEP_Y), 0, 3);
    }

    public bool IsActivelyWorkingOrMoving
    {
        get
        {
            if (isWorking || targetWaste != null || carriedItems.Count > 0 || isCarryingSack || targetBin != null || targetWorkshop != null || HasActiveAreaTask)
                return true;
            if (agent != null && agent.isOnNavMesh && agent.remainingDistance > 0.7f)
                return true;
            return false;
        }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = 6.2f;
            agent.acceleration = 22f;
            agent.angularSpeed = 420f;
            baseMoveSpeed = agent.speed;
        }

        SetSelected(false);

        if (sharedBarTex == null)
        {
            sharedBarTex = new Texture2D(1, 1);
            sharedBarTex.SetPixel(0, 0, Color.white);
            sharedBarTex.Apply();
        }
    }

    void Start()
    {
        int idx = AllUnits.IndexOf(this);
        autoDutyCheckTimer = Random.Range(0.1f, 0.7f);

        if (!roleAutoAssigned)
        {
            if (idx == 0)
            {
                SetRole(UnitRole.Janitor);
                AssignFloorShift(0); // Zemin Kat (Yemekhane & Kantin)
            }
            else if (idx == 1)
            {
                SetRole(UnitRole.Janitor);
                AssignFloorShift(1); // 1. Kat Sınıflar
            }
            else if (idx == 2)
            {
                SetRole(UnitRole.EcoClubStudent);
                AssignFloorShift(2); // 2. Kat Sınıflar
            }
            else if (idx == 3)
            {
                SetRole(UnitRole.TechClubStudent);
                AssignFloorShift(0); // Zemin Kat Atölyeler & Sensör Desteği
            }
            else
            {
                SetRole(unitRole);
            }
        }
        else
        {
            ApplyRoleVisualsAndStats();
        }

        if (unitRole == UnitRole.Janitor && janitorProfile == null && SchoolTraitsAndStaff.Instance != null)
        {
            janitorProfile = SchoolTraitsAndStaff.Instance.CreateStarterJanitorProfile(Mathf.Max(0, idx));
        }
    }

    public void SetRole(UnitRole newRole)
    {
        unitRole = newRole;
        roleAutoAssigned = true;
        ApplyRoleVisualsAndStats();
    }

    public void ApplyRoleVisualsAndStats()
    {
        Renderer mainRend = GetComponent<Renderer>();
        if (mainRend != null)
        {
            switch (unitRole)
            {
                case UnitRole.Janitor:
                    mainRend.material.color = new Color(0.32f, 0.38f, 0.48f);
                    baseMoveSpeed = 6.2f;
                    break;
                case UnitRole.EcoClubStudent:
                    mainRend.material.color = new Color(0.22f, 0.72f, 0.42f);
                    baseMoveSpeed = 7.0f;
                    break;
                case UnitRole.TechClubStudent:
                    mainRend.material.color = new Color(0.92f, 0.52f, 0.18f);
                    baseMoveSpeed = 6.5f;
                    break;
            }
        }

        // Low-poly baş ve rol şapkası/yelek bandı (tembel kurulum, collider yok)
        Transform headTr = transform.Find("UnitHead");
        if (headTr == null)
        {
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "UnitHead";
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.12f, 0f);
            head.transform.localScale = new Vector3(0.58f, 0.58f, 0.58f);
            head.GetComponent<Renderer>().material.color = new Color(0.95f, 0.79f, 0.64f);
            headTr = head.transform;
        }

        Transform oldCap = transform.Find("UnitCap");
        if (oldCap != null) Destroy(oldCap.gameObject);
        Transform oldVest = transform.Find("UnitVest");
        if (oldVest != null) Destroy(oldVest.gameObject);

        if (unitRole == UnitRole.Janitor)
        {
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "UnitCap";
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(transform, false);
            cap.transform.localPosition = new Vector3(0f, 1.38f, 0.04f);
            cap.transform.localScale = new Vector3(0.58f, 0.12f, 0.64f);
            cap.GetComponent<Renderer>().material.color = new Color(0.14f, 0.22f, 0.36f);
        }
        else if (unitRole == UnitRole.EcoClubStudent)
        {
            GameObject vest = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vest.name = "UnitVest";
            Destroy(vest.GetComponent<Collider>());
            vest.transform.SetParent(transform, false);
            vest.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            vest.transform.localScale = new Vector3(1.06f, 0.34f, 1.06f);
            vest.GetComponent<Renderer>().material.color = new Color(0.28f, 0.90f, 0.44f);
        }
        else if (unitRole == UnitRole.TechClubStudent)
        {
            GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            helmet.name = "UnitCap";
            Destroy(helmet.GetComponent<Collider>());
            helmet.transform.SetParent(transform, false);
            helmet.transform.localPosition = new Vector3(0f, 1.36f, 0.06f);
            helmet.transform.localScale = new Vector3(0.60f, 0.24f, 0.64f);
            helmet.GetComponent<Renderer>().material.color = new Color(0.96f, 0.56f, 0.16f);
        }
    }

    public string GetRoleShortTurkish()
    {
        switch (unitRole)
        {
            case UnitRole.Janitor:
                if (janitorProfile != null && !string.IsNullOrEmpty(janitorProfile.fullName))
                    return $"{janitorProfile.fullName} (Sv.{janitorProfile.level})";
                return "Hademe";
            case UnitRole.EcoClubStudent: return "Çevre Kulübü";
            case UnitRole.TechClubStudent: return "Teknik Kulüp";
            default: return "Birim";
        }
    }

    // Birimi belirli bir kata vardiya sorumlusu olarak atar ve merdivenden o kata çıkarır!
    public void AssignFloorShift(int floorIdx)
    {
        assignedFloorIndex = Mathf.Clamp(floorIdx, 0, 3);
        if (!isCarryingSack && carriedItems.Count == 0)
        {
            ClearAllTasks();
            Vector3 floorCenter = new Vector3(Random.Range(-8f, 8f), assignedFloorIndex * FLOOR_STEP_Y + 0.9f, -4f);
            SetSmartDestination(floorCenter);
        }
    }

    // ========================================================================
    // 4 KAT ARASI AKILLI MERDİVEN KAPISI (PORTAL) NAVİGASYONU
    // ========================================================================
    void SetSmartDestination(Vector3 worldDest)
    {
        if (agent == null || !agent.isOnNavMesh) return;

        finalWorldDestination = worldDest;
        int curFloor = CurrentFloor;
        int dstFloor = GetFloorFromY(worldDest.y);

        if (curFloor != dstFloor)
        {
            isUsingStairPortal = true;
            stairTargetFloor = dstFloor;
            Vector3 portalEntry = GetStairPortalForFloor(curFloor, transform.position);
            agent.SetDestination(portalEntry);
        }
        else
        {
            isUsingStairPortal = false;
            agent.SetDestination(worldDest);
        }
    }

    Vector3 GetStairPortalForFloor(int floorIdx, Vector3 refPos)
    {
        // Sağ merdiven sahanlığı / koridor birleşim noktası
        float portalX = (floorIdx == 0 && refPos.z < -16f) ? 8f : 18f;
        float portalZ = (floorIdx == 0 && refPos.z < -16f) ? -14f : -7.5f;
        return new Vector3(portalX, floorIdx * FLOOR_STEP_Y + 0.9f, portalZ);
    }

    bool UpdateStairPortalTraversal()
    {
        if (!isUsingStairPortal || agent == null || !agent.isOnNavMesh) return false;

        Vector3 entryPos = GetStairPortalForFloor(CurrentFloor, transform.position);
        float planarDist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(entryPos.x, entryPos.z));

        if (planarDist <= 3.8f)
        {
            Vector3 exitPos = new Vector3(
                Mathf.Clamp(finalWorldDestination.x, -16f, 18f),
                stairTargetFloor * FLOOR_STEP_Y + 0.9f,
                -6.5f);

            agent.Warp(exitPos);
            isUsingStairPortal = false;
            agent.SetDestination(finalWorldDestination);
        }
        return true; // Hala kat değiştiriyor
    }

    void OnEnable()
    {
        if (!AllUnits.Contains(this))
            AllUnits.Add(this);
    }

    void OnDisable()
    {
        ReleaseWorkshopOperator();
        ReleaseBinReservation();
        AllUnits.Remove(this);
    }

    void Update()
    {
        if (temporaryAlertTimer > 0f)
            temporaryAlertTimer -= Time.deltaTime;

        float globalMoveMult = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.GetWorkerActionSpeedMultiplier() : 1f;
        if (SchoolSkillTree.IsUnlocked(SkillId.MultiCarryBag))
            globalMoveMult *= 1.25f;

        if (SchoolDataHub.Instance != null && SchoolDataHub.Instance.State.budgetProfile == BudgetAllocationProfile.StaffFocused)
            globalMoveMult *= 1.18f;
        if (SchoolProgressionTree.IsNodeUnlocked("M1"))
            globalMoveMult *= 1.10f;

        bool mobilizationOn = SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.mobilizationTimer > 0f;
        float traitMoveMult = 1f;
        float traitWorkMult = 1f;
        if (unitRole == UnitRole.Janitor && janitorProfile != null)
        {
            bool robotOnFloor = false;
            int myFloor = CurrentFloor;
            for (int ri = 0; ri < CleanBotAgent.AllBots.Count; ri++)
            {
                var rb = CleanBotAgent.AllBots[ri];
                if (rb != null && rb.CurrentFloor == myFloor) { robotOnFloor = true; break; }
            }
            traitMoveMult = janitorProfile.GetMoveSpeedMultiplier(robotOnFloor);
            bool isRepairing = (targetWorkshop != null && targetWorkshop.isBroken);
            bool isSweeping = (targetWaste != null);
            traitWorkMult = janitorProfile.GetWorkSpeedMultiplier(isSweeping, isRepairing, mobilizationOn);
        }

        if (unitRole == UnitRole.Janitor && SchoolProgressionTree.IsNodeUnlocked("H3"))
        {
            traitMoveMult *= 1.35f;
            traitWorkMult *= 1.35f;
        }

        float workSpeedMult = globalMoveMult * traitWorkMult * ((unitRole == UnitRole.EcoClubStudent) ? 1.35f : 1.0f);
        if (unitRole != UnitRole.Janitor && SchoolCalendarAndInspector.Instance != null && SchoolCalendarAndInspector.Instance.IsExamWeek)
            workSpeedMult *= 0.65f;
        if (SchoolSkillTree.IsUnlocked(SkillId.ErgonomicGear))
            workSpeedMult *= 1.45f;

        float workDelta = Time.deltaTime * workSpeedMult;

        if (agent != null)
        {
            agent.speed = baseMoveSpeed * globalMoveMult * traitMoveMult;
        }

        // Teknoloji Doktrini Kademe 1: IoT Sensör & Veri Ağı (Yürürken 10m çevredeki kutuların doluluk durumunu günceller)
        if (SchoolSkillTree.IsUnlocked(SkillId.SmartSensorGrid))
        {
            radarTimer += Time.deltaTime;
            if (radarTimer >= 0.8f)
            {
                radarTimer = 0f;
                foreach (RecyclingBin b in RecyclingBin.AllBins)
                {
                    if (b != null && !b.isGeneralDumpster && Vector3.Distance(transform.position, b.transform.position) <= 10.5f)
                    {
                        b.InspectAndUpdateStatus();
                    }
                }
            }
        }

        // Kulüp Öğrencileri Ders & Teneffüs Etkisi (Skill Tree 'Yeşil Müfredat' açılırsa akademik ceza tamamen kalkar!)
        if (SchoolCoreSystems.Instance != null && SchoolRTSManager.Instance != null)
        {
            if (unitRole != UnitRole.Janitor && SchoolRTSManager.Instance.CurrentPeriod == SchoolPeriod.Lesson
                && IsActivelyWorkingOrMoving && !SchoolSkillTree.IsUnlocked(SkillId.GreenCurriculum))
            {
                SchoolCoreSystems.Instance.ApplyClubLessonPenalty(Time.deltaTime);
            }
            if (unitRole == UnitRole.EcoClubStudent && SchoolRTSManager.Instance.CurrentPeriod != SchoolPeriod.Lesson)
            {
                SchoolCoreSystems.Instance.ApplyEcoClubPeerEducation(Time.deltaTime);
            }
        }

        // Eğer merdiven portalından kat değiştiriyorsak önce kat geçişini tamamla
        if (UpdateStairPortalTraversal())
            return;

        // Manuel yürüme emri bittiyse bayrağı indir ki otonom vardiya devreye girebilsin
        if (manualWalkInProgress && agent != null && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= 0.8f)
        {
            manualWalkInProgress = false;
        }

        // 0-A. ELİMİZDE ÇUVAL VARSA -> Kat Atık Şutuna veya Zemin Kattaki Atık Deposuna Götür!
        if (isCarryingSack)
        {
            HandleSackDeliveryMovement();
            return;
        }

        // 0-B. DEPODA KİRLİ ATIK AYRIŞTIRMA GÖREVİNDEYSEK:
        if (isPurifyingAtDepot && targetDepot != null)
        {
            float dist = Vector3.Distance(transform.position, targetDepot.transform.position);
            if (dist <= interactDistance + 1.4f)
            {
                agent.ResetPath();
                if (targetDepot.contaminatedStockKg <= 0)
                {
                    isPurifyingAtDepot = false;
                    targetDepot = null;
                    isWorking = false;
                    StartNextQueuedTask();
                    return;
                }

                isWorking = true;
                currentTaskDuration = (unitRole == UnitRole.TechClubStudent || unitRole == UnitRole.EcoClubStudent) ? 2.0f : 3.0f;
                workTimer += workDelta;
                if (workTimer >= currentTaskDuration)
                {
                    workTimer = 0f;
                    targetDepot.PurifyContaminatedBatchByWorker();
                    if (unitRole == UnitRole.Janitor && janitorProfile != null) janitorProfile.AddXp(15f, transform.position);
                    FloatingTextManager.Spawn(targetDepot.transform.position, "Ayrıştırıldı! +10 P", new Color(0.82f, 0.96f, 0.86f));
                    if (targetDepot.contaminatedStockKg <= 0)
                    {
                        isPurifyingAtDepot = false;
                        targetDepot = null;
                        isWorking = false;
                        StartNextQueuedTask();
                    }
                }
            }
            return;
        }

        // 0-C. ATÖLYE OPERATÖRLÜĞÜ VEYA TAMİR GÖREVİNDEYSEK:
        if (targetWorkshop != null)
        {
            float dist = Vector3.Distance(transform.position, targetWorkshop.transform.position);
            if (dist <= interactDistance + 1.4f)
            {
                agent.ResetPath();
                if (targetWorkshop.isBroken)
                {
                    isWorking = true;
                    currentTaskDuration = (unitRole == UnitRole.TechClubStudent) ? 1.8f : 4.0f;
                    if (SchoolProgressionTree.IsNodeUnlocked("X1"))
                        currentTaskDuration /= 1.4f;
                    workTimer += workDelta;
                    if (workTimer >= currentTaskDuration)
                    {
                        targetWorkshop.RepairStation();
                        if (unitRole == UnitRole.Janitor && janitorProfile != null) janitorProfile.AddXp(25f, transform.position);
                        isWorking = false;
                        workTimer = 0f;
                        FloatingTextManager.Spawn(targetWorkshop.transform.position, "Tamir Edildi!", new Color(0.80f, 0.96f, 0.85f));
                    }
                }
                else
                {
                    isWorking = false;
                    workTimer = 0f;
                    if (targetWorkshop.assignedOperator == null)
                        targetWorkshop.assignedOperator = this;

                    // Otonom Teknik Kulüp: Eğer atölyenin ham maddesi bittiyse boş boş beklemesin, başka işe geçebilsin
                    if (isAutonomous && !targetWorkshop.HasRequiredInputs())
                    {
                        ReleaseWorkshopOperator();
                    }
                }
            }
            return;
        }

        // Tüm kutuları gezip dolu olduğunu gördüysek ve kenarda bekliyorsak -> Bir kutu boşaldığı anda git at!
        if (carriedItems.Count > 0 && allBinsCheckedAndFull && targetBin == null)
        {
            WasteItem topWaste = carriedItems[0];
            if (topWaste == null)
            {
                carriedItems.RemoveAt(0);
                return;
            }

            RecyclingBin freedBin = RecyclingBin.FindAnyActuallyAvailableBin(transform.position, topWaste.wasteType);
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
                if (targetWaste == null && carriedItems.Count == 0 && targetBin == null)
                {
                    ReturnToOriginIfNeeded();
                }
            }
            else if (targetWaste == null && carriedItems.Count == 0 && targetBin == null)
            {
                WasteItem areaWaste = assignedArea.FindAvailableWasteInArea(transform.position);
                if (areaWaste != null)
                {
                    areaWaste.isBeingCollected = true;
                    targetWaste = areaWaste;
                    SetSmartDestination(targetWaste.transform.position);
                }
                else if (Vector3.Distance(transform.position, assignedArea.transform.position) > assignedArea.areaSize * 0.45f)
                {
                    SetSmartDestination(assignedArea.transform.position);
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
                DecideAfterPickupOrContinue();
                return;
            }

            float dist = Vector3.Distance(transform.position, targetWaste.transform.position);
            if (dist <= interactDistance)
            {
                agent.ResetPath();
                isWorking = true;
                currentTaskDuration = collectDuration;
                workTimer += workDelta;

                if (workTimer >= currentTaskDuration)
                {
                    FinishCollectingWaste();
                }
            }
            else
            {
                isWorking = false;
                workTimer = 0f;
            }
            return;
        }

        // 2. Hedefimizde bir Geri Dönüşüm Kutusu varsa:
        if (targetBin != null)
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
            if (dist <= interactDistance + 0.6f)
            {
                agent.ResetPath();

                // Çantamızda atık(lar) varsa kutuya bırak:
                if (carriedItems.Count > 0 && !isGoingToEmptyBin)
                {
                    DepositCarriedItemsMatchingBin(targetBin);
                }
                else if (isGoingToEmptyBin)
                {
                    targetBin.InspectAndUpdateStatus();
                    isWorking = true;
                    currentTaskDuration = SchoolSkillTree.IsUnlocked(SkillId.FactoryMassLine) ? 0.5f : emptyBinDuration;
                    workTimer += workDelta;

                    if (workTimer >= currentTaskDuration)
                    {
                        if (targetBin.ExtractWasteSack(out WasteType sType, out int sAmt, out bool sContam))
                        {
                            if (unitRole == UnitRole.Janitor && janitorProfile != null) janitorProfile.AddXp(18f, transform.position);
                            targetBin = null;
                            isGoingToEmptyBin = false;
                            isWorking = false;
                            workTimer = 0f;
                            BeginCarryingSackToDepotOrChute(sType, sAmt, sContam);
                        }
                        else
                        {
                            targetBin = null;
                            isGoingToEmptyBin = false;
                            isWorking = false;
                            workTimer = 0f;
                            StartNextQueuedTask();
                        }
                    }
                }
                else
                {
                    if (unitRole == UnitRole.TechClubStudent && !targetBin.isGeneralDumpster && !targetBin.hasSmartSensor
                        && SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.ConsumeSmartSensor())
                    {
                        targetBin.InstallSmartSensor();
                        FloatingTextManager.Spawn(targetBin.transform.position, "Sensör Takıldı!", new Color(0.80f, 0.92f, 1f));
                    }
                    else
                    {
                        targetBin.InspectAndUpdateStatus();
                        // Fiziksel kontrol sonrası kutunun gerçekten >= %80 dolu olduğu görüldüyse hemen boşaltmaya geç!
                        if (!targetBin.isGeneralDumpster && (targetBin.IsFull || targetBin.ActualPercentage >= 80f)
                            && (targetBin.emptyingWorker == null || targetBin.emptyingWorker == this))
                        {
                            targetBin.emptyingWorker = this;
                            isGoingToEmptyBin = true;
                            isWorking = false;
                            workTimer = 0f;
                            return;
                        }
                    }
                    targetBin = null;
                    StartNextQueuedTask();
                }
            }
            return;
        }

        // ====================================================================
        // 3. TAM OTONOM KAT VARDİYASI YAPAY ZEKASI (Tek tek tıklama angaryasını bitirir!)
        // ====================================================================
        if (isAutonomous && !manualWalkInProgress && assignedArea == null && wasteQueue.Count == 0 && carriedItems.Count == 0)
        {
            autoDutyCheckTimer -= Time.deltaTime;
            if (autoDutyCheckTimer <= 0f)
            {
                autoDutyCheckTimer = Random.Range(0.5f, 0.9f);
                RunAutonomousDutyDecision();
            }
        }
    }

    void RunAutonomousDutyDecision()
    {
        // A) Teknik Kulüp Öğrencisi Öncelikleri: Arızalı Atölye -> Sensör Montajı -> Aktif Atölye Operatörlüğü
        if (unitRole == UnitRole.TechClubStudent)
        {
            foreach (WorkshopStation ws in WorkshopStation.AllWorkshops)
            {
                if (ws != null && ws.isUnlocked && ws.isBroken)
                {
                    CommandWorkAtWorkshop(ws);
                    return;
                }
            }

            if (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.smartSensorStock > 0)
            {
                foreach (RecyclingBin b in RecyclingBin.AllBins)
                {
                    if (b != null && !b.isGeneralDumpster && !b.hasSmartSensor)
                    {
                        CommandInteractWithBin(b);
                        return;
                    }
                }
            }

            foreach (WorkshopStation ws in WorkshopStation.AllWorkshops)
            {
                if (ws != null && ws.isUnlocked && !ws.isBroken && ws.HasRequiredInputs() && ws.assignedOperator == null)
                {
                    CommandWorkAtWorkshop(ws);
                    return;
                }
            }
        }

        // B) Önce kendi vardiya katımızda değilsek (örn. depoya çuval indirmişsek) kendi vardiya katımıza çıkalım!
        if (CurrentFloor != assignedFloorIndex)
        {
            Vector3 homeFloorSpot = new Vector3(Random.Range(-8f, 8f), assignedFloorIndex * FLOOR_STEP_Y + 0.9f, -4f);
            SetSmartDestination(homeFloorSpot);
            return;
        }

        float floorY = assignedFloorIndex * FLOOR_STEP_Y;

        // C) Sorumlu olduğumuz katta BİLİNEN DOLU (sensörlü veya daha önce kontrol edilmiş >=%80) kutu varsa boşaltmaya git!
        // Sensörsüz kutulara telepatiyle bakılmaz; yakından (6m) geçerken görülür veya rutin devriyeyle kontrol edilir.
        RecyclingBin fullBinOnFloor = null;
        float bestBinDist = Mathf.Infinity;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            RecyclingBin b = RecyclingBin.AllBins[i];
            if (b == null || b.isGeneralDumpster || b.emptyingWorker != null) continue;
            if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;

            float d = Vector3.Distance(transform.position, b.transform.position);
            float visualInspectRadius = SchoolProgressionTree.IsNodeUnlocked("X1") ? 12.0f : 6.0f;
            if (d <= visualInspectRadius)
            {
                b.InspectAndUpdateStatus();
            }

            bool knownNeedsEmpty = b.isReportedFull
                || (b.hasSmartSensor && b.ActualPercentage >= 80f)
                || b.lastReportedPercentage >= 80f;

            if (knownNeedsEmpty && d < bestBinDist)
            {
                bestBinDist = d;
                fullBinOnFloor = b;
            }
        }

        if (fullBinOnFloor != null)
        {
            CommandInteractWithBin(fullBinOnFloor);
            return;
        }

        // D) Sorumlu olduğumuz katta yerde sahipsiz çöp varsa (ve okulda o türde kutu varsa) otomatik toplamaya git!
        WasteItem bestWaste = FindNearestCollectibleWasteOnFloor(assignedFloorIndex, 999f);
        if (bestWaste != null)
        {
            bestWaste.isBeingCollected = true;
            targetWaste = bestWaste;
            SetSmartDestination(targetWaste.transform.position);
            return;
        }

        // E) Boştaysa ve katta sensörsüz kutular varsa rutin kontrol devriyesine çık (telepatisiz gerçek denetim!)
        patrolInspectTimer -= 0.7f;
        if (patrolInspectTimer <= 0f)
        {
            patrolInspectTimer = Random.Range(6f, 10f);
            List<RecyclingBin> blindBins = new List<RecyclingBin>();
            for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
            {
                RecyclingBin b = RecyclingBin.AllBins[i];
                if (b == null || b.isGeneralDumpster || b.hasSmartSensor || b.emptyingWorker != null) continue;
                if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;
                blindBins.Add(b);
            }
            if (blindBins.Count > 0)
            {
                CommandInteractWithBin(blindBins[Random.Range(0, blindBins.Count)]);
            }
        }
    }

    WasteItem FindNearestCollectibleWasteOnFloor(int floorIdx, float maxRadius)
    {
        float floorY = floorIdx * FLOOR_STEP_Y;
        WasteItem best = null;
        float minDist = maxRadius;

        for (int i = 0; i < WasteItem.AllItems.Count; i++)
        {
            WasteItem w = WasteItem.AllItems[i];
            if (w == null || w.isPickedUp || w.isBeingCollected) continue;
            if (Mathf.Abs(w.transform.position.y - floorY) > 2.6f) continue;
            if (!RecyclingBin.HasAnyBinOfType(w.wasteType)) continue;

            float d = Vector3.Distance(transform.position, w.transform.position);
            if (d < minDist)
            {
                minDist = d;
                best = w;
            }
        }
        return best;
    }

    void DepositCarriedItemsMatchingBin(RecyclingBin bin)
    {
        if (carriedItems.Count == 0) return;

        // Genel çöp konteyneriyse çantadaki her şeyi boşalt
        if (bin.isGeneralDumpster)
        {
            for (int i = carriedItems.Count - 1; i >= 0; i--)
            {
                if (carriedItems[i] != null)
                    bin.TryDepositWaste(carriedItems[i]);
            }
            carriedItems.Clear();
            targetBin = null;
            checkedFullBins.Clear();
            allBinsCheckedAndFull = false;
            StartNextQueuedTask();
            return;
        }

        // Bu kutunun türüne uyan (veya tek bir hedef kutuya zorla yönlendirildiyse ilk) atıkları yatır
        bool depositedAny = false;
        for (int i = carriedItems.Count - 1; i >= 0; i--)
        {
            WasteItem item = carriedItems[i];
            if (item == null)
            {
                carriedItems.RemoveAt(i);
                continue;
            }

            if (item.wasteType == bin.acceptedType || carriedItems.Count == 1)
            {
                if (bin.TryDepositWaste(item))
                {
                    carriedItems.RemoveAt(i);
                    depositedAny = true;
                }
                else
                {
                    // Kutu doldu!
                    break;
                }
            }
        }

        if (depositedAny)
        {
            if (unitRole == UnitRole.Janitor && janitorProfile != null && !SchoolProgressionTree.IsNodeUnlocked("H3"))
            {
                var pSpec = SchoolTraitsAndStaff.GetTraitSpec(janitorProfile.primaryTrait);
                if (pSpec.carelessContamChance > 0f && Random.value < pSpec.carelessContamChance)
                {
                    bin.isContaminated = true;
                    FloatingTextManager.Spawn(bin.transform.position, "Dalgınlık! (Kirli)", new Color(1f, 0.80f, 0.78f), 1.4f);
                }
                else
                {
                    FloatingTextManager.Spawn(bin.transform.position, "+10 P", new Color(0.84f, 0.96f, 0.86f), 1.1f);
                }
            }
            else
            {
                FloatingTextManager.Spawn(bin.transform.position, "+10 P", new Color(0.84f, 0.96f, 0.86f), 1.1f);
            }
        }

        // Çantada hala başka türde (veya kutu dolduğu için kalan) atık varsa sıradaki uygun kutuya git!
        if (carriedItems.Count > 0)
        {
            if (bin.IsFull && !checkedFullBins.Contains(bin))
                checkedFullBins.Add(bin);

            targetBin = null;
            TryGoToNextUncheckedBin(bin.transform.position);
        }
        else
        {
            targetBin = null;
            checkedFullBins.Clear();
            allBinsCheckedAndFull = false;
            StartNextQueuedTask();
        }
    }

    void BeginCarryingSackToDepotOrChute(WasteType sType, int sAmount, bool sContam)
    {
        if (WasteStorageDepot.Instance == null)
        {
            RecyclingBin.TotalRecyclingScore += sAmount * 5;
            RecyclingBin.SchoolBudget += sAmount * 12;
            StartNextQueuedTask();
            return;
        }

        isCarryingSack = true;
        carriedSackType = sType;
        carriedSackAmount = sAmount;
        carriedSackContaminated = sContam;

        if (sackVisualObj == null)
        {
            sackVisualObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sackVisualObj.name = "Atik_Cuvali";
            Destroy(sackVisualObj.GetComponent<Collider>());
            sackVisualObj.transform.SetParent(transform);
            sackVisualObj.transform.localPosition = new Vector3(0f, 1.1f, 0.55f);
            sackVisualObj.transform.localScale = new Vector3(0.68f, 0.78f, 0.68f);
        }
        sackVisualObj.SetActive(true);
        Renderer sr = sackVisualObj.GetComponent<Renderer>();
        if (sr != null)
        {
            sr.material.color = sContam ? new Color(0.45f, 0.18f, 0.18f) : WasteItem.GetWasteColor(sType);
        }

        WasteChute floorChute = WasteChute.FindChuteOnFloor(transform.position);
        if (floorChute != null)
        {
            targetChute = floorChute;
            targetDepot = null;
            SetSmartDestination(targetChute.transform.position);
        }
        else
        {
            targetChute = null;
            targetDepot = WasteStorageDepot.Instance;
            SetSmartDestination(targetDepot.transform.position);
        }
    }

    void HandleSackDeliveryMovement()
    {
        if (targetChute != null)
        {
            float dist = Vector3.Distance(transform.position, targetChute.transform.position);
            if (dist <= interactDistance + 0.8f)
            {
                int amt = carriedSackAmount;
                WasteType st = carriedSackType;
                targetChute.DropSackIntoChute(carriedSackType, carriedSackAmount, carriedSackContaminated);
                FloatingTextManager.Spawn(targetChute.transform.position, $"+{amt} Kg {WasteItem.GetTurkishName(st)} ▼", new Color(0.82f, 0.95f, 0.99f));
                ClearCarriedSack();
                StartNextQueuedTask();
            }
        }
        else if (targetDepot != null)
        {
            float dist = Vector3.Distance(transform.position, targetDepot.transform.position);
            if (dist <= interactDistance + 1.6f)
            {
                int amt = carriedSackAmount;
                bool contam = carriedSackContaminated;
                WasteType st = carriedSackType;
                targetDepot.DeliverSack(carriedSackType, carriedSackAmount, carriedSackContaminated);
                string txt = contam ? $"+{amt} Kg Kirli Atık!" : $"+{amt} Kg {WasteItem.GetTurkishName(st)}";
                Color c = contam ? new Color(1f, 0.80f, 0.80f) : new Color(0.82f, 0.96f, 0.86f);
                FloatingTextManager.Spawn(targetDepot.transform.position, txt, c);
                ClearCarriedSack();
                StartNextQueuedTask();
            }
        }
        else
        {
            ClearCarriedSack();
            StartNextQueuedTask();
        }
    }

    void ClearCarriedSack()
    {
        isCarryingSack = false;
        carriedSackAmount = 0;
        carriedSackContaminated = false;
        targetChute = null;
        targetDepot = null;
        if (sackVisualObj != null)
            sackVisualObj.SetActive(false);
    }

    void TryGoToNextUncheckedBin(Vector3 lastBinPosition)
    {
        if (carriedItems.Count == 0) return;

        // Çantadaki ilk geçerli atığın türünü al
        while (carriedItems.Count > 0 && carriedItems[0] == null)
            carriedItems.RemoveAt(0);
        if (carriedItems.Count == 0) return;

        WasteType neededType = carriedItems[0].wasteType;
        RecyclingBin nextBin = RecyclingBin.FindNearestUncheckedBin(transform.position, neededType, checkedFullBins);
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
            SetSmartDestination(waitSpot);
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (selectionVisual != null)
            selectionVisual.SetActive(isSelected);
    }

    public void MoveTo(Vector3 destination)
    {
        if (isCarryingSack) return;
        ClearAllTasks();
        hasOriginPosition = false;
        manualWalkInProgress = true;
        assignedFloorIndex = GetFloorFromY(destination.y); // Gönderildiği kat yeni vardiya katı olur!
        SetSmartDestination(destination);
    }

    public void CommandWorkAtWorkshop(WorkshopStation workshop)
    {
        if (workshop == null || !workshop.isUnlocked) return;
        if (isCarryingSack) return;

        DropCarriedWasteOnGround();
        ClearAllTasks();

        targetWorkshop = workshop;
        if (!workshop.isBroken && workshop.assignedOperator == null)
        {
            workshop.assignedOperator = this;
        }
        SetSmartDestination(workshop.transform.position);
    }

    public void CommandInteractWithDepot(WasteStorageDepot depot)
    {
        if (depot == null) return;
        if (isCarryingSack)
        {
            targetChute = null;
            targetDepot = depot;
            SetSmartDestination(depot.transform.position);
            return;
        }

        if (depot.contaminatedStockKg > 0)
        {
            DropCarriedWasteOnGround();
            ClearAllTasks();
            targetDepot = depot;
            isPurifyingAtDepot = true;
            SetSmartDestination(depot.transform.position);
        }
        else
        {
            MoveTo(depot.transform.position);
        }
    }

    public void EnqueueWasteTask(WasteItem waste)
    {
        if (waste == null || waste.isPickedUp) return;

        ReleaseWorkshopOperator();
        assignedArea = null;
        manualWalkInProgress = false;

        if (!hasOriginPosition && targetWaste == null && carriedItems.Count == 0 && !isCarryingSack && wasteQueue.Count == 0)
        {
            taskOriginPosition = transform.position;
            hasOriginPosition = true;
        }

        if (targetWaste == waste || wasteQueue.Contains(waste)) return;

        waste.isBeingCollected = true;
        wasteQueue.Enqueue(waste);

        if (targetWaste == null && carriedItems.Count == 0 && !isCarryingSack && targetBin == null)
        {
            StartNextQueuedTask();
        }
    }

    public void AssignToCleaningArea(ActiveCleaningArea area, Vector3 standOffset)
    {
        ClearAllTasks();
        assignedFloorIndex = GetFloorFromY(area.transform.position.y);
        taskOriginPosition = transform.position;
        hasOriginPosition = true;

        assignedArea = area;
        SetSmartDestination(area.transform.position + standOffset);
    }

    void StartNextQueuedTask()
    {
        isWorking = false;
        workTimer = 0f;

        if (carriedItems.Count > 0)
        {
            TryGoToNextUncheckedBin(transform.position);
            return;
        }

        while (wasteQueue.Count > 0)
        {
            WasteItem next = wasteQueue.Dequeue();
            if (next != null && !next.isPickedUp)
            {
                targetWaste = next;
                SetSmartDestination(targetWaste.transform.position);
                return;
            }
        }

        if (assignedArea != null && !assignedArea.IsExpired)
        {
            return;
        }

        // Otonom birimse başka katta kaldıysa kendi vardiya katına geri dönsün!
        if (isAutonomous && CurrentFloor != assignedFloorIndex)
        {
            Vector3 homePos = new Vector3(Random.Range(-8f, 8f), assignedFloorIndex * FLOOR_STEP_Y + 0.9f, -4f);
            SetSmartDestination(homePos);
            return;
        }

        ReturnToOriginIfNeeded();
    }

    void ReturnToOriginIfNeeded()
    {
        if (!isAutonomous && returnToStartPosition && hasOriginPosition)
        {
            hasOriginPosition = false;
            SetSmartDestination(taskOriginPosition);
        }
    }

    public void DropCarriedWasteOnGround()
    {
        if (carriedItems.Count == 0) return;

        for (int i = 0; i < carriedItems.Count; i++)
        {
            if (carriedItems[i] != null)
            {
                Vector3 dropPos = transform.position + transform.forward * (0.6f + i * 0.25f);
                dropPos.y = CurrentFloor * FLOOR_STEP_Y + 0.25f;
                carriedItems[i].DropOnGround(dropPos);
            }
        }
        carriedItems.Clear();
        checkedFullBins.Clear();
        allBinsCheckedAndFull = false;
    }

    public void CommandInteractWithBin(RecyclingBin bin)
    {
        if (isCarryingSack || bin == null) return;

        ReleaseWorkshopOperator();
        ReleaseBinReservation();
        isPurifyingAtDepot = false;
        manualWalkInProgress = false;
        targetWaste = null;
        isWorking = false;
        workTimer = 0f;
        targetBin = bin;

        if (carriedItems.Count > 0 && !bin.isGeneralDumpster && bin.isReportedFull)
        {
            ShowTemporaryAlert("Elimdekini bırakıp kutuyu boşaltıyorum!", 2.2f);
            DropCarriedWasteOnGround();
        }

        if (carriedItems.Count > 0)
        {
            allBinsCheckedAndFull = false;
            isGoingToEmptyBin = false;
            SetSmartDestination(bin.transform.position);
        }
        else if (!bin.isGeneralDumpster && (bin.hasSmartSensor || bin.isReportedFull || bin.lastReportedPercentage >= 80f)
            && bin.currentCount > 0 && (bin.emptyingWorker == null || bin.emptyingWorker == this))
        {
            bin.emptyingWorker = this;
            isGoingToEmptyBin = true;
            SetSmartDestination(bin.transform.position);
        }
        else
        {
            isGoingToEmptyBin = false;
            SetSmartDestination(bin.transform.position);
        }
    }

    void FinishCollectingWaste()
    {
        if (targetWaste == null) return;

        WasteItem picked = targetWaste;
        targetWaste = null;
        isWorking = false;
        workTimer = 0f;

        if (!RecyclingBin.HasAnyBinOfType(picked.wasteType))
        {
            string wName = WasteItem.GetTurkishName(picked.wasteType);
            ShowTemporaryAlert($"! {wName} Kutusu Yok !", 2.5f);
            picked.isBeingCollected = false;
            StartNextQueuedTask();
            return;
        }

        picked.PickUp(transform);
        SchoolAudioAndJuice.Instance?.PlayWastePop();
        SchoolAudioAndJuice.Instance?.SpawnPickupBurst(transform.position, WasteItem.GetWasteColor(picked.wasteType));
        if (unitRole == UnitRole.Janitor && janitorProfile != null) janitorProfile.AddXp(8f, transform.position);
        // Çantada üst üste dizili gösterim
        picked.transform.localPosition = new Vector3(0f, 1.25f + carriedItems.Count * 0.28f, 0.42f);
        carriedItems.Add(picked);

        DecideAfterPickupOrContinue();
    }

    // Skill Tree 'Çoklu Toplama Çantası / Kat Arabası' açıksa yakındaki diğer çöpleri de aynı seferde süpürür!
    void DecideAfterPickupOrContinue()
    {
        if (carriedItems.Count < MaxCarryCapacity)
        {
            // Önce manuel kuyrukta çöp varsa ona git
            while (wasteQueue.Count > 0)
            {
                WasteItem qNext = wasteQueue.Dequeue();
                if (qNext != null && !qNext.isPickedUp)
                {
                    targetWaste = qNext;
                    SetSmartDestination(targetWaste.transform.position);
                    return;
                }
            }

            // Yoksa ve otonomsa 12 metre yakında başka çöp varsa kutuya gitmeden onu da al!
            if (isAutonomous)
            {
                WasteItem nearby = FindNearestCollectibleWasteOnFloor(CurrentFloor, 12.5f);
                if (nearby != null)
                {
                    nearby.isBeingCollected = true;
                    targetWaste = nearby;
                    SetSmartDestination(targetWaste.transform.position);
                    return;
                }
            }
        }

        checkedFullBins.Clear();
        allBinsCheckedAndFull = false;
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

    void ReleaseWorkshopOperator()
    {
        if (targetWorkshop != null && targetWorkshop.assignedOperator == this)
        {
            targetWorkshop.assignedOperator = null;
        }
        targetWorkshop = null;
    }

    void ClearAllTasks()
    {
        ReleaseWorkshopOperator();
        ReleaseBinReservation();
        assignedArea = null;
        isPurifyingAtDepot = false;
        manualWalkInProgress = false;
        isUsingStairPortal = false;
        if (!isCarryingSack)
            targetDepot = null;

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

    void OnGUI()
    {
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;

        Renderer mainRend = GetComponent<Renderer>();
        if (mainRend != null && !mainRend.enabled) return;

        if (isWorking)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.2f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                float width = 56f;
                float height = 9f;
                float x = screenPos.x - width / 2f;
                float y = Screen.height - screenPos.y - height / 2f;

                if (sharedBarTex == null)
                {
                    sharedBarTex = new Texture2D(1, 1);
                    sharedBarTex.SetPixel(0, 0, Color.white);
                    sharedBarTex.Apply();
                }

                GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
                GUI.DrawTexture(new Rect(x - 1, y - 1, width + 2, height + 2), sharedBarTex);

                float progress = Mathf.Clamp01(workTimer / currentTaskDuration);
                GUI.color = new Color(0.2f, 0.9f, 0.3f, 1f);
                GUI.DrawTexture(new Rect(x, y, width * progress, height), sharedBarTex);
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
                Rect r = new Rect(screenPos.x - 95f, y - 12f, 190f, 22f);
                BinPlacementManager.DrawCleanPanel(r, new Color(1f, 0.93f, 0.82f));
                GUI.Label(r, temporaryAlertText, BinPlacementManager.GetSmallCenterStyle());
            }
        }
        else if (allBinsCheckedAndFull && carriedItems.Count > 0)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.4f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                Rect r = new Rect(screenPos.x - 75f, y - 12f, 150f, 22f);
                BinPlacementManager.DrawCleanPanel(r, new Color(1f, 0.80f, 0.80f));
                GUI.Label(r, "! Kutular Dolu !", BinPlacementManager.GetSmallCenterStyle());
            }
        }
        else if (isCarryingSack)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.2f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                string tag = carriedSackContaminated ? "Kirli Çuval" : $"{WasteItem.GetTurkishName(carriedSackType)} ({carriedSackAmount}Kg)";
                Rect r = new Rect(screenPos.x - 60f, y - 11f, 120f, 20f);
                BinPlacementManager.DrawCleanPanel(r, BinPlacementManager.CloudWhite);
                GUI.Label(r, tag, BinPlacementManager.GetSmallCenterStyle());
            }
        }
        else if (carriedItems.Count > 1)
        {
            Vector3 worldPos = transform.position + Vector3.up * 2.3f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z > 0)
            {
                float y = Screen.height - screenPos.y;
                Rect r = new Rect(screenPos.x - 42f, y - 10f, 84f, 20f);
                BinPlacementManager.DrawCleanPanel(r, BinPlacementManager.CloudWhite);
                GUI.Label(r, $"Çanta: {carriedItems.Count}/{MaxCarryCapacity}", BinPlacementManager.GetSmallCenterStyle());
            }
        }
    }
}
