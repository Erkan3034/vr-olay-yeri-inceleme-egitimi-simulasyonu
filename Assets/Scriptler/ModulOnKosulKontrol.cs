using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(-5000)]
public class ModulOnKosulKontrol : MonoBehaviour
{
    [Header("Modul Ayarlari")]
    public string GuncelModulAdi = "Modul_2_DelilTespiti";
    public int GerekliOncekiModulIndex = 0;
    public string GerekliOncekiModulAdi = "Modul_1_OlayYeri";

    [Header("Gorsel Sureklilik")]
    public GameObject SeritObjesi;

    private void Awake()
    {
        ApplyModule2TaskSetupIfPossible();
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

        ApplyModule2TaskSetupIfPossible();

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
            Debug.LogWarning("Onceki modul tamamlanmamis: " + GerekliOncekiModulAdi);

        if (SeritObjesi != null)
        {
            bool seritCekildiMi = (PlayerState.Instance != null && PlayerState.Instance.SartSaglaniyorMu("Serit")) || oncekiBittiMi;
            SeritObjesi.SetActive(seritCekildiMi);
        }

        string ekipmanDurumu = string.Empty;
        if (PlayerState.Instance != null)
        {
            bool eldiven = PlayerState.Instance.SartSaglaniyorMu("Eldiven") || oncekiBittiMi;
            bool maske = PlayerState.Instance.SartSaglaniyorMu("Maske") || oncekiBittiMi;
            bool galos = PlayerState.Instance.SartSaglaniyorMu("Galos") || oncekiBittiMi;

            if (eldiven) ekipmanDurumu += "<color=green>[Eldiven Giyili]</color> ";
            if (maske) ekipmanDurumu += "<color=green>[Maske Takili]</color> ";
            if (galos) ekipmanDurumu += "<color=green>[Galos Giyili]</color> ";
        }

        foreach (var text in FindObjectsOfType<TextMeshProUGUI>(true))
        {
            if (text.name.Contains("AnaMetin") && text.transform.root.name.Contains("Karsilama_Canvas"))
            {
                text.text =
                    "Alan guvenli. Simdi sira delilleri tespit edip belgelemede.\n" +
                    "Yere numaralar yerlestir ve fotograflarini cek.\n\n" +
                    ekipmanDurumu;
            }
        }

        if (ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.GorevKonfigurasyonunuYenile();
            ConfigureModule2PhotoTaskIndices();
            ConfigureModule2NumeratorSocketIndices();
            ConfigureModule2GuidanceMessages();
        }
    }

    private void ApplyModule2TaskSetupIfPossible()
    {
        if (ModularTaskManager.Instance == null)
            return;

        ModularTaskManager.Instance.ModulAdi = GuncelModulAdi;
        ModularTaskManager.Instance.siraliGorevZorunlulugu = true;

        if (ModularTaskManager.Instance.Gorevler != null
            && ModularTaskManager.Instance.Gorevler.Count == 7
            && !string.IsNullOrEmpty(ModularTaskManager.Instance.Gorevler[0].GorevAdi)
            && ModularTaskManager.Instance.Gorevler[0].GorevAdi.Contains("Numarator 1"))
        {
            ConfigureModule2GuidanceMessages();
            return;
        }

        ModularTaskManager.Instance.Gorevler.Clear();
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 1 (Kanli Sopa)", BasariMesaji = "Numarator 1 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 2 (Kan Lekesi)", BasariMesaji = "Numarator 2 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Numarator 3 (Mermi Kovani)", BasariMesaji = "Numarator 3 yerlestirildi.", HataMesaji = "Once gerekli ekipmanlari takmalisiniz!", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Genis Aci Fotograf", BasariMesaji = "Genis aci fotograf cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Kanli Sopa)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Kan Lekesi)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });
        ModularTaskManager.Instance.Gorevler.Add(new GorevTanimi { GorevAdi = "Yakin Plan (Mermi)", BasariMesaji = "Yakin plan cekildi.", HataMesaji = "Hata", HataCezasi = -10, GerekenSartlar = new string[0] });

        ModularTaskManager.Instance.GorevKonfigurasyonunuYenile();
        ConfigureModule2GuidanceMessages();
    }

    private void ConfigureModule2GuidanceMessages()
    {
        if (ModularTaskManager.Instance == null)
            return;

        var visualGuidance = ModularTaskManager.Instance.GetComponent<VisualGuidanceManager>();
        if (visualGuidance == null)
            return;

        visualGuidance.gorevYonlendirmeMesajlari = new[]
        {
            "Numarator 1'i kanli sopanin yanina yerlestirin.",
            "Numarator 2'yi kan lekesinin yanina yerlestirin.",
            "Numarator 3'u mermi kovaninin yanina yerlestirin.",
            "Tum sahneyi gorecek sekilde genis aci fotograf cekin.",
            "Kanli sopa icin yakin plan fotograf cekin.",
            "Kan lekesi icin yakin plan fotograf cekin.",
            "Mermi kovani icin yakin plan fotograf cekin."
        };
    }

    private void ConfigureModule2PhotoTaskIndices()
    {
        foreach (var validator in FindObjectsOfType<ForensicPhotoValidator>(true))
        {
            if (validator == null)
                continue;

            validator.GenisAciGorevIndex = 3;

            string ad = (validator.DelilAdi ?? string.Empty).ToLowerInvariant();
            if (ad.Contains("sopa"))
                validator.YakinPlanGorevIndex = 4;
            else if (ad.Contains("kan"))
                validator.YakinPlanGorevIndex = 5;
            else
                validator.YakinPlanGorevIndex = 6;
        }

        foreach (var yonetici in FindObjectsOfType<FotografGorevYoneticisi>(true))
        {
            if (yonetici == null || yonetici.fotoAlanlari == null)
                continue;

            for (int i = 0; i < yonetici.fotoAlanlari.Length; i++)
            {
                var alan = yonetici.fotoAlanlari[i];
                if (alan == null)
                    continue;

                if (i == 0) alan.gorevIndex = 3;
                else if (i == 1) alan.gorevIndex = 4;
                else if (i == 2) alan.gorevIndex = 5;
                else if (i == 3) alan.gorevIndex = 6;
            }
        }
    }

    private void ConfigureModule2NumeratorSocketIndices()
    {
        foreach (var socket in FindObjectsOfType<NumeratorSocket>(true))
        {
            if (socket == null)
                continue;

            int number = ExtractFirstNumber(socket.DogruNumeratorTag);
            if (number > 0)
                socket.GorevIndex = number - 1;
        }
    }

    private static int ExtractFirstNumber(string value)
    {
        if (string.IsNullOrEmpty(value))
            return -1;

        Match match = Regex.Match(value, @"(\d+)");
        if (!match.Success)
            return -1;

        return int.TryParse(match.Groups[1].Value, out int number) ? number : -1;
    }
}
