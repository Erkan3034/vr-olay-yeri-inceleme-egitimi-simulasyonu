using UnityEngine;
using System;
using System.Collections;
[RequireComponent(typeof(Collider))]
public class FotografGorevAlani : MonoBehaviour
{
    [Header("Görev Ayarları")]
    [Tooltip("Bu alan fotoğraf çekilince hangi görevi (ModularTaskManager içindeki Index) tamamlayacak?")]
    public int gorevIndex = -1;

    [Header("Açı Kontrolü (Opsiyonel)")]
    [Tooltip("Eğer boş bırakılmazsa, karakter bu alanın içindeyken fotoğraf makinesinin bu objeye dönük olması zorunlu tutulur.")]
    public Transform bakilmasiGerekenHedef;
    [Tooltip("Kameranın hedefe bakma toleransı (0 = mükemmel isabet, 180 = her yere bakabilir, önerilen 45)")]
    public float maksimumBakisAcisi = 45f;

    [Header("Görsel Yönlendirme (Hologram)")]
    [Tooltip("İsteğe bağlı: Kutunun ortasında duracak şeffaf hologram obje (örneğin ufak bir kamera veya sembol).")]
    public GameObject hologramObje;
    [Tooltip("Kameranın fotoğrafı kabul etmesi için holograma ne kadar yaklaşması gerektiği (metre).")]
    public float hologramTemasMesafesi = 0.4f;

    [Header("Fotoğraf Ayarları - Yükleme Oranı")]
    [Tooltip("Firebase'e giderken JPG kalitesi (Çok yüksek verirseniz veritabanı yavaşlar)")]
    [Range(10, 100)] public int fotoKalitesi = 40;

    private bool makineAlanIcindeMi = false;
    private bool hataSinyaliVeriyor = false;

    void Start()
    {
        // Collider'ı otomatik olarak isTrigger yapar
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true; 
    }

    void OnEnable()
    {
        FotografMakinesi.OnFotografCekildi += HandleFotografCekildi;
    }

    void OnDisable()
    {
        FotografMakinesi.OnFotografCekildi -= HandleFotografCekildi;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Eğer makinenin ana objesi tetikleyiciye girerse algıla
        if (other.GetComponentInParent<FotografMakinesi>() != null)
        {
            makineAlanIcindeMi = true;
            
            // Kullanıcıya UI üzerinden bilgi ver
            if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null && !ModularTaskManager.Instance.GorevTamamlandiMi(gorevIndex))
            {
                ModularTaskManager.Instance.uiManager.ShowSuccess("Pozisyon Doğru! Kamerayı önündeki hologramın üzerine getir ve tıkla.");
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<FotografMakinesi>() != null)
        {
            makineAlanIcindeMi = false;
        }
    }

    void Update()
    {
        // Hologram objesini sürekli yanıp söndür
        if (hologramObje != null)
        {
            Color hedefRenk;
            float hiz;
            float minimumGörünürlük;

            // Eğer bir hata varsa (Uzaklık veya Açı) 1.5 saniyeliğine hızla kırmızı yanıp sönsün
            if (hataSinyaliVeriyor)
            {
                hedefRenk = Color.red;
                hiz = 15f; 
                minimumGörünürlük = 0.5f;
            }
            else
            {
                // Normal durum: İçindeyse yeşil, dışındaysa sarı
                hedefRenk = makineAlanIcindeMi ? Color.green : Color.yellow;
                hiz = makineAlanIcindeMi ? 4f : 2f;
                minimumGörünürlük = makineAlanIcindeMi ? 0.6f : 0.2f;
            }

            hedefRenk.a = minimumGörünürlük + Mathf.PingPong(Time.time * hiz, 1f - minimumGörünürlük);

            Renderer[] renderers = hologramObje.GetComponentsInChildren<Renderer>();
            
            // Eğer modelin birden fazla render'ı varsa (kamera gövdesi, lens vb.) hepsine uygula
            bool rendererBulundu = false;
            foreach (Renderer r in renderers)
            {
                rendererBulundu = true;
                if (r is SpriteRenderer sr)
                    sr.color = hedefRenk;
                else
                    r.material.color = hedefRenk;
            }

            if (!rendererBulundu) 
            {
                // Eğer Canvas resmi kullanılmışsa
                UnityEngine.UI.Image img = hologramObje.GetComponentInChildren<UnityEngine.UI.Image>();
                if (img != null) img.color = hedefRenk;
            }
        }
    }

    private void HandleFotografCekildi(FotografMakinesi makine, Texture2D cekilenGorsel)
    {
        // 1. Makine bu alanın içinde mi? Değilse boşver.
        if (!makineAlanIcindeMi) return;

        if (gorevIndex < 0) 
        {
            Debug.LogError($"[KRİTİK HATA] {gameObject.name} objesindeki FotografGorevAlani scriptinde 'Gorev Index' -1 olarak kalmış! Lütfen Inspector'dan doğru görev numarasını (Örn: 4) yazın.");
            StartCoroutine(HataSinyali());
            return;
        }

        // 2. Holograma temas (Mesafe) Kontrolü
        if (hologramObje != null)
        {
            float mesafe = Vector3.Distance(makine.transform.position, hologramObje.transform.position);
            if (mesafe > hologramTemasMesafesi)
            {
                Debug.LogWarning($"[HATA - UZAKLIK] Kamera holograma çok uzak! Mesafe: {mesafe}m (Gereken max: {hologramTemasMesafesi}m)");
                if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
                    ModularTaskManager.Instance.uiManager.ShowWarning("Fotoğraf Çekilemedi! Lütfen kamerayı havadaki kamera (hologramın) tam üzerine getirin.");
                
                StartCoroutine(HataSinyali());
                return;
            }
        }

        // 3. Makine istenen hedefe doğru mu bakıyor (Eğer bir hedef atanmışsa)?
        if (bakilmasiGerekenHedef != null && makine.makineKamerasi != null)
        {
            Vector3 hedefeGidenYon = (bakilmasiGerekenHedef.position - makine.makineKamerasi.transform.position).normalized;
            Vector3 kameraninBaktigiYon = makine.makineKamerasi.transform.forward;

            float aciFarki = Vector3.Angle(kameraninBaktigiYon, hedefeGidenYon);

            if (aciFarki > maksimumBakisAcisi)
            {
                Debug.LogWarning($"[HATA - AÇI] Fotoğraf çekildi ama açı hatalı! Gerekense: <{maksimumBakisAcisi}, Mevcut Açı: {aciFarki}");
                if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.uiManager != null)
                    ModularTaskManager.Instance.uiManager.ShowWarning($"Açı hatalı ({Mathf.Round(aciFarki)} derece sapma). Kamerayı tam {bakilmasiGerekenHedef.name} objesine çevir.");
                
                StartCoroutine(HataSinyali());
                return;
            }
        }

        // 4. ModularTaskManager aracılığıyla görevi tamamla
        if (ModularTaskManager.Instance != null)
        {
            if (!ModularTaskManager.Instance.GorevTamamlandiMi(gorevIndex))
            {
                // 5. Görseli Firebase için Base64 (JPG) Koduna Çevir 
                byte[] jpgData = cekilenGorsel.EncodeToJPG(fotoKalitesi);
                string base64Format = Convert.ToBase64String(jpgData);

                // 6. Sisteme fotoğrafı kaydet ve görevi tetikle
                ModularTaskManager.Instance.FotografKaydet(gorevIndex, base64Format);
                ModularTaskManager.Instance.GorevTamamla(gorevIndex); // Bu işlem eldiven vs. eksikse görevi tamamlamaz!

                // ŞART KONTROLÜ: Eğer hata yapmadıysa (Galoş/Eldiven vs. tamamsa) görev gerçekten tamamlanır.
                if (ModularTaskManager.Instance.GorevTamamlandiMi(gorevIndex))
                {
                    Debug.Log($"[FotografGorevAlani] Fotoğraf görevi {gorevIndex} BAŞARILI!");
                    // Görev SAHİDEN bittiğine göre bu tetikleyicinin işi bitti.
                    this.gameObject.SetActive(false);
                } 
                else
                {
                    // Görev tamamlanamadı (Büyük ihtimalle "Maske takmadın" uyarısı fırlatıldı)
                    // Hata mesajını zaten GameManager veriyor, bir de kırmızı flash çaktıralım.
                    StartCoroutine(HataSinyali());
                }
            }
        }
    }

    private IEnumerator HataSinyali()
    {
        hataSinyaliVeriyor = true;
        yield return new WaitForSeconds(1.5f);
        hataSinyaliVeriyor = false;
    }
}
