#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ZeroWasteDataGenerator
{
    private const string RootFolder = "Assets/ScriptableObjects";
    private const string ResourcesFolder = "Assets/Resources";

    [MenuItem("Sifir Atik/Varsayilan ScriptableObject Veritabanini Olustur")]
    public static void GenerateDefaultDatabase()
    {
        EnsureFolder("Assets", "ScriptableObjects");
        EnsureFolder(RootFolder, "Traits");
        EnsureFolder(RootFolder, "StatusEffects");
        EnsureFolder(RootFolder, "Events");
        EnsureFolder(RootFolder, "ProgressionNodes");
        EnsureFolder(RootFolder, "Difficulties");
        EnsureFolder("Assets", "Resources");

        // 1. Örnek Trait'ler (Katmanlı: Hademe, Öğretmen, Öğrenci, Müfettiş)
        var tMeticulous = CreateOrLoad<TraitDefinitionSO>($"{RootFolder}/Traits/Trait_TitizObsesif.asset", t =>
        {
            t.traitId = "janitor_meticulous";
            t.displayName = "Titiz Obsesif";
            t.description = "Yanlış kutuya çöp atmaz ve kontaminasyonu önler, ama yavaş yürür.";
            t.targetLayer = TraitTargetLayer.Janitor;
            t.polarity = TraitPolarity.TradeOff;
            t.moveSpeedMultiplier = 0.72f;
            t.contaminationChanceOffset = -0.5f;
        });

        var tWorkshopPro = CreateOrLoad<TraitDefinitionSO>($"{RootFolder}/Traits/Trait_AtolyeKalfasi.asset", t =>
        {
            t.traitId = "janitor_workshop_pro";
            t.displayName = "Atölye Kalfası";
            t.description = "Arızaları çok hızlı tamir eder; yer süpürmekten nefret eder.";
            t.targetLayer = TraitTargetLayer.Janitor;
            t.polarity = TraitPolarity.TradeOff;
            t.repairSpeedMultiplier = 1.85f;
            t.prefersWorkshops = true;
            t.hatesSweeping = true;
        });

        var tStrictTeacher = CreateOrLoad<TraitDefinitionSO>($"{RootFolder}/Traits/Trait_DisiplinDelisi.asset", t =>
        {
            t.traitId = "teacher_strict";
            t.displayName = "Disiplin Delisi";
            t.description = "Bulunduğu katta atık üretimi düşer, ama öğrenci morali yavaşça aşınır.";
            t.targetLayer = TraitTargetLayer.Teacher;
            t.polarity = TraitPolarity.TradeOff;
            t.wasteRateMultiplier = 0.72f;
            t.moraleAuraPerHour = -0.6f;
        });

        var tEcoAwareStudent = CreateOrLoad<TraitDefinitionSO>($"{RootFolder}/Traits/Trait_BilincliOgrenci.asset", t =>
        {
            t.traitId = "student_eco_aware";
            t.displayName = "Çevre Bilinçli";
            t.description = "Çevresindeki öğrencilere olumlu örnek olur; temiz katlarda sonradan kazanılır.";
            t.targetLayer = TraitTargetLayer.Student;
            t.polarity = TraitPolarity.Positive;
            t.isDynamicAcquirable = true;
            t.awarenessAuraPerHour = 0.35f;
        });

        var tInspectorRobotSkeptic = CreateOrLoad<TraitDefinitionSO>($"{RootFolder}/Traits/Trait_MufettisRobotSuphecisi.asset", t =>
        {
            t.traitId = "inspector_robot_skeptic";
            t.displayName = "Robot Şüphecisi";
            t.description = "Yıl sonunda tam otomasyondan ziyade öğrenci bilinci ve insan katılımına ekstra puan verir.";
            t.targetLayer = TraitTargetLayer.Inspector;
            t.polarity = TraitPolarity.TradeOff;
            t.inspectorScoreWeightBonus = 20f;
            t.inspectorCategoryTag = "EcoCulture";
        });

        // 2. Örnek Okul Ruhları (Status Effects)
        var sMunicipalityGrant = CreateOrLoad<StatusEffectSO>($"{RootFolder}/StatusEffects/Status_BelediyeHibesi.asset", s =>
        {
            s.effectId = "status_municipality_grant";
            s.displayName = "Belediye Hibesi";
            s.description = "Pilot okul statüsü sayesinde başlangıç bütçesi ve günlük destek yüksektir.";
            s.isNegative = false;
            s.startingBudgetBonus = 220;
            s.dailyBudgetDelta = 40;
        });

        var sChronicWaste = CreateOrLoad<StatusEffectSO>($"{RootFolder}/StatusEffects/Status_KronikIsraf.asset", s =>
        {
            s.effectId = "status_chronic_waste";
            s.displayName = "Kronik İsraf";
            s.description = "Eski alışkanlıklar yüzünden öğrenciler normalden daha fazla çöp üretir.";
            s.isNegative = true;
            s.isPermanentUntilCleared = true;
            s.wasteRateMultiplier = 1.35f;
            s.tensionDriftPerDay = 2.5f;
        });

        // 3. Zorluk Ön Ayarları
        var dEasy = CreateOrLoad<DifficultyPresetSO>($"{RootFolder}/Difficulties/Diff_Kolay.asset", d =>
        {
            d.presetId = "easy";
            d.displayName = "Pilot Proje Lisesi (Kolay)";
            d.description = "Dolgun kasa ve belediye desteğiyle rahat başlangıç.";
            d.startingBudget = 420;
            d.startingAdminPower = 35;
            d.startingMorale = 85f;
            d.startingAcademic = 88f;
            d.startingAwareness = 60f;
            d.startingStatusEffects = new[] { sMunicipalityGrant };
        });

        var dNormal = CreateOrLoad<DifficultyPresetSO>($"{RootFolder}/Difficulties/Diff_Normal.asset", d =>
        {
            d.presetId = "normal";
            d.displayName = "Standart Devlet Okulu (Normal)";
            d.description = "Dengeli bütçe ve klasik okul dinamikleri.";
            d.startingBudget = 300;
            d.startingAdminPower = 25;
            d.startingMorale = 78f;
            d.startingAcademic = 84f;
            d.startingAwareness = 50f;
            d.startingStatusEffects = new StatusEffectSO[0];
        });

        var dHard = CreateOrLoad<DifficultyPresetSO>($"{RootFolder}/Difficulties/Diff_Zor.asset", d =>
        {
            d.presetId = "hard";
            d.displayName = "Krizdeki Kampüs (Zor)";
            d.description = "Kıt bütçe ve temizlenmesi gereken Kronik İsraf ruhu ile zorlu yıl.";
            d.startingBudget = 200;
            d.startingAdminPower = 15;
            d.startingMorale = 66f;
            d.startingAcademic = 76f;
            d.startingAwareness = 38f;
            d.startingStatusEffects = new[] { sChronicWaste };
        });

        // 4. Örnek İlerleme Ağacı Düğümleri (PoE Merkez -> HOI4 Kilitli Dış Halka)
        var nCore = CreateOrLoad<ProgressionNodeSO>($"{RootFolder}/ProgressionNodes/Node_M1_KampusDuzeni.asset", n =>
        {
            n.nodeId = "core_campus_order";
            n.displayName = "Kampüs Düzeni";
            n.branchTag = "Core";
            n.graphPosition = Vector2.zero;
            n.isCenterCoreNode = true;
            n.costTL = 0;
            n.costAdminPower = 10;
            n.costProgressPoints = 1;
            n.researchDays = 1f;
            n.removedStatusEffectIds = new[] { "status_chronic_waste" };
            n.effectSummary = "Takvim hazırlık sinyalleri netleşir ve başlangıç dağınıklığını giderir.";
        });

        var nRoboticsKeystone = CreateOrLoad<ProgressionNodeSO>($"{RootFolder}/ProgressionNodes/Node_R3_InsansizKoridorlar.asset", n =>
        {
            n.nodeId = "robotics_unmanned_halls";
            n.displayName = "İnsansız Koridorlar";
            n.branchTag = "Robotics";
            n.graphPosition = new Vector2(260f, 120f);
            n.isOuterKeystone = true;
            n.prerequisiteNodeIds = new[] { "core_campus_order" };
            n.mutuallyExclusiveNodeIds = new[] { "staff_veteran_team" };
            n.requiredResearchedPartIds = new[] { "part_optic_sorter" };
            n.costTL = 550;
            n.costAdminPower = 35;
            n.costProgressPoints = 3;
            n.researchDays = 4f;
            n.effectSummary = "Robot filosu dolu kutuları taşır, maaş gideri büyük ölçüde düşer.";
            n.tradeOffSummary = "Yeni hademe alımı kapanır ve öğrenci morali tavanı düşer.";
        });

        // 5. Örnek Olay Kartları (Müdür Masası)
        var eClassRep = CreateOrLoad<SchoolEventSO>($"{RootFolder}/Events/Event_11B_TemizSinif.asset", e =>
        {
            e.eventId = "event_11b_clean_class";
            e.title = "11-B Sınıf Temsilcisi Kapıda";
            e.senderName = "11-B Temsilcisi";
            e.bodyText = "Koridorumuza mavi kağıt kutusu koyarsanız nöbetçileri biz ayarlayacağız.";
            e.tier = NotificationTier.DeskBadgeTimed;
            e.sourceType = EventSourceType.StudentCouncil;
            e.targetFloorIndex = 2;
            e.expiryGameDays = 2;
            e.choices = new[]
            {
                new EventChoiceData
                {
                    choiceLabel = "Söz Ver (-50 TL)",
                    outcomeSummary = "Öğrenciler sevindi, bilinç yükseldi.",
                    budgetDelta = -50,
                    moraleDelta = 6f,
                    awarenessDelta = 5f,
                    spawnSocialPostText = "@okul_itiraf: 11-B'ye sonunda mavi kutu geliyor, diğer sınıflar kıskandı!"
                },
                new EventChoiceData
                {
                    choiceLabel = "Şu An Bütçe Yok",
                    outcomeSummary = "Temsilci hayal kırıklığıyla ayrıldı.",
                    moraleDelta = -4f,
                    tensionDelta = 4f
                }
            };
        });

        var eBoilerGreenwash = CreateOrLoad<SchoolEventSO>($"{RootFolder}/Events/Event_KazanDairesi_Kolpa.asset", e =>
        {
            e.eventId = "event_boiler_greenwash";
            e.title = "İlçe Ziyareti Öncesi Taşan Çöpler";
            e.senderName = "Müdür Yardımcısı";
            e.bodyText = "10 dakika sonra konuklar geliyor; yemekhane arkası doldu. Ne yapalım?";
            e.tier = NotificationTier.MajorModalAutoPause;
            e.sourceType = EventSourceType.VicePrincipal;
            e.targetFloorIndex = 0;
            e.expiryGameDays = 1;
            e.choices = new[]
            {
                new EventChoiceData
                {
                    choiceLabel = "Acil Mesai Çağır (-120 TL)",
                    outcomeSummary = "Temiz ve dürüst çözüm ama kasa yandı.",
                    budgetDelta = -120,
                    scoreDelta = 15,
                    moraleDelta = 2f
                },
                new EventChoiceData
                {
                    choiceLabel = "Kazan Dairesine Tık (Riskli!)",
                    outcomeSummary = "Şimdilik görünmüyor ama biri fotoğrafını çekerse skandal olur.",
                    scoreDelta = 10,
                    tensionDelta = 8f,
                    isGreenwashingChoice = true,
                    scandalRiskChance = 0.45f,
                    spawnSocialPostText = "@okul_itiraf: Kazan dairesi kapısı yine kilitlenmiş, koku 1. kata vuruyor..."
                }
            };
        });

        // 6. Resources/GameDatabase.asset oluştur / güncelle
        string dbPath = $"{ResourcesFolder}/GameDatabase.asset";
        var db = CreateOrLoad<GameDatabaseSO>(dbPath, _ => { });
        db.traits.Clear();
        db.traits.AddRange(new[] { tMeticulous, tWorkshopPro, tStrictTeacher, tEcoAwareStudent, tInspectorRobotSkeptic });

        db.statusEffects.Clear();
        db.statusEffects.AddRange(new[] { sMunicipalityGrant, sChronicWaste });

        db.difficulties.Clear();
        db.difficulties.AddRange(new[] { dEasy, dNormal, dHard });

        db.progressionNodes.Clear();
        db.progressionNodes.AddRange(new[] { nCore, nRoboticsKeystone });

        db.events.Clear();
        db.events.AddRange(new[] { eClassRep, eBoilerGreenwash });

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Sıfır Atık] Varsayılan ScriptableObject veritabanı oluşturuldu: Assets/Resources/GameDatabase.asset");
    }

    static void EnsureFolder(string parent, string child)
    {
        string full = Path.Combine(parent, child).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    static T CreateOrLoad<T>(string assetPath, System.Action<T> init) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (existing != null)
            return existing;

        T asset = ScriptableObject.CreateInstance<T>();
        init?.Invoke(asset);
        AssetDatabase.CreateAsset(asset, assetPath);
        EditorUtility.SetDirty(asset);
        return asset;
    }
}
#endif
