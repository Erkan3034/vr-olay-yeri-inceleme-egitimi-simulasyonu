using UnityEngine;
using Firebase;
using Firebase.Database;
using Firebase.Extensions;
using System;
using System.Threading.Tasks;

/// <summary>
/// Firebase Realtime Database bağlantısını ve veri gönderimini yöneten merkezi sınıf.
/// </summary>
public class FirebaseDatabaseManager : MonoBehaviour
{
    public static FirebaseDatabaseManager Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; }

    private DatabaseReference dbReference;
    private DependencyStatus dependencyStatus = DependencyStatus.UnavailableOther;
    private bool isFirebaseInitialized = false;

    public bool IsReady => isFirebaseInitialized && dbReference != null;
    public DatabaseReference RootReference => dbReference;

    [Header("Ayarlar")]
    public string rootNode = "Reports";
    public bool testOnStart = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Firebase bağımlılıklarını kontrol et ve gerekirse düzelt
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                InitializeFirebase();
            }
            else
            {
                Debug.LogError("[Firebase] Bağımlılıklar çözülemedi: " + dependencyStatus);
            }
        });
    }

    void InitializeFirebase()
    {
        Debug.Log("[Firebase] Başlatılıyor...");
        FirebaseApp app = FirebaseApp.DefaultInstance;
        dbReference = FirebaseDatabase.DefaultInstance.RootReference;
        isFirebaseInitialized = true;
        Debug.Log("[Firebase] Başarıyla bağlandı!");

        if (testOnStart)
        {
            TestConnection();
        }
    }

    /// <summary>
    /// Bağlantıyı test etmek için basit bir veri yazar.
    /// </summary>
    [ContextMenu("Test Connection")]
    public void TestConnection()
    {
        if (!isFirebaseInitialized) return;

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        dbReference.Child("test_connection").SetValueAsync(timestamp).ContinueWithOnMainThread(task => {
            if (task.IsCompleted)
            {
                Debug.Log("[Firebase] Test verisi başarıyla gönderildi: " + timestamp);
            }
            else
            {
                Debug.LogError("[Firebase] Test verisi gönderilemedi: " + task.Exception);
            }
        });
    }

    /// <summary>
    /// Simülasyon raporunu Firebase Realtime Database'e gönderir.
    /// </summary>
    public void SendReport(SimulasyonRaporu rapor)
    {
        if (!isFirebaseInitialized)
        {
            Debug.LogWarning("[Firebase] Rapor gönderilemedi: Firebase henüz hazır değil.");
            return;
        }

        if (rapor == null) return;

        // Kullanıcı ID'si yoksa "Guest" kullan
        string userID = string.IsNullOrEmpty(rapor.KullaniciID) ? "Guest" : rapor.KullaniciID;
        // Benzersiz bir anahtar oluştur (Zaman damgası + Modül Adı)
        string reportID = DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + rapor.ModulAdi;

        string json = rapor.ToJSON();
        
        Debug.Log("[Firebase] Rapor gönderiliyor: " + reportID);

        dbReference.Child(rootNode).Child(userID).Child(reportID).SetRawJsonValueAsync(json).ContinueWithOnMainThread(task => {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("[Firebase] Rapor gönderim hatası: " + task.Exception);
            }
            else
            {
                Debug.Log("[Firebase] Rapor başarıyla kaydedildi! ID: " + reportID);
            }
        });
    }
    /// <summary>
    /// Detaylı quiz raporunu Firebase'e gönderir.
    /// </summary>
    public void SendQuizReport(QuizRaporu rapor)
    {
        if (!isFirebaseInitialized)
        {
            Debug.LogWarning("[Firebase] Quiz raporu gönderilemedi: Firebase hazır değil.");
            return;
        }

        if (rapor == null) return;

        string userID = string.IsNullOrEmpty(rapor.KullaniciID) ? "Guest" : rapor.KullaniciID;
        string reportID = DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_Quiz_" + rapor.ModulAdi;

        string json = rapor.ToJSON();
        
        Debug.Log("[Firebase] Quiz raporu gönderiliyor: " + reportID);

        dbReference.Child("QuizReports").Child(userID).Child(reportID).SetRawJsonValueAsync(json).ContinueWithOnMainThread(task => {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("[Firebase] Quiz raporu gönderim hatası: " + task.Exception);
            }
            else
            {
                Debug.Log("[Firebase] Quiz raporu başarıyla kaydedildi! ID: " + reportID);
            }
        });
    }
}
