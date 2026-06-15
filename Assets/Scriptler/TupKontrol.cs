using UnityEngine;

public class TupKontrol : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // Eğer çarpan objenin etiketi SwapCubugu ise
        if (other.CompareTag("SwapCubugu"))
        {
            // O objedeki SwabMechanic scriptini bul ve TupeKoy fonksiyonunu çalıştır
            SwabMechanic swab = other.GetComponent<SwabMechanic>();
            if (swab != null)
            {
                swab.TupeKoy();
            }
        }
    }
}