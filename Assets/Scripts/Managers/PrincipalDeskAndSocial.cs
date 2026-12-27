using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DeskChoice
{
    public string label;
    public string outcomeText;
    public int budgetDelta;
    public int scoreDelta;
    public float adminPowerDelta;
    public float moraleDelta;
    public float academicDelta;
    public float awarenessDelta;
    public float tensionDelta;
    public bool isGreenwashing;
    public float scandalRisk;
    public string socialAuthor;
    public string socialPostText;
}

[System.Serializable]
public class ActiveDeskNotification
{
    public string id;
    public string title;
    public string senderName;
    public string body;
    public NotificationTier tier;
    public int targetFloor;
    public int remainingDays;
    public DeskChoice[] choices;
    public string timeoutText;
    public float timeoutMoraleDelta;
    public float timeoutTensionDelta;
}

[System.Serializable]
public class SocialFeedPost
{
    public string author;
    public string message;
    public int dayPosted;
    public int targetFloor;
    public bool isInspectorLeak;
    public bool isViralNegative;
}

[System.Serializable]
public class PendingScandal
{
    public int triggerDay;
    public string headline;
    public int floorIndex;
    public int scorePenalty;
    public float moralePenalty;
    public float tensionGain;
}

public class PrincipalDeskAndSocial : MonoBehaviour
{
    public static PrincipalDeskAndSocial Instance { get; private set; }

    public List<ActiveDeskNotification> activeNotifications = new List<ActiveDeskNotification>();
    public List<SocialFeedPost> feedPosts = new List<SocialFeedPost>();
    public int UnreadFeedCount { get; private set; }
    public int TotalResolvedEvents { get; private set; }

    public ActiveDeskNotification CurrentlyOpenModal { get; set; }

    private readonly List<PendingScandal> pendingScandals = new List<PendingScandal>();
    private readonly List<int> usedEventIndices = new List<int>();
    private List<ActiveDeskNotification> eventTemplates = new List<ActiveDeskNotification>();

    private float radarPostCooldown = 18f;
    private bool spawnedToday = false;
    private float todaySpawnClock = 610f; // 10:10 civarı
    private bool wasSpeedPausedBeforeModal = false;
    private float savedSpeedBeforeModal = 1f;

    void Awake()
    {
        Instance = this;
        BuildTurkishHighSchoolEventPool();
    }

    void Start()
    {
        LoadCustomEventsFromDatabase();
        AddSocialPost("@okul_itiraf", "Yeni eğitim öğretim yılı başladı! Bakalım bu sene kantin ve koridorlar ne halde olacak?", 0, false, false);
        AddSocialPost("İlçe Kulisi", "Bakanlık bu yıl sonunda rastgele özellikli bir Sıfır Atık müfettişi gönderecek.", -1, true, false);
    }

    void LoadCustomEventsFromDatabase()
    {
        if (SchoolDataHub.Instance == null || SchoolDataHub.Instance.database == null) return;
        var dbEvents = SchoolDataHub.Instance.database.events;
        if (dbEvents == null) return;

        for (int i = 0; i < dbEvents.Count; i++)
        {
            var so = dbEvents[i];
            if (so == null || string.IsNullOrEmpty(so.eventId)) continue;

            bool exists = false;
            for (int j = 0; j < eventTemplates.Count; j++)
            {
                if (eventTemplates[j].id == so.eventId) { exists = true; break; }
            }
            if (exists) continue;

            DeskChoice[] mappedChoices = new DeskChoice[so.choices != null ? so.choices.Length : 0];
            for (int c = 0; c < mappedChoices.Length; c++)
            {
                var sc = so.choices[c];
                mappedChoices[c] = new DeskChoice
                {
                    label = sc.choiceLabel,
                    outcomeText = sc.outcomeSummary,
                    budgetDelta = sc.budgetDelta,
                    scoreDelta = sc.scoreDelta,
                    adminPowerDelta = sc.adminPowerDelta,
                    moraleDelta = sc.moraleDelta,
                    academicDelta = sc.academicDelta,
                    awarenessDelta = sc.awarenessDelta,
                    tensionDelta = sc.tensionDelta,
                    isGreenwashing = sc.isGreenwashingChoice,
                    scandalRisk = sc.scandalRiskChance,
                    socialPostText = sc.spawnSocialPostText,
                    socialAuthor = "@okul_itiraf"
                };
            }

            eventTemplates.Add(new ActiveDeskNotification
            {
                id = so.eventId,
                title = so.title,
                senderName = so.senderName,
                body = so.bodyText,
                tier = so.tier,
                targetFloor = so.targetFloorIndex,
                remainingDays = Mathf.Max(1, so.expiryGameDays),
                choices = mappedChoices,
                timeoutText = so.timeoutOutcomeText,
                timeoutMoraleDelta = so.timeoutMoraleDelta,
                timeoutTensionDelta = so.timeoutTensionDelta
            });
        }
    }

    void Update()
    {
        if (SchoolRTSManager.Instance == null || SchoolRTSManager.Instance.IsPaused) return;
        if (SchoolCalendarAndInspector.Instance != null && SchoolCalendarAndInspector.Instance.YearCompleted) return;

        // Günde 1 adet müdür masası olayı düşür
        if (!spawnedToday && SchoolRTSManager.Instance.CurrentTotalMinutes >= todaySpawnClock)
        {
            spawnedToday = true;
            SpawnNextScheduledEvent();
        }

        // İşlevsel harita radarı: Bir katta çöp şiştiyse @okul_itiraf uyarsın!
        radarPostCooldown -= Time.deltaTime;
        if (radarPostCooldown <= 0f)
        {
            radarPostCooldown = 36f;
            TryEmitFloorRadarPost();
        }
    }

    void TryEmitFloorRadarPost()
    {
        if (SchoolFloorFocus.Instance == null) return;
        for (int f = 0; f < 4; f++)
        {
            if (SchoolFloorFocus.Instance.GetFloorAlertLevel(f) == 2)
            {
                string fName = (f == 0) ? "Zemin kat" : $"{f}. kat";
                string[] lines = {
                    $"{fName} koridorunda koku fena vuruyor, biri şu kutulara baksın!",
                    $"Biri {fName} merdiven önüne şişe yığmış, video çektiler...",
                    $"Teneffüste {fName} savaştan çıkmış gibi, acil temizlik lazım!"
                };
                AddSocialPost("@okul_itiraf", lines[Random.Range(0, lines.Length)], f, false, true);
                SchoolCoreSystems.Instance?.ModifyCampusTension(3f);
                return;
            }
        }
    }

    public void AddSocialPost(string author, string message, int targetFloor = -1, bool isInspectorLeak = false, bool isViralNegative = false)
    {
        int day = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.currentDay : 1;
        feedPosts.Insert(0, new SocialFeedPost
        {
            author = author,
            message = message,
            dayPosted = day,
            targetFloor = targetFloor,
            isInspectorLeak = isInspectorLeak,
            isViralNegative = isViralNegative
        });

        if (feedPosts.Count > 30)
            feedPosts.RemoveAt(feedPosts.Count - 1);

        UnreadFeedCount++;
        if (isViralNegative)
        {
            SchoolAudioAndJuice.Instance?.PlayAlertTone();
            SchoolCoreSystems.Instance?.ModifyMorale(-2f);
        }
        else if (isInspectorLeak)
        {
            SchoolAudioAndJuice.Instance?.PlayNotificationPing();
        }
    }

    public void MarkFeedAsRead()
    {
        UnreadFeedCount = 0;
    }

    void SpawnNextScheduledEvent()
    {
        if (activeNotifications.Count >= 3 || eventTemplates.Count == 0) return;

        List<int> available = new List<int>();
        for (int i = 0; i < eventTemplates.Count; i++)
        {
            if (!usedEventIndices.Contains(i))
                available.Add(i);
        }
        if (available.Count == 0)
        {
            usedEventIndices.Clear();
            for (int i = 0; i < eventTemplates.Count; i++) available.Add(i);
        }

        int pickIdx = available[Random.Range(0, available.Count)];
        usedEventIndices.Add(pickIdx);
        ActiveDeskNotification template = eventTemplates[pickIdx];

        ActiveDeskNotification live = new ActiveDeskNotification
        {
            id = template.id,
            title = template.title,
            senderName = template.senderName,
            body = template.body,
            tier = template.tier,
            targetFloor = template.targetFloor,
            remainingDays = template.remainingDays,
            choices = template.choices,
            timeoutText = template.timeoutText,
            timeoutMoraleDelta = template.timeoutMoraleDelta,
            timeoutTensionDelta = template.timeoutTensionDelta
        };

        activeNotifications.Add(live);
        SpawnPhysicalWorldEffectForEvent(live.id);

        if (live.tier == NotificationTier.MajorModalAutoPause)
        {
            SchoolAudioAndJuice.Instance?.PlayAlertTone();
            OpenNotificationModal(live);
        }
        else
        {
            SchoolAudioAndJuice.Instance?.PlayNotificationPing();
            SchoolCoreSystems.Instance?.ShowBanner($"MÜDÜR MASASI: {live.senderName} — {live.title}");
        }
    }

    void SpawnPhysicalWorldEffectForEvent(string eventId)
    {
        if (eventId == "ev_chemistry_glass")
        {
            for (int i = 0; i < 6; i++)
                WasteItem.Spawn(WasteType.Glass, new Vector3(Random.Range(-16f, -8f), 5.75f, Random.Range(1f, 7f)));
        }
        else if (eventId == "ev_paper_mountain")
        {
            for (int i = 0; i < 7; i++)
                WasteItem.Spawn(WasteType.Paper, new Vector3(Random.Range(-14f, 14f), 16.75f, Random.Range(0f, 7f)));
        }
    }

    void DespawnGroundWasteOnFloor(int floorIdx, WasteType? filterType, int maxCount)
    {
        float floorY = floorIdx * 5.5f;
        int removed = 0;
        for (int i = WasteItem.AllItems.Count - 1; i >= 0 && removed < maxCount; i--)
        {
            var w = WasteItem.AllItems[i];
            if (w == null || w.isPickedUp) continue;
            if (Mathf.Abs(w.transform.position.y - floorY) > 2.6f) continue;
            if (filterType.HasValue && w.wasteType != filterType.Value) continue;
            WasteItem.Despawn(w);
            removed++;
        }
    }

    void SpawnCourtyardCatProp()
    {
        if (GameObject.Find("Okul_Kedisi_Pamuk") != null) return;
        GameObject cat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cat.name = "Okul_Kedisi_Pamuk";
        cat.transform.position = new Vector3(4f, 0.35f, -20f);
        cat.transform.localScale = new Vector3(0.45f, 0.32f, 0.65f);
        Renderer r = cat.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(0.95f, 0.62f, 0.24f);
        Destroy(cat.GetComponent<Collider>());
    }

    public void PushEmergencyBailoutEvent()
    {
        for (int i = 0; i < activeNotifications.Count; i++)
            if (activeNotifications[i].id == "ev_emergency_bailout") return;

        var bailout = new ActiveDeskNotification
        {
            id = "ev_emergency_bailout",
            title = "ACİL: Okul Kasası Eksiye Düştü!",
            senderName = "Belediye Mali İşler",
            body = "Üst üste 3 gün ağır bütçe açığı (-80 TL altı) iflasa yol açar. Acil kredi ister misin?",
            tier = NotificationTier.MajorModalAutoPause,
            targetFloor = 0,
            remainingDays = 1,
            choices = new[]
            {
                new DeskChoice
                {
                    label = "Acil Belediye Desteği (+250 TL | -10 Moral, -15 P)",
                    outcomeText = "Kasa nefes aldı ama okul itibarı zedelendi.",
                    budgetDelta = 250, scoreDelta = -15, moraleDelta = -10f, tensionDelta = 10f
                },
                new DeskChoice
                {
                    label = "Kendi İmkanlarımızla Çıkarız",
                    outcomeText = "Risk alındı; atölye ve satışları hızlandır!",
                    adminPowerDelta = 4f
                }
            },
            timeoutText = "Bütçe açığı devam ediyor.",
            timeoutMoraleDelta = -4f,
            timeoutTensionDelta = 8f
        };

        activeNotifications.Insert(0, bailout);
        OpenNotificationModal(bailout);
    }

    public bool CanAffordChoice(DeskChoice c, out string failReason)
    {
        failReason = "";
        if (c == null) return false;
        if (c.budgetDelta < 0 && RecyclingBin.SchoolBudget < -c.budgetDelta)
        {
            failReason = "Yetersiz TL";
            return false;
        }
        if (c.adminPowerDelta < 0f && (SchoolDataHub.Instance == null || SchoolDataHub.Instance.State.adminPower < -c.adminPowerDelta))
        {
            failReason = "Yetersiz İG";
            return false;
        }
        return true;
    }

