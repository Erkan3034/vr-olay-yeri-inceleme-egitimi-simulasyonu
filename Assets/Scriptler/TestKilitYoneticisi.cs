using UnityEngine;
using UnityEngine.UI;

public class TestKilitYoneticisi : MonoBehaviour
{
    [Header("UI Elemanlarý")]
    public Button testButonu;
    public GameObject kilitIkonu;

    void Start()
    {
        KilitDurumunuKontrolEt();
    }

    public void KilitDurumunuKontrolEt()
    {
        if (CoreGameManager.Instance == null) return;

        // CoreGameManager'dan O AN SEÇÝLÝ OLAN modülün indeksini al (0, 1, 2 veya 3)
        int aktifModul = CoreGameManager.Instance.activeModuleIndex;

        // Seçili modül tamamlanmýþ mý kontrol et
        if (CoreGameManager.Instance.isModuleCompleted[aktifModul])
        {
            testButonu.interactable = true;
            if (kilitIkonu != null) kilitIkonu.SetActive(false); // Kilidi gizle
        }
        else
        {
            testButonu.interactable = false;
            if (kilitIkonu != null) kilitIkonu.SetActive(true); // Kilidi göster
        }
    }
}