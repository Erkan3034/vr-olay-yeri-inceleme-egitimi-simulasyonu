using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Firebase.Database;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[Serializable]
public class AIOpenAIRequest
{
    public string deviceId;
    public string sessionId;
    public string platform;
    public string model;
    public AIMessage[] messages;
    public float temperature = 0.7f;
    public int maxTokens = 512;
}

[Serializable] public class AIMessage { public string role; public string content; }
[Serializable] public class AIOpenAIResponse { public AIChoice[] choices; }
[Serializable] public class AIChoice { public AIMessage message; }
[Serializable] public class WhisperResponse { public string text; }
[Serializable] public class BackendErrorResponse { public bool ok; public string error; }

[Serializable]
public class AIRuntimeConfigEnvelope
{
    public bool ok;
    public string error;
    public AIRuntimeConfig config;
}

[Serializable]
public class AIRuntimeConfig
{
    public bool enabled = true;
    public string chatModel;
    public string sttModel;
    public string ttsModel;
    public string ttsVoice;
    public float temperature = 0.2f;
    public int maxTokens = 512;
    public string promptVersion;
    public string maintenanceMessage;
    public string systemPrompt;
}

[Serializable]
public class STTBackendRequest
{
    public string deviceId;
    public string sessionId;
    public string platform;
    public string audioBase64;
    public string mimeType = "audio/wav";
    public string filename = "audio.wav";
    public string model;
    public string language = "tr";
}

[Serializable]
public class TTSBackendRequest
{
    public string deviceId;
    public string sessionId;
    public string platform;
    public string input;
    public string model;
    public string voice;
    public string responseFormat = "wav";
}

public class KriminalAIController : MonoBehaviour
{
    [Header("=== Backend Ayarlari ===")]
    public string functionsBaseUrl = "https://us-central1-olay-yeri-inceleme-eed8b.cloudfunctions.net";
    public string runtimeConfigEndpoint = "aiConfig";
    public string chatEndpoint = "aiChat";
    public string sttEndpoint = "aiSpeechToText";
    public string ttsEndpoint = "aiTextToSpeech";
    public string runtimeConfigUrl = "";
    public bool autoLoadRuntimeConfig = true;
    public bool manageDevicePresence = true;
    public float heartbeatIntervalSeconds = 15f;
    public float commandPollIntervalSeconds = 5f;
    public string deviceIdOverride = "";

    [Header("=== AI Runtime Ayarlari ===")]
    public string apiUrl = "";
    [HideInInspector] public string apiKey = "";
    public string apiModel = "llama-3.3-70b-versatile";
    public float apiTemperature = 0.2f;
    public int apiMaxTokens = 512;

    [Header("=== Ses Runtime Ayarlari ===")]
    public string sttUrl = "";
    public string sttModel = "whisper-large-v3-turbo";
    public string ttsUrl = "";
    public string ttsModel = "canopylabs/orpheus-v1-english";
    public string ttsVoice = "troy";
    public bool ttsEnabled = true;

    [Header("=== UI Referanslari ===")]
    public TMP_InputField chatInputField;
    public ScrollRect scrollRect;
    public Transform messageContainer;
    public Button micButton;

    [Header("=== Ayarlar ===")]
    public string defaultAIName = "Adli Rehber";
    public float distanceFromUser = 1.0f;
    public int micRecordSeconds = 15;
    public int micSampleRate = 16000;

    private readonly Color userCardColor = new Color(0.10f, 0.18f, 0.35f, 0.95f);
    private readonly Color aiCardColor = new Color(0.04f, 0.07f, 0.14f, 0.95f);
    private readonly Color sysCardColor = new Color(0.08f, 0.12f, 0.08f, 0.90f);

    private Camera mainCamera;
    private bool isPanelActive;
    private CanvasGroup canvasGroup;
    private bool isSending;
    private TMP_FontAsset chatFont;
    private GameObject thinkingCard;

    private AudioSource audioSource;
    private AudioClip micClip;
    private bool isRecording;
    private string micDevice;
    private Image micButtonImage;
    private readonly Color micDefaultColor = new Color(0.10f, 0.35f, 0.85f, 1f);
    private readonly Color micRecordingColor = new Color(0.85f, 0.15f, 0.15f, 1f);

    private string deviceId;
    private bool runtimeAiEnabled = true;
    private bool localAiTemporarilyDisabled;
    private string maintenanceMessage = "";
    private string promptVersion = "v2";
    private Coroutine heartbeatCoroutine;
    private Coroutine commandPollCoroutine;

#if UNITY_ANDROID && !UNITY_EDITOR
    private bool pendingMicStartAfterPermission;
    private UnityEngine.Android.PermissionCallbacks microphonePermissionCallbacks;
#endif

    [TextArea(5, 10)]
    public string systemPrompt = "Sen Kriminal AI adli rehberisin. Polis akademisi kursiyerine olay yeri inceleme egitiminde destek olursun. Her zaman Turkce cevap ver. Cevaplarin VR panelinde okunacagi icin 1-3 kisa cumle kur. Tonun sakin, profesyonel ve yardimci olsun; gereksiz azarlama yapma. Soru egitim disi olsa bile cok kisa ve nazik cevap ver, sonra kursiyeri olay yeri gorevine geri yonlendir. Adli konularda kanit butunlugu, kontaminasyon, zincirleme muhafaza ve guvenlik ilkelerini dogru kullan.";

    public static KriminalAIController Instance { get; private set; }

    private const string DeviceIdPrefsKey = "KriminalAI_DeviceId";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeBackendEndpoints();
        deviceId = GetOrCreateDeviceId();
    }

    void Start()
    {
        Debug.Log("[KriminalAI] Start basladi.");
        mainCamera = Camera.main;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (chatInputField != null && chatInputField.fontAsset != null)
            chatFont = chatInputField.fontAsset;
        else
            chatFont = TMP_Settings.defaultFontAsset;

        Selectable[] allSelectables = GetComponentsInChildren<Selectable>(true);
        foreach (Selectable sel in allSelectables)
        {
            Navigation nav = sel.navigation;
            nav.mode = Navigation.Mode.None;
            sel.navigation = nav;
        }

        if (chatInputField != null)
            chatInputField.interactable = true;

        SetupMicButton();

        SetPanelActive(false);
        AddMessageCard("Sistem", "Olay yeri inceleme egitimine hos geldiniz.\nSorularinizi yazabilir veya mikrofon ile sesli sorabilirsiniz.", false, true);

        if (autoLoadRuntimeConfig)
            StartCoroutine(LoadRuntimeConfig(false));

        if (manageDevicePresence)
        {
            heartbeatCoroutine = StartCoroutine(DeviceHeartbeatLoop());
            commandPollCoroutine = StartCoroutine(DeviceCommandLoop());
        }
    }

    void Update()
    {
        bool togglePressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            togglePressed = true;
#else
        if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton2))
            togglePressed = true;
