using UnityEngine;
using UnityEngine.SceneManagement;

public class SinifaDonusKapisi : MonoBehaviour
{
    [Header("Gidilecek Sinif Sahnesinin Adi")]
    public string sinifSahnesiAdi = "sinif_egitimi";

    public void SncDegistirSinifa()
    {
        Debug.Log("Kapi tetiklendi, Sinifa dönülüyor...");

        if (CoreGameManager.Instance != null)
        {
            CoreGameManager.Instance.isReturningFromSimulation = true;
            CoreGameManager.Instance.CompleteCurrentModule();
        }

        AkilliKonumlandirici.SahneDegistir(sinifSahnesiAdi);
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.XRBaseController>() != null || other.name.Contains("Controller") || other.name.Contains("Hand"))
        {
            Invoke("SncDegistirSinifa", 0.1f);
        }
    }
}