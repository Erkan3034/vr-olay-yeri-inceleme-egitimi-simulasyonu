using UnityEngine;

/// <summary>
/// AI Kullanım Sayacı.
/// KriminalAIController.cs'e DOKUNMADAN, AI Canvas'ın aktiflik durumunu izler.
/// Canvas her açıldığında ModularTaskManager.AIKullanimiKaydet() çağırır.
/// 
/// KULLANIM:
/// 1. KriminalAI Canvas objesinin PARENT'ına veya sahnedeki herhangi bir objeye ekleyin.
/// 2. Inspector'dan aiCanvas referansını (KriminalAI Canvas objesi) sürükleyin.
/// 3. Otomatik çalışır, başka ayar gerekmez.
/// </summary>
public class AIUsageTracker : MonoBehaviour
{
    [Header("========== BAĞLANTI ==========")]
    [Tooltip("KriminalAI Canvas objesi (aktiflik durumu izlenecek)")]
    public GameObject aiCanvas;

    [Header("========== AYARLAR ==========")]
    [Tooltip("Art arda açılışlar arası minimum bekleme (saniye) — spam kontrolü")]
    public float MinBekleme = 2f;

    // State tracking
    private bool oncekiDurum = false;
    private float sonKayitZamani = -999f;

    void Update()
    {
        if (aiCanvas == null) return;

        bool suankiDurum = aiCanvas.activeSelf;

        // Canvas kapalıdan açığa geçti mi? (false → true)
        if (suankiDurum && !oncekiDurum)
        {
            // Cooldown kontrolü
            if (Time.time - sonKayitZamani >= MinBekleme)
            {
                sonKayitZamani = Time.time;

                if (ModularTaskManager.Instance != null)
                {
                    ModularTaskManager.Instance.AIKullanimiKaydet();
                }

                Debug.Log("[AIUsageTracker] AI Canvas açıldı. Kullanım kaydedildi.");
            }
        }

        oncekiDurum = suankiDurum;
    }
}
