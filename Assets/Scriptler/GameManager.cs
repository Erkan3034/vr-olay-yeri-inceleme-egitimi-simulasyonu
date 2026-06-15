using UnityEngine;

public class GameManager : MonoBehaviour
{
    public UIManager uiManager;

    [Header("Görev Takibi")]
    public int currentStep = 0; 
    public int totalStepsInScene; 

    public void CompleteStep(string successMessage)
    {
        // 1. UIManager'a haber ver, o anki görevin üstünü çizsin
        uiManager.GoreviTamamlaGorsel(currentStep);

        // 2. Adımı ilerlet
        currentStep++; 
        Debug.Log("Bir görev tamamlandı! Yeni Adım: " + currentStep);

        // 3. Bildirim paneline mesajı gönder
        if (currentStep >= totalStepsInScene)
        {
            uiManager.ShowSuccess(successMessage + "\n\nTüm görevler tamamlandı! Olay yerine girebilirsin.");
        }
        else
        {
            uiManager.ShowSuccess(successMessage);
        }
    }
}