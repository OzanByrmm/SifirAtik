using System.IO;
using SifirAtik.Contracts;
using UnityEditor;
using UnityEngine;

namespace SifirAtik.EditorTools
{
    /// <summary>Takvim, hava, kulüp, robot parçası ve paylaşım dosyalarının ilk hâlini üretir. Var olan dosyaya dokunmaz: elle yapılan ayar kaybolmaz.</summary>
    public static class DefinitionBuilder
    {
        const string Root = "Assets/SifirAtik/Resources/Tanimlar";
        static T Make<T>(string dir, string id, string title, int order, System.Action<T> set) where T : DefinitionSO
        {
            string d = Root + "/" + dir, path = $"{d}/{id}.asset"; Directory.CreateDirectory(d); var o = AssetDatabase.LoadAssetAtPath<T>(path); if (o) return o;
            o = ScriptableObject.CreateInstance<T>(); o.id = id; o.title = title; o.order = order; set(o); AssetDatabase.CreateAsset(o, path); return o;
        }

        [MenuItem("Sıfır Atık/Eksik tanım dosyalarını oluştur")]
        public static void Build()
        {
            Directory.CreateDirectory(Root); Hazards(); Days(); Parts(); Clubs(); Posts(); Scenarios(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("Tanım dosyaları hazır.");
        }

        /// <summary>Senaryo görüntüleri aynı klasördeki .json kayıtlarıdır; oyunun kendi kayıt biçimini kullanır.</summary>
        static void Scenarios()
        {
            int n = 0; void S(string id, string title, string text)
            {
                n++; var snap = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Root}/Senaryolar/{id}_kayit.json"); if (!snap) { Debug.LogWarning($"Senaryo kaydı yok: {id}"); return; }
                Make<ScenarioSO>("Senaryolar", id, title, n, x => { x.description = text; x.snapshot = snap; });
            }
            S("juri_turu", "Jüri turu", "Kasım ortası: oturmuş bir okul, her sistem açık"); S("kis_sinavi", "Kış sınavı", "Ocak: sınav haftası, yarısı açılmış araştırma ağacı"); S("robot_filosu", "Robot filosu", "Nisan: robotlar, uzun araştırma yolu"); S("yil_sonu", "Yıl sonu", "Haziranın son günleri: karne ve yıl raporu");
        }

        static void Hazards()
        {
            int n = 0; // ağırlıklar: Eylül ... Haziran
            void H(string id, string title, Hava sky, int d0, int d1, int cool, bool severe, params float[] w) => Make<HazardSO>("Hava", id, title, n++, h => { h.skyId = (int)sky; h.monthWeight = w; h.durationMinutes = new Vector2Int(d0, d1); h.cooldownDays = cool; h.severe = severe; });
            H("yagmur", "Yağmur", Hava.Yagmur, 120, 260, 2, false, 14, 20, 22, 14, 8, 10, 20, 24, 16, 6); H("ciseleme", "Çiseleme", Hava.Ciseleme, 120, 300, 1, false, 14, 18, 18, 10, 6, 8, 16, 18, 14, 6); H("sis", "Sis", Hava.Sis, 150, 260, 3, false, 4, 14, 20, 14, 12, 12, 8, 4, 2, 0); H("ruzgar", "Rüzgâr", Hava.Ruzgar, 150, 320, 2, false, 14, 16, 14, 10, 8, 12, 18, 14, 10, 10);
            H("sicak", "Sıcak dalgası", Hava.SicakDalga, 260, 420, 4, false, 22, 2, 0, 0, 0, 0, 0, 3, 16, 46); H("kar", "Kar", Hava.Kar, 180, 420, 2, false, 0, 0, 3, 26, 34, 30, 6, 0, 0, 0); H("don", "Don", Hava.Don, 160, 280, 2, false, 0, 0, 6, 20, 26, 20, 5, 0, 0, 0);
            H("firtina", "Fırtına", Hava.Firtina, 110, 190, 14, true, 4, 6, 6, 0, 0, 0, 5, 6, 5, 5); H("tipi", "Tipi", Hava.Tipi, 110, 200, 14, true, 0, 0, 0, 5, 9, 8, 0, 0, 0, 0); H("sel", "Sel", Hava.Sel, 90, 150, 30, true, 1, 2, 3, 0, 0, 0, 3, 4, 3, 1); H("siddetli_don", "Şiddetli don", Hava.SiddetliDon, 180, 300, 20, true, 0, 0, 0, 3, 6, 5, 0, 0, 0, 0);
            Make<HazardSO>("Hava", "deprem", "Deprem", 99, h => { h.hidden = true; h.durationMinutes = new Vector2Int(1, 1); h.cooldownDays = 100; });
        }

        static void Days()
        {
            void D(int day, string id, string title, string text, float waste = 1, int money = 0, int ev = -1, bool off = false, int len = 1, int notice = 2, ActionKind locks = ActionKind.None, bool final = false, int date = 0) =>
                Make<CalendarEventSO>("Takvim", id, title, day, e => { e.day = day; e.description = text; e.waste = waste; e.money = money; e.eventId = ev; e.holiday = off; e.length = len; e.noticeDays = notice; e.locks = locks; e.irreversible = final; e.monthDay = date; });
            const ActionKind Org = ActionKind.Organize, Exam = ActionKind.Organize | ActionKind.Travel;
            D(9, "kantin_sozlesme", "Kantin sözleşmesi", "Kantin sözleşmesi bugün yenileniyor.", ev: Game.EvKantinKarar, final: true); D(14, "kermes", "Kermes", "Kermes günü! Çok çöp çıkacak ama okula para girecek.", 1.6f, 1500); D(17, "veli_gunu", "Veli günü", "Veliler bugün okulda.", 1.15f, ev: Game.EvVeliGunu);
            D(20, "cumhuriyet", "Cumhuriyet Bayramı", "29 Ekim Cumhuriyet Bayramı kutlu olsun! Bugün okul tatil.", off: true, date: 29); D(24, "ataturk", "Atatürk'ü Anma", "10 Kasım: 09.05'te bütün okul saygı duruşunda.", .85f, locks: Org); D(28, "ogretmenler", "Öğretmenler Günü", "Öğretmenler Günü: çiçekler, paketler ve pasta kutuları.", 1.25f, date: 24);
            D(33, "mufettis", "Müfettiş ziyareti", "Bakanlık müfettişi bugün geliyor.", ev: Game.EvMufettis, notice: 4); D(35, "yerli_mali", "Yerli Malı Haftası", "Yerli Malı Haftası: herkes evden yiyecek getirdi, organik atık artacak.", 1.3f); D(41, "yilbasi", "Yılbaşı", "Yeni yıl tatili. Mutlu yıllar!", off: true);
            D(44, "sinav_1", "Sınav haftası", "Sınav haftası: koridorlar sessiz, dolaplar kâğıt dolu.", .85f, ev: Game.EvSinav, len: 2, locks: Exam, notice: 3); D(48, "karne", "Karne günü", "Karneler dağıtılıyor, birinci dönem bitiyor.", 1.2f); D(49, "yariyil", "Yarıyıl tatili", "Yarıyıl tatili: okul boş, büyük temizlik için iyi zaman.", off: true, len: 3, notice: 3);
            D(56, "sozlesme", "Atık alım sözleşmesi", "Belediye ile alım sözleşmesi bugün konuşulacak.", ev: Game.EvSozlesme, final: true); D(61, "konferans", "Sıfır Atık konferansı", "İlçenin okulları bugün konferans salonunda.", 1.25f, ev: Game.EvKonferans); D(66, "canakkale", "Çanakkale Anması", "18 Mart: Çanakkale şehitleri anılıyor.", .9f, locks: Org, date: 18);
            D(73, "robot_yarismasi", "Robot Yarışması", "Robot Yarışması günü! Takımlar hazırlanıyor.", ev: Game.EvYarisma, notice: 3); D(77, "bahar_senligi", "Bahar şenliği", "Bahar şenliği! Bahçe kalabalık olacak.", 1.5f, 1200); D(78, "cocuk_bayrami", "23 Nisan", "23 Nisan Ulusal Egemenlik ve Çocuk Bayramı kutlu olsun! Bugün okul tatil.", off: true, date: 23); D(81, "isci_bayrami", "1 Mayıs", "1 Mayıs Emek ve Dayanışma Günü: Hüseyin ile Ali dayı da dinleniyor.", off: true);
            D(84, "sinav_2", "Sınav haftası", "İkinci dönem sınavları başladı.", .85f, ev: Game.EvSinav, len: 2, locks: Exam, notice: 3); D(87, "genclik", "19 Mayıs", "19 Mayıs Atatürk'ü Anma, Gençlik ve Spor Bayramı kutlu olsun! Bugün okul tatil.", off: true); D(92, "cevre_gunu", "Dünya Çevre Günü", "Dünya Çevre Günü: bugün bütün eğitimler yarı fiyatına.", date: 5); D(96, "mufettis_2", "Yıl sonu denetimi", "Müfettiş yıl sonu raporu için geliyor.", ev: Game.EvMufettis, notice: 4); D(99, "mezuniyet", "Mezuniyet", "Mezuniyet töreni! Yılın en kalabalık günü.", 1.7f, 2000); D(100, "kapanis", "Yıl sonu", "Son karneler, son zil. Okul yılı bu akşam bitiyor.", 1.2f, notice: 0);
        }

        static void Parts()
        {
            void P(RobotSlot s, int i, string title, string text, int cost, int cap = 0, float speed = 1, float energy = 1, float wear = 1, float sort = 0, int tech = -1) =>
                Make<RobotPartSO>("RobotParcalari", $"{s.ToString().ToLowerInvariant()}_{i}", title, (int)s * 10 + i, p => { p.slot = s; p.description = text; p.cost = cost; p.capacity = cap; p.speed = speed; p.energy = energy; p.wear = wear; p.sort = sort; p.tech = tech; });
            P(RobotSlot.Sasi, 0, "Hafif", "Hızlı ama az taşır, çabuk yıpranır", -1000, 20, 1.25f, 1, 1.25f); P(RobotSlot.Sasi, 1, "Standart", "Dengeli", 0, 30); P(RobotSlot.Sasi, 2, "Ağır", "Yavaş ama çok taşır, sağlamdır", 2000, 55, .8f, 1, .75f);
            P(RobotSlot.Agiz, 0, "Fırça", "Çöpü tek tek toplar", 0); P(RobotSlot.Agiz, 1, "Geniş fırça", "Yanındaki çöpleri de alır", 1500, 0, .92f, 1, 1.1f); P(RobotSlot.Agiz, 2, "Kıskaç", "Dolu kutuları 3 kat hızlı boşaltır", 1000, 0, 1, 1, 1.15f, 0, Tech.RobotKol);
            P(RobotSlot.Batarya, 0, "Küçük", "Ucuz, sık şarj olur", -500, 0, 1, .65f); P(RobotSlot.Batarya, 1, "Standart", "Dengeli", 0); P(RobotSlot.Batarya, 2, "Büyük", "Uzun gider, biraz ağırdır", 1200, 0, .93f, 1.8f);
            P(RobotSlot.Sensor, 0, "Basit", "Çizgi izler, tür ayırmaz", 0); P(RobotSlot.Sensor, 1, "Renk kamerası", "Topladığını hatasız ayırır", 1300, 0, 1, .95f, 1, .3f, Tech.Goruntu); P(RobotSlot.Sensor, 2, "LIDAR", "Yolunu görür: %15 hızlı, az yıpranır", 2200, 0, 1.15f, .9f, .7f, 0, Tech.Goruntu);
        }

        static void Clubs()
        {
            int n = 0; ClubSO C(string id, string title, string text, string icon, string color, int members, ClubPerk perk, float power, string perkText, string zone, params ClubGoalSO[] goals)
            { ColorUtility.TryParseHtmlString("#" + color, out var col); return Make<ClubSO>("Kulupler", id, title, n++, c => { c.description = text; c.icon = icon; c.color = col; c.startMembers = members; c.perk = perk; c.perkPower = power; c.perkText = perkText; c.zoneName = zone; c.goals.AddRange(goals); }); }
            int k = 0; ClubGoalSO G(string id, string title, string text, int open, int due, int res, int cost, float chance, EffectSet ok, EffectSet bad, int rank = 0, bool travel = false, bool robot = false) =>
                Make<ClubGoalSO>("Hedefler", id, title, k++, g => { g.description = text; g.openDay = open; g.dueDay = due; g.resultDay = res; g.cost = cost; g.baseChance = chance; g.minRank = rank; g.travel = travel; g.needsRobot = robot; g.success = ok; g.failure = bad; });
            EffectSet E(string text, int money = 0, int rep = 0, float moral = 0, int xp = 0, float waste = 1, float research = 1, int days = 1) => new() { text = text, money = money, reputation = rep, morale = moral, xp = xp, waste = waste, research = research, days = days };

            var izci = C("izcilik", "İzcilik Kulübü", "Arazi temizliği, kamp ve zor günlerde ilk koşan ekip.", "l -9 -7 0 9 9 -7 -9 -7;l -3 -7 0 0 3 -7", "4E8B3E", 16, ClubPerk.BahceTemizligi, 9, "Her gün bahçeden çöp toplar", "Ön Bahçe",
                G("izci_guz", "Güz kampı", "İki günlük kamp ve orman temizliği.", 5, 9, 12, 900, .75f, E("Ormandan 40 kilo çöple döndüler.", rep: 4, moral: 5, xp: 18, waste: 1.1f), E("Yağmur kampı erken bitirdi.", moral: -1, xp: 6), travel: true), G("izci_kis", "Kış kampı", "Yarıyıl tatilinde kar kampı.", 43, 47, 51, 1500, .65f, E("Karda iz sürdüler, iz bırakmadılar.", rep: 6, moral: 7, xp: 24), E("Tipi yolu kapattı, kamp okulda yapıldı.", xp: 8), 1, true), G("izci_sahil", "Sahil temizliği", "İlçenin sahilini bir günde temizlemek.", 74, 79, 82, 1100, .7f, E("Sahil haberlere çıktı.", 1500, 8, 6, 26), E("Rüzgâr topladıklarını geri getirdi.", moral: -1, xp: 8), 0, true));
            var cevre = C("cevre", "Çevre ve Sıfır Atık Kulübü", "Kutuların başında bekleyen, soran, anlatan ekip.", "p 0 9 7 2 5 -6 0 -9 -5 -6 -7 2;l 0 -9 0 5", "2E7D4F", 18, ClubPerk.Aliskanlik, .004f, "Alışkanlık her gün biraz artar", "Giriş Holü",
                G("cevre_proje", "TÜBİTAK 4006 bilim fuarı", "Atıktan yapılan on proje.", 26, 31, 39, 1400, .6f, E("Kompost standı fuarın en kalabalık köşesiydi.", 2000, 7, 4, 24), E("Jüri fikri beğendi, sunumu beğenmedi.", xp: 9)), G("cevre_okul", "Eko-Okul başvurusu", "Bir yıllık veriyle bayrak başvurusu.", 67, 72, 90, 1200, .5f, E("Eko-Okul bayrağı göndere çekildi.", 3000, 12, 6, 34), E("Eksik belge: seneye tekrar.", moral: -2, xp: 10), 1));
            var hava = C("havacilik", "Havacılık Kulübü", "Model uçak, drone ve gökyüzüne bakan herkes.", "l -10 -1 10 4;l 0 1.5 -4 -8;l 0 1.5 5 9;l -8 -.5 -10 4", "2F78C4", 12, ClubPerk.Moral, 1.5f, "Okulun moralini yükseltir", "Basket Sahası",
                G("hava_model", "Model uçak şenliği", "Bahçede uçuş günü.", 19, 23, 27, 800, .7f, E("On iki uçak kalktı, on biri indi.", rep: 3, moral: 5, xp: 16, waste: 1.1f), E("Uçaklar ağaçta kaldı.", xp: 6)), G("hava_teknofest", "TEKNOFEST ön eleme", "Geri dönüşüm malzemesinden insansız hava aracı.", 55, 60, 75, 2600, .4f, E("Finaldeyiz! Gövdesi pet şişeden.", 5000, 12, 7, 36), E("Teknik rapor puanı yetmedi.", moral: -2, xp: 12), 1));
            var frc = C("robotik", "Robotik ve FRC Kulübü", "4972 ve 7444: iki takım, tek atölye.", "l -7 -8 7 -8 7 3 -7 3 -7 -8;c -3 -2 1.6;c 3 -2 1.6;l 0 3 0 7;c 0 8.4 1.7", "7A55C7", 20, ClubPerk.Arastirma, .08f, "Araştırmalar hızlanır", "Robot Lab 4972",
                G("frc_bolge", "FRC bölgesel turnuvası", "Altı haftada robot, üç günde turnuva.", 46, 52, 64, 3500, .45f, E("Bölgesel ittifak galibi olduk!", 6000, 14, 8, 38, research: 1.15f, days: 5), E("Çeyrek finalde bir kablo çıktı.", rep: 2, xp: 16), 0, true, true), G("frc_ulusal", "FRC ulusal finali", "Türkiye'nin en iyi kırk takımı.", 68, 71, 83, 4500, .35f, E("Kupa vitrinde. Yanında el yapımı kaide.", 9000, 18, 12, 50, research: 1.25f, days: 7), E("Dünya şampiyonuna yenildik, sorun değil.", rep: 4, xp: 20), 1, true, true));
            var gezi = C("gezi", "Gezi Kulübü", "Müzeler, fabrikalar, millî parklar.", "o 0 3 6;c 0 3 2;l -4.5 -1 0 -10 4.5 -1", "D08A14", 14, ClubPerk.Moral, 1.5f, "Okulun moralini yükseltir", "Avlu",
                G("gezi_fabrika", "Geri dönüşüm fabrikası gezisi", "Kutudan çıkan şişe nereye gidiyor?", 11, 15, 18, 1000, .85f, E("Kaan artık kapağı ayrı atıyor.", rep: 2, moral: 6, xp: 15, waste: 1.12f, days: 2), E("Otobüs bozuldu, yarım gün yolda geçti.", moral: -2, xp: 5), 0, true), G("gezi_park", "Millî park rotası", "Çöpünü geri getiren gezi.", 82, 86, 90, 1800, .75f, E("Gidenden fazla çöple döndüler: yoldakileri de topladılar.", rep: 5, moral: 9, xp: 24, waste: 1.15f, days: 2), E("Rota kapalıydı, piknik yapıldı.", moral: 2, xp: 8, waste: 1.2f), 0, true));
            var tiyatro = C("tiyatro", "Tiyatro Kulübü", "Dekorları hurdadan, alkışı gerçek.", "o 0 2 7.5;c -2.8 4 1;c 2.8 4 1;a 0 1.5 4 200 340", "B23A5E", 15, ClubPerk.Itibar, .25f, "İtibar her gün biraz artar", "Konferans Salonu",
                G("tiyatro_oyun", "Kış oyunu", "Bir perdelik oyun: Son Pet Şişe.", 29, 34, 40, 1200, .7f, E("Son sahnede bütün salon ayaktaydı.", 1800, 6, 6, 20, 1.15f), E("Dekor ikinci perdede devrildi.", rep: 1, xp: 8, waste: 1.1f)), G("tiyatro_gala", "Bahar galası", "İlçe protokolü ön sırada.", 62, 69, 76, 2200, .5f, E("Belediye oyunu ilçe turnesine aldı.", 4000, 11, 7, 32, 1.2f), E("Elektrikler kesildi, oyun mumla bitti.", rep: 2, xp: 12, waste: 1.1f), 1));
            var spor = C("spor", "Spor Kulübü", "Basketbol, voleybol ve her teneffüs penaltı.", "o 0 0 9;l -9 0 9 0;l 0 -9 0 9;a -12 0 8 -45 45;a 12 0 8 135 225", "C4552D", 22, ClubPerk.Moral, 2, "Okulun moralini yükseltir", "Spor Salonu",
                G("spor_ilce", "İlçe basketbol kupası", "Dört maç, tek forma takımı.", 37, 42, 47, 1300, .5f, E("Kupa bizim! Tribünden tek çöp kalmadı.", 2000, 6, 9, 22, 1.12f), E("Bir sayıyla kaybettik.", moral: -2, xp: 9)), G("spor_sampiyona", "Bölge şampiyonası", "Deplasman, otobüs, bando.", 70, 75, 80, 2400, .42f, E("Bölge şampiyonuyuz!", 4000, 10, 11, 32, 1.15f), E("Yarı finalde elendik ama alkışlandık.", rep: 2, xp: 12), 1, true));
            var sanat = C("sanat", "Kültür ve Sanat Kulübü", "Resim, müzik ve atıktan heykeller.", "c -4 -3 5;l .8 -3 9 9;l 9 9 6 9.6;c -5.5 -1.5 1", "8C6BB1", 14, ClubPerk.RobotBakimi, .12f, "Atölyeyle çalışır, robot bakımı ucuzlar", "Resim Dersliği",
                G("sanat_sergi", "Atıktan sanat sergisi", "Girişte dev bir kapak mozaiği.", 53, 58, 63, 1000, .72f, E("Mozaik kalıcı olarak girişte.", 2200, 7, 5, 22), E("Yapıştırıcı tutmadı, mozaik yarım kaldı.", xp: 8)), G("sanat_festival", "İlçe gençlik festivali", "Hurda enstrümanlarla konser.", 86, 89, 94, 1700, .6f, E("Varil davulu bütün ilçe duydu.", 2800, 9, 8, 28, 1.12f), E("Ses sistemi bizi yarı yolda bıraktı.", moral: -1, xp: 10)));
            void Rival(ClubSO a, ClubSO b) { if (!a.rivals.Contains(b)) { a.rivals.Add(b); EditorUtility.SetDirty(a); } if (!b.rivals.Contains(a)) { b.rivals.Add(a); EditorUtility.SetDirty(b); } }
            Rival(hava, frc); Rival(tiyatro, spor); Rival(gezi, izci); if (cevre && sanat) { }
        }

