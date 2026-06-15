using UnityEngine;

/// <summary>
/// Delil Koruma Sistemi.
/// Delilin fiziksel olarak itilmesini, konumunun bozulmasını algılar.
/// Oyuncu delile el veya ayakla temas ederse (XR Grab olmadan) ceza verir.
/// 
/// KULLANIM:
/// 1. Delil objesine (kovan, bıçak vb.) bu scripti ekleyin.
/// 2. Objeye ek bir Collider (isTrigger=true) ekleyin (koruma alanı).
/// 3. Delil itilirse veya konumu değişirse otomatik algılar.
/// </summary>
public class EvidenceProtection : MonoBehaviour
{
    [Header("========== KORUMA AYARLARI ==========")]
    [Tooltip("Delilin konumu şu kadar birimden fazla değişirse ihlal sayılır")]
    public float KonumDegisimEsigi = 0.05f;

    [Tooltip("Delile izinsiz dokunulduğunda verilecek ceza")]
    public int DokunmaCezasi = -20;

    [Tooltip("Delil itildiğinde gösterilecek hata mesajı")]
    [TextArea(2, 3)]
    public string DokunmaHataMesaji = "Delilin konumu değiştirildi! Delillere dokunmadan önce prosedürleri uygulayın.";

    [Header("========== İZİN SİSTEMİ ==========")]
    [Tooltip("Bu delile dokunulabilmesi için PlayerState'de aktif olması gereken ekipmanlar")]
    public string[] GerekenEkipmanlar;

    [Tooltip("Bu delile dokunulmadan önce tamamlanması gereken görev index'i (-1 = kontrolsüz)")]
    public int GerekenGorevIndex = -1;

    [Header("========== NUMARATÖR KONTROLÜ ==========")]
    [Tooltip("Bu delilin yanına numaratör yerleştirildi mi? (NumeratorSocket tarafından set edilir)")]
    public bool NumeratorYerlestirildi = false;

    [Tooltip("Numaratör zorunlu mu? Yoksa sadece ekipmanla dokunulabilir mi?")]
    public bool NumeratorZorunlu = false;

    [Tooltip("Numaratör eksikse gösterilecek mesaj")]
    public string NumeratorEksikMesaji = "Önce delilin yanına numaratör yerleştirin!";

    // Başlangıç konumu (displacement tracking)
    private Vector3 baslangicKonumu;
    private bool ihlalKayitli = false;
    private bool dokunmaIzniVar = false;

    void Start()
    {
        baslangicKonumu = transform.position;
    }

    void Update()
    {
        // Konum değişimi kontrolü (fizikle itilme algılama)
        if (!ihlalKayitli && Vector3.Distance(transform.position, baslangicKonumu) > KonumDegisimEsigi)
        {
            KonumIhlali();
        }
    }

    /// <summary>
    /// XR Grab Interactable'ın OnSelectEntered event'ine bağlanır.
    /// Delil alınmaya çalışıldığında prosedür kontrolü yapar.
    /// </summary>
    public void DelileDokunmaDenemesi()
    {
        if (dokunmaIzniVar) return; // Zaten izin verilmiş

        bool izinVer = true;
        string engelMesaji = "";

        // 1. Ekipman kontrolü
        if (GerekenEkipmanlar != null && GerekenEkipmanlar.Length > 0 && PlayerState.Instance != null)
        {
            foreach (string ekipman in GerekenEkipmanlar)
            {
                if (!string.IsNullOrEmpty(ekipman) && !PlayerState.Instance.SartSaglaniyorMu(ekipman))
                {
                    izinVer = false;
                    engelMesaji = "Eksik ekipman: " + ekipman + "! Delile dokunmadan önce tüm PPE'leri giyin.";
                    break;
                }
            }
        }

        // 2. Görev kontrolü
        if (izinVer && GerekenGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            if (!ModularTaskManager.Instance.GorevTamamlandiMi(GerekenGorevIndex))
            {
                izinVer = false;
                engelMesaji = "Bu delile dokunmak için önce sıradaki görevleri tamamlayın!";
            }
        }

        // 3. Numaratör kontrolü
        if (izinVer && NumeratorZorunlu && !NumeratorYerlestirildi)
        {
            izinVer = false;
            engelMesaji = NumeratorEksikMesaji;
        }

        if (!izinVer)
        {
            // İzin yok — ceza ver
            if (ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.DirekHataVer(engelMesaji, DokunmaCezasi);
            Debug.LogWarning("[EvidenceProtection] Dokunma engellendi: " + engelMesaji);
        }
        else
        {
            dokunmaIzniVar = true;
            Debug.Log("[EvidenceProtection] Delile dokunma izni verildi: " + gameObject.name);
        }
    }

    /// <summary>
    /// Delilin konumu fiziksel olarak değiştiğinde çağrılır.
    /// </summary>
    private void KonumIhlali()
    {
        ihlalKayitli = true;

        if (ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.DirekHataVer(DokunmaHataMesaji, DokunmaCezasi);
        }

        Debug.LogWarning("[EvidenceProtection] Konum ihlali! " + gameObject.name
            + " orijinal: " + baslangicKonumu + " şimdi: " + transform.position);
    }

    /// <summary>
    /// Dışarıdan izin vermek için (örn: tüm prosedürler tamamlandığında).
    /// </summary>
    public void DokunmaIzniVer()
    {
        dokunmaIzniVar = true;
    }

    /// <summary>
    /// Numaratör yerleştirildiğinde NumeratorSocket tarafından çağrılır.
    /// </summary>
    public void NumeratorYerlesti()
    {
        NumeratorYerlestirildi = true;
        Debug.Log("[EvidenceProtection] Numaratör yerleştirildi: " + gameObject.name);
    }
}
