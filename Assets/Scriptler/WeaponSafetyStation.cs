using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Silah guvenlik istasyonu.
/// 2-adimli prosedür: Sarjor cikar → Silahi kutula
/// Adim-adim UI rehberleme ve validasyon.
/// </summary>
public class WeaponSafetyStation : MonoBehaviour
{
    [Header("Durum")]
    public bool SarjorCikarildi = false;
    public bool TabancaKutulandi = false;
    [HideInInspector] public bool silahEldeMi = false;

    [Tooltip("Modul 3: Sarjor cikarma adimi yok; tabanca kutuya degince direkt kutulama.")]
    public bool SarjorAdimiAtla = false;

    [Header("Ceza Ayarlari")]
    public int SarjorsuzKutulamaCezasi = -20;
    public string SarjorsuzKutulamaMesaji = "Sarjor cikarilmadan silah kutulanamaz! Once guvenlik prosedurunu uygulayin.";

    public int ElleDokunmaCezasi = -15;
    public string ElleDokunmaMesaji = "Silaha ciplak elle dokunmayin! Cimbiz veya ozel alet kullanin.";

    [Header("UI Rehberlik Mesajlari")]
    public string Step1Message = "1) Sarjorü çıkar. Silah güvenli değildir!";
    public string Step1CompleteMessage = "✓ Sarjör çıkarıldı (Adım 1/2). Şimdi silahı delil kutusuna yerleştir.";
    public string Step2Message = "2) Silahı delil kutusuna yerleştir (Sarjör çıkarıldı ✓)";
    public string CompletionMessage = "✓ Silah güvenle kutulandi (Adım 2/2)";

    private bool userNotifiedStep1 = false;
    private bool userNotifiedStep2 = false;

    [Header("Gorev Entegrasyonu")]
    public int SarjorCikarmaGorevIndex = -1;
    public int KutulamaGorevIndex = -1;

    [Header("Baglantilar")]
    public GameObject sarjorObjesi;
    public GameObject kutuObjesi;
    public float kutuAlgilamaMesafesi = 0.35f;

    private void OnEnable()
    {
        // Reset on scene reload
        userNotifiedStep1 = false;
        userNotifiedStep2 = false;
    }

    private void Update()
    {
        if (!silahEldeMi || TabancaKutulandi)
            return;

        if (SceneManager.GetActiveScene().name != "egitim_modul3")
            return;

        if (KutulamaGorevIndex >= 0
            && ModularTaskManager.Instance != null
            && ModularTaskManager.Instance.AktifGorevIndex != KutulamaGorevIndex)
            return;

        Transform targetBox = ResolveDropZoneTransform();
        if (targetBox == null)
            return;

        if (Vector3.Distance(transform.position, targetBox.position) <= kutuAlgilamaMesafesi)
            OnWeaponBoxPlacementAttempt();
    }

    public void OnWeaponInteractionStarted()
    {
        // Call this when user first grabs/interacts with weapon
        silahEldeMi = true;
        
        // Modul 3: sarjor adimi yok, direkt kutuya koyma yonlendirmesi
        if (SarjorAdimiAtla && ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            if (!userNotifiedStep1)
            {
                ModularTaskManager.Instance.uiManager.UyariGoster(
                    "Silahi alin ve <b>delil kutusuna</b>  yerlestirin.",
                    false
                );
                userNotifiedStep1 = true;
            }
            return;
        }

        if (!userNotifiedStep1 && ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(Step1Message, false);
            userNotifiedStep1 = true;
        }
    }

    public void OnWeaponReleased()
    {
        silahEldeMi = false;
    }

    public void SarjoruCikar()
    {
        if (SarjorCikarildi) return;

        SarjorCikarildi = true;

        if (sarjorObjesi != null)
            sarjorObjesi.SetActive(false);

        // Show step 1 completion + step 2 guidance
        if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(
                Step1CompleteMessage + "\n" + Step2Message,
                false
            );
            userNotifiedStep2 = true;
        }

        // CRITICAL: DO NOT auto-trigger GorevTamamla here
        // TabancayiKutula handles the final completion

        if (SarjorCikarmaGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            // Optional: sub-task completion (if setup)
            // ModularTaskManager.Instance.GorevTamamla(SarjorCikarmaGorevIndex);
        }

        Debug.Log("[WeaponSafetyStation] Sarjor basariyla cikarildi.");
    }

    public void OnWeaponBoxPlacementAttempt()
    {
        if (KutulamaGorevIndex >= 0
            && ModularTaskManager.Instance != null
            && ModularTaskManager.Instance.AktifGorevIndex != KutulamaGorevIndex)
        {
            return;
        }

        // Call this when user tries to place weapon in box
        if (!SarjorAdimiAtla && !SarjorCikarildi)
        {
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(
                    "❌ " + SarjorsuzKutulamaMesaji,
                    SarjorsuzKutulamaCezasi
                );
            }
            return;
        }

        TabancayiKutulaIyilestir();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!silahEldeMi || TabancaKutulandi || other == null)
            return;

        if (SceneManager.GetActiveScene().name != "egitim_modul3")
            return;

        string lowerName = other.gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("kutu") || lowerName.Contains("box"))
            OnWeaponBoxPlacementAttempt();
    }

    private Transform ResolveDropZoneTransform()
    {
        if (kutuObjesi != null)
            return kutuObjesi.transform;

        try
        {
            GameObject tagged = GameObject.FindGameObjectWithTag("WeaponDropZone");
            if (tagged != null)
                return tagged.transform;
        }
        catch
        {
        }

        GameObject byName = GameObject.Find("delil_kutusu")
            ?? GameObject.Find("Silah Kutusu")
            ?? GameObject.Find("WeaponDropZone");

        return byName != null ? byName.transform : null;
    }

    private void TabancayiKutulaIyilestir()
    {
        if (TabancaKutulandi) return;

        TabancaKutulandi = true;

        // Activate weapon in box placeholder
        if (kutuObjesi != null)
        {
            kutuObjesi.SetActive(true);
            if (!SarjorAdimiAtla && sarjorObjesi != null && !sarjorObjesi.activeInHierarchy)
                sarjorObjesi.SetActive(true);
        }

        // Trigger final task completion (UI: GorevTamamla zaten BasariMesaji + tum gorevler bittiyse modulBitisMesaji gosterir)
        if (KutulamaGorevIndex >= 0 && ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.GorevTamamla(KutulamaGorevIndex);

        // Deactivate original weapon from scene
        gameObject.SetActive(false);
    }

    public void TabancayiKutula()
    {
        // Legacy wrapper - call new method
        OnWeaponBoxPlacementAttempt();
    }

    public void ElleDokunmaDenemesi()
    {
        if (PlayerState.Instance != null && PlayerState.Instance.SartSaglaniyorMu("Cimbiz"))
        {
            Debug.Log("[WeaponSafetyStation] Cimbiz aktif, silaha dokunulabilir.");
            return;
        }

        if (ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.DirekHataVer(ElleDokunmaMesaji, ElleDokunmaCezasi);
    }
}
