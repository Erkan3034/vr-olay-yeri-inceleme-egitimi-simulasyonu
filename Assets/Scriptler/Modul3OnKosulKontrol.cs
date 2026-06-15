using UnityEngine;
using System.Collections;
using TMPro;

/// <summary>
/// Modul 3 on kosul ve gorev yukleyici.
/// Onceki modullerden gelen durumlari korur, gorev canvas'inda ise sadece modul 3 gorevlerini gosterir.
/// </summary>
[DefaultExecutionOrder(-5000)]
public class Modul3OnKosulKontrol : MonoBehaviour
{
    [Header("Modul Ayarlari")]
    public string GuncelModulAdi = "Modul_3_DelilToplama";
    public int GerekliOncekiModulIndex = 1;
    public string GerekliOncekiModulAdi = "Modul_2_DelilTespiti";

    [Header("Gorsel Sureklilik")]
    public GameObject SeritObjesi;
    public GameObject[] NumaratorObjeleri;

    [Header("Modul 3 Objeleri")]
    public GameObject kanLekesiObjesi;
    public GameObject silahObjesi;
    public GameObject parmakIziObjesi;

    private void Awake()
    {
        ApplyModule3TaskSetupIfPossible();
    }

    private void Start()
    {
        StartCoroutine(KontrolRutini());
    }

    private IEnumerator KontrolRutini()
    {
        yield return null;

        float waitUntil = Time.time + 2f;
        while (ModularTaskManager.Instance == null && Time.time < waitUntil)
            yield return null;

        ApplyModule3TaskSetupIfPossible();

        bool oncekiBittiMi = false;
        if (CoreGameManager.Instance != null)
        {
            if (GerekliOncekiModulIndex >= 0 && GerekliOncekiModulIndex < CoreGameManager.Instance.isModuleCompleted.Length)
                oncekiBittiMi = CoreGameManager.Instance.isModuleCompleted[GerekliOncekiModulIndex];
        }
        else if (PlayerState.Instance != null)
        {
            oncekiBittiMi = PlayerState.Instance.ModulTamamlandiMi(GerekliOncekiModulAdi);
        }

        if (!oncekiBittiMi)
            Debug.LogWarning("[Modul3OnKosulKontrol] Onceki modul tamamlanmamis: " + GerekliOncekiModulAdi);

        if (oncekiBittiMi && PlayerState.Instance != null)
        {
            if (!PlayerState.Instance.SartSaglaniyorMu("Eldiven"))
                PlayerState.Instance.NesneAktifEt("Eldiven");
            if (!PlayerState.Instance.SartSaglaniyorMu("Maske"))
                PlayerState.Instance.NesneAktifEt("Maske");
            if (!PlayerState.Instance.SartSaglaniyorMu("Galos"))
                PlayerState.Instance.NesneAktifEt("Galos");
        }
        
        // Modul 3 tek basina test edilebilsin diye (scene direct play):
        // Kan/iz toplama gorevleri Eldiven sartina bagli; eldiven yoksa otomatik aktif et.
        if (PlayerState.Instance != null && !PlayerState.Instance.SartSaglaniyorMu("Eldiven"))
            PlayerState.Instance.NesneAktifEt("Eldiven");

        if (SeritObjesi != null)
        {
            bool seritCekildiMi = (PlayerState.Instance != null && PlayerState.Instance.SartSaglaniyorMu("Serit")) || oncekiBittiMi;
            SeritObjesi.SetActive(seritCekildiMi);
        }

        if (NumaratorObjeleri != null)
        {
            foreach (var num in NumaratorObjeleri)
            {
                if (num != null) num.SetActive(oncekiBittiMi);
            }
        }

        string ekipmanDurumu = "";
        if (PlayerState.Instance != null)
        {
            bool eldiven = PlayerState.Instance.SartSaglaniyorMu("Eldiven") || oncekiBittiMi;
            bool maske = PlayerState.Instance.SartSaglaniyorMu("Maske") || oncekiBittiMi;
            bool galos = PlayerState.Instance.SartSaglaniyorMu("Galos") || oncekiBittiMi;

            if (eldiven) ekipmanDurumu += "<color=green>[Eldiven Giyili]</color> ";
            if (maske) ekipmanDurumu += "<color=green>[Maske Takili]</color> ";
            if (galos) ekipmanDurumu += "<color=green>[Galos Giyili]</color> ";
        }

        var texts = FindObjectsOfType<TextMeshProUGUI>(true);
        foreach (var t in texts)
        {
            if (t.name.Contains("AnaMetin") && t.transform.root.name.Contains("Karsilama_Canvas"))
            {
                t.text = "<b>MODUL 3: DELIL TOPLAMA YONTEMLERI</b>\n\n"
                    + "Bu sahnede sadece modul 3 gorevleri gorunecek.\n"
                    + "Kan swapi, silah guvenligi ve parmak izi toplama adimlarini tamamlayin.\n\n"
                    + ekipmanDurumu;
            }
        }

        if (ModularTaskManager.Instance == null)
        {
            Debug.LogError("[Modul3OnKosulKontrol] ModularTaskManager bulunamadi.");
            yield break;
        }

        var mgr = ModularTaskManager.Instance;
        GorevCanvasiniHazirla(mgr);
        MekanikIndexleriniHazirla();

        var visualGuidance = mgr.GetComponent<VisualGuidanceManager>();
        if (visualGuidance != null)
        {
            visualGuidance.gorevYonlendirmeMesajlari = new string[]
            {
                "Kuru swap ile kan lekesine surun, kurutun, ardindan numune tupune yerlestirin.",
                "Parmak izi bolgesinde manyetik firca ile tozlayin; ardindan fircayi toz kabina goturun.",
                "Silahi tutarak delil kutusuna degdirin (sarjor adimi yok)."
            };
        }

        mgr.GorevKonfigurasyonunuYenile();
        MekanikIndexleriniHazirla();
        SetupInitialGuidance();
        Debug.Log("[Modul3OnKosulKontrol] Modul 3 gorevleri 3 ana baslik olarak yuklendi.");
    }

    private void ApplyModule3TaskSetupIfPossible()
    {
        if (ModularTaskManager.Instance == null)
            return;

        var mgr = ModularTaskManager.Instance;
        mgr.ModulAdi = GuncelModulAdi;
        mgr.siraliGorevZorunlulugu = true;
        mgr.modulBitisMesaji =
            "<b>TEBRIKLER, 3. MODULU DE BASARIYLA BITIRDIN!</b>\n"
            + "Delil toplama tekniklerini basariyla ogrendin.\n"
            + "Simdi basladigin noktadaki sinif kapisina tiklayarak sinifa donebilirsin.";

        if (mgr.Gorevler != null
            && mgr.Gorevler.Count == 3
            && mgr.Gorevler[0].GorevAdi != null
            && mgr.Gorevler[0].GorevAdi.Contains("Kan Numunesi"))
        {
            return;
        }

        mgr.Gorevler.Clear();
        mgr.Gorevler.Add(new GorevTanimi
        {
            GorevAdi = "Kan Numunesi Alimi",
            BasariMesaji = "<color=green>Kan ornegi alindi, kurutuldu ve deney tupune guvenle yerlestirildi.</color>",
            HataMesaji = "Islem prosedure uygun degil veya numune henuz hazir degil.",
            HataCezasi = -15,
            GerekenSartlar = new string[] { "Eldiven" }
        });
        mgr.Gorevler.Add(new GorevTanimi
        {
            GorevAdi = "Parmak Izi Numunesi",
            BasariMesaji = "<color=green>Parmak izi alindi ve toz kabina teslim edildi.</color>",
            HataMesaji = "Once izi tozlayin, ardindan manyetik fircayi toz kabina goturun.",
            HataCezasi = -10,
            GerekenSartlar = new string[] { "Eldiven" }
        });
        mgr.Gorevler.Add(new GorevTanimi
        {
            GorevAdi = "Silah Delil Kutusu",
            BasariMesaji = "<color=green>Silah delil kutusuna guvenle yerlestirildi.</color>",
            HataMesaji = "Silahi delil kutusuna uygun sekilde degdiremediniz.",
            HataCezasi = -20,
            GerekenSartlar = new string[0]
        });

        mgr.GorevKonfigurasyonunuYenile();
    }

    private void SetupInitialGuidance()
    {
        var mgr = ModularTaskManager.Instance;
        if (mgr == null || mgr.uiManager == null) return;

        // First guidance on scene start (delay for scene load)
        Invoke(nameof(ShowInitialWelcomeGuidance), 1.5f);
    }

    private void ShowInitialWelcomeGuidance()
    {
        if (ModularTaskManager.Instance?.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(
                "<b>Delil Toplama Tekniklerini Uygula</b>\n" +
                "Adım adım talimatları izle. Hata = Ceza Puanı ↓",
                false
            );
        }
    }

    private void GorevCanvasiniHazirla(ModularTaskManager mgr)
    {
        if (mgr.uiManager != null)
            mgr.uiManager.GorevListesiniYenile(mgr);
    }

