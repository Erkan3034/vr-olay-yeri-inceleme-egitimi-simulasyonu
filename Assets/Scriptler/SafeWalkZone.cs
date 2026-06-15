using UnityEngine;
using Unity.XR.CoreUtils;

/// <summary>
/// Güvenli Yürüyüş Yolu Kontrolü.
/// Olay yerinde "güvenli olmayan" bölgelere (ayak izleri, delil alanları) 
/// oyuncu basarsa ceza verir.
/// 
/// KULLANIM: Bu scripti YASAK BÖLGE objelerine ekleyin (güvenli yola değil!).
/// Objeye BoxCollider (isTrigger=true) ekleyin.
/// Oyuncu bu bölgeye girerse ceza alır ve geri itilir.
/// </summary>
public class SafeWalkZone : MonoBehaviour
{
    [Header("========== CEZA AYARLARI ==========")]
    [Tooltip("Yasak bölgeye girildiğinde verilecek ceza")]
    public int CezaPuani = -10;

    [Tooltip("Yasak bölgeye girildiğinde gösterilecek hata mesajı")]
    [TextArea(2, 3)]
    public string HataMesaji = "Olay yeri rotası ihlali! Güvenli yürüyüş yolundan çıkmayın.";

    [Header("========== GERİ İTME ==========")]
    [Tooltip("Oyuncuyu yasak bölgeden geri itsín mi?")]
    public bool GeriIt = true;

    [Tooltip("Geri itilecek güvenli nokta (Boşsa oyuncu olduğu yerde kalır)")]
    public Transform GeriItmeNoktasi;

    [Tooltip("Hiyerarşideki XR Origin objesi (geri itme için) Atanmazsa otomatik olarak bulunur.")]
    public GameObject xrOrigin;

    [Header("========== TEKRAR KONTROLÜ ==========")]
    [Tooltip("Aynı bölge için art arda ceza vermeyi önlemek için bekleme süresi (saniye)")]
    public float CezaBeklemeSuresi = 3f;

    [Header("========== GÜVENLİK AYARLARI ==========")]
    [Tooltip("Sahne başlangıcında bu kadar saniye boyunca kontrol YAPILMAZ (spawn koruması)")]
    public float BaslangicKorumasiSuresi = 3f;

    [Tooltip("İki geri itme arasındaki minimum süre (saniye) — hareket donmasını önler")]
    public float GeriItmeCooldown = 0.5f;

    private float sonCezaZamani = -999f;
    private float sonGeriItmeZamani = -999f;
    private float sahneBaslangicZamani;
    private Collider bolgeCollider;

    private void Start()
    {
        bolgeCollider = GetComponent<Collider>();
        sahneBaslangicZamani = Time.time;
        FindXROrigin();
    }

    private void FindXROrigin()
    {
        if (xrOrigin != null) return;
        var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (origin != null) xrOrigin = origin.gameObject;
    }

    private void Update()
    {
        if (bolgeCollider == null) return;
        if (xrOrigin == null) { FindXROrigin(); if (xrOrigin == null) return; }

        // === SPAWN KORUMASI: Sahne yeni yüklendiyse kontrol yapma ===
        if (Time.time - sahneBaslangicZamani < BaslangicKorumasiSuresi) return;

        // Oyuncunun başının pozisyonu
        Transform cameraTransform = Camera.main != null ? Camera.main.transform : xrOrigin.transform;
        Vector3 playerPos = cameraTransform.position;

        // Eger geri itme noktasidaysa veya cok yakinsa, tetikleme. (Donguye girmemesi icin)
        if (GeriIt && GeriItmeNoktasi != null)
        {
            if (Vector3.Distance(new Vector3(playerPos.x, 0, playerPos.z), new Vector3(GeriItmeNoktasi.position.x, 0, GeriItmeNoktasi.position.z)) < 0.5f)
                return;
        }

        // Oyuncu collider'ın içinde mi? (ClosestPoint icindeyse kendisine, disindaysa kosesine doner)
        Vector3 closest = bolgeCollider.ClosestPoint(playerPos);
        if (Vector3.Distance(closest, playerPos) < 0.05f) 
        {
            IhlalKontrol();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // === SPAWN KORUMASI ===
        if (Time.time - sahneBaslangicZamani < BaslangicKorumasiSuresi) return;

        // Tetikleyici artik Update tarafindan da desteklendigi icin ekstra güvenlik saglar
        if (IsPlayer(other)) IhlalKontrol();
    }

    private bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") || other.CompareTag("MainCamera") || other.CompareTag("VRKarakter") || 
               other.GetComponent<CharacterController>() != null || other.GetComponentInParent<CharacterController>() != null;
    }

    private void IhlalKontrol()
    {

        // 1. GERİ İTME (Cooldown ile — sürekli itme döngüsünü önler)
        if (GeriIt && GeriItmeNoktasi != null && xrOrigin != null)
        {
            // === COOLDOWN KONTROLÜ: Art arda geri itmeyi önle ===
            if (Time.time - sonGeriItmeZamani < GeriItmeCooldown) return;

            // VR Room-Scale desteği: Origin'i değil, kamerayı GeriItmeNoktasi'na getirmeliyiz.
            // Aksi takdirde oyuncu fiziksel olarak yürürse, Origin zaten güvenli noktada olduğu için itme çalışmaz.
            Transform cameraTransform = Camera.main != null ? Camera.main.transform : xrOrigin.transform;
            Vector3 offset = cameraTransform.position - xrOrigin.transform.position;
            offset.y = 0; // Yüksekliği (Y ekseni) koruyalım, sadece yatayda itelim.

            Vector3 hedefOriginKonumu = GeriItmeNoktasi.position - offset;

            // Eğer kamera zaten hedefe çok yakınsa tekrar itme (titremeyi önlemek için)
            if (Vector3.Distance(new Vector3(cameraTransform.position.x, 0, cameraTransform.position.z), 
                                 new Vector3(GeriItmeNoktasi.position.x, 0, GeriItmeNoktasi.position.z)) > 0.15f)
            {
                // CharacterController varsa geçici olarak kapatmalıyız, yoksa teleport engellenebilir.
                CharacterController cc = xrOrigin.GetComponent<CharacterController>();
                bool ccWasEnabled = cc != null && cc.enabled;
                
                try
                {
                    if (ccWasEnabled) cc.enabled = false;
                    xrOrigin.transform.position = hedefOriginKonumu;
                }
                finally
                {
                    // try-finally ile CharacterController'ın MUTLAKA geri açılmasını garanti ediyoruz
                    if (ccWasEnabled && cc != null) cc.enabled = true;
                }

                sonGeriItmeZamani = Time.time;
                Debug.Log("[SafeWalkZone] Oyuncu hassas şekilde (Room-Scale) geri itildi.");
            }
        }

        // 2. CEZA VE UYARI (Sadece bekleme süresi dolunca)
        if (Time.time - sonCezaZamani >= CezaBeklemeSuresi)
        {
            sonCezaZamani = Time.time;

            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(HataMesaji, CezaPuani);
            }
            else
            {
                Debug.LogWarning("[SafeWalkZone] ModularTaskManager bulunamadı! Ceza verilemedi.");
            }
            Debug.Log("[SafeWalkZone] Rota ihlali algılandı: " + gameObject.name);
        }
    }
}