#endif
        if (togglePressed)
        {
            TogglePanel();

            if (isPanelActive && ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.AIKullanimiKaydet();
        }
    }

    private void OnApplicationQuit()
    {
        if (!manageDevicePresence || FirebaseDatabaseManager.Instance == null || !FirebaseDatabaseManager.Instance.IsReady)
            return;

        try
        {
            Dictionary<string, object> offlineStatus = BuildDeviceStatusPayload();
            offlineStatus["isOnline"] = false;
            offlineStatus["lastSeen"] = DateTime.UtcNow.ToString("o");
            offlineStatus["updatedAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            FirebaseDatabaseManager.Instance.RootReference.Child("DeviceStatus").Child(deviceId).UpdateChildrenAsync(offlineStatus);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[KriminalAI] Cikis durumu yazilamadi: " + ex.Message);
        }
    }

    public void TogglePanel()
    {
        SetPanelActive(!isPanelActive);
    }

    public void SendInputFromKeyboard()
    {
        OnSendClicked();
    }

    public void OnMicButtonClicked()
    {
        if (!EnsureMicrophoneReady())
            return;

        if (isRecording)
            StopRecordingAndSend();
        else
            StartRecording();
    }

    private void OnSendClicked()
    {
        if (isSending)
            return;

        if (!IsAiInteractionAllowed(true))
            return;

        if (chatInputField == null)
        {
            Debug.LogError("[KriminalAI] InputField NULL!");
            return;
        }

        string txt = chatInputField.text;
        if (string.IsNullOrWhiteSpace(txt))
            return;

        string userMsg = txt.Trim();
        chatInputField.text = "";

        AddMessageCard("Kursiyer", userMsg, true);

        if (ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.LogAISoru(userMsg);

        StartCoroutine(GenerateAIResponse(userMsg, false));
    }

    private void SetupMicButton()
    {
        if (micButton == null)
        {
            Transform micTr = transform.Find("MicButton");
            if (micTr != null)
                micButton = micTr.GetComponent<Button>();
        }

        if (micButton != null)
        {
            micButtonImage = micButton.GetComponent<Image>();
            if (micButtonImage != null)
                micButtonImage.color = micDefaultColor;

            micButton.onClick.RemoveAllListeners();
            micButton.onClick.AddListener(OnMicButtonClicked);

            Navigation nav = micButton.navigation;
            nav.mode = Navigation.Mode.None;
            micButton.navigation = nav;
        }

        if (Microphone.devices.Length > 0)
            micDevice = Microphone.devices[0];
    }

    private void SetPanelActive(bool active)
    {
        isPanelActive = active;
        canvasGroup.alpha = active ? 1f : 0f;
        canvasGroup.interactable = active;
        canvasGroup.blocksRaycasts = active;

        if (ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.PanelDurumuDegisti(active);

        if (active && mainCamera != null)
            RepositionInFrontOfUser();
    }

    private void RepositionInFrontOfUser()
    {
        Vector3 fwd = mainCamera.transform.forward;
        fwd.y = 0;
        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();
        else fwd = transform.forward;

        Vector3 pos = mainCamera.transform.position + fwd * distanceFromUser;
        pos.y = mainCamera.transform.position.y - 0.2f;
        transform.position = pos;

        Vector3 lookAt = new Vector3(mainCamera.transform.position.x, pos.y, mainCamera.transform.position.z);
        transform.LookAt(lookAt);
        transform.Rotate(0, 180, 0);
    }

    private GameObject AddMessageCard(string sender, string message, bool isUser, bool isSystem = false)
    {
        if (messageContainer == null)
        {
            Debug.LogError("[KriminalAI] messageContainer NULL!");
            return null;
        }

        GameObject card = new GameObject(isUser ? "Msg_User" : (isSystem ? "Msg_Sys" : "Msg_AI"));
        card.transform.SetParent(messageContainer, false);

        Image bg = card.AddComponent<Image>();
        if (isSystem) bg.color = sysCardColor;
        else bg.color = isUser ? userCardColor : aiCardColor;

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 8, 10);
        vlg.spacing = 4;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;

        ContentSizeFitter csf = card.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject bar = new GameObject("Bar");
        bar.transform.SetParent(card.transform, false);
        Image barImg = bar.AddComponent<Image>();
        if (isSystem) barImg.color = new Color(0.2f, 0.8f, 0.3f);
        else barImg.color = isUser ? new Color(0.3f, 0.5f, 1f) : new Color(0f, 0.85f, 0.85f);
        LayoutElement barLE = bar.AddComponent<LayoutElement>();
        barLE.preferredHeight = 2;
        barLE.flexibleWidth = 1;

        GameObject senderObj = new GameObject("Sender");
        senderObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI senderTMP = senderObj.AddComponent<TextMeshProUGUI>();
        senderTMP.text = sender;
        senderTMP.fontSize = 16;
        senderTMP.fontStyle = FontStyles.Bold;
        senderTMP.color = isSystem ? new Color(0.4f, 0.9f, 0.4f) : (isUser ? new Color(0.5f, 0.7f, 1f) : new Color(0f, 0.85f, 0.85f));
        if (chatFont != null) senderTMP.font = chatFont;
        LayoutElement sLE = senderObj.AddComponent<LayoutElement>();
        sLE.preferredHeight = 22;

        GameObject msgObj = new GameObject("MsgText");
        msgObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI msgTMP = msgObj.AddComponent<TextMeshProUGUI>();
        msgTMP.text = message;
        msgTMP.fontSize = 22;
        msgTMP.color = Color.white;
        msgTMP.enableWordWrapping = true;
        if (chatFont != null) msgTMP.font = chatFont;

        StartCoroutine(ScrollToBottom());
        return card;
    }

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
    }

    private bool EnsureMicrophoneReady()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            pendingMicStartAfterPermission = true;
            EnsureMicrophonePermissionCallbacks();
            UnityEngine.Android.Permission.RequestUserPermission(
                UnityEngine.Android.Permission.Microphone,
                microphonePermissionCallbacks);
            AddMessageCard("Sistem", "Mikrofon izni isteniyor. Izin verildikten sonra kayit otomatik baslayacak.", false, true);
            return false;
        }
#endif
        return true;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void EnsureMicrophonePermissionCallbacks()
    {
        if (microphonePermissionCallbacks != null)
            return;

        microphonePermissionCallbacks = new UnityEngine.Android.PermissionCallbacks();
        microphonePermissionCallbacks.PermissionGranted += OnMicrophonePermissionGranted;
        microphonePermissionCallbacks.PermissionDenied += OnMicrophonePermissionDenied;
        microphonePermissionCallbacks.PermissionDeniedAndDontAskAgain += OnMicrophonePermissionDenied;
    }

    private void OnMicrophonePermissionGranted(string permissionName)
    {
        if (permissionName != UnityEngine.Android.Permission.Microphone || !pendingMicStartAfterPermission)
            return;

        pendingMicStartAfterPermission = false;
        StartRecording();
    }

    private void OnMicrophonePermissionDenied(string permissionName)
    {
        if (permissionName != UnityEngine.Android.Permission.Microphone)
            return;

        pendingMicStartAfterPermission = false;
        AddMessageCard("Sistem", "Sesli soru icin mikrofon izni gerekli. Android ayarlarindan izin verin.", false, true);
    }
