using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(FotografMakinesi))]
public class PhotoTaskBridge : MonoBehaviour
{
    private FotografMakinesi fotografMakinesi;
    private ForensicPhotoValidator[] photoValidators;

    [Header("Görev Kontrolleri")]
    [Tooltip("Önce tüm numaratörler yerleştirilmeli mi?")]
    public bool NumaratorKontroluZorunlu = true;

    [Tooltip("Hangi görevler numaratör görevleri? (Index listesi)")]
    public int[] NumaratorGorevIndexleri = new int[] { 0, 1, 2 };

    void Awake()
    {
        fotografMakinesi = GetComponent<FotografMakinesi>();
        if (fotografMakinesi != null && fotografMakinesi.grabInteractable != null)
        {
            fotografMakinesi.grabInteractable.activated.AddListener(OnFotografCekildi);
        }
    }

    void OnDestroy()
    {
        if (fotografMakinesi != null && fotografMakinesi.grabInteractable != null)
        {
            fotografMakinesi.grabInteractable.activated.RemoveListener(OnFotografCekildi);
        }
    }

    void OnFotografCekildi(ActivateEventArgs arg)
    {
        // Önce numaratör kontrolü
        if (NumaratorKontroluZorunlu && !TumNumaratorlerYerindeMi())
        {
            if (ModularTaskManager.Instance != null)
            {
                ModularTaskManager.Instance.DirekHataVer("HATA: Fotoğraflamadan önce tüm delillerin yanına numaratör koymalısın!", -15);
            }
            return;
        }

        // Tüm validator'lara haber ver (kamera pozisyonu ile)
        if (photoValidators == null || photoValidators.Length == 0)
        {
            photoValidators = FindObjectsOfType<ForensicPhotoValidator>();
        }

        Vector3 camPos = (fotografMakinesi.makineKamerasi != null) ? fotografMakinesi.makineKamerasi.transform.position : transform.position;

        foreach (var validator in photoValidators)
        {
            validator.FotografCekildi(camPos);
        }
    }

    bool TumNumaratorlerYerindeMi()
    {
        if (ModularTaskManager.Instance == null) return true;

        foreach (int index in NumaratorGorevIndexleri)
        {
            // Görev tamamlanmadıysa (başarı durumu false ise)
            if (!ModularTaskManager.Instance.GorevTamamlandiMi(index))
            {
                return false;
            }
        }
        return true;
    }
}
