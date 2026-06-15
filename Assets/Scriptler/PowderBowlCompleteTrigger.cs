using UnityEngine;

/// <summary>
/// Modul 3: Toz kabina (Collider is Trigger) manyetik firca girdiginde FingerprintDusting.TozFircasiTozKabinaUlasti cagrilir.
/// PowderBowl veya toz kabı objesine ekleyin; tag: ManyetikFirca olan firca ile tetiklenir.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowderBowlCompleteTrigger : MonoBehaviour
{
    public FingerprintDusting fingerprint;

    private void Start()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
        if (fingerprint == null)
            fingerprint = FindObjectOfType<FingerprintDusting>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("ManyetikFirca")) return;
        if (fingerprint == null)
            fingerprint = FindObjectOfType<FingerprintDusting>();
        if (fingerprint != null
            && fingerprint.fircaEldeMi
            && fingerprint.mevcutDurum == FingerprintDusting.ParmakIziDurumu.Tozlandi
            && (ModularTaskManager.Instance == null
                || fingerprint.TozlamaGorevIndex < 0
                || ModularTaskManager.Instance.AktifGorevIndex == fingerprint.TozlamaGorevIndex))
            fingerprint.TozFircasiTozKabinaUlasti();
    }
}
