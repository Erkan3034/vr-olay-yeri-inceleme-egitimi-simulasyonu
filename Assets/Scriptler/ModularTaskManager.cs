using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine.XR.Interaction.Toolkit;

// ============================================================
// GÖREV TANIMI — Inspector'dan doldurulan görev yapısı
// ============================================================
[System.Serializable]
public class GorevTanimi
{
    [Header("Görev Bilgileri")]
    [Tooltip("Görevin kısa adı (Örn: Güvenlik Şeridini Çek)")]
    public string GorevAdi;

    [TextArea(2, 4)]
    [Tooltip("Görev tamamlandığında gösterilecek başarı mesajı")]
    public string BasariMesaji;

    [Header("Şart Kontrolü (PlayerState ile Haberleşme)")]
    [Tooltip("Bu görevin tamamlanabilmesi için PlayerState'de aktif olması gereken nesneler (Örn: Eldiven, Galoş)")]
    public string[] GerekenSartlar;

    [Header("Hata ve Ceza Ayarları")]
    [Tooltip("Şart sağlanmadan görev denenirse gösterilecek hata mesajı")]
    public string HataMesaji;

    [Tooltip("Hata yapıldığında düşülecek ceza puanı (negatif değer girin: Örn: -10)")]
    public int HataCezasi = -10;

    [Header("Ses ve Görsel")]
    [Tooltip("Görev tamamlanınca çalınacak onay sesi (opsiyonel)")]
    public AudioClip TamamlanmaSesi;

    // Runtime durumu (Inspector'da gözükmez)
    [HideInInspector] public bool Tamamlandi = false;
}