        static void Posts()
        {
            int n = 0; void S(string trigger, string account, int cool, float rep, bool official, params string[] text) => Make<SocialPostSO>("Paylasimlar", $"{trigger}_{++n:00}", trigger, n, p => { p.trigger = trigger; p.account = account; p.cooldownDays = cool; p.reputation = rep; p.official = official; p.variants = text; });
            const string Bel = "İlçe Belediyesi", Okul = "BAKMTAL Öğrenci Meclisi";
            S("koku", "@elif.10b", 2, -.6f, false, "{yer} tarafında bir koku var, burnumuz dayanmıyor", "{yer} yine kokuyor. Kutuyu boşaltacak biri yok mu?"); S("koku", "@kaan_9a", 3, -.6f, false, "{yer} önünden nefesimi tutup geçiyorum, rekorum 14 saniye."); S("koku", Bel, 9, -1.5f, true, "Okul çevresinden koku şikâyeti aldık, {yer} için bilgi bekliyoruz.");
            S("kirli", "@burakk11", 2, -.5f, false, "{yer} çöpten görünmüyor. Kutu iki adım ötede arkadaşlar.", "{yer}: önce ayakkabım, sonra ümidim yapıştı."); S("kirli", Okul, 3, -.4f, false, "Bugün {yer} için gönüllü arıyoruz. Eldiven bizden."); S("temiz", "@zeynep.12c", 4, .6f, false, "Koridorlar parlıyor, yere oturup ders çalıştım", "Bugün yerde tek çöp görmedim. Ekran görüntüsü aldım."); S("temiz", Bel, 9, 1, true, "BAKMTAL temizlikte ilçemize örnek oluyor. Teşekkürler gençler.");
            S("mutlu", "@elif.10b", 5, .4f, false, "Bu okulda pazartesi bile güzel.", "Mezun olmak istemiyorum, bir yıl daha kalabilir miyim?"); S("mutsuz", "@kaan_9a", 4, -.5f, false, "Kimsenin yüzü gülmüyor bu aralar.", "Teneffüs beş dakika uzasa her şey düzelirdi bence."); S("itibar", Bel, 7, .5f, true, "Başka okullar BAKMTAL'ın atık merkezini görmek için sıraya girdi."); S("itibar", "@mezun.nilgun", 8, .5f, false, "Okulumun adını haberde gördüm, gözlerim doldu.");
            S("gunluk", "@burakk11", 3, 0, false, "Recep Usta tostu bugün konuşturdu.", "Ali dayı koridorda ıslık çalıyor, notalar doğru.", "Avludaki kedi derse geldi, yoklamada var."); S("gunluk", "@zeynep.12c", 3, 0, false, "Pil kutusu dolmuş, eski kumandamı sonunda attım.", "Kütüphanede en güzel masa cam kenarı. Söylemedim sayın."); S("gunluk", Okul, 4, .2f, false, "Hatırlatma: kapaklar ayrı, şişeler ayrı", "Bu hafta ligde kim önde? Panoya bakın.");
            S("kulup_basari", Okul, 0, .8f, false, "{konu}: başardık! Emeği geçen herkese alkış.", "{konu} bizim! Yarın tören var."); S("kulup_basari", Bel, 0, 1, true, "{konu} başarısı için BAKMTAL'ı kutluyoruz."); S("kulup_kayip", Okul, 0, 0, false, "{konu} bu kez olmadı. Seneye daha güçlü.", "{konu}: kaybettik ama çok şey öğrendik."); S("kulup_pasif", "@elif.10b", 0, -.5f, false, "{konu} dağılmış... Kimse sormadı bile.");
            S("robot_ariza", "@frc.bakmtal", 1, 0, false, "{konu} {yer} ortasında pes etti. Tornavidası olan?", "{konu} için bir dakikalık sessizlik. Sonra tamir."); S("tatil", "@kaan_9a", 0, 0, false, "{konu}! Alarmı kapattım, ruhumu açtım.", "Bugün okul yok, yine de saat yedide uyandım."); S("tatil", Bel, 2, 0, true, "{konu} kutlu olsun. İyi tatiller.");
            S("hava_yagmur", "@elif.10b", 5, 0, false, "Yağmur, cam kenarı, sıcak çay. Teneffüs içeride."); S("hava_kar", "@kaan_9a", 4, .2f, false, "KAR YAĞIYOR. Tekrar ediyorum: KAR."); S("hava_firtina", "@burakk11", 3, 0, false, "Az önce bir poşet üçüncü kattan geçti, el salladı."); S("hava_tipi", Okul, 3, 0, false, "Tipi var, servisler gecikebilir. Okulda kalın."); S("hava_sicak", "@zeynep.12c", 5, 0, false, "Matara doldurma sırası kantin sırasını geçti"); S("hava_sel", Bel, 5, 0, true, "Kuvvetli yağış sürüyor. Mazgallara çöp atmayalım.");
            S("gizli_sarsinti", Okul, 0, .5f, false, "Çök, kapan, tutun: tatbikatlar işe yaradı. Herkes iyi, kedi dâhil.");
        }
    }
}
