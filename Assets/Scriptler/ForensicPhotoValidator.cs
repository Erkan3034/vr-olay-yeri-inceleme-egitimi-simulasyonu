using UnityEngine;

/// <summary>
/// Adli Fotoğraf Doğrulama Sistemi.
/// Mevcut FotografMakinesi.cs'e DOKUNMADAN, fotoğraf kurallarını kontrol eder:
/// 1. Önce geniş açı fotoğraf çekilmeli
/// 2. Yakın plan için delilin yanına Adli Cetvel bırakılmalı
/// 3. Cetvel olmadan yakın plan kabul edilmez
/// 
/// KULLANIM:
/// Her delil objesinin yakınına bir ForensicPhotoValidator ekleyin.
/// Kamera tetiklendiğinde bu script mesafe ve cetvel kontrolü yapar.
/// </summary>
public class ForensicPhotoValidator : MonoBehaviour
{
    [Header("========== DELİL BİLGİSİ ==========")]
    [Tooltip("Bu fotoğraf doğrulayıcının kontrol ettiği delilin adı")]
    public string DelilAdi = "Kovan";

    [Header("========== MESAFE AYARLARI ==========")]
    [Tooltip("Geniş açı fotoğraf için kamera bu mesafeden uzakta olmalı (metre)")]
    public float GenisAciMinMesafe = 1.5f;

    [Tooltip("Yakın plan fotoğraf için kamera bu mesafeden yakın olmalı (metre)")]
    public float YakinPlanMaxMesafe = 0.8f;

    [Header("========== CETVEL KONTROLÜ ==========")]
    [Tooltip("Yakın plan çekim için cetvel soketinin dolu olması gerekiyor mu?")]
    public bool CetvelZorunlu = true;

    [Tooltip("Cetvel yerleştirildi mi? (CetvelSocket scripti tarafından set edilir)")]
    public bool CetvelYerlestirildi = false;

    [Tooltip("Cetvel eksikse gösterilecek mesaj")]
    [TextArea(2, 3)]
    public string CetvelEksikMesaji = "Yakın plan çekim için önce delilin yanına Adli Cetvel (Scale) bırakın!";

    [Tooltip("Cetvel eksik cezası")]
    public int CetvelEksikCezasi = -15;

    [Header("========== GÖREV ENTEGRASYONU ==========")]
    [Tooltip("Geniş açı fotoğraf görevi index'i (-1 = yok)")]
    public int GenisAciGorevIndex = -1;

    [Tooltip("Yakın plan fotoğraf görevi index'i (-1 = yok)")]
    public int YakinPlanGorevIndex = -1;

    [Header("========== DURUM ==========")]
    public bool GenisAciCekildi = false;
    public bool YakinPlanCekildi = false;

    /// <summary>
    /// FotografMakinesi fotoğraf çektiğinde bu fonksiyon çağrılır.
    /// Kameranın pozisyonunu alarak mesafe kontrolü yapar.
    /// </summary>
    public void FotografCekildi(Vector3 kameraPozisyonu)
    {
        float mesafe = Vector3.Distance(kameraPozisyonu, transform.position);

        if (mesafe >= GenisAciMinMesafe)
        {
            // GENİŞ AÇI FOTOĞRAF
            GenisAciFotografKaydet();
        }
        else if (mesafe <= YakinPlanMaxMesafe)
        {
            // YAKIN PLAN FOTOĞRAF — cetvel kontrolü
            YakinPlanFotografDene();
        }
        else
        {
            // Orta mesafe — ne geniş açı ne yakın plan
            Debug.Log("[ForensicPhotoValidator] Orta mesafe çekim: " + mesafe.ToString("F2") + "m — "
                + "Geniş açı için " + GenisAciMinMesafe + "m+, yakın plan için " + YakinPlanMaxMesafe + "m- olmalı.");
        }
    }

    private void GenisAciFotografKaydet()
    {
        if (GenisAciCekildi) return;

        GenisAciCekildi = true;

        if (GenisAciGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.GorevTamamla(GenisAciGorevIndex);
        }

        Debug.Log("[ForensicPhotoValidator] Geniş açı fotoğraf çekildi: " + DelilAdi);
    }

    private void YakinPlanFotografDene()
    {
        if (YakinPlanCekildi) return;

        // Geniş açı önce çekilmiş mi kontrol?
        if (!GenisAciCekildi)
        {
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(
                    "Önce geniş açı fotoğraf çekilmeli!", -10);
            }
            return;
        }

        // Cetvel kontrolü
        if (CetvelZorunlu && !CetvelYerlestirildi)
        {
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer(CetvelEksikMesaji, CetvelEksikCezasi);
            }
            return;
        }

        // YAKIN PLAN BAŞARILI
        YakinPlanCekildi = true;

        if (YakinPlanGorevIndex >= 0 && ModularTaskManager.Instance != null)
        {
            ModularTaskManager.Instance.GorevTamamla(YakinPlanGorevIndex);
        }

        Debug.Log("[ForensicPhotoValidator] Yakın plan fotoğraf çekildi (cetvel ile): " + DelilAdi);
    }

    /// <summary>
    /// Cetvel sokete yerleştirildiğinde dışarıdan çağrılır.
    /// </summary>
    public void CetvelYerlesti()
    {
        CetvelYerlestirildi = true;
        Debug.Log("[ForensicPhotoValidator] Adli cetvel yerleştirildi: " + DelilAdi);
    }
}