// ============================================================
// MODULAR TASK MANAGER — Ana Görev Merkezi
// ============================================================
public class ModularTaskManager : MonoBehaviour
{
    // ===== SINGLETON =====
    public static ModularTaskManager Instance;
    public static event System.Action<int> OnGorevTamamlandi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; OnGorevTamamlandi = null; }

    [Header("========== MODÜL AYARLARI ==========")]
    [Tooltip("Bu sahnenin modül adı (Örn: Modul_1_Guvenlik)")]
    public string ModulAdi = "Modul_1";

    [TextArea(3, 5)]
    [Tooltip("Tüm görevler bittiğinde gösterilecek final mesajı")]
    public string modulBitisMesaji = "<b>TEBRİKLER, 2. MODÜLÜ DE BAŞARIYLA BİTİRDİN!</b>\nŞimdi başladığın noktadaki sınıf kapısına tıklayarak sınıfa dönebilirsin.";

    [Header("========== GÖREV LİSTESİ ==========")]
    [Tooltip("Inspector'dan bu sahne için görevleri sırayla ekleyin")]
    public List<GorevTanimi> Gorevler = new List<GorevTanimi>();

    [Tooltip("Eğer aktifse, görevler SADECE listedeki (yukarıdan aşağıya) sıraya göre tamamlanabilir.")]
    public bool siraliGorevZorunlulugu = true;

    [Header("========== SİSTEM BAĞLANTILARI ==========")]
    [Tooltip("Sahnedeki UIManager referansı (uyarı ve görev listesi için)")]
    public UIManager uiManager;

    [Tooltip("Görev tamamlandığında çalınacak varsayılan ses (görevde özel ses yoksa)")]
    public AudioClip varsayilanTamamlanmaSesi;

    [Tooltip("Hata yapıldığında çalınacak ses")]
    public AudioClip hataSesi;

    [Tooltip("Ses kaynağı (boşsa otomatik oluşturulur)")]
    public AudioSource audioSource;

    [Header("========== ÇIKIŞ KAPISI ==========")]
    [Tooltip("Tüm görevler bitince aktif edilecek çıkış kapısı/objesi")]
    public GameObject cikisKapisi;

    // ===== RUNTIME DEĞİŞKENLERİ =====
    private int aktifGorevIndex = 0;
    private float sahneBaslangicZamani;
    private SimulasyonRaporu aktifRapor;
    private int aiKullanimSayaci = 0;
    private bool ilkEtkilesimYapildi = false;

    // ============================================================
    // ANALİTİK LOGLAMA
    // ============================================================

    /// <summary>
    /// AI'ya sorulan soruyu rapora kaydeder.
    /// </summary>
    public void LogAISoru(string soru)
    {
        if (aktifRapor != null && !string.IsNullOrEmpty(soru))
        {
            aktifRapor.AISoruKayitlari.Add(soru);
            IlkEtkilesimKontrol();
        }
    }

    /// <summary>
    /// İlk eylemin gerçekleştiği süreyi kaydeder (Karar Verme Hızı).
    /// </summary>
    private void IlkEtkilesimKontrol()
    {
        if (!ilkEtkilesimYapildi)
        {
            ilkEtkilesimYapildi = true;
            if (aktifRapor != null)
            {
                aktifRapor.IlkEtkilesimSuresi = Time.time - sahneBaslangicZamani;
                Debug.Log("[Analytics] İlk etkilesim kaydedildi: " + aktifRapor.IlkEtkilesimSuresi + " sn");
            }
        }
    }

    // ===== PROPERTY'LER =====
    /// <summary>Şu anki aktif görevin index'i</summary>
    public int AktifGorevIndex { get { return aktifGorevIndex; } }

    /// <summary>Tüm görevler tamamlandı mı?</summary>
    public bool TumGorevlerTamamlandi
    {
        get
        {
            foreach (GorevTanimi g in Gorevler)
            {
                if (!g.Tamamlandi) return false;
            }
            return Gorevler.Count > 0;
        }
    }

    // ============================================================
    // UNITY YAŞAM DÖNGÜSÜ
    // ============================================================

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    void Start()
    {
        sahneBaslangicZamani = Time.time;
        EnsureUiManagerReference();

        // Varsayılan bitiş mesajı (dosyada Modül 2 yazıyor) bazı sahnelerde override edilmeyince yanlış çıkıyor.
        // ModulAdi'ndan modül numarasını yakalayıp otomatik düzelt.
        modulBitisMesaji = FixupDefaultModuleCompletionMessage(modulBitisMesaji, ModulAdi);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (cikisKapisi != null)
            cikisKapisi.SetActive(false);

        string kullaniciID = "";
        string kullaniciAdi = "";
        if (CoreGameManager.Instance != null)
        {
            kullaniciID = CoreGameManager.Instance.userID;
            kullaniciAdi = CoreGameManager.Instance.userName;
        }

        aktifRapor = new SimulasyonRaporu(
            kullaniciID,
            kullaniciAdi,
            ModulAdi,
            SceneManager.GetActiveScene().name,
            Gorevler.Count
        );

        // ANALİTİK: Global izleyiciye yeni raporu bildir
        if (HeatmapTracker.Instance != null)
            HeatmapTracker.Instance.SetTargetReport(aktifRapor);

        GorevKonfigurasyonunuYenile();

        Debug.Log("[ModularTaskManager] " + ModulAdi + " başlatıldı. Toplam görev: " + Gorevler.Count);
    }

    private static string FixupDefaultModuleCompletionMessage(string msg, string modulAdi)
    {
        if (string.IsNullOrEmpty(msg))
            msg = "";

        // Mesaj zaten özel yazıldıysa dokunma (Modul3OnKosulKontrol gibi).
        // Sadece "2. MODÜL" default metnini yakalayıp düzelt.
        bool looksLikeDefault = msg.Contains("2. MODÜL") || msg.Contains("2. MODUL");
        if (!looksLikeDefault)
            return msg;

        int moduleNumber = ExtractModuleNumber(modulAdi);
        if (moduleNumber <= 0)
            return msg;

        return "<b>TEBRİKLER, " + moduleNumber + ". MODÜLÜ DE BAŞARIYLA BİTİRDİN!</b>\n"
               + "Şimdi başladığın noktadaki sınıf kapısına tıklayarak sınıfa dönebilirsin.";
    }

    private static int ExtractModuleNumber(string modulAdi)
    {
        if (string.IsNullOrEmpty(modulAdi))
            return -1;

        // Örn: "Modul_1", "Modul_3_DelilToplama", "Modul 2" vb.
        var m = Regex.Match(modulAdi, @"(?i)modul\\D*(\\d+)");
        if (m.Success && int.TryParse(m.Groups[1].Value, out int n))
            return n;
        return -1;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!isActiveAndEnabled)
            return;

        StartCoroutine(ApplySceneSpecificTaskFallback(scene.name));
    }

    private System.Collections.IEnumerator ApplySceneSpecificTaskFallback(string sceneName)
    {
        yield return null;
        yield return null;

        EnsureUiManagerReference();

        if (sceneName == "egitim_modul2")
            EnsureModule2TaskConfiguration();
        else if (sceneName == "egitim_modul3")
            EnsureModule3TaskConfiguration();
        else if (sceneName == "egitim_modul4")
            EnsureModule4TaskConfiguration();
        else if (uiManager != null)
            uiManager.RefreshTaskListFromCurrentManager();
    }

    // ============================================================
    // GÖREV YÖNETİMİ
    // ============================================================

    /// <summary>
    /// Çekilen başarılı fotoğrafları o anki rapora ekler (Firebase için)
    /// </summary>
    public void GorevKonfigurasyonunuYenile()
    {
        foreach (GorevTanimi g in Gorevler)
            g.Tamamlandi = false;

        aktifGorevIndex = 0;

        if (aktifRapor != null)
        {
            aktifRapor.ModulAdi = ModulAdi;
            aktifRapor.SahneAdi = SceneManager.GetActiveScene().name;
            aktifRapor.ToplamGorevSayisi = Gorevler.Count;
            aktifRapor.TamamlananGorevSayisi = 0;
        }

        EnsureUiManagerReference();
        if (uiManager != null)
            uiManager.GorevListesiniYenile(this);

        GuncelGoreviLogla();
    }

    private void EnsureModule2TaskConfiguration()
    {
        bool alreadyModule2 =
            Gorevler != null &&
            Gorevler.Count == 7 &&
            Gorevler[0].GorevAdi != null &&
            Gorevler[0].GorevAdi.Contains("Numarator 1");

        if (!alreadyModule2)
        {
            ModulAdi = "Modul_2_DelilTespiti";
            siraliGorevZorunlulugu = true;
            Gorevler.Clear();
            Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 1 (Kanli Sopa)", BasariMesaji = "Numarator 1 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 2 (Kan Lekesi)", BasariMesaji = "Numarator 2 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 3 (Mermi Kovani)", BasariMesaji = "Numarator 3 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Genis Aci Fotograf", BasariMesaji = "Genis aci fotograf cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Kanli Sopa)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Kan Lekesi)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
            Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Mermi)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
            GorevKonfigurasyonunuYenile();
        }

        ConfigureGuidanceMessages(new string[]
        {
            "Numarator 1'i kanli sopanin yanina yerlestirin.",
            "Numarator 2'yi kan lekesinin yanina yerlestirin.",
            "Numarator 3'u mermi kovaninin yanina yerlestirin.",
            "Tum sahneyi gorecek sekilde genis aci fotograf cekin.",
            "Kanli sopa icin yakin plan fotograf cekin.",
            "Kan lekesi icin yakin plan fotograf cekin.",
            "Mermi kovani icin yakin plan fotograf cekin."
        });

        if (uiManager != null)
            uiManager.GorevListesiniYenile(this);
    }

    private void EnsureModule3TaskConfiguration()
    {
        bool alreadyModule3 =
            Gorevler != null &&
            Gorevler.Count == 3 &&
            Gorevler[0].GorevAdi != null &&
            Gorevler[0].GorevAdi.Contains("Kan Numunesi");

        if (!alreadyModule3)
        {
            ModulAdi = "Modul_3_DelilToplama";
            siraliGorevZorunlulugu = true;
            Gorevler.Clear();
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Kan Numunesi Alimi",
                BasariMesaji = "<color=green>Kan ornegi alindi, kurutuldu ve deney tupune guvenle yerlestirildi.</color>",
                HataMesaji = "Islem prosedure uygun degil veya numune henuz hazir degil.",
                HataCezasi = -15,
                GerekenSartlar = new[] { "Eldiven" }
            });
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Parmak Izi Numunesi",
                BasariMesaji = "<color=green>Parmak izi alindi ve toz kabina teslim edildi.</color>",
                HataMesaji = "Once izi tozlayin, ardindan manyetik fircayi toz kabina goturun.",
                HataCezasi = -10,
                GerekenSartlar = new[] { "Eldiven" }
            });
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Silah Delil Kutusu",
                BasariMesaji = "<color=green>Silah delil kutusuna guvenle yerlestirildi.</color>",
                HataMesaji = "Silahi delil kutusuna uygun sekilde degdiremediniz.",
                HataCezasi = -20,
                GerekenSartlar = new string[0]
            });
            GorevKonfigurasyonunuYenile();
        }

        ConfigureGuidanceMessages(new string[]
        {
            "Kuru swap ile kan lekesine surun, kurutun, ardindan numune tupune yerlestirin.",
            "Parmak izi bolgesinde manyetik firca ile tozlayin; ardindan fircayi toz kabina goturun.",
            "Silahi tutarak delil kutusuna degdirin."
        });

        if (uiManager != null)
            uiManager.GorevListesiniYenile(this);
    }

    private void EnsureModule4TaskConfiguration()
    {
        bool alreadyModule4 =
            Gorevler != null &&
            Gorevler.Count == 3 &&
            Gorevler[0].GorevAdi != null &&
            Gorevler[0].GorevAdi.Contains("delil kutusuna");

        if (!alreadyModule4)
        {
            ModulAdi = "Modul_4_DelilPaketleme";
            modulBitisMesaji = "<b>TEBRIKLER, SON MODULU DE BASARIYLA BITIRDIN!</b>\n"
                             + "Simdi basladigin noktadaki sinif kapisina tiklayarak sinifa donebilirsin.";
            siraliGorevZorunlulugu = true;
            Gorevler.Clear();
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Silahi delil kutusuna yerlestir.",
                BasariMesaji = "Silah guvenli bir sekilde kutuya alindi.",
                HataMesaji = "Silahi once delil kutusuna yerlestirmelisiniz.",
                HataCezasi = -10,
                GerekenSartlar = new string[0]
            });
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Torbanin uzerine delil etiketini yapistir.",
                BasariMesaji = "Delil etiketi yapistirildi.",
                HataMesaji = "Etiketi dogru torbaya yapistirin.",
                HataCezasi = -10,
                GerekenSartlar = new string[0]
            });
            Gorevler.Add(new GorevTanimi
            {
                GorevAdi = "Torbayi muhurleme bandi ile muhurle.",
                BasariMesaji = "Delil muhurlendi.",
                HataMesaji = "Muhurleme bandini kullanarak torbayi kapatin.",
                HataCezasi = -10,
                GerekenSartlar = new string[0]
            });
            GorevKonfigurasyonunuYenile();
        }

        ConfigureGuidanceMessages(new string[]
        {
            "Silahi delil kutusuna yerlestirin.",
            "Delil etiketini torbanin uzerine yapistirin.",
            "Son olarak torbayi muhurleme bandi ile kapatin."
        });

        DisableModule4LegacyPhotoValidators();

        if (uiManager != null)
            uiManager.GorevListesiniYenile(this);
    }

    private void DisableModule4LegacyPhotoValidators()
    {
        var validators = FindObjectsOfType<ForensicPhotoValidator>(true);
        if (validators == null || validators.Length == 0)
            return;

        foreach (var validator in validators)
        {
            if (validator == null)
                continue;

            if (validator.GenisAciGorevIndex >= Gorevler.Count || validator.YakinPlanGorevIndex >= Gorevler.Count)
                validator.enabled = false;
        }
    }

    private void ConfigureGuidanceMessages(string[] messages)
    {
        var guidance = GetComponent<VisualGuidanceManager>();
        if (guidance != null)
            guidance.gorevYonlendirmeMesajlari = messages;
    }

    public void FotografKaydet(int gorevIndex, string base64Foto)
    {
        if (aktifRapor != null && gorevIndex >= 0 && gorevIndex < Gorevler.Count)
        {
            string gAdi = Gorevler[gorevIndex].GorevAdi;
            aktifRapor.Fotograflar.Add(new CekilenFotograf 
            { 
                GorevIndex = gorevIndex, 
                GorevAdi = gAdi, 
                Base64Data = base64Foto 
            });
            Debug.Log($"[ModularTaskManager] Fotoğraf rapora eklendi: {gAdi}");
        }
    }

    /// <summary>
    /// Belirtilen index'teki görevi tamamlar.
    /// GorevTetikleyici scriptleri veya diğer mekanikler tarafından çağrılır.
    /// </summary>
    public void GorevTamamla(int gorevIndex)
    {
        if (gorevIndex < 0 || gorevIndex >= Gorevler.Count)
        {
            Debug.LogWarning("[ModularTaskManager] Geçersiz görev index: " + gorevIndex);
            return;
        }

        if (!IsSceneSpecificCompletionAllowed(gorevIndex))
            return;

        GorevTanimi gorev = Gorevler[gorevIndex];

        if (gorev.Tamamlandi)
        {
            Debug.Log("[ModularTaskManager] Görev zaten tamamlanmış: " + gorev.GorevAdi);
            return;
        }

        // Sıralı görev zorunluluğu kontrolü (Canvas'taki o anki görev değilse reddet)
        if (siraliGorevZorunlulugu && gorevIndex != aktifGorevIndex)
        {
            string aktifGorevIsmi = Gorevler[aktifGorevIndex].GorevAdi;
            string hata = $"[SIRA HATASI] Önce listedeki sıradaki görevi yapmalısınız: '{aktifGorevIsmi}'";
            HataKaydet(hata, -5); // Sıra atladığı için küçük bir prosedür cezası
            Debug.LogWarning(hata);
            return;
        }

        // Şart kontrolü (PlayerState ile haberleşme)
        if (gorev.GerekenSartlar != null && gorev.GerekenSartlar.Length > 0 && PlayerState.Instance != null)
        {
            foreach (string sart in gorev.GerekenSartlar)
            {
                if (!string.IsNullOrEmpty(sart) && !PlayerState.Instance.SartSaglaniyorMu(sart))
                {
                    HataKaydet(gorev.HataMesaji, gorev.HataCezasi);
                    return;
                }
            }
        }

        // ===== GÖREV BAŞARILI =====
        gorev.Tamamlandi = true;
        aktifRapor.TamamlananGorevSayisi++;
        IlkEtkilesimKontrol(); // ANALİTİK: İlk eylem süresini kaydet

        OnGorevTamamlandi?.Invoke(gorevIndex);

        EnsureUiManagerReference();
        if (uiManager != null)
        {
            uiManager.GoreviTamamlaGorsel(gorevIndex);
            uiManager.ShowSuccess(gorev.BasariMesaji);
        }

        AudioClip ses = gorev.TamamlanmaSesi != null ? gorev.TamamlanmaSesi : varsayilanTamamlanmaSesi;
        if (ses != null && audioSource != null)
            audioSource.PlayOneShot(ses);

        Debug.Log("[ModularTaskManager] Görev tamamlandı: " + gorev.GorevAdi
            + " (" + aktifRapor.TamamlananGorevSayisi + "/" + Gorevler.Count + ")");

        SiradakiGoreveBak();
    }

    private void SiradakiGoreveBak()
    {
        if (TumGorevlerTamamlandi)
        {
            ModulSonlandir();
            return;
        }

        for (int i = 0; i < Gorevler.Count; i++)
        {
            if (!Gorevler[i].Tamamlandi)
            {
                aktifGorevIndex = i;
                GuncelGoreviLogla();
                return;
            }
        }
    }

    private void GuncelGoreviLogla()
    {
        if (aktifGorevIndex < Gorevler.Count)
        {
            Debug.Log("[ModularTaskManager] Aktif Görev: " + Gorevler[aktifGorevIndex].GorevAdi);
        }
    }

    // ============================================================
    // HATA VE CEZA SİSTEMİ
    // ============================================================

    /// <summary>
    /// Bir prosedür hatası kaydeder, ceza verir ve kullanıcıyı uyarır.
    /// </summary>
    public void HataKaydet(string hataMesaji, int cezaPuani)
    {
        if (aktifRapor == null) return;

        aktifRapor.HataKaydet(hataMesaji, cezaPuani);
        IlkEtkilesimKontrol(); // ANALİTİK: Hata yapılması da bir etkileşimdir

        if (hataSesi != null && audioSource != null)
            audioSource.PlayOneShot(hataSesi);

        EnsureUiManagerReference();
        if (uiManager != null)
        {
            uiManager.ShowWarning(hataMesaji + "\n<color=yellow>Ceza: " + cezaPuani + " puan</color>"
                + "\n<size=80%>Kalan Puan: " + aktifRapor.FinalPuan + "/100</size>");
        }

        Debug.Log("[ModularTaskManager] HATA: " + hataMesaji
            + " | Ceza: " + cezaPuani
            + " | Kalan: " + aktifRapor.FinalPuan + "/100");
    }

    /// <summary>
    /// Şart kontrolü yapmadan direkt hata yazan kısa yol.
    /// </summary>
    public void DirekHataVer(string hataMesaji, int cezaPuani)
    {
        HataKaydet(hataMesaji, cezaPuani);
    }

    // ============================================================
    // AI KULLANIM METRİĞİ
    // ============================================================

    /// <summary>
    /// AI Asistan her açıldığında çağrılır.
    /// </summary>
    public void AIKullanimiKaydet()
    {
        aiKullanimSayaci++;
        if (aktifRapor != null)
        {
            aktifRapor.AIKullanimSayisi = aiKullanimSayaci;
            IlkEtkilesimKontrol(); // ANALİTİK: AI'ya soru sormak ilk eylem olabilir
        }

        Debug.Log("[ModularTaskManager] AI Kullanım #" + aiKullanimSayaci);
    }

    private float panelAcilisZamani = 0f;
    /// <summary>
    /// Talimat/AI paneli açıldığında veya kapandığında süreyi hesaplar.
    /// </summary>
    public void PanelDurumuDegisti(bool acildi)
    {
        if (acildi)
        {
            panelAcilisZamani = Time.time;
        }
        else
        {
            if (panelAcilisZamani > 0 && aktifRapor != null)
            {
                aktifRapor.TalimatOkumaSuresi += (Time.time - panelAcilisZamani);
                panelAcilisZamani = 0f;
            }
        }
    }

    // ============================================================
    // SAHNE BİTİŞ İŞLEMLERİ
    // ============================================================

    private void ModulSonlandir()
    {
        float toplamSure = Time.time - sahneBaslangicZamani;
        aktifRapor.RaporuSonlandir(toplamSure);

        PlayerState.sonSimulasyonRaporu = aktifRapor;

        // Firebase'e raporu gönder
        if (FirebaseDatabaseManager.Instance != null)
        {
            FirebaseDatabaseManager.Instance.SendReport(aktifRapor);
        }

        if (cikisKapisi != null)
            cikisKapisi.SetActive(true);

        EnsureUiManagerReference();
        if (uiManager != null)
        {
            uiManager.ShowSuccess(
                modulBitisMesaji + "\n\n"
                + "<size=80%>Süre: " + Mathf.RoundToInt(toplamSure) + " saniye | Puan: " + aktifRapor.FinalPuan + "/100</size>"
            );
        }

        Debug.Log("[ModularTaskManager] ========== MODÜL RAPORU ==========");
        Debug.Log(aktifRapor.ToJSON());
        Debug.Log("[ModularTaskManager] ==================================");
    }

    // ============================================================
    // YARDIMCI FONKSİYONLAR
    // ============================================================

    /// <summary>Belirli bir görev tamamlandı mı?</summary>
    public bool GorevTamamlandiMi(int gorevIndex)
    {
        if (gorevIndex < 0 || gorevIndex >= Gorevler.Count) return false;
        return Gorevler[gorevIndex].Tamamlandi;
    }

    /// <summary>Aktif rapordaki güncel puanı döndürür.</summary>
    public int GuncelPuanAl()
    {
        return aktifRapor != null ? aktifRapor.FinalPuan : 100;
    }

    /// <summary>Aktif rapor objesine erişim.</summary>
    public SimulasyonRaporu AktifRaporuAl()
    {
        return aktifRapor;
    }

    private void EnsureUiManagerReference()
    {
        if (uiManager != null)
            return;

        uiManager = GetComponent<UIManager>();
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>(true);
    }

    private bool IsSceneSpecificCompletionAllowed(int gorevIndex)
    {
        if (SceneManager.GetActiveScene().name != "egitim_modul4")
            return true;

        switch (gorevIndex)
        {
            case 0:
                return SocketContainsExpected(
                    new[] { "Silah_Socket" },
                    new[] { "silah", "tabanca", "pistol", "colt" });
            case 1:
                return SocketContainsExpected(
                    new[] { "Etiket_Socket" },
                    new[] { "etiket" });
            case 2:
                return SocketContainsExpected(
                    new[] { "Muhur_Socket", "Mühür_Socket" },
                    new[] { "muhur", "mühür", "band" });
            default:
                return true;
        }
    }

    private bool SocketContainsExpected(string[] socketNames, string[] requiredNameFragments)
    {
        var sockets = FindObjectsOfType<XRSocketInteractor>(true);
        if (sockets == null || sockets.Length == 0)
            return false;

        XRSocketInteractor matchedSocket = null;
        foreach (var socket in sockets)
        {
            if (socket == null || socket.gameObject == null)
                continue;

            foreach (string socketName in socketNames)
            {
                if (string.Equals(socket.gameObject.name, socketName, System.StringComparison.OrdinalIgnoreCase))
                {
                    matchedSocket = socket;
                    break;
                }
            }

            if (matchedSocket != null)
                break;
        }

        if (matchedSocket == null || !matchedSocket.hasSelection || matchedSocket.firstInteractableSelected == null)
            return false;

        GameObject selectedObject = matchedSocket.firstInteractableSelected.transform != null
            ? matchedSocket.firstInteractableSelected.transform.gameObject
            : null;

        if (selectedObject == null)
            return false;

        string selectedText = (selectedObject.name + " " + selectedObject.tag).ToLowerInvariant();
        foreach (string fragment in requiredNameFragments)
        {
            if (!string.IsNullOrWhiteSpace(fragment) && selectedText.Contains(fragment.ToLowerInvariant()))
                return true;
        }

        return false;
    }
}
