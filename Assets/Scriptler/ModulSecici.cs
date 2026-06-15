using UnityEngine;

public class ModulSecici : MonoBehaviour
{
    [Header("Bu Buton Hangi Modüle Ait? (0=Modül1, 1=Modül2 ...)")]
    public int modulIndeksi = 0;

    [Header("Yan Menüdeki Test Kilidi")]
    public TestKilitYoneticisi kilitYoneticisi;

    // Tahtadaki Modül butonlarýna týklandýðýnda bu çalýþacak
    public void ModuluAktifEt()
    {
        if (CoreGameManager.Instance != null)
        {
            CoreGameManager.Instance.activeModuleIndex = modulIndeksi;
            Debug.Log("Aktif Modül Seçildi: " + modulIndeksi);
        }

        // Modül deðiþtiði için yan menüdeki Test Butonunu uyar (Kilitli mi açýk mý diye baþtan baksýn)
        if (kilitYoneticisi != null)
        {
            kilitYoneticisi.KilitDurumunuKontrolEt();
        }
    }
}