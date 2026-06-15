using UnityEngine;
using UnityEngine.SceneManagement;

public class HandAppearanceManager : MonoBehaviour
{
    [Header("Etkileşim Objeleri")]
    public GameObject masadakiEldivenObjesi;

    public string nesneSartAdi = "Eldiven";

    void Start()
    {
        if (PlayerState.Instance != null && PlayerState.Instance.SartSaglaniyorMu(nesneSartAdi))
        {
            EquipGloves(false);
        }
    }

    public void EquipGloves(bool playSound = true)
    {
        if (ModularTaskManager.Instance != null && playSound)
        {
            if (PlayerState.Instance != null && (!PlayerState.Instance.SartSaglaniyorMu("Galos") || !PlayerState.Instance.SartSaglaniyorMu("Maske")))
            {
                ModularTaskManager.Instance.DirekHataVer("PPE giyim sirasi yanlis! Once Galos ve Maske giymelisiniz.", -5);
                Debug.LogWarning("[HandAppearance] Sira hatasi! Eldiven giyilemez.");
                return;
            }
        }

        if (masadakiEldivenObjesi != null)
        {
            masadakiEldivenObjesi.SetActive(false);
        }

        if (PlayerState.Instance != null)
        {
            PlayerState.Instance.NesneAktifEt(nesneSartAdi);
        }

        if (ModularTaskManager.Instance != null && playSound)
        {
            // Eldiven görevi sadece Modül 1 (PPE) içinde anlamlı.
            if (SceneManager.GetActiveScene().name == "egitim_modul1")
                ModularTaskManager.Instance.GorevTamamla(2);
        }

        if (playSound)
        {
            Debug.Log(nesneSartAdi + " giyildi! Hafizaya yazildi.");
        }
    }
}