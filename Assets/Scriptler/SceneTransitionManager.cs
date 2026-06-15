using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { Instance = null; }

    [Header("Fade Ayarları")]
    [SerializeField] private float fadeDuration = 0.7f;
    [SerializeField] private Color fadeColor = Color.black;

    [Header("Yükleme Ekranı")]
    [SerializeField] private Sprite loadingSprite;
    [SerializeField] private string loadingText = "Sahne Yükleniyor...";

    private CanvasGroup fadeCanvasGroup;
    private Image fadeImage;
    private Image loadingImage;
    private TextMeshProUGUI loadingLabel;
    private bool isFading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildFadeCanvasIfNeeded();
    }

    private void BuildFadeCanvasIfNeeded()
    {
        if (fadeCanvasGroup != null && fadeImage != null)
            return;

        GameObject canvasGO = new GameObject("SceneFadeCanvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        // VR UYUMLU: ScreenSpaceOverlay Quest'te calismiyor (tek gozde render olur).
        // ScreenSpaceCamera kullaniyoruz, kamera yoksa Overlay'e fallback yapariz.
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 0.5f;
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        canvas.sortingOrder = 32767;

        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // Fade arka plan
        GameObject imageGO = new GameObject("FadeImage");
        imageGO.transform.SetParent(canvasGO.transform, false);

        fadeImage = imageGO.AddComponent<Image>();
        fadeImage.color = fadeColor;
        RectTransform rect = fadeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        fadeCanvasGroup = imageGO.AddComponent<CanvasGroup>();
        fadeCanvasGroup.alpha = 0f;
        fadeCanvasGroup.blocksRaycasts = false;

        // Yükleme görseli (ortada)
        GameObject imgGO = new GameObject("LoadingImage");
        imgGO.transform.SetParent(canvasGO.transform, false);
        loadingImage = imgGO.AddComponent<Image>();
        loadingImage.preserveAspect = true;

        RectTransform imgRect = loadingImage.rectTransform;
        imgRect.anchorMin = new Vector2(0.5f, 0.5f);
        imgRect.anchorMax = new Vector2(0.5f, 0.5f);
        imgRect.pivot = new Vector2(0.5f, 0.5f);
        imgRect.sizeDelta = new Vector2(200f, 200f);
        imgRect.anchoredPosition = new Vector2(0f, 40f);

        if (loadingSprite != null)
            loadingImage.sprite = loadingSprite;
        else
            loadingImage.color = Color.clear;

        loadingImage.gameObject.SetActive(false);

        // Yükleme yazısı (görselin altında)
        GameObject txtGO = new GameObject("LoadingLabel");
        txtGO.transform.SetParent(canvasGO.transform, false);
        loadingLabel = txtGO.AddComponent<TextMeshProUGUI>();
        loadingLabel.text = loadingText;
        loadingLabel.fontSize = 28f;
        loadingLabel.color = Color.white;
        loadingLabel.alignment = TextAlignmentOptions.Center;

        RectTransform txtRect = loadingLabel.rectTransform;
        txtRect.anchorMin = new Vector2(0.5f, 0.5f);
        txtRect.anchorMax = new Vector2(0.5f, 0.5f);
        txtRect.pivot = new Vector2(0.5f, 0.5f);
        txtRect.sizeDelta = new Vector2(600f, 60f);
        txtRect.anchoredPosition = new Vector2(0f, -80f);

        loadingLabel.gameObject.SetActive(false);
    }

    public static void LoadSceneWithFade(string sceneName, float? customDuration = null)
    {
        var mgr = GetOrCreateInstance();
        if (customDuration.HasValue && customDuration.Value > 0f)
        {
            mgr.fadeDuration = customDuration.Value;
        }

        mgr.StartCoroutine(mgr.FadeAndSwitch(sceneName));
    }

    private static SceneTransitionManager GetOrCreateInstance()
    {
        if (Instance != null)
            return Instance;

        GameObject go = new GameObject("SceneTransitionManager");
        return go.AddComponent<SceneTransitionManager>();
    }

    private IEnumerator FadeAndSwitch(string sceneName)
    {
        if (isFading || string.IsNullOrEmpty(sceneName))
            yield break;

        BuildFadeCanvasIfNeeded();
        isFading = true;
        fadeCanvasGroup.blocksRaycasts = true;

        SetLoadingVisible(true);
        VRPlayerManager.PrepareForSceneTransition();

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
        loadOp.allowSceneActivation = false;

        yield return Fade(0f, 1f);

        while (loadOp.progress < 0.9f)
            yield return null;

        loadOp.allowSceneActivation = true;
        while (!loadOp.isDone)
            yield return null;

        // VR UYUMU: Yeni sahnenin kamerasini bagla
        Camera newCam = Camera.main;
        if (newCam != null)
        {
            Canvas c = fadeCanvasGroup.GetComponentInParent<Canvas>();
            if (c != null && c.renderMode == RenderMode.ScreenSpaceCamera)
            {
                c.worldCamera = newCam;
            }
        }

        // Yukleme ekranini gizle
        SetLoadingVisible(false);

        // Fade-in
        yield return Fade(1f, 0f);

        // GUVENLIK: blocksRaycasts MUTLAKA kapatilmali, yoksa oyuncu hicbir seye tiklayamaz
        fadeCanvasGroup.blocksRaycasts = false;
        fadeCanvasGroup.alpha = 0f; // Ekstra garanti
        isFading = false;
    }

    /// <summary>
    /// Guvenlik: Fade isleminin takilmasi durumunda disaridan sifirlama.
    /// Sahne yuklendiginde otomatik cagrilir.
    /// </summary>
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoadedSafety;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedSafety;
    }

    private void OnSceneLoadedSafety(Scene scene, LoadSceneMode mode)
    {
        // Fade takilmissa zorla sifirla (3 saniye sonra)
        StartCoroutine(FadeGuvenlikSifirla());
    }

    private IEnumerator FadeGuvenlikSifirla()
    {
        yield return new WaitForSeconds(3f);
        if (fadeCanvasGroup != null && fadeCanvasGroup.blocksRaycasts && !isFading)
        {
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvasGroup.alpha = 0f;
            Debug.LogWarning("[SceneTransitionManager] Guvenlik sifirlama: blocksRaycasts zorla kapatildi!");
        }
    }

    private void SetLoadingVisible(bool visible)
    {
        if (loadingImage != null)
            loadingImage.gameObject.SetActive(visible && loadingSprite != null);

        if (loadingLabel != null)
            loadingLabel.gameObject.SetActive(visible && !string.IsNullOrEmpty(loadingText));
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        fadeCanvasGroup.alpha = to;
    }
}