#endif

    private void StartRecording()
    {
        if (!IsAiInteractionAllowed(true))
            return;

        if (string.IsNullOrEmpty(micDevice))
        {
            if (Microphone.devices.Length > 0)
                micDevice = Microphone.devices[0];
            else
            {
                AddMessageCard("Sistem", "Mikrofon bulunamadi!", false, true);
                return;
            }
        }

        if (isSending)
            return;

        isRecording = true;
        micClip = Microphone.Start(micDevice, false, micRecordSeconds, micSampleRate);

        if (micButtonImage != null)
            micButtonImage.color = micRecordingColor;

        StartCoroutine(AutoStopRecording());
    }

    private IEnumerator AutoStopRecording()
    {
        yield return new WaitForSeconds(micRecordSeconds);
        if (isRecording)
            StopRecordingAndSend();
    }

    private void StopRecordingAndSend()
    {
        if (!isRecording)
            return;

        isRecording = false;
        int lastPos = Microphone.GetPosition(micDevice);
        Microphone.End(micDevice);

        if (micButtonImage != null)
            micButtonImage.color = micDefaultColor;

        if (lastPos <= 0)
        {
            AddMessageCard("Sistem", "Ses kaydi bos. Tekrar deneyin.", false, true);
            return;
        }

        byte[] wavData = AudioClipToWav(micClip, lastPos);
        StartCoroutine(TranscribeAudio(wavData));
    }

    private byte[] AudioClipToWav(AudioClip clip, int sampleCount)
    {
        float[] samples = new float[sampleCount * clip.channels];
        clip.GetData(samples, 0);

        int byteRate = clip.frequency * clip.channels * 2;
        int dataSize = sampleCount * clip.channels * 2;
        int fileSize = 44 + dataSize;

        byte[] wav = new byte[fileSize];
        Buffer.BlockCopy(Encoding.ASCII.GetBytes("RIFF"), 0, wav, 0, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(fileSize - 8), 0, wav, 4, 4);
        Buffer.BlockCopy(Encoding.ASCII.GetBytes("WAVE"), 0, wav, 8, 4);
        Buffer.BlockCopy(Encoding.ASCII.GetBytes("fmt "), 0, wav, 12, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(16), 0, wav, 16, 4);
        Buffer.BlockCopy(BitConverter.GetBytes((short)1), 0, wav, 20, 2);
        Buffer.BlockCopy(BitConverter.GetBytes((short)clip.channels), 0, wav, 22, 2);
        Buffer.BlockCopy(BitConverter.GetBytes(clip.frequency), 0, wav, 24, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(byteRate), 0, wav, 28, 4);
        Buffer.BlockCopy(BitConverter.GetBytes((short)(clip.channels * 2)), 0, wav, 32, 2);
        Buffer.BlockCopy(BitConverter.GetBytes((short)16), 0, wav, 34, 2);
        Buffer.BlockCopy(Encoding.ASCII.GetBytes("data"), 0, wav, 36, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(dataSize), 0, wav, 40, 4);

        int offset = 44;
        for (int i = 0; i < samples.Length; i++)
        {
            short val = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
            Buffer.BlockCopy(BitConverter.GetBytes(val), 0, wav, offset, 2);
            offset += 2;
        }

        return wav;
    }

    private IEnumerator TranscribeAudio(byte[] wavData)
    {
        isSending = true;
        thinkingCard = AddMessageCard(defaultAIName, "Ses taniniyor...", false);

        STTBackendRequest request = new STTBackendRequest
        {
            deviceId = deviceId,
            sessionId = GetCurrentSessionId(),
            platform = Application.platform.ToString(),
            audioBase64 = Convert.ToBase64String(wavData),
            model = sttModel,
            language = "tr",
        };

        using (UnityWebRequest www = BuildJsonPostRequest(sttUrl, JsonUtility.ToJson(request)))
        {
            ApplyCommonHeaders(www);
            yield return www.SendWebRequest();

            RemoveThinkingCard();

            if (www.result != UnityWebRequest.Result.Success)
            {
                AddMessageCard("Sistem", "Ses tanima hatasi: " + BuildRequestError(www), false, true);
                isSending = false;
                yield break;
            }

            try
            {
                WhisperResponse resp = JsonUtility.FromJson<WhisperResponse>(www.downloadHandler.text);
                if (resp != null && !string.IsNullOrWhiteSpace(resp.text))
                {
                    if (chatInputField != null)
                    {
                        chatInputField.text = resp.text.Trim();
                        chatInputField.ForceLabelUpdate();
                    }
                }
                else
                {
                    AddMessageCard("Sistem", "Ses taninamadi. Tekrar deneyin.", false, true);
                }
            }
            catch (Exception ex)
            {
                AddMessageCard("Sistem", "Ses tanima parse hatasi: " + ex.Message, false, true);
            }
        }

        isSending = false;
    }

    private IEnumerator GenerateAIResponse(string prompt, bool speakResponse = false)
    {
        isSending = true;
        thinkingCard = AddMessageCard(defaultAIName, "Dusunuyor...", false);

        string requestJson = BuildChatRequestJson(prompt);

        using (UnityWebRequest www = BuildJsonPostRequest(apiUrl, requestJson))
        {
            ApplyCommonHeaders(www);
            yield return www.SendWebRequest();

            RemoveThinkingCard();

            if (www.result != UnityWebRequest.Result.Success)
            {
                AddMessageCard("Sistem", "API hatasi: " + BuildRequestError(www), false, true);
            }
            else
            {
                try
                {
                    AIOpenAIResponse resp = JsonUtility.FromJson<AIOpenAIResponse>(www.downloadHandler.text);
                    if (resp != null && resp.choices != null && resp.choices.Length > 0 && resp.choices[0].message != null)
                    {
                        string answer = resp.choices[0].message.content;
                        AddMessageCard(defaultAIName, answer, false);

                        if (ttsEnabled && (speakResponse || true))
                            StartCoroutine(SpeakText(answer));
                    }
                    else
                    {
                        AddMessageCard("Sistem", "AI bos yanit dondu.", false, true);
                    }
                }
                catch (Exception ex)
                {
                    AddMessageCard("Sistem", "JSON parse hatasi: " + ex.Message, false, true);
                }
            }
        }

        isSending = false;
    }

    private IEnumerator SpeakText(string text)
    {
        if (!ttsEnabled || string.IsNullOrWhiteSpace(text) || !IsAiInteractionAllowed(false))
            yield break;

        TTSBackendRequest request = new TTSBackendRequest
        {
            deviceId = deviceId,
            sessionId = GetCurrentSessionId(),
            platform = Application.platform.ToString(),
            input = PrepareTtsInput(text),
            model = GetSupportedTtsModel(ttsModel),
            voice = GetSupportedTtsVoice(ttsVoice),
            responseFormat = "wav",
        };

        using (UnityWebRequest www = BuildJsonPostRequest(ttsUrl, JsonUtility.ToJson(request)))
        {
            ApplyCommonHeaders(www);
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[KriminalAI] TTS Hatasi: " + BuildRequestError(www));
                yield break;
            }

            AudioClip ttsClip = WavToAudioClip(www.downloadHandler.data);
            if (ttsClip != null)
            {
                audioSource.clip = ttsClip;
                audioSource.Play();
            }
            else
            {
                Debug.LogError("[KriminalAI] TTS WAV decode basarisiz.");
            }
        }
    }

    private AudioClip WavToAudioClip(byte[] wavData)
    {
        try
        {
            if (wavData == null || wavData.Length < 44)
                return null;

            int channels = BitConverter.ToInt16(wavData, 22);
            int sampleRate = BitConverter.ToInt32(wavData, 24);
            int bitsPerSample = BitConverter.ToInt16(wavData, 34);

            int dataOffset = 44;
            for (int i = 12; i < wavData.Length - 8; i++)
            {
                if (wavData[i] == (byte)'d' && wavData[i + 1] == (byte)'a' &&
                    wavData[i + 2] == (byte)'t' && wavData[i + 3] == (byte)'a')
                {
                    dataOffset = i + 8;
                    break;
                }
            }

            int dataSize = wavData.Length - dataOffset;
            int sampleCount = dataSize / (bitsPerSample / 8) / channels;
            float[] samples = new float[sampleCount * channels];

            if (bitsPerSample == 16)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    int byteIndex = dataOffset + i * 2;
                    if (byteIndex + 1 >= wavData.Length) break;
                    short val = BitConverter.ToInt16(wavData, byteIndex);
                    samples[i] = val / 32768f;
                }
            }
            else if (bitsPerSample == 32)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    int byteIndex = dataOffset + i * 4;
                    if (byteIndex + 3 >= wavData.Length) break;
                    float val = BitConverter.ToSingle(wavData, byteIndex);
                    samples[i] = val;
                }
            }

            AudioClip clip = AudioClip.Create("TTS_Audio", sampleCount, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        catch (Exception ex)
        {
            Debug.LogError("[KriminalAI] WAV parse hatasi: " + ex.Message);
            return null;
        }
    }

    private string PrepareTtsInput(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string normalized = text.Replace("\r", " ").Replace("\n", " ").Trim();
        if (normalized.Length <= 190)
            return normalized;

        string trimmed = normalized.Substring(0, 190).TrimEnd();
        int lastSentenceEnd = Mathf.Max(trimmed.LastIndexOf('.'), Mathf.Max(trimmed.LastIndexOf('!'), trimmed.LastIndexOf('?')));
        if (lastSentenceEnd >= 60)
            return trimmed.Substring(0, lastSentenceEnd + 1);

        return trimmed + "...";
    }

    private string GetSupportedTtsModel(string model)
    {
        if (string.IsNullOrWhiteSpace(model) || string.Equals(model, "playai-tts", StringComparison.OrdinalIgnoreCase))
            return "canopylabs/orpheus-v1-english";

        return model.Trim();
    }

    private string GetSupportedTtsVoice(string voice)
    {
        if (string.IsNullOrWhiteSpace(voice) || string.Equals(voice, "Aaliyah-PlayAI", StringComparison.OrdinalIgnoreCase))
            return "troy";

        return voice.Trim();
    }


    private void InitializeBackendEndpoints()
    {
        functionsBaseUrl = (functionsBaseUrl ?? "").Trim().TrimEnd('/');
        runtimeConfigEndpoint = string.IsNullOrWhiteSpace(runtimeConfigEndpoint) ? "aiConfig" : runtimeConfigEndpoint.Trim('/');
        chatEndpoint = string.IsNullOrWhiteSpace(chatEndpoint) ? "aiChat" : chatEndpoint.Trim('/');
        sttEndpoint = string.IsNullOrWhiteSpace(sttEndpoint) ? "aiSpeechToText" : sttEndpoint.Trim('/');
        ttsEndpoint = string.IsNullOrWhiteSpace(ttsEndpoint) ? "aiTextToSpeech" : ttsEndpoint.Trim('/');

        if (string.IsNullOrWhiteSpace(runtimeConfigUrl) || runtimeConfigUrl.Contains("api.groq.com"))
            runtimeConfigUrl = BuildFunctionUrl(runtimeConfigEndpoint);
        if (string.IsNullOrWhiteSpace(apiUrl) || apiUrl.Contains("api.groq.com"))
            apiUrl = BuildFunctionUrl(chatEndpoint);
        if (string.IsNullOrWhiteSpace(sttUrl) || sttUrl.Contains("api.groq.com"))
            sttUrl = BuildFunctionUrl(sttEndpoint);
        if (string.IsNullOrWhiteSpace(ttsUrl) || ttsUrl.Contains("api.groq.com"))
            ttsUrl = BuildFunctionUrl(ttsEndpoint);

        if (!string.IsNullOrEmpty(apiKey))
        {
            Debug.LogWarning("[KriminalAI] Prefab icinde eski Groq apiKey tespit edildi. Runtime icinde temizleniyor.");
            apiKey = string.Empty;
        }
    }

    private string BuildFunctionUrl(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(functionsBaseUrl))
            return endpoint;

        return functionsBaseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
    }

    private UnityWebRequest BuildJsonPostRequest(string url, string json)
    {
        UnityWebRequest www = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        www.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        www.downloadHandler = new DownloadHandlerBuffer();
        www.SetRequestHeader("Content-Type", "application/json");
        www.timeout = 30;
        return www;
    }

    private void ApplyCommonHeaders(UnityWebRequest www)
    {
        www.SetRequestHeader("x-device-id", deviceId);
        www.SetRequestHeader("x-session-id", GetCurrentSessionId());
        www.SetRequestHeader("x-client-platform", Application.platform.ToString());
    }

    private IEnumerator LoadRuntimeConfig(bool showFeedback)
    {
        using (UnityWebRequest www = UnityWebRequest.Get(runtimeConfigUrl))
        {
            ApplyCommonHeaders(www);
            www.timeout = 20;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[KriminalAI] Runtime config okunamadi: " + BuildRequestError(www));
                if (showFeedback)
                    AddMessageCard("Sistem", "AI ayarlari yenilenemedi: " + BuildRequestError(www), false, true);
                yield break;
            }

            AIRuntimeConfigEnvelope envelope = null;
            try
            {
                envelope = JsonUtility.FromJson<AIRuntimeConfigEnvelope>(www.downloadHandler.text);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[KriminalAI] Runtime config parse hatasi: " + ex.Message);
            }

            if (envelope == null || !envelope.ok || envelope.config == null)
            {
                if (showFeedback)
                    AddMessageCard("Sistem", "AI runtime config gecersiz dondu.", false, true);
                yield break;
            }

            ApplyRuntimeConfig(envelope.config);

            if (showFeedback)
                AddMessageCard("Sistem", "AI ayarlari guncellendi. Prompt: " + promptVersion, false, true);
        }
    }

    private void ApplyRuntimeConfig(AIRuntimeConfig config)
    {
        runtimeAiEnabled = config.enabled;
        maintenanceMessage = config.maintenanceMessage ?? "";
        promptVersion = string.IsNullOrWhiteSpace(config.promptVersion) ? promptVersion : config.promptVersion;
        apiModel = string.IsNullOrWhiteSpace(config.chatModel) ? apiModel : config.chatModel;
        sttModel = string.IsNullOrWhiteSpace(config.sttModel) ? sttModel : config.sttModel;
        ttsModel = GetSupportedTtsModel(string.IsNullOrWhiteSpace(config.ttsModel) ? ttsModel : config.ttsModel);
        ttsVoice = GetSupportedTtsVoice(string.IsNullOrWhiteSpace(config.ttsVoice) ? ttsVoice : config.ttsVoice);
        apiTemperature = config.temperature <= 0f ? apiTemperature : config.temperature;
        apiMaxTokens = config.maxTokens <= 0 ? apiMaxTokens : config.maxTokens;

        if (!string.IsNullOrWhiteSpace(config.systemPrompt))
            systemPrompt = config.systemPrompt;

        if (!runtimeAiEnabled && !string.IsNullOrWhiteSpace(maintenanceMessage))
            Debug.Log("[KriminalAI] Backend devre disi: " + maintenanceMessage);
    }

    private bool IsAiInteractionAllowed(bool showFeedback)
    {
        if (localAiTemporarilyDisabled)
        {
            if (showFeedback)
                AddMessageCard("Sistem", "AI asistani bu cihaz icin yonetici tarafindan gecici olarak kapatildi.", false, true);
            return false;
        }

        if (!runtimeAiEnabled)
        {
            if (showFeedback)
                AddMessageCard("Sistem", string.IsNullOrWhiteSpace(maintenanceMessage) ? "AI asistani su anda devre disi." : maintenanceMessage, false, true);
            return false;
        }

        return true;
    }

    private string BuildRequestError(UnityWebRequest www)
    {
        string fallback = !string.IsNullOrWhiteSpace(www.error) ? www.error : ("HTTP " + www.responseCode);
        string body = www.downloadHandler != null ? www.downloadHandler.text : "";
        if (string.IsNullOrWhiteSpace(body))
            return fallback;

        try
        {
            BackendErrorResponse parsed = JsonUtility.FromJson<BackendErrorResponse>(body);
            if (parsed != null && !string.IsNullOrWhiteSpace(parsed.error))
                return parsed.error;
        }
        catch
        {
            // ignore
        }

        if (!string.IsNullOrWhiteSpace(body))
            return fallback + " | " + body;

        return fallback;
    }

    private string BuildChatRequestJson(string prompt)
    {
        string safeModel = EscapeJson(apiModel);
        string safePrompt = EscapeJson(prompt);
        string safeSystemPrompt = EscapeJson(systemPrompt);

        return "{" +
               "\"model\":\"" + safeModel + "\"," +
               "\"temperature\":" + apiTemperature.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," +
               "\"maxTokens\":" + apiMaxTokens + "," +
               "\"systemPrompt\":\"" + safeSystemPrompt + "\"," +
               "\"messages\":[{\"role\":\"user\",\"content\":\"" + safePrompt + "\"}]" +
               "}";
    }

    private string EscapeJson(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t");
    }

    private IEnumerator DeviceHeartbeatLoop()
    {
        while (true)
        {
            yield return WaitForFirebaseReady();

            Task heartbeatTask = null;
            try
            {
                Dictionary<string, object> payload = BuildDeviceStatusPayload();
                heartbeatTask = FirebaseDatabaseManager.Instance.RootReference.Child("DeviceStatus").Child(deviceId).UpdateChildrenAsync(payload);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[KriminalAI] Heartbeat yazilamadi: " + ex.Message);
            }

            if (heartbeatTask != null)
                yield return WaitForTask(heartbeatTask);

            yield return new WaitForSeconds(heartbeatIntervalSeconds);
        }
    }

    private IEnumerator DeviceCommandLoop()
    {
        while (true)
        {
            yield return WaitForFirebaseReady();
            yield return PollPendingDeviceCommands();
            yield return new WaitForSeconds(commandPollIntervalSeconds);
        }
    }

    private IEnumerator PollPendingDeviceCommands()
    {
        DatabaseReference commandsRef = FirebaseDatabaseManager.Instance.RootReference.Child("DeviceCommands").Child(deviceId);
        var readTask = commandsRef.GetValueAsync();
        yield return WaitForTask(readTask);

        if (readTask.IsFaulted || readTask.IsCanceled || readTask.Result == null || !readTask.Result.Exists)
            yield break;

        foreach (DataSnapshot commandSnapshot in readTask.Result.Children)
        {
            string status = commandSnapshot.Child("status").Value?.ToString() ?? "pending";
            if (!string.Equals(status, "pending", StringComparison.OrdinalIgnoreCase))
                continue;

            string commandType = commandSnapshot.Child("type").Value?.ToString() ?? "";
            yield return ExecuteRemoteCommand(commandType);

            Dictionary<string, object> update = new Dictionary<string, object>
            {
                { "status", "processed" },
                { "processedAt", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() },
                { "processedBy", deviceId }
            };

            Task ackTask = commandsRef.Child(commandSnapshot.Key).UpdateChildrenAsync(update);
            yield return WaitForTask(ackTask);
        }
    }

    private IEnumerator ExecuteRemoteCommand(string commandType)
    {
        switch (commandType)
        {
            case "reload_config":
                yield return LoadRuntimeConfig(true);
                break;

            case "restart_assistant":
                isSending = false;
                isRecording = false;
                if (audioSource != null)
                    audioSource.Stop();
                RemoveThinkingCard();
                SetPanelActive(false);
                yield return LoadRuntimeConfig(true);
                break;

            case "enable_ai":
                localAiTemporarilyDisabled = false;
                AddMessageCard("Sistem", "AI asistani bu cihaz icin tekrar etkinlestirildi.", false, true);
                break;

            case "disable_ai":
                localAiTemporarilyDisabled = true;
                AddMessageCard("Sistem", "AI asistani bu cihaz icin yonetici tarafindan kapatildi.", false, true);
                break;
        }
    }

    private Dictionary<string, object> BuildDeviceStatusPayload()
    {
        string activeUserName = CoreGameManager.Instance != null ? CoreGameManager.Instance.userName : "";
        string activeUserId = CoreGameManager.Instance != null ? CoreGameManager.Instance.userID : "";

        return new Dictionary<string, object>
        {
            { "deviceId", deviceId },
            { "deviceName", string.IsNullOrWhiteSpace(deviceIdOverride) ? SystemInfo.deviceName : deviceIdOverride },
            { "platform", Application.platform.ToString() },
            { "clientType", Application.isEditor ? "unity-editor" : "unity-client" },
            { "currentScene", SceneManager.GetActiveScene().name },
            { "assistantEnabled", runtimeAiEnabled && !localAiTemporarilyDisabled },
            { "panelOpen", isPanelActive },
            { "isOnline", true },
            { "lastSeen", DateTime.UtcNow.ToString("o") },
            { "updatedAt", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() },
            { "appVersion", Application.version },
            { "promptVersion", promptVersion },
            { "activeUserName", activeUserName },
            { "activeUserId", activeUserId }
        };
    }

    private IEnumerator WaitForFirebaseReady()
    {
        while (FirebaseDatabaseManager.Instance == null || !FirebaseDatabaseManager.Instance.IsReady || FirebaseDatabaseManager.Instance.RootReference == null)
            yield return new WaitForSeconds(1f);
    }

    private IEnumerator WaitForTask(Task task)
    {
        while (task != null && !task.IsCompleted)
            yield return null;
    }

    private string GetCurrentSessionId()
    {
        if (CoreGameManager.Instance != null && !string.IsNullOrWhiteSpace(CoreGameManager.Instance.userID))
            return CoreGameManager.Instance.userID;

        return "GuestSession";
    }

    private string GetOrCreateDeviceId()
    {
        if (!string.IsNullOrWhiteSpace(deviceIdOverride))
            return deviceIdOverride.Trim();

        if (PlayerPrefs.HasKey(DeviceIdPrefsKey))
            return PlayerPrefs.GetString(DeviceIdPrefsKey);

        string baseId = SystemInfo.deviceUniqueIdentifier;
        if (string.IsNullOrWhiteSpace(baseId) || baseId == SystemInfo.unsupportedIdentifier)
            baseId = Guid.NewGuid().ToString("N");

        string normalized = baseId.Replace(" ", "").Replace("-", "").ToLowerInvariant();
        if (normalized.Length > 20)
            normalized = normalized.Substring(0, 20);

        string generated = Application.platform.ToString().ToLowerInvariant() + "-" + normalized;
        PlayerPrefs.SetString(DeviceIdPrefsKey, generated);
        PlayerPrefs.Save();
        return generated;
    }

    private void RemoveThinkingCard()
    {
        if (thinkingCard != null)
        {
            Destroy(thinkingCard);
            thinkingCard = null;
        }
    }
}
