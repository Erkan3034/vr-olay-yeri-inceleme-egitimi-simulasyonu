using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Global Takip Sistemi: Kullanıcının hareketlerini tüm sahnelerde otomatik takip eder, 
/// toplam mesafeyi hesaplar ve ısı haritası için veri toplar.
/// </summary>
public class HeatmapTracker : MonoBehaviour
{
    public static HeatmapTracker Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; }

    [Header("Ayarlar")]
    public float orneklemeAraligi = 5f; 
    public float mesafeHassasiyeti = 0.5f; 

    private float gecenSure = 0f;
    private Vector3 sonKonum;
    private bool trackingBasladi = false;
    private Transform targetTransform;
    private SimulasyonRaporu hedefRapor;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            // Fix: Sadece bileşeni sil, tüm objeyi değil!
            Destroy(this);
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Invoke(nameof(FindMainCamera), 0.5f); // Kameraların yüklenmesi için kısa bir gecikme
    }

    private void FindMainCamera()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            targetTransform = mainCam.transform;
            sonKonum = targetTransform.position;
            trackingBasladi = (hedefRapor != null);
            Debug.Log("[HeatmapTracker] Yeni sahne için kamera takibi başladı: " + SceneManager.GetActiveScene().name);
        }
    }

    /// <summary>
    /// ModularTaskManager tarafından çağrılır. İzlenecek raporu günceller.
    /// </summary>
    public void SetTargetReport(SimulasyonRaporu rapor)
    {
        hedefRapor = rapor;
        gecenSure = 0f;
        if (targetTransform != null)
        {
            sonKonum = targetTransform.position;
            trackingBasladi = true;
        }
    }

    void Update()
    {
        if (!trackingBasladi || targetTransform == null || hedefRapor == null) return;

        // 1. Mesafe Hesaplama
        float mesafe = Vector3.Distance(targetTransform.position, sonKonum);
        if (mesafe > mesafeHassasiyeti)
        {
            hedefRapor.ToplamMesafe += mesafe;
            sonKonum = targetTransform.position;
        }

        // 2. Zaman Bazlı Konum Örnekleme (Heatmap)
        gecenSure += Time.deltaTime;
        if (gecenSure >= orneklemeAraligi)
        {
            gecenSure = 0f;
            hedefRapor.HareketIzleri.Add(targetTransform.position);
        }
    }
}
