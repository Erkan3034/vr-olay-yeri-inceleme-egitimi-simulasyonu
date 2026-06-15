using UnityEngine;

public class ActionValidator : MonoBehaviour
{
    [Header("Sistem Bağlantısı")]
    public GameManager gameManager;
    [Tooltip("Geri itme için hiyerarşideki en üstteki XR Origin objesini buraya sürükleyin.")]
    public GameObject xrOrigin; 

    [Header("Etkileşim Şartları")]
    public int requiredStep; 
    public string errorMessage; 

    [Header("Geri İtme (Görünmez Duvarlar)")]
    public bool pushBackOnFail = false;
    public Transform pushBackPoint;

    [Header("Başarı Durumu (Görev Objeleri)")]
    public bool isTaskCompleter = false; 
    public string successMessage;

    private void OnTriggerEnter(Collider other)
    {
        // Tetikleyiciye giren objenin tag kontrolü veya CharacterController kontrolü (Player tag'i silinmişse diye)
        if (other.CompareTag("MainCamera") || other.CompareTag("VRKarakter") || other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
        {
            HandleInteraction();
        }
    }

    // VR Lazer veya tıklama ile etkileşim için bu fonksiyonu çağırabilirsin
    public void CheckAction()
    {
        HandleInteraction();
    }

    private void HandleInteraction()
    {
        // HATA KORUMASI: Eğer GameManager atanmamışsa hatayı engelle ve uyar
        if (gameManager == null)
        {
            Debug.LogError($"<color=red>HATA:</color> {gameObject.name} objesindeki ActionValidator'da GameManager eksik!");
            return;
        }

        if (gameManager.uiManager == null)
        {
            Debug.LogError("<color=red>HATA:</color> Sistem_Yoneticisi içindeki GameManager'a UIManager atanmamış!");
            return;
        }

        // MANTIK KONTROLÜ
        if (gameManager.currentStep < requiredStep)
        {
            // Uyarı göster
            gameManager.uiManager.ShowWarning(errorMessage);
            
            // Geri itme ayarı açıksa ve gerekli objeler atanmışsa
            if (pushBackOnFail)
            {
                if (pushBackPoint != null && xrOrigin != null)
                {
                    xrOrigin.transform.position = pushBackPoint.position;
                }
                else
                {
                    Debug.LogWarning($"{gameObject.name}: Geri itme açık ama PushBackPoint veya XrOrigin atanmamış!");
                }
            }
        }
        else
        {
            // Adım yeterliyse ve bu bir görev objesiyse
            if (isTaskCompleter)
            {
                gameManager.CompleteStep(successMessage);
                
                // Görsel olarak şerit çekildiğini görmek istersen objeyi yok etmek yerine
                // bu scripti kapatabilir veya objeyi gizleyebilirsin.
                gameObject.SetActive(false); 
            }
        }
    }

    // Editörde fareyle tıklayarak test etmek için
    private void OnMouseDown() { CheckAction(); }
}