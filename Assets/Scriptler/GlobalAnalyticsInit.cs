using UnityEngine;

/// <summary>
/// Oyun başlar başlamaz analitik ve veri tabanı sistemlerinin 
/// her sahnede var olduğundan emin olan otomatik başlatıcı.
/// </summary>
public static class GlobalAnalyticsInit
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitializeSystems()
    {
        Debug.Log("[GlobalAnalytics] Sistemler otomatik başlatılıyor...");

        // 1. Firebase Manager Kontrolü
        if (FirebaseDatabaseManager.Instance == null)
        {
            GameObject firebaseObj = new GameObject("FirebaseDatabaseManager");
            firebaseObj.AddComponent<FirebaseDatabaseManager>();
            Debug.Log("[GlobalAnalytics] FirebaseDatabaseManager oluşturuldu.");
        }

        // 2. Heatmap Tracker Kontrolü
        if (HeatmapTracker.Instance == null)
        {
            GameObject trackerObj = new GameObject("GlobalHeatmapTracker");
            trackerObj.AddComponent<HeatmapTracker>();
            Debug.Log("[GlobalAnalytics] GlobalHeatmapTracker oluşturuldu.");
        }
    }
}
