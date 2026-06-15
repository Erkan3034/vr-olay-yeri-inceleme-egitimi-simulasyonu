using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.SceneManagement;

public class GloveItem : MonoBehaviour
{
    private void Start()
    {
        var interactable = GetComponent<XRBaseInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnSelected);
        }
    }

    private void OnSelected(SelectEnterEventArgs args)
    {
        WearThisGlove();
    }

    public void WearThisGlove()
    {
        if (PlayerState.Instance != null && ModularTaskManager.Instance != null)
        {
            if (!PlayerState.Instance.SartSaglaniyorMu("Galos") || !PlayerState.Instance.SartSaglaniyorMu("Maske"))
            {
                ModularTaskManager.Instance.DirekHataVer("PPE giyim sirasi yanlis! Once Galos ve Maske giymelisiniz.", -5);
                return;
            }

            PlayerState.Instance.NesneAktifEt("Eldiven");
            // Eldiven görevi sadece Modül 1 (PPE) içinde anlamlı.
            if (SceneManager.GetActiveScene().name == "egitim_modul1")
                ModularTaskManager.Instance.GorevTamamla(2);
        }
        else if (PlayerState.Instance != null)
        {
            PlayerState.Instance.NesneAktifEt("Eldiven");
        }

        if (CoreGameManager.Instance != null)
            CoreGameManager.Instance.areGlovesEquipped = true;

        var grabInteractable = GetComponent<XRGrabInteractable>();
        if (grabInteractable != null)
            grabInteractable.enabled = false;

        gameObject.SetActive(false);
        Debug.Log("[GloveItem] Eldiven giyildi ve gizlendi.");
    }
}