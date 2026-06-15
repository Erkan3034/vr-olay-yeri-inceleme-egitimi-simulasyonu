using UnityEngine;

public class TriggerSender : MonoBehaviour
{
    private void OnTriggerEnter(Collider other) 
    {
        if (other.CompareTag("SwapCubugu")) 
        {
            // SwabMechanic scriptine ulaşıp KanaSurt fonksiyonunu çalıştırır
            other.GetComponent<SwabMechanic>().KanaSurt();
        }
    }
}