using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Biyolojik delil toplama icin swap mekanigi.
/// Kuruma bar ile profesyonel UI, renk gradient (kirmizi->sari->yesil), adim-adim yonlendirme.
/// </summary>
public class SwabMechanic : MonoBehaviour
{
    [Header("Swap Durumlari")]
    public SwapDurumu mevcutDurum = SwapDurumu.Kuru;

    [Header("Kuruma Ayarlari")]
    public float KurumaSuresi = 5f;
    public Image KurumaBarUI;
    public GameObject KurumaBarCanvas;
    public TextMeshProUGUI KurumaProgressLabel;

    [Header("Ceza Ayarlari")]
    public int IslakTupeCezasi = -15;
    public string IslakTupeMesaji = "Islak swap direkt tupe konulamaz! Once 5 saniye kurutun.";

    [Header("Gorev Entegrasyonu")]
    public int KanAlimGorevIndex = -1;
    public int TupeKoymaGorevIndex = -1;

    [Header("UI Rehberlik Mesajlari")]
    public string Step1StartMessage = "Kan lekesine swap uygulanmistir. Otomatik kuruma baslatildi...";
    public string Step1CompleteMessage = "✓ Kan ornegi kurudu (Adim 1/2). Simdi numune deney tupune guvenle yerlestirebilirsiniz.";

    private float kurumaProgress = 0f;
    private Color[] dryingColors;
    private bool kurumaMesajiGosterildi = false;
    [HideInInspector] public bool eldeMi = false;

    public enum SwapDurumu
    {
        Kuru,
        Islak,
        Kuruyor,
        Kurumus,
        Tamamlandi
    }

    private void Start()
    {
        var grab = GetComponent<XRGrabInteractable>();
        if (grab != null)
        {
            grab.selectEntered.AddListener(_ => eldeMi = true);
            grab.selectExited.AddListener(_ => eldeMi = false);
        }

        if (KurumaBarCanvas == null)
        {
            Transform canvasTransform = transform.root.Find("KurumaBarCanvas");
            if (canvasTransform == null)
                canvasTransform = transform.Find("KurumaBarCanvas");

            if (canvasTransform != null)
                KurumaBarCanvas = canvasTransform.gameObject;
        }

        if (KurumaBarUI == null && KurumaBarCanvas != null)
            KurumaBarUI = KurumaBarCanvas.GetComponentInChildren<Image>(true);

        if (KurumaProgressLabel == null && KurumaBarCanvas != null)
        {
            var labels = KurumaBarCanvas.GetComponentsInChildren<TextMeshProUGUI>();
            if (labels.Length > 0)
                KurumaProgressLabel = labels[0];
        }

        if (TupeKoymaGorevIndex == KanAlimGorevIndex && KanAlimGorevIndex >= 0)
            TupeKoymaGorevIndex = KanAlimGorevIndex + 1;

        if (KurumaBarCanvas != null)
            KurumaBarCanvas.SetActive(false);

        InitializeDryingColors();
        kurumaMesajiGosterildi = false;
    }

    private void InitializeDryingColors()
    {
        dryingColors = new Color[]
        {
            new Color(1f, 0f, 0f),     // Red (0%)
            new Color(1f, 1f, 0f),     // Yellow (50%)
            new Color(0f, 1f, 0f)      // Green (100%)
        };
    }

    private void Update()
    {
        if (mevcutDurum != SwapDurumu.Kuruyor) return;

        kurumaProgress += Time.deltaTime / KurumaSuresi;
        UpdateDryingVisualsLerp();

        if (kurumaProgress >= 1f)
        {
            mevcutDurum = SwapDurumu.Kurumus;
            if (KurumaBarCanvas != null)
                KurumaBarCanvas.SetActive(false);

            if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
                ModularTaskManager.Instance.uiManager.ShowSuccess(Step1CompleteMessage);

            Debug.Log("[SwabMechanic] Swap kurudu! Artik tupe konabilir.");
        }
    }

    private void UpdateDryingVisualsLerp()
    {
        if (KurumaBarUI == null) return;

        // Color gradient calculation: Red -> Yellow -> Green
        float colorT = kurumaProgress;
        Color targetColor;

        if (colorT < 0.5f)
            targetColor = Color.Lerp(dryingColors[0], dryingColors[1], colorT * 2f);
        else
            targetColor = Color.Lerp(dryingColors[1], dryingColors[2], (colorT - 0.5f) * 2f);

        KurumaBarUI.color = targetColor;
        KurumaBarUI.fillAmount = Mathf.Clamp01(kurumaProgress);

        // Update progress label
        if (KurumaProgressLabel != null)
            KurumaProgressLabel.text = $"Kuruma: {Mathf.RoundToInt(kurumaProgress * 100)}%";
    }

    public void KanaSurt()
    {
        if (mevcutDurum != SwapDurumu.Kuru) return;

        mevcutDurum = SwapDurumu.Islak;

        Renderer rend = GetComponent<Renderer>();
        if (rend != null) rend.material.color = new Color(0.8f, 0.1f, 0.1f);

        if (KanAlimGorevIndex >= 0 && ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.GorevTamamla(KanAlimGorevIndex);

        Debug.Log("[SwabMechanic] Swap kana suruldu! Kuruma otomatik basliyor...");
        KurumayiBaslat();
    }

    public void KurumayiBaslat()
    {
        if (mevcutDurum != SwapDurumu.Islak) return;

        mevcutDurum = SwapDurumu.Kuruyor;
        kurumaProgress = 0f;
        kurumaMesajiGosterildi = false;

        if (KurumaBarCanvas != null)
            KurumaBarCanvas.SetActive(true);

        if (KurumaBarUI != null)
        {
            KurumaBarUI.fillAmount = 0f;
            KurumaBarUI.color = dryingColors[0]; // Start with red
        }

        // Show initial step guidance
        if (!kurumaMesajiGosterildi && ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
        {
            ModularTaskManager.Instance.uiManager.UyariGoster(Step1StartMessage, false);
            kurumaMesajiGosterildi = true;
        }

        Debug.Log("[SwabMechanic] Kuruma bari acildi.");
    }

    public void TupeKoy()
    {
        switch (mevcutDurum)
        {
            case SwapDurumu.Kuru:
                Debug.LogWarning("[SwabMechanic] Bos swap tupe konulamaz!");
                break;

            case SwapDurumu.Islak:
            case SwapDurumu.Kuruyor:
                if (ModularTaskManager.Instance != null)
                    ModularTaskManager.Instance.DirekHataVer(IslakTupeMesaji, IslakTupeCezasi);
                break;

            case SwapDurumu.Kurumus:
                if (TupeKoymaGorevIndex >= 0 && ModularTaskManager.Instance != null)
                {
                    ModularTaskManager.Instance.GorevTamamla(TupeKoymaGorevIndex);

                    if (!ModularTaskManager.Instance.Gorevler[TupeKoymaGorevIndex].Tamamlandi)
                        return;
                }

                mevcutDurum = SwapDurumu.Tamamlandi;
                gameObject.SetActive(false);
                Debug.Log("[SwabMechanic] Basarili!");
                break;
        }
    }
}