    private void MekanikIndexleriniHazirla()
    {
        SwabMechanic birincilSwab = ResolvePrimarySwab();
        foreach (var swab in FindObjectsOfType<SwabMechanic>(true))
        {
            bool isPrimary = swab == birincilSwab;
            swab.enabled = isPrimary;

            if (!isPrimary)
                continue;

            swab.KanAlimGorevIndex = -1;
            swab.TupeKoymaGorevIndex = 0;
        }

        foreach (var trigger in FindObjectsOfType<DelilToplamaTetikleyici>(true))
        {
            if (trigger == null)
                continue;

            if (trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.KanLekesi_SwabAlgila
                || trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.Tup_SwabAlgila)
            {
                trigger.swabMechanic = birincilSwab;
            }
        }

        // Sahnedeki tüm FingerprintDusting'leri Modul3 moduna al (prefab kopyalari olabiliyor).
        FingerprintDusting birincilParmakIzi = null;
        if (parmakIziObjesi != null)
            birincilParmakIzi = parmakIziObjesi.GetComponent<FingerprintDusting>();
        if (birincilParmakIzi == null)
            birincilParmakIzi = FindObjectOfType<FingerprintDusting>();

        Transform powderBowl = null;
        GameObject foundPowderBowl = GameObject.Find("PowderBowl") ?? GameObject.Find("TozKabi");
        if (foundPowderBowl != null)
            powderBowl = foundPowderBowl.transform;

        foreach (var fingerprint in FindObjectsOfType<FingerprintDusting>(true))
        {
            bool isPrimary = fingerprint == birincilParmakIzi;
            fingerprint.enabled = isPrimary;

            if (!isPrimary)
            {
                foreach (var trigger in fingerprint.GetComponents<DelilToplamaTetikleyici>())
                    trigger.enabled = false;
                continue;
            }

            fingerprint.SetModul3Mode(true);
            fingerprint.TozlamaGorevIndex = 1;
            fingerprint.BantGorevIndex = -1;
            fingerprint.KartGorevIndex = -1;
            fingerprint.CompletionMessage = "<color=green>Parmak izi ornegi toz kabina teslim edildi.</color>";
            fingerprint.PowderBowlTransform = powderBowl;
        }

        foreach (var trigger in FindObjectsOfType<DelilToplamaTetikleyici>(true))
        {
            if (trigger == null || trigger.fingerprintDusting == null)
                continue;

            if (birincilParmakIzi != null && trigger.fingerprintDusting != birincilParmakIzi)
            {
                if (trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.ParmakIzi_FircaAlgila
                    || trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.ParmakIzi_BantAlgila
                    || trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.IzKarti_BantAlgila
                    || trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.TozKabina_FircaAlgila)
                {
                    trigger.enabled = false;
                }
            }
        }

        if (silahObjesi != null)
        {
            var weaponStation = silahObjesi.GetComponent<WeaponSafetyStation>();
            if (weaponStation != null)
            {
                weaponStation.SarjorAdimiAtla = true;
                weaponStation.SarjorCikarmaGorevIndex = -1;
                weaponStation.KutulamaGorevIndex = 2;
            }
        }

        var holo = FindObjectOfType<Modul3HologramGuide>();
        if (holo != null)
        {
            if (birincilSwab != null)
                holo.swabReferans = birincilSwab;
            if (holo.parmakIziReferans == null && parmakIziObjesi != null)
                holo.parmakIziReferans = parmakIziObjesi.GetComponent<FingerprintDusting>();
        }
    }

    private SwabMechanic ResolvePrimarySwab()
    {
        var holo = FindObjectOfType<Modul3HologramGuide>();
        if (holo != null && holo.swabReferans != null)
            return holo.swabReferans;

        var namedSwab = GameObject.Find("Kan_Swabi_Objesi");
        if (namedSwab != null)
        {
            var swab = namedSwab.GetComponent<SwabMechanic>();
            if (swab != null)
                return swab;
        }

        foreach (var trigger in FindObjectsOfType<DelilToplamaTetikleyici>(true))
        {
            if (trigger == null || trigger.swabMechanic == null)
                continue;

            if (trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.KanLekesi_SwabAlgila
                || trigger.tetikleyiciTipi == DelilToplamaTetikleyici.TetikleyiciTipi.Tup_SwabAlgila)
            {
                return trigger.swabMechanic;
            }
        }

        return FindObjectOfType<SwabMechanic>();
    }
}