    public void OpenNotificationModal(ActiveDeskNotification notif)
    {
        if (notif == null) return;
        CurrentlyOpenModal = notif;

        if (SchoolRTSManager.Instance != null)
        {
            wasSpeedPausedBeforeModal = SchoolRTSManager.Instance.IsPaused;
            savedSpeedBeforeModal = SchoolRTSManager.Instance.CurrentTimeScale;
            if (notif.tier == NotificationTier.MajorModalAutoPause && !wasSpeedPausedBeforeModal)
                SchoolRTSManager.Instance.SetGameSpeed(0f);
        }

        CloudOverlayPanels.Instance?.RefreshAllOverlays();
    }

    public void CloseNotificationModalWithoutResolving()
    {
        CurrentlyOpenModal = null;
        if (SchoolRTSManager.Instance != null && !wasSpeedPausedBeforeModal && SchoolCalendarAndInspector.Instance?.YearCompleted != true)
        {
            SchoolRTSManager.Instance.SetGameSpeed(savedSpeedBeforeModal > 0.1f ? savedSpeedBeforeModal : 1f);
        }
        CloudOverlayPanels.Instance?.RefreshAllOverlays();
    }

    public void ResolveNotification(ActiveDeskNotification notif, int choiceIdx)
    {
        if (notif == null || notif.choices == null || choiceIdx < 0 || choiceIdx >= notif.choices.Length) return;

        DeskChoice c = notif.choices[choiceIdx];
        if (!CanAffordChoice(c, out string failReason))
        {
            SchoolCoreSystems.Instance?.ShowBanner($"Seçilemez: {failReason}!");
            return;
        }

        var core = SchoolCoreSystems.Instance;
        var rts = SchoolRTSManager.Instance;

        if (c.budgetDelta != 0) RecyclingBin.SchoolBudget += c.budgetDelta;
        if (c.scoreDelta != 0) RecyclingBin.TotalRecyclingScore = Mathf.Max(0, RecyclingBin.TotalRecyclingScore + c.scoreDelta);
        if (c.adminPowerDelta != 0f) core?.ModifyAdminPower(c.adminPowerDelta);
        if (c.moraleDelta != 0f) core?.ModifyMorale(c.moraleDelta);
        if (c.academicDelta != 0f && core != null) core.academicSuccess = Mathf.Clamp(core.academicSuccess + c.academicDelta, 0f, 100f);
        if (c.awarenessDelta != 0f && rts != null) rts.studentEcoAwareness = Mathf.Clamp(rts.studentEcoAwareness + c.awarenessDelta, 0f, 100f);
        if (c.tensionDelta != 0f) core?.ModifyCampusTension(c.tensionDelta);

        // Olayların 3D sahaya fiziksel etkileri!
        if (notif.id == "ev_chemistry_glass" && choiceIdx == 0)
            DespawnGroundWasteOnFloor(1, WasteType.Glass, 6);
        else if (notif.id == "ev_paper_mountain" && choiceIdx == 0)
            DespawnGroundWasteOnFloor(3, WasteType.Paper, 4);
        else if (notif.id == "ev_11b_blue_bin" && choiceIdx == 0)
            BinPlacementManager.Instance?.SpawnBinAtWorldPos(WasteType.Paper, new Vector3(-4f, 11.5f, -5.5f));
        else if (notif.id == "ev_cat_courtyard" && choiceIdx == 0)
            SpawnCourtyardCatProp();
        else if (notif.id == "ev_boiler_greenwash" && choiceIdx == 1)
        {
            DespawnGroundWasteOnFloor(0, null, 8);
            int emptied = 0;
            for (int i = 0; i < RecyclingBin.AllBins.Count && emptied < 2; i++)
            {
                var b = RecyclingBin.AllBins[i];
                if (b != null && !b.isGeneralDumpster && b.currentCount > 0 && Mathf.Abs(b.transform.position.y) <= 2.6f)
                {
                    b.ExtractWasteSack(out _, out _, out _);
                    emptied++;
                }
            }
        }

        TotalResolvedEvents++;

        // Kulis Araştırması olayı: 1. veya 2. müfettiş özelliğini anında sızdır/netleştir!
        if (notif.id == "ev_district_rumor" && choiceIdx == 0 && SchoolCalendarAndInspector.Instance != null)
        {
            var cal = SchoolCalendarAndInspector.Instance;
            if (!cal.PrimaryTraitRumored)
            {
                cal.PrimaryTraitRumored = true;
                AddSocialPost("İlçe Kulisi", SchoolCalendarAndInspector.GetTraitInfo(cal.PrimaryTrait).rumorHint, -1, true, false);
            }
            else if (!cal.PrimaryTraitConfirmed)
            {
                cal.PrimaryTraitConfirmed = true;
                AddSocialPost("İlçe Kulisi", $"Kesin Bilgi: {SchoolCalendarAndInspector.GetTraitInfo(cal.PrimaryTrait).displayName}", -1, true, false);
            }
            else if (!cal.SecondaryTraitRumored)
            {
                cal.SecondaryTraitRumored = true;
                AddSocialPost("İlçe Kulisi", SchoolCalendarAndInspector.GetTraitInfo(cal.SecondaryTrait).rumorHint, -1, true, false);
            }
            else
            {
                cal.SecondaryTraitConfirmed = true;
                AddSocialPost("İlçe Kulisi", $"Kesin Bilgi: {SchoolCalendarAndInspector.GetTraitInfo(cal.SecondaryTrait).displayName}", -1, true, false);
            }
        }

        if (!string.IsNullOrEmpty(c.socialPostText))
        {
            AddSocialPost(string.IsNullOrEmpty(c.socialAuthor) ? "@okul_itiraf" : c.socialAuthor,
                c.socialPostText, notif.targetFloor, false, c.isGreenwashing);
        }

        // Yeşil Badana (Kolpa) seçildiyse gelecek günlerde skandal riski!
        if (c.isGreenwashing && Random.value < c.scandalRisk)
        {
            int curDay = (rts != null) ? rts.currentDay : 1;
            pendingScandals.Add(new PendingScandal
            {
                triggerDay = curDay + Random.Range(2, 4),
                headline = $"SKANDAL: '{notif.title}' olayındaki gizli kestirme ifşa oldu!",
                floorIndex = notif.targetFloor,
                scorePenalty = 35,
                moralePenalty = 10f,
                tensionGain = 16f
            });
        }

        activeNotifications.Remove(notif);
        core?.ShowBanner($"KARAR: {c.outcomeText}");
        CloseNotificationModalWithoutResolving();
    }

    public void OnDayCompleted(int finishedDay)
    {
        spawnedToday = false;
        todaySpawnClock = Random.Range(570f, 760f);

        // Süresi dolan bildirimler sessizce sonuç doğurur
        for (int i = activeNotifications.Count - 1; i >= 0; i--)
        {
            var n = activeNotifications[i];
            n.remainingDays--;
            if (n.remainingDays <= 0)
            {
                if (n.timeoutMoraleDelta != 0f) SchoolCoreSystems.Instance?.ModifyMorale(n.timeoutMoraleDelta);
                if (n.timeoutTensionDelta != 0f) SchoolCoreSystems.Instance?.ModifyCampusTension(n.timeoutTensionDelta);
                SchoolCoreSystems.Instance?.ShowBanner($"SÜRE DOLDU ({n.title}): {n.timeoutText}");
                if (CurrentlyOpenModal == n) CurrentlyOpenModal = null;
                activeNotifications.RemoveAt(i);
            }
        }

        // Zamanı gelen yeşil badana skandallarını patlat!
        for (int i = pendingScandals.Count - 1; i >= 0; i--)
        {
            var s = pendingScandals[i];
            if (finishedDay >= s.triggerDay)
            {
                RecyclingBin.TotalRecyclingScore = Mathf.Max(0, RecyclingBin.TotalRecyclingScore - s.scorePenalty);
                SchoolCoreSystems.Instance?.ModifyMorale(-s.moralePenalty);
                SchoolCoreSystems.Instance?.ModifyCampusTension(s.tensionGain);
                SchoolCoreSystems.Instance?.ShowBanner($"{s.headline} (-{s.scorePenalty} P, -{s.moralePenalty:F0} Moral)");
                AddSocialPost("@okul_itiraf", $"{s.headline} Herkes hikaye atıyor!", s.floorIndex, false, true);
                pendingScandals.RemoveAt(i);
            }
        }
    }

    void BuildTurkishHighSchoolEventPool()
    {
        eventTemplates.Clear();

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_11b_blue_bin",
            title = "11-B Sınıf Temsilcisi Kapıda",
            senderName = "11-B Temsilcisi",
            body = "Hocam koridorumuza mavi kağıt kutusu ayırırsanız sınıfça nöbetçi yazarız.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 2,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Destek Ver (-45 TL)", outcomeText = "11-B coştu, bilinç ve moral yükseldi!", budgetDelta = -45, moraleDelta = 6f, awarenessDelta = 5f, socialPostText = "11-B sonunda mavi kutuyu kaptı, diğer sınıflar kıskandı!" },
                new DeskChoice { label = "Şimdilik Bütçe Yok", outcomeText = "Temsilci bozularak ayrıldı.", moraleDelta = -4f, tensionDelta = 4f }
            },
            timeoutText = "Talebi duymazdan geldin, sınıf soğudu.",
            timeoutMoraleDelta = -3f,
            timeoutTensionDelta = 3f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_boiler_greenwash",
            title = "Taşan Çöpler & Konuk Heyet",
            senderName = "Müdür Yardımcısı",
            body = "Az sonra ilçe heyeti yemekhane arkasından geçecek, çöpler taştı. Ne yapıyoruz?",
            tier = NotificationTier.MajorModalAutoPause,
            targetFloor = 0,
            remainingDays = 1,
            choices = new[]
            {
                new DeskChoice { label = "Acil Temizlik Ekibi (-110 TL)", outcomeText = "Pahalı ama tertemiz, vicdanımız rahat.", budgetDelta = -110, scoreDelta = 15, moraleDelta = 2f },
                new DeskChoice { label = "Kazan Dairesine Tık (Kolpa!)", outcomeText = "Şimdilik gizlendi ama koku ve ifşa riski var!", scoreDelta = 10, tensionDelta = 9f, isGreenwashing = true, scandalRisk = 0.55f, socialPostText = "Kazan dairesi kapısı yine kilitlenmiş, içeriden değişik kokular geliyor..." }
            },
            timeoutText = "Heyet pisliği gördü!",
            timeoutMoraleDelta = -6f,
            timeoutTensionDelta = 12f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_cat_courtyard",
            title = "Bahçeye Yavru Kedi Dadandı",
            senderName = "Öğrenci Konseyi",
            body = "Çardak altında sarman bir yavru kedi var. Okul olarak sahiplenelim mi?",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 0,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Mama Köşesi Yap (-35 TL)", outcomeText = "Öğrencilerin keyfi tavan yaptı!", budgetDelta = -35, moraleDelta = 9f, awarenessDelta = 3f, socialPostText = "Okulun yeni maskotu Pamuk resmen kadroya girdi!" },
                new DeskChoice { label = "Barınağa Bildir", outcomeText = "Düzen korundu ama öğrenciler biraz üzüldü.", moraleDelta = -5f }
            },
            timeoutText = "Kedi kantin önünde sosis kovalıyor.",
            timeoutMoraleDelta = -2f,
            timeoutTensionDelta = 2f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_canteen_price",
            title = "Kantinci Tostlara Zam İstiyor",
            senderName = "Kantin İşletmecisi",
            body = "Maliyetler uçtu müdür bey, ya zam yapayım ya da ucuz tek kullanımlık kaplara döneyim.",
            tier = NotificationTier.MajorModalAutoPause,
            targetFloor = 0,
            remainingDays = 1,
            choices = new[]
            {
                new DeskChoice { label = "Zamı Onayla (Temiz Ambalaj)", outcomeText = "Atık artmadı ama kantin boykotu konuşuluyor.", budgetDelta = 40, moraleDelta = -7f, tensionDelta = 7f, socialPostText = "Tost yine zamlandı, yarın herkes evden börek getiriyor!" },
                new DeskChoice { label = "Kira İndirimi Yap (-60 TL)", outcomeText = "Öğrenci mutlu, çevre korundu.", budgetDelta = -60, moraleDelta = 5f, awarenessDelta = 3f },
                new DeskChoice { label = "Ucuz Plastiğe İzin Ver", outcomeText = "Kasa rahatladı ama plastik atık artacak!", budgetDelta = 70, scoreDelta = -12, awarenessDelta = -5f, tensionDelta = 4f }
            },
            timeoutText = "Kantinci kafasına göre zam yaptı.",
            timeoutMoraleDelta = -6f,
            timeoutTensionDelta = 6f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_cheap_hauler",
            title = "Ucuz Taşeron Teklifi",
            senderName = "Dış Firma",
            body = "Ayrıştırmayla uğraşmayın, hepsini tek kamyona atıp götürelim; size 140 TL de bırakalım!",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 0,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Kabul Et (+140 TL Kolpa!)", outcomeText = "Kasa doldu ama duyulursa ağır skandal!", budgetDelta = 140, scoreDelta = -18, isGreenwashing = true, scandalRisk = 0.60f, socialPostText = "Okulun mavi ve sarı çöplerini aynı kamyona bastılar, şaka mı bu?" },
                new DeskChoice { label = "Reddet (+8 İG)", outcomeText = "İlke bozulmadı, idari güven arttı.", adminPowerDelta = 8f, scoreDelta = 10 }
            },
            timeoutText = "Firma teklifini geri çekti.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 0f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_chemistry_glass",
            title = "Kimya Laboratuvarında Cam Kırıldı",
            senderName = "Kimya Öğretmeni",
            body = "9-C deneyde 4 deney tüpü kırdı, güvenli cam atık kutusu ve temizlik desteği lazım.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 1,
            remainingDays = 1,
            choices = new[]
            {
                new DeskChoice { label = "Özel Ekipman Al (-50 TL)", outcomeText = "Güvenle temizlendi, akademik not korundu.", budgetDelta = -50, academicDelta = 4f, scoreDelta = 10 },
                new DeskChoice { label = "Kendiniz Süpürün De", outcomeText = "Hoca küplere bindi, ders aksadı!", academicDelta = -5f, tensionDelta = 8f, moraleDelta = -3f }
            },
            timeoutText = "Laboratuvar yarım gün kilitli kaldı.",
            timeoutMoraleDelta = -4f,
            timeoutTensionDelta = 6f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_forced_cleanup",
            title = "Zorunlu 'Sosyal Sorumluluk' Önerisi",
            senderName = "Müdür Yardımcısı",
            body = "Hademelere yetişmiyor; geç kalan sınıfa ceza olarak koridor temizletelim mi?",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 2,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Uygula (+15 P, Kolpa Riski!)", outcomeText = "Koridorlar hızla temizlendi ama veliler kızabilir.", scoreDelta = 15, moraleDelta = -9f, tensionDelta = 10f, isGreenwashing = true, scandalRisk = 0.45f, socialPostText = "Derste geç kalanları süpürgeyle koridora saldılar, veliler CİMER'e yazıyor!" },
                new DeskChoice { label = "Gönüllü Kulübe Bırak (+4 Bilinç)", outcomeText = "Öğrenciler gönülden sahiplendi.", awarenessDelta = 4f, moraleDelta = 3f }
            },
            timeoutText = "Konu öğretmenler odasında kapandı.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 0f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_battery_campaign",
            title = "Atık Pil Yarışması",
            senderName = "Selin Hoca",
            body = "Belediye en çok pil toplayan okula destek veriyor. Katılalım mı?",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 2,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Kampanya Başlat (-40 TL)", outcomeText = "Harika katılım! +110 TL teşvik + bilinç.", budgetDelta = 70, awarenessDelta = 7f, scoreDelta = 18, socialPostText = "Evden poşet poşet bitmiş pil getirdik, kesin 1. oluruz!" },
                new DeskChoice { label = "Pas Geç", outcomeText = "Fırsat kaçtı.", moraleDelta = -2f }
            },
            timeoutText = "Yarışma başvurusu kapandı.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 0f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_robot_club_grant",
            title = "FRC 7444 Sponsorluk Görüşmesi",
            senderName = "Murat Hoca",
            body = "Sanayiden bir mezun robot atölyesine destek olmak istiyor, küçük bir sunum hazırlayalım.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 3,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "İdari Güç Harca (-8 İG)", outcomeText = "Sponsor ikna oldu! +180 TL ve prestij.", adminPowerDelta = -8f, budgetDelta = 180, scoreDelta = 15, socialPostText = "Bizim robotik ekibi yine sağlam sponsor bağladı!" },
                new DeskChoice { label = "Sonraya Bırak", outcomeText = "Mezun başka okula döndü.", moraleDelta = -2f }
            },
            timeoutText = "Sponsorluk fırsatı kaçtı.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 2f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_paper_mountain",
            title = "Sınav Öncesi Fotokopi Patlaması",
            senderName = "12. Sınıflar",
            body = "Zümreler yüzlerce sayfa deneme bastı; 3. kattaki kutular taşmak üzere.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 3,
            remainingDays = 1,
            choices = new[]
            {
                new DeskChoice { label = "Çift Taraflı Baskı Kuralı (-6 İG)", outcomeText = "Kağıt tasarrufu başladı, akademik düzen yüksek.", adminPowerDelta = -6f, awarenessDelta = 5f, scoreDelta = 12 },
                new DeskChoice { label = "Serbest Bırak", outcomeText = "Öğrenciler memnun ama kağıt atığı arttı.", moraleDelta = 3f, scoreDelta = -8 }
            },
            timeoutText = "3. kat koridoru fotokopi doldu.",
            timeoutMoraleDelta = -2f,
            timeoutTensionDelta = 6f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_pta_tea",
            title = "Okul Aile Birliği Çay Günü",
            senderName = "Veli Başkanı",
            body = "Geliri okul için kullanılacak ama veliler plastik bardak kullanmak istiyor.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 0,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Cam/Karton Şartı Koy (-30 TL)", outcomeText = "Örnek davranış, +110 TL net bağış!", budgetDelta = 80, awarenessDelta = 5f, moraleDelta = 4f },
                new DeskChoice { label = "Karışma (+140 TL)", outcomeText = "İyi bağış ama çevre puanı düştü.", budgetDelta = 140, scoreDelta = -10, tensionDelta = 3f }
            },
            timeoutText = "Çay günü plansız geçti.",
            timeoutMoraleDelta = -2f,
            timeoutTensionDelta = 2f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_janitor_coffee",
            title = "Hademeler Odası Çay Makinesi Bozuldu",
            senderName = "Ahmet Abi",
            body = "Sabahları bir bardak çayımız vardı, o da yandı. Yenisini alsak ekip uçar!",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 0,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Yenisini Al (-45 TL)", outcomeText = "Ekibin yüzü güldü! Gerilim düştü.", budgetDelta = -45, moraleDelta = 7f, tensionDelta = -8f },
                new DeskChoice { label = "Bütçe Yok De", outcomeText = "Çalışanların hevesi kaçtı.", moraleDelta = -5f, tensionDelta = 7f }
            },
            timeoutText = "Hademeler surat asıyor.",
            timeoutMoraleDelta = -4f,
            timeoutTensionDelta = 6f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_music_contest",
            title = "Teneffüs Çalma Listesi Yarışı",
            senderName = "Öğrenci Konseyi",
            body = "En temiz sınıf haftanın teneffüs müziklerini seçsin mi?",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = 1,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Harika Fikir! (+8 Bilinç)", outcomeText = "Okulda tatlı bir rekabet başladı!", awarenessDelta = 8f, moraleDelta = 7f, tensionDelta = -6f, socialPostText = "Temiz sınıf olana DJ'lik hakkı gelmiş, herkes çöp topluyor!" },
                new DeskChoice { label = "Gürültü Olur, İptal", outcomeText = "Sıradan devam.", moraleDelta = -3f }
            },
            timeoutText = "Öneri unutuldu.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 0f
        });

        eventTemplates.Add(new ActiveDeskNotification
        {
            id = "ev_district_rumor",
            title = "Müfettişle İlgili Yeni Kulis",
            senderName = "İlçe Eğitim'den Tanıdık",
            body = "İstersen küçük bir ziyaret/dosya incelemesiyle yıl sonu müfettişinin bir huyunu erken öğrenebilirsin.",
            tier = NotificationTier.DeskBadgeTimed,
            targetFloor = -1,
            remainingDays = 2,
            choices = new[]
            {
                new DeskChoice { label = "Kulis Araştırması (-10 İG)", outcomeText = "Dosya aralandı! Sağdaki Müfettiş sekmesine bak.", adminPowerDelta = -10f, scoreDelta = 5 },
                new DeskChoice { label = "Gerek Yok, Kendi Bildiğimiz", outcomeText = "Sürprize hazır ol.", moraleDelta = 1f }
            },
            timeoutText = "Kulis bilgisi soğudu.",
            timeoutMoraleDelta = 0f,
            timeoutTensionDelta = 0f
        });
    }
}
