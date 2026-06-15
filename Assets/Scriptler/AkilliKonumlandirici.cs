using UnityEngine;
using UnityEngine.SceneManagement;

public class AkilliKonumlandirici : MonoBehaviour
{
    [Header("Do˜u˜ Noktalar˜ (Spawn Points)")]
    [Tooltip("Lobiden S˜n˜fa giri˜ VEYA Sim˜lasyonda do˜ulacak ana yer")]
    public Transform lobidenGelisNoktasi;

    [Tooltip("SADECE Sinif sahnesinde, sim˜lasyondan d˜n˜nce do˜ulacak yer")]
    public Transform simulasyondanDonusNoktasi;

    public static string neredenGeldik = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { neredenGeldik = ""; }

    // S˜n˜f sahnenin ad˜n˜ buraya yaz ki script nerede oldu˜unu bilsin
    public string sinifSahnesiAdi = "sinif_egitimi";

    void Start()
    {
        string suAnkiSahne = SceneManager.GetActiveScene().name;

        // 1. DURUM: ˜u an SINIF (sinif_egitimi) SAHNES˜NDEY˜Z
        if (suAnkiSahne == sinifSahnesiAdi)
        {
            // Oyuna ilk giri˜ mi?
            if (string.IsNullOrEmpty(neredenGeldik))
            {
                if (lobidenGelisNoktasi != null) OyuncuyuYerlestir(lobidenGelisNoktasi);
            }
            // Sim˜lasyondan d˜n˜˜ m˜?
            else
            {
                if (simulasyondanDonusNoktasi != null) OyuncuyuYerlestir(simulasyondanDonusNoktasi);
            }
        }
        // 2. DURUM: ˜u an S˜M˜LASYON (uygulama_yedek, vb.) SAHNES˜NDEY˜Z
        else
        {
            // Sim˜lasyon sahnelerinde nereden geldi˜imizin bir ˜nemi yoktur.
            // Direkt 1. yuvaya (lobidenGelisNoktasi) koydu˜umuz hedefte do˜ar˜z.
            if (lobidenGelisNoktasi != null) OyuncuyuYerlestir(lobidenGelisNoktasi);
        }
    }

    void OyuncuyuYerlestir(Transform hedefNokta)
    {
        transform.position = hedefNokta.position;
        transform.rotation = hedefNokta.rotation;
    }

    public static void SahneDegistir(string gidilecekSahneAdi)
    {
        neredenGeldik = SceneManager.GetActiveScene().name;
        SceneTransitionManager.LoadSceneWithFade(gidilecekSahneAdi);
    }
}