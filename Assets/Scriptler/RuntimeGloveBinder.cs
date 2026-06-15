using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.SceneManagement;

public class RuntimeGloveBinder : MonoBehaviour
{
    private void Start()
    {
        var interactable = GetComponent<XRBaseInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnGloveGrabbed);
        }
    }

    private void OnGloveGrabbed(SelectEnterEventArgs args)
    {
        var ham = FindObjectOfType<HandAppearanceManager>();
        if (ham != null)
        {
            ham.masadakiEldivenObjesi = gameObject;
            ham.EquipGloves(true);
        }
        else
        {
            if (PlayerState.Instance != null)
                PlayerState.Instance.NesneAktifEt("Eldiven");
            if (ModularTaskManager.Instance != null)
            {
                // Eldiven görevi sadece Modül 1 (PPE) içinde anlamlı.
                if (SceneManager.GetActiveScene().name == "egitim_modul1")
                    ModularTaskManager.Instance.GorevTamamla(2);
            }
            gameObject.SetActive(false);
        }
    }
}