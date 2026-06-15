using UnityEngine;

/// <summary>
/// Adli Mühür Bandı Mekaniği.
/// Poşetlerin ağzına mühür bandı sürterek kapatma işlemi.
/// 
/// KULLANIM:
/// 1. Bu scripti poşet objesine ekleyin.
/// 2. Poşetin ağzına bir Collider (isTrigger=true) yerleştirin.
/// 3. Mühür bandı objesine "MuhurBandi" tag'ı verin.
/// 4. Oyuncu bandı sürüklediğinde trigger tetiklenir.
/// </summary>
public class SealingMechanic : MonoBehaviour
{
    [Header("========== MÜHÜR AYARLARI ==========")]
    [Tooltip("Mühür bandı objesinin tag'i")]
    public string MuhurBandiTag = "MuhurBandi";

    [Tooltip("Mühürlendiğinde görünecek görsel (bant görseli, başlangıçta gizli)")]
    public GameObject MuhurGorseli;

    [Tooltip("Mühürleme başarılı olduğunda poşetin rengi değişsin mi?")]
    public bool RenkDegistir = true;
    public Color muhurluRenk = new Color(0.2f, 0.8f, 0.2f, 0.9f);

    [Header("========== ÖN KOŞUL ==========")]
    [Tooltip("Mühürlemeden önce bu poşetin dolu olması gerekiyor mu?")]
    public bool PosetDoluOlmali = true;

    [Tooltip("Bağlantılı EvidencePackaging scripti (poşetin doluluk kontrolü için)")]
    public EvidencePackaging baglantiliPoset;

    [Header("========== GÖREV ENTEGRASYONU ==========")]
    [Tooltip("Mühürleme görevi index'i")]
    public int GorevIndex = -1;

    // Durum
    private bool muhurlendiMi = false;

    void Start()
    {
        if (MuhurGorseli != null)
            MuhurGorseli.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (muhurlendiMi) return;

        if (!other.CompareTag(MuhurBandiTag)) return;

        // Ön koşul: Poşet dolu mu?
        if (PosetDoluOlmali && baglantiliPoset != null)
        {
            // EvidencePackaging'in doğru eşleşip eşleşmediğini kontrol et
            // (dogruEslesti private olduğu için GorevIndex'ten kontrol ederiz)
            if (baglantiliPoset.GorevIndex >= 0 && ModularTaskManager.Instance != null)
            {
                if (!ModularTaskManager.Instance.GorevTamamlandiMi(baglantiliPoset.GorevIndex))
                {
                    if (ModularTaskManager.Instance != null)
                    {
                        ModularTaskManager.Instance.DirekHataVer(
                            "Boş poşet mühürlenemez! Önce delili poşete koyun.", -5);
                    }
                    return;
                }
            }
        }

        // MÜHÜRLEME BAŞARILI
        muhurlendiMi = true;

        // Görsel
        if (MuhurGorseli != null)
            MuhurGorseli.SetActive(true);

        if (RenkDegistir)
        {
            Renderer rend = GetComponent<Renderer>();
            if (rend != null) rend.material.color = muhurluRenk;
        }

        // Görev
        if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.GorevTamamla(GorevIndex);

        Debug.Log("[SealingMechanic] Poşet başarıyla mühürlendi: " + gameObject.name);
    }
}
