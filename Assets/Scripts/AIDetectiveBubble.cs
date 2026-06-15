using UnityEngine;
using UnityEngine.UI;

public class AIDetectiveBubble : MonoBehaviour
{
    [Header("Sahnedeki Balon Objesi")]
    [Tooltip("Sahnede dedektifin üzerindeki Canvas veya ana balon.")]
    public GameObject bubbleContainer;

    [Header("Animasyon Ayarları")]
    public float floatSpeed = 2f;      // Yüzme hızı
    public float floatAmplitude = 0.1f; // Yüzme mesafesi (genlik)

    private Vector3 startOffset;

    void Start()
    {
        if (bubbleContainer == null)
        {
            Debug.LogWarning("[AIDetectiveBubble] Lütfen 'Bubble Container' kısmına sahnede tasarladığınız objeyi atayın!");
        }
        else
        {
            // Başlangıç pozisyonunu kaydet
            startOffset = bubbleContainer.transform.localPosition;
        }
    }

    void Update()
    {
        if (bubbleContainer != null)
        {
            // 1. Billboarding: Kameraya Dönme
            Transform camTransform = null;
            if (Camera.main != null) camTransform = Camera.main.transform;
            
            if (camTransform != null)
            {
                bubbleContainer.transform.LookAt(bubbleContainer.transform.position + camTransform.rotation * Vector3.forward,
                                                 camTransform.rotation * Vector3.up);
            }

            // 2. Pulse (Yüzme) Animasyonu: Yukarı-Aşağı Hareket
            float newY = startOffset.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            bubbleContainer.transform.localPosition = new Vector3(startOffset.x, newY, startOffset.z);
        }
    }

    // Bu metodu Butonunuzun OnClick olayına bağlayın!
    public void OpenAssistant()
    {
        Debug.Log("[AIDetectiveBubble] Buton aracılığıyla AI Asistanı açılıyor...");
        if (KriminalAIController.Instance != null)
        {
            KriminalAIController.Instance.TogglePanel();
        }
        else
        {
            Debug.LogError("[AIDetectiveBubble] KriminalAIController.Instance bulunamadı! Linklendiğinden emin olun.");
        }
    }
}
