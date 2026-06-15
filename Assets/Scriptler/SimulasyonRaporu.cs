using System.Collections.Generic;

/// <summary>
/// Firebase-Ready Simülasyon Raporu Veri Modeli.
/// Her modül sahnesi bittiğinde ModularTaskManager tarafından doldurulur
/// ve PlayerState.sonSimulasyonRaporu'na kaydedilir.
/// İleride Firebase Realtime Database veya Firestore'a JSON olarak gönderilecek.
/// </summary>
[System.Serializable]
public class SimulasyonRaporu
{
    // ===== KİMLİK BİLGİLERİ =====
    public string KullaniciID;
    public string KullaniciAdi;
    public string ModulAdi;
    public string SahneAdi;

    // ===== ZAMAN METRİKLERİ =====
    public string BaslangicZamani;           // ISO 8601 formatı (Örn: "2026-04-07T23:30:00")
    public string BitisZamani;
    public float GorevTamamlamaSuresiSaniye;

    // ===== PERFORMANS METRİKLERİ =====
    public int BaslangicPuani;               // Her zaman 100 ile başlar
    public int CezaPuanlari;                 // Toplam düşülen puan (negatif birikim)
    public int FinalPuan;                    // BaslangicPuani + CezaPuanlari (ceza negatif olduğu için toplam düşer)

    // ===== GÖREV METRİKLERİ =====
    public int TamamlananGorevSayisi;
    public int ToplamGorevSayisi;

    // ===== GELİŞMİŞ ANALİTİK METRİKLERİ =====
    public float IlkEtkilesimSuresi;         // Karar verme hızı (İlk eylem anı)
    public float TalimatOkumaSuresi;         // Görev listesinin açık kaldığı toplam süre
    public float ToplamMesafe;               // Kullanıcının katettiği mesafe
    public List<string> AISoruKayitlari;     // AI Asistan'a sorulan tüm sorular
    public List<UnityEngine.Vector3> HareketIzleri; // Isı haritası için konum örnekleri

    // ===== HATA KAYITLARI =====
    public List<string> YapilanHatalar;      // Örn: ["Eldivensiz delile dokundu", "PPE sırası yanlış"]

    // ===== AI KULLANIM METRİĞİ =====
    public int AIKullanimSayisi;             // C tuşuna (veya A/X) kaç kez basıldı

    // ===== KAYITLI GÖRSELLER =====
    public List<CekilenFotograf> Fotograflar;        // Görev sırasında çekilmiş fotoğraflar (Base64)

    // ===== HESAPLANAN DEĞERLERİ =====

    /// <summary>
    /// Başarı yüzdesini hesaplar (0-100 arası).
    /// Firebase'e gönderilmeden hemen önce çağrılmalı.
    /// </summary>
    public float HesaplananBasariYuzdesi
    {
        get
        {
            if (ToplamGorevSayisi <= 0) return 0f;
            // Görev tamamlama oranı (%50 ağırlık) + Puan koruma oranı (%50 ağırlık)
            float gorevOrani = (float)TamamlananGorevSayisi / ToplamGorevSayisi;
            float puanOrani = (float)System.Math.Max(0, FinalPuan) / 100f;
            return (gorevOrani * 50f) + (puanOrani * 50f);
        }
    }

    /// <summary>
    /// Yeni bir rapor oluşturur ve zamanlayıcıyı başlatır.
    /// </summary>
    public SimulasyonRaporu(string kullaniciID, string kullaniciAdi, string modulAdi, string sahneAdi, int gorevSayisi)
    {
        KullaniciID = kullaniciID;
        KullaniciAdi = kullaniciAdi;
        ModulAdi = modulAdi;
        SahneAdi = sahneAdi;
        BaslangicZamani = System.DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
        BaslangicPuani = 100;
        CezaPuanlari = 0;
        FinalPuan = 100;
        TamamlananGorevSayisi = 0;
        ToplamGorevSayisi = gorevSayisi;
        GorevTamamlamaSuresiSaniye = 0f;
        YapilanHatalar = new List<string>();
        AISoruKayitlari = new List<string>();
        HareketIzleri = new List<UnityEngine.Vector3>();
        AIKullanimSayisi = 0;
        IlkEtkilesimSuresi = 0f;
        TalimatOkumaSuresi = 0f;
        ToplamMesafe = 0f;
        Fotograflar = new List<CekilenFotograf>();
    }

    /// <summary>
    /// Bir hata kaydeder ve ceza puanını uygular.
    /// </summary>
    public void HataKaydet(string hataMesaji, int cezaMiktari)
    {
        YapilanHatalar.Add(hataMesaji);
        CezaPuanlari += cezaMiktari; // cezaMiktari negatif gelir (Örn: -10)
        FinalPuan = BaslangicPuani + CezaPuanlari;
        if (FinalPuan < 0) FinalPuan = 0;
    }

    /// <summary>
    /// Raporu sonlandırır, bitiş zamanını ve toplam süreyi yazar.
    /// </summary>
    public void RaporuSonlandir(float toplamSureSaniye)
    {
        BitisZamani = System.DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
        GorevTamamlamaSuresiSaniye = toplamSureSaniye;
    }

    /// <summary>
    /// Firebase'e gönderilmek üzere JSON string döndürür.
    /// </summary>
    public string ToJSON()
    {
        return UnityEngine.JsonUtility.ToJson(this, true);
    }
}

/// <summary>
/// Çekilen fotoğraf verilerini barındıran yardımcı sınıf.
/// </summary>
[System.Serializable]
public class CekilenFotograf
{
    public int GorevIndex;
    public string GorevAdi;
    public string Base64Data;
}
