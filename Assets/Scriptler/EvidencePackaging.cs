using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Delil Paketleme Soket Sistemi.
/// Doğru delil → doğru poşet eşleştirmesini kontrol eder.
/// Kanlı swap → Kağıt Torba, Telefon → Faraday Poşeti, Mermi → Plastik Poşet
/// 
/// KULLANIM:
/// 1. Her poşet objesine XRSocketInteractor ekleyin.
/// 2. Bu scripti aynı objeye ekleyin.  
/// 3. Inspector'dan DogruDelilTag'ı ayarlayın.
/// </summary>
public class EvidencePackaging : MonoBehaviour
{
    [Header("========== PAKET TÜRÜ ==========")]
    [Tooltip("Bu poşetin türü (UI ve log için)")]
    public string PosetTuru = "Kağıt Torba";

    [Header("========== EŞLEŞTİRME ==========")]
    [Tooltip("Bu poşete konması gereken doğru delilin Tag'i")]
    public string DogruDelilTag = "KanliDelil";

    [Tooltip("Yanlış delil konulduğunda ceza")]
    public int YanlisEslesmeCezasi = -25;

    [Tooltip("Yanlış eşleştirme mesajı")]
    [TextArea(2, 3)]
    public string YanlisEslesmeMesaji = "Kritik paketleme hatası! Bu delil bu tür poşete konulamaz, delil çürüyebilir!";

    [Header("========== GÖREV ENTEGRASYONU ==========")]
    [Tooltip("Doğru eşleştirme görevi index'i")]
    public int GorevIndex = -1;

    [Header("========== GÖRSEL ==========")]
    [Tooltip("Doğru eşleştirme sonrası poşetin rengi değişsin mi?")]
    public bool BasariRengiGoster = true;
    public Color basariRengi = Color.green;

    private XRSocketInteractor socketInteractor;
    private bool dogruEslesti = false;

    void Start()
    {
        socketInteractor = GetComponent<XRSocketInteractor>();

        if (socketInteractor != null)
        {
            socketInteractor.selectEntered.AddListener(DelilKonuldu);
        }
        else
        {
            Debug.LogError("[EvidencePackaging] XRSocketInteractor bulunamadı: " + gameObject.name);
        }
    }

    void OnDestroy()
    {
        if (socketInteractor != null)
        {
            socketInteractor.selectEntered.RemoveListener(DelilKonuldu);
        }
    }

    private void DelilKonuldu(SelectEnterEventArgs args)
    {
        if (dogruEslesti) return;

        GameObject konulanDelil = args.interactableObject.transform.gameObject;

        if (konulanDelil.CompareTag(DogruDelilTag))
        {
            // DOĞRU EŞLEŞTİRME
            dogruEslesti = true;

            if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.GorevTamamla(GorevIndex);

            if (BasariRengiGoster)
            {
                Renderer rend = GetComponent<Renderer>();
                if (rend != null) rend.material.color = basariRengi;
            }

            Debug.Log("[EvidencePackaging] Doğru paketleme: " + konulanDelil.name + " → " + PosetTuru);
        }
        else
        {
            // YANLIŞ EŞLEŞTİRME — ciddi ceza
            if (ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.DirekHataVer(YanlisEslesmeMesaji, YanlisEslesmeCezasi);

            Debug.LogWarning("[EvidencePackaging] Yanlış paketleme! " + konulanDelil.name
                + " → " + PosetTuru + " (Beklenen tag: " + DogruDelilTag + ")");
        }
    }

    /// <summary>
    /// Trigger tabanlı alternatif (soket yerine).
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (dogruEslesti) return;
        if (socketInteractor != null) return; // Soket varsa trigger kullanma

        if (other.CompareTag(DogruDelilTag))
        {
            dogruEslesti = true;
            if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.GorevTamamla(GorevIndex);
            Debug.Log("[EvidencePackaging] Trigger ile doğru paketleme: " + other.name);
        }
    }
}
