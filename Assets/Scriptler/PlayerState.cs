using UnityEngine;
using System.Collections.Generic;

public class PlayerState : MonoBehaviour
{
    // İŞTE EKSİK OLAN KISIM: Diğer scriptlerin bu beyni bulmasını sağlayan köprü (Singleton)
    public static PlayerState Instance;
    public static List<string> aktifEdilenNesneler = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; aktifEdilenNesneler = new List<string>(); }

    void Awake()
    {
        // Eğer sahnede henüz bir beyin yoksa, bu objeyi merkez yap ve ASLA SİLME
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // <--- İŞTE ÖLÜMSÜZLÜK KODU
        }
        else
        {
            // Eğer sınıfa döndüğümüzde zaten ölümsüz bir beyin varsa, yenisini kopyalamamak için yok et
            Destroy(gameObject);
        }
    }

    // Oyuncu bir nesneyi (eldiven, cımbız vs.) giydiğinde bu çalışır
    public void NesneAktifEt(string nesneAdi)
    {
        if (!aktifEdilenNesneler.Contains(nesneAdi))
        {
            aktifEdilenNesneler.Add(nesneAdi);
            Debug.Log(nesneAdi + " aktif edildi/giyildi ve hafızaya yazıldı.");
        }
    }

    // Delil, "Bu şart (nesne) aktif mi?" diye sorduğunda cevap verir
    public bool SartSaglaniyorMu(string arananNesne)
    {
        return aktifEdilenNesneler.Contains(arananNesne);
    }

    [Header("Eğitim ve Test Metrikleri (Firebase Hazırlığı)")]
    // Sahneler arası silinmemesi için static liste kullanıyoruz
    public static List<string> tamamlananModuller = new List<string>();

    // Yarın Firebase'e göndereceğimiz nihai veri
    public static int sonTestPuani = 0;
    public static string sonCozulenModul = "";

    // YENİ: Simülasyon sonunda ModularTaskManager tarafından doldurulan rapor (Firebase'e gönderilecek)
    public static SimulasyonRaporu sonSimulasyonRaporu;

    // Uygulama sahnesi bittiğinde çağrılacak
    public void ModulTamamla(string modulAdi)
    {
        if (!tamamlananModuller.Contains(modulAdi))
        {
            tamamlananModuller.Add(modulAdi);
            Debug.Log(modulAdi + " tamamlandı! Sınıfa dönünce test kilidi açılacak.");
        }
    }

    // Sınıftaki tahta, "Kilit açılsın mı?" diye buraya soracak
    public bool ModulTamamlandiMi(string modulAdi)
    {
        return tamamlananModuller.Contains(modulAdi);
    }
}