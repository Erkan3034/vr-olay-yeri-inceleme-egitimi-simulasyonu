using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;
using System.Collections;
using TMPro;

public class CoreGameManager : MonoBehaviour
{
    public static CoreGameManager Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; }

    [Header("Kullanıcı Verileri")]
    public string userID = "";
    public string userName = "";
    public float totalScore = 0f;
    public TMP_InputField nameInputField; // Yeni: UI'dan ismi almak için

    [Header("Eğitim İlerlemesi (4 Modül)")]
    public bool[] isModuleCompleted = new bool[4];
    public int activeModuleIndex = 0;
    public bool allModulesFinished = false;

    [Header("Sistem Hafızası (Sahneler Arası)")]
    public bool isReturningFromSimulation = false;
    public int lastTestScore = 0;

    [Header("Işınlanma (Teleport) Ayarları")]
    public Transform xrOrigin;
    public Transform classroomSpawnPoint;

    [Header("Anons ve Ses Sistemi")]
    public AudioSource globalAudioSource;
    public AudioClip welcomeVoiceClip;

    // ---- YENİ: UI BİLDİRİM SİSTEMİ ----
    [Header("Görsel Geri Bildirim (UI)")]
    public GameObject welcomeUIPanel; // Ekranda çıkacak "Hoş Geldin" paneli veya yazısı
    public float uiStayDuration = 4f; // Yazının ekranda kalma süresi (saniye)

    public bool areGlovesEquipped = false; // Eldiven giyili mi?

    private void Awake()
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

    private void Start()
    {
        // Otomatik buton bağlama (Eğer editörden atanmadıysa kodla bağlarız)
        GameObject btnObj = GameObject.Find("Start_Button_New");
        if (btnObj != null)
        {
            UnityEngine.UI.Button btn = btnObj.GetComponent<UnityEngine.UI.Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(LoginUser);
            }
        }

        // Otomatik InputField bağlama (serialized referans kırılırsa)
        if (nameInputField == null)
        {
            GameObject inputObj = GameObject.Find("Login_InputField");
            if (inputObj != null)
            {
                nameInputField = inputObj.GetComponent<TMP_InputField>();
                Debug.Log("nameInputField otomatik bağlandı: " + (nameInputField != null));
            }
        }
    }

    public void LoginUser()
    {
        // Eğer simülasyondan dönüyorsak login işlemlerini yapma (Akıllı Konumlandırıcı yapsın)
        if (isReturningFromSimulation) return;

        // Son şans: InputField hala null ise tekrar ara
        if (nameInputField == null)
        {
            GameObject inputObj = GameObject.Find("Login_InputField");
            if (inputObj != null) nameInputField = inputObj.GetComponent<TMP_InputField>();
        }

        // İsim kontrolü
        string enteredName = nameInputField != null ? nameInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(enteredName))
        {
            if (nameInputField != null)
            {
                var placeholder = nameInputField.placeholder as TMPro.TextMeshProUGUI;
                if (placeholder != null)
                {
                    placeholder.text = "EĞİTİME BAŞLAMAK İÇİN LÜTFEN İSMİNİZİ GİRİN!";
                    placeholder.color = UnityEngine.Color.red;
                }
            }
            Debug.LogWarning("İsim girilmedi, eğitime başlanamaz!");
            return; // BLOKLANIR
        }
        
        userName = enteredName;
        userID = "User_" + System.DateTime.Now.ToString("HHmmss");
        Debug.Log("Kursiyer ismi alındı: " + userName);

        Debug.Log("Sisteme başarılı giriş yapıldı: " + userName + " (" + userID + "). Sınıfa ışınlanıyor...");

        // Login Canvas'ı gizle
        GameObject loginCanvas = GameObject.Find("LoginCanvas");
        if (loginCanvas != null) loginCanvas.SetActive(false);

        if (xrOrigin != null && classroomSpawnPoint != null)
        {
            TeleportXROrigin(classroomSpawnPoint.position, classroomSpawnPoint.rotation);

            PlayWelcomeAudio();
            ShowWelcomeUI();
        }
    }

    public void TeleportXROrigin(Vector3 targetPos, Quaternion targetRot)
    {
        if (xrOrigin == null) return;

        XROrigin origin = xrOrigin.GetComponent<XROrigin>();
        if (origin != null && origin.Camera != null)
        {
            xrOrigin.rotation = targetRot;

            Vector3 camWorldPos = origin.Camera.transform.position;
            Vector3 originPos = xrOrigin.position;
            Vector3 offset = camWorldPos - originPos;
            offset.y = 0f;

            xrOrigin.position = targetPos - offset;
        }
        else
        {
            xrOrigin.position = targetPos;
            xrOrigin.rotation = targetRot;
        }
    }

    private void PlayWelcomeAudio()
    {
        if (globalAudioSource != null && welcomeVoiceClip != null)
        {
            if (!isReturningFromSimulation)
            {
                globalAudioSource.clip = welcomeVoiceClip;
                globalAudioSource.Play();
            }
        }
    }

    // YENİ: Bildirim Başlatıcı
    private void ShowWelcomeUI()
    {
        if (welcomeUIPanel != null && !isReturningFromSimulation)
        {
            welcomeUIPanel.SetActive(true);
        }
    }

    public void DismissWelcomeUI()
    {
        if (welcomeUIPanel != null)
        {
            welcomeUIPanel.SetActive(false);
        }
    }

    public void CompleteCurrentModule()
    {
        isModuleCompleted[activeModuleIndex] = true;
        Debug.Log("Modül " + (activeModuleIndex + 1) + " başarıyla tamamlandı!");
        CheckAllModules();
    }

    private void CheckAllModules()
    {
        allModulesFinished = true;
        for (int i = 0; i < isModuleCompleted.Length; i++)
        {
            if (!isModuleCompleted[i]) allModulesFinished = false;
        }

        if (allModulesFinished)
            Debug.Log("TÜM EĞİTİMLER BİTTİ! Gerçek Olay Yerlerine (Cinayet/Kaza) Geçiş Kilidi Açıldı.");
    }
}