using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Text.RegularExpressions;

/// <summary>
/// Numaratör Soket Eşleştirme Sistemi.
/// Delillerin yanına doğru numaratör çadırlarının yerleştirilmesini kontrol eder.
/// XRSocketInteractor kullanır.
/// 
/// KULLANIM:
/// 1. Delilin yanına boş bir GameObject ekleyin, XRSocketInteractor component'ı verin.
/// 2. Bu scripti aynı objeye ekleyin.
/// 3. Inspector'dan DogruNumeratorTag'ı ayarlayın (Örn: "Numerator_1").
/// 4. İlgili EvidenceProtection scriptine referans verin.
/// </summary>
public class NumeratorSocket : MonoBehaviour
{
    [Header("========== EŞLEŞTIRME ==========")]
    [Tooltip("Bu sokete girmesi gereken doğru numaratörün Tag'i")]
    public string DogruNumeratorTag = "Numerator_1";

    [Tooltip("Yanlış numaratör yerleştirildiğinde ceza")]
    public int YanlisEslesmeCezasi = -10;

    [Tooltip("Yanlış eşleştirme mesajı")]
    public string YanlisEslesmeMesaji = "Yanlış numaratör! Bu delil için doğru numarayı kullanın.";

    [Header("========== BAĞLANTILAR ==========")]
    [Tooltip("Bu numaratörün koruyacağı delilin EvidenceProtection scripti")]
    public EvidenceProtection baglantiliDelil;

    [Tooltip("ModularTaskManager'daki görev index'i (-1 = görevle bağlantı yok)")]
    public int GorevIndex = -1;

    [Header("========== GÖRSEL ==========")]
    [Tooltip("Doğru yerleştirildiğinde soketin rengi değişsin mi?")]
    public bool BasariRengiGoster = true;

    private XRSocketInteractor socketInteractor;
    private bool dogruYerlestirildi = false;

    void Start()
    {
        socketInteractor = GetComponent<XRSocketInteractor>();

        // Inspector'da boş kalırsa, DogruNumeratorTag içindeki numaradan otomatik görev index üret.
        // Modül 2 için: Numerator_1 -> 0, Numerator_2 -> 1, Numerator_3 -> 2
        if (GorevIndex < 0)
        {
            // Önce tag'den, yoksa soketin kendi isminden türet
            int n = ExtractFirstNumber(DogruNumeratorTag);
            if (n <= 0) n = ExtractFirstNumber(gameObject.name);
            if (n > 0) GorevIndex = n - 1;
        }

        if (socketInteractor != null)
        {
            socketInteractor.selectEntered.AddListener(NumeratorYerlestirildi);
            socketInteractor.selectExited.AddListener(NumeratorCikarildi);
        }
        else
        {
            Debug.LogError("[NumeratorSocket] XRSocketInteractor bulunamadı: " + gameObject.name);
        }
    }

    void OnDestroy()
    {
        if (socketInteractor != null)
        {
            socketInteractor.selectEntered.RemoveListener(NumeratorYerlestirildi);
            socketInteractor.selectExited.RemoveListener(NumeratorCikarildi);
        }
    }

    private void NumeratorYerlestirildi(SelectEnterEventArgs args)
    {
        if (dogruYerlestirildi) return;

        GameObject yerlestirilen = args.interactableObject.transform.gameObject;

        // Eşleştirme: Tag'ler VCS/merge sonrası bozulabiliyor veya tanımsız olabiliyor.
        // Bu yüzden önce tag ile deneriz, olmazsa isimdeki numara ile fallback yaparız.
        bool matched = false;
        if (!string.IsNullOrEmpty(DogruNumeratorTag))
        {
            try
            {
                matched = yerlestirilen.CompareTag(DogruNumeratorTag);
            }
            catch
            {
                matched = false;
            }
        }

        if (!matched)
        {
            int expected = ExtractFirstNumber(DogruNumeratorTag);
            int got = ExtractFirstNumber(yerlestirilen.name);
            if (expected > 0 && got > 0)
                matched = expected == got;
        }

        if (matched)
        {
            // DOĞRU EŞLEŞTİRME
            dogruYerlestirildi = true;

            // Bağlantılı delile haber ver
            if (baglantiliDelil != null)
            {
                baglantiliDelil.NumeratorYerlesti();
            }

            // Görev tamamla
            if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.GorevTamamla(GorevIndex);
            }

            // Görsel geri bildirim
            if (BasariRengiGoster)
            {
                Renderer rend = GetComponent<Renderer>();
                if (rend != null) rend.material.color = Color.green;
            }

            Debug.Log("[NumeratorSocket] Doğru numaratör yerleştirildi: " + DogruNumeratorTag);
        }
        else
        {
            // YANLIŞ EŞLEŞTİRME — ceza ver
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(YanlisEslesmeMesaji, YanlisEslesmeCezasi);
            }

            Debug.LogWarning("[NumeratorSocket] Yanlış numaratör! Beklenen: " + DogruNumeratorTag
                + " Gelen: " + yerlestirilen.tag);
        }
    }

    private static int ExtractFirstNumber(string s)
    {
        if (string.IsNullOrEmpty(s)) return -1;
        var m = Regex.Match(s, @"(\d+)");
        if (!m.Success) return -1;
        if (int.TryParse(m.Groups[1].Value, out int n)) return n;
        return -1;
    }

    private void NumeratorCikarildi(SelectExitEventArgs args)
    {
        // Doğru yerleştirildikten sonra çıkarılırsa uyarı ver (opsiyonel)
        if (dogruYerlestirildi)
        {
            Debug.LogWarning("[NumeratorSocket] Numaratör çıkarıldı! " + DogruNumeratorTag);
        }
    }
}
