using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Koruyucu Ekipman (PPE) Scripti.
/// Galoş, Maske ve Eldiven gibi koruyucu ekipmanlar için ortak kullanılır.
/// Doğru sıra kontrolü yapar: 1.Galoş → 2.Maske → 3.Eldiven
/// 
/// KULLANIM:
/// 1. Masadaki ekipman objesine (veya placeholder'a) bu scripti ekleyin.
/// 2. Inspector'dan EkipmanAdi, EkipmanSirasi ve GiyildigindekiRenk ayarlayın.
/// 3. XR Grab Interactable'ın OnSelectEntered event'ine EkipmaniGiy() bağlayın.
/// 4. Veya objeye Collider(isTrigger) ekleyip otomatik tetikleme kullanın.
/// </summary>
public class PPEItem : MonoBehaviour
{
    [Header("========== EKİPMAN BİLGİLERİ ==========")]
    [Tooltip("Bu ekipmanın PlayerState'e kaydedilecek adı (Örn: Galos, Maske, Eldiven)")]
    public string EkipmanAdi = "Galos";

    [Tooltip("Doğru giyim sırası (1=Galoş, 2=Maske, 3=Eldiven)")]
    public int EkipmanSirasi = 1;

    [Header("========== SIRA KONTROLÜ ==========")]
    [Tooltip("Bu ekipmandan önce giyilmesi GEREKEN ekipmanların adları")]
    public string[] OncekiSartlar;

    [Tooltip("Sıra yanlışsa verilecek ceza puanı")]
    public int SiraHatasiCezasi = -5;

    [Tooltip("Sıra yanlışsa gösterilecek hata mesajı")]
    [TextArea(2, 3)]
    public string SiraHatasiMesaji = "PPE giyim sırası yanlış! Önce doğru sırayı takip edin.";

    [Header("========== GÖREV ENTEGRASYONU ==========")]
    [Tooltip("ModularTaskManager'daki görev index'i (-1 = görevle bağlantı yok)")]
    public int GorevIndex = -1;

    [Header("========== GÖRSEL AYARLAR ==========")]
    [Tooltip("Ekipman giyildiğinde oyuncunun ellerinde/ayaklarında görünecek renk (opsiyonel)")]
    public Color GiyildigindekiRenk = Color.blue;

    [Tooltip("Giyildikten sonra masadaki obje gizlensin mi?")]
    public bool GiyildigindeGizle = true;

    [Header("========== SES ==========")]
    [Tooltip("Giyildiğinde çalınacak ses (opsiyonel)")]
    public AudioClip giyilmeSesi;

    // Tekrar giyilmeyi önle
    private bool giyildi = false;

    /// <summary>
    /// XR Grab event'ine veya UI butonuna bağlanacak ana fonksiyon.
    /// Oyuncu ekipmanı aldığında/tıkladığında çağrılır.
    /// </summary>
    public void EkipmaniGiy()
    {
        if (giyildi) return;

        // Sıra kontrolü — önceki ekipmanlar giyilmiş mi?
        if (OncekiSartlar != null && OncekiSartlar.Length > 0 && PlayerState.Instance != null)
        {
            foreach (string oncekiSart in OncekiSartlar)
            {
                if (!string.IsNullOrEmpty(oncekiSart) && !PlayerState.Instance.SartSaglaniyorMu(oncekiSart))
                {
                    // Sıra hatası — ceza ver
                    if (ModularTaskManager.Instance != null)
                    {
                        ModularTaskManager.Instance.DirekHataVer(SiraHatasiMesaji, SiraHatasiCezasi);
                    }
                    Debug.LogWarning("[PPEItem] Sıra hatası! " + EkipmanAdi + " giyilemez. Eksik: " + oncekiSart);
                    return;
                }
            }
        }

        // ===== EKİPMAN GİYİLDİ =====
        giyildi = true;

        // PlayerState'e kaydet
        if (PlayerState.Instance != null)
        {
            PlayerState.Instance.NesneAktifEt(EkipmanAdi);
        }

        // Ses çal
        if (giyilmeSesi != null)
        {
            AudioSource.PlayClipAtPoint(giyilmeSesi, transform.position);
        }

        // Masadaki objeyi gizle
        if (GiyildigindeGizle)
        {
            gameObject.SetActive(false);
        }

        // Görev entegrasyonu
        if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            // PPE görevleri sadece Modül 1 (PPE) içinde geçerli.
            if (SceneManager.GetActiveScene().name == "egitim_modul1")
                ModularTaskManager.Instance.GorevTamamla(GorevIndex);
        }

        Debug.Log("[PPEItem] " + EkipmanAdi + " giyildi! (Sıra: " + EkipmanSirasi + ")");
    }

    /// <summary>
    /// Trigger zone ile otomatik tetikleme (opsiyonel).
    /// Objeye Collider (isTrigger=true) eklenirse oyuncu yaklaşınca çalışır.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("MainCamera") || other.CompareTag("VRKarakter"))
        {
            EkipmaniGiy();
        }
    }
}
