using UnityEngine;
using UnityEngine.SceneManagement;

public class GorevBitirici : MonoBehaviour
{
    [Header("Biten Modülün Adý")]
    public string modulAdi = "Modul_1_OlayYeri";

    [Header("Dönülecek Sahne")]
    public string sinifSahnesiAdi = "SinifSahnesi";

    // Bunu XR Interactable (Örn: Çýkýþ Kapýsý) veya son delil poþetlendiðinde tetikle
    public void GoreviBitirVeSinifaDon()
    {
        if (PlayerState.Instance != null)
        {
            // Beyne modülün bittiðini yaz
            PlayerState.Instance.ModulTamamla(modulAdi);
        }

        // Sýnýf sahnesini yükle
        SceneTransitionManager.LoadSceneWithFade(sinifSahnesiAdi);
    }
}