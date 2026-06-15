using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Parmak izi tozlama ve karta aktarma mekanigi.
/// 3-adimli prosedür: Tozla → Bant → Karta
/// Hologram pulse efekti, toz kabı otomatik takip, adim-adim UI rehberleme.
/// </summary>
public class FingerprintDusting : MonoBehaviour
{
    [Header("Durum")]
    public ParmakIziDurumu mevcutDurum = ParmakIziDurumu.Gizli;

    [Header("Gorsel")]
    public GameObject ParmakIziGorseli;
    public IzRengi izRengi = IzRengi.Siyah;

    [Header("Hologram & Gorsel Efektler")]
    public float HologramPulseSpeed = 2f;
    public float HologramMaxScale = 1.2f;
    private float hologramPulseTime = 0f;

    [Header("Toz Kabı Takibi")]
    public Transform PowderBowlTransform;
    public float BowlFollowSpeed = 15f;
    private Transform brushTransform;
    [HideInInspector] public bool fircaEldeMi = false;

    [Header("Kart Eslestirme")]
    public string DogruKartTag = "BeyazKart";
    public int YanlisKartCezasi = -10;
    public string YanlisKartMesaji = "Yanlis renk kart! Izin rengine zit olan karti kullanin.";

    [Header("UI Rehberlik Mesajlari")]
    public string Step1Message = "1) Fırçayı işaretli alana sür ve parmak izini tozla";
    public string Step1CompleteMessage = "✓ Parmak izi belirginleşti (Adım 1/3)";
    public string Step2Message = "2) Bandı tozlanmış alana yapıştır";
    public string Step2CompleteMessage = "✓ İz banda transfer edildi (Adım 2/3)";
    public string Step3Message = "3) Bandı beyaz karta aktar";
    public string CompletionMessage = "✓ Parmak izi başarıyla toplandı! (Adım 3/3)";

    private bool userGuided = false;
    private bool modul3TozlamaBasladi = false;

    [Header("Gorev Entegrasyonu")]
    public int TozlamaGorevIndex = -1;
    public int BantGorevIndex = -1;
    public int KartGorevIndex = -1;

    [Header("Modul 3 (Basitlestirilmis Akis)")]
    [Tooltip("True ise: sadece firca ile tozla + fircayi toz kabina gotur; bant/kart adimlari devre disi ve gorev TozlamaGorevIndex tek seferde tamamlanir.")]
    public bool modul3SadeceTozVeKab = false;

    private void Awake()
    {
        // Sahne direkt calistirilinca modul3 flag'i gec set edilebiliyor.
        // Modul3'te parmak izi alani basindan beri gorunsun.
        if (SceneManager.GetActiveScene().name == "egitim_modul3")
            SetModul3Mode(true);
    }

    public void SetModul3Mode(bool enabled)
    {
        modul3SadeceTozVeKab = enabled;
        modul3TozlamaBasladi = false;

        if (ParmakIziGorseli == null)
            ParmakIziGorseli = gameObject;

        if (ParmakIziGorseli != null)
        {
            // Modul3: alan gorunsun; klasik: sadece tozlamadan sonra gorunsun
            ParmakIziGorseli.SetActive(modul3SadeceTozVeKab || mevcutDurum != ParmakIziDurumu.Gizli);
        }
    }

    public enum ParmakIziDurumu
    {
        Gizli,
        Tozlandi,
        BantYapistirildi,
        KartaYerlesti
    }

    public enum IzRengi
    {
        Siyah,
        Beyaz
    }

    private void Start()
    {
        SetModul3Mode(modul3SadeceTozVeKab);

        // Find powder bowl if not assigned
        if (PowderBowlTransform == null)
        {
            GameObject found = GameObject.Find("PowderBowl");
            if (found != null)
                PowderBowlTransform = found.transform;
        }

        userGuided = false;
        hologramPulseTime = 0f;
    }

    private void Update()
    {
        // Animate hologram visibility (Modul3 basit akista bu gorsel "gercek iz" gibi kullaniliyor,
        // hologram/pulse istemiyoruz)
        if (!modul3SadeceTozVeKab
            && mevcutDurum == ParmakIziDurumu.Gizli
            && ParmakIziGorseli != null
            && ParmakIziGorseli.activeInHierarchy)
        {
            AnimateHologramPulse();
        }

        // Auto-follow brush with powder bowl
        if (!modul3SadeceTozVeKab
            && brushTransform != null
            && PowderBowlTransform != null
            && mevcutDurum == ParmakIziDurumu.Gizli)
        {
            FollowBrushWithBowl();
        }
    }

    private void AnimateHologramPulse()
    {
        hologramPulseTime += Time.deltaTime;
        float pulse = Mathf.Sin(hologramPulseTime * HologramPulseSpeed) * 0.5f + 0.5f;

        Vector3 pulseScale = Vector3.one * Mathf.Lerp(1f, HologramMaxScale, pulse);
        ParmakIziGorseli.transform.localScale = pulseScale;

        // Optional: pulse alpha
        var renderer = ParmakIziGorseli.GetComponent<Renderer>();
        if (renderer != null)
        {
            foreach (var mat in renderer.materials)
            {
                Color c = mat.color;
                c.a = Mathf.Lerp(0.5f, 1f, pulse);
                mat.color = c;
            }
        }
    }

    private void FollowBrushWithBowl()
    {
        if (PowderBowlTransform == null) return;

        // Smoothly lerp bowl towards brush position
        PowderBowlTransform.position = Vector3.Lerp(
            PowderBowlTransform.position,
            brushTransform.position,
            Time.deltaTime * BowlFollowSpeed
        );
    }

    public void RegisterBrushGrab(Transform brush)
    {
        // Call this from brush XR grab event
        brushTransform = brush;
        fircaEldeMi = true;

        if (!userGuided && ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(Step1Message, false);
            userGuided = true;
        }
    }

    public void RegisterBrushRelease()
    {
        fircaEldeMi = false;
    }

    public void FircaIleTozla()
    {
        FircaIleTozlaIyilestir();
    }

    private void FircaIleTozlaIyilestir()
    {
        if (!fircaEldeMi) return;
        if (mevcutDurum != ParmakIziDurumu.Gizli) return;
        if (modul3SadeceTozVeKab
            && ModularTaskManager.Instance != null
            && TozlamaGorevIndex >= 0
            && ModularTaskManager.Instance.AktifGorevIndex != TozlamaGorevIndex)
            return;

        mevcutDurum = ParmakIziDurumu.Tozlandi;
        modul3TozlamaBasladi = true;

        if (ParmakIziGorseli != null)
            ParmakIziGorseli.SetActive(true);

        if (modul3SadeceTozVeKab)
        {
            if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
            {
                ModularTaskManager.Instance.uiManager.UyariGoster(
                    "Parmak izi yuzeye uygulandi. Manyetik fircayi <b>toz kabina</b> goturup birakin.",
                    false
                );
            }

            hologramPulseTime = 0f;
            Debug.Log("[FingerprintDusting] Modul3: Tozlama yapildi, toz kabina bekleniyor.");
            return;
        }

        // Show step 1 complete + step 2 guidance
        if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(
                Step1CompleteMessage + ". " + Step2Message,
                false
            );
        }

        if (TozlamaGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.GorevTamamla(TozlamaGorevIndex);
        }

        hologramPulseTime = 0f;
        Debug.Log("[FingerprintDusting] Parmak izi tozlandi.");
    }

    /// <summary>
    /// Modul 3: Firca toz kabina degdiginde / trigger ile cagrilir; gorevi tamamlar.
    /// </summary>
    public void TozFircasiTozKabinaUlasti()
    {
        if (!modul3SadeceTozVeKab) return;
        if (mevcutDurum != ParmakIziDurumu.Tozlandi) return;
        if (!fircaEldeMi) return;
        if (!modul3TozlamaBasladi) return;

        int gorevIndex = TozlamaGorevIndex;
        var mgr = ModularTaskManager.Instance;

        if (mgr != null && gorevIndex >= 0 && mgr.AktifGorevIndex != gorevIndex)
            return;

        if (gorevIndex >= 0 && mgr != null)
        {
            mgr.GorevTamamla(gorevIndex);
            if (gorevIndex < mgr.Gorevler.Count && !mgr.Gorevler[gorevIndex].Tamamlandi)
                return;
        }

        mevcutDurum = ParmakIziDurumu.KartaYerlesti;
        modul3TozlamaBasladi = false;

        Debug.Log("[FingerprintDusting] Modul3: Toz kabina tamamlandi.");
    }

    public void BantYapistir()
    {
        BantYapistirIyilestir();
    }

    private void BantYapistirIyilestir()
    {
        if (modul3SadeceTozVeKab)
            return;

        if (mevcutDurum != ParmakIziDurumu.Tozlandi)
        {
            if (mevcutDurum == ParmakIziDurumu.Gizli)
                Debug.LogWarning("[FingerprintDusting] Once tozlama yapilmali.");
            return;
        }

        mevcutDurum = ParmakIziDurumu.BantYapistirildi;

        // Hide hologram on tape step
        if (ParmakIziGorseli != null)
            ParmakIziGorseli.SetActive(false);

        if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(
                Step2CompleteMessage + ". " + Step3Message,
                false
            );
        }

        if (BantGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.GorevTamamla(BantGorevIndex);
        }

        Debug.Log("[FingerprintDusting] Bant yapistirildi.");
    }

    public void KartaYerlestir(string kartTag)
    {
        KartaYerlestirIyilestir(kartTag);
    }

    private void KartaYerlestirIyilestir(string kartTag)
    {
        if (modul3SadeceTozVeKab)
            return;

        if (mevcutDurum != ParmakIziDurumu.BantYapistirildi) return;

        if (kartTag == DogruKartTag)
        {
            mevcutDurum = ParmakIziDurumu.KartaYerlesti;

            if (KartGorevIndex >= 0 && ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.GorevTamamla(KartGorevIndex);
                if (ModularTaskManager.Instance.uiManager != null)
                    ModularTaskManager.Instance.uiManager.UyariGoster(CompletionMessage, false);
            }

            Debug.Log("[FingerprintDusting] Bant dogru karta yerlestirildi.");
        }
        else
        {
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(
                    "❌ " + YanlisKartMesaji,
                    YanlisKartCezasi
                );
            }

            Debug.LogWarning("[FingerprintDusting] Yanlis renk kart kullanildi.");
        }
    }
}
