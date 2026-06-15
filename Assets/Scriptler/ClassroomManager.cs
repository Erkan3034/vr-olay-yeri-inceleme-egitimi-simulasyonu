using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

[System.Serializable]
public class ModuleData
{
    public string moduleName; 
    public Sprite[] pdfSlides; 
    public VideoClip videoClip; 
    public Sprite infographicSprite; 
    public string simulationSceneName; 
}

public class ClassroomManager : MonoBehaviour
{
    [Header("Egitim Modulleri")]
    public ModuleData[] modules; 

    private ModuleData currentModuleData; 

    [Header("Egitim Akisi (Ana Paneller)")]
    public GameObject panelModulSecim; 
    public GameObject panel_SideMenu;   
    public GameObject panel_MainContentArea; 

    [Header("Icerik Panelleri")]
    public GameObject panelSunum;
    public GameObject panelVideo;
    public GameObject panelInfografik;
    public GameObject panelTest;

    [Header("Sunum Arayuzu")]
    private int currentSlideIndex = 0;
    public Image slideDisplay;
    public TextMeshProUGUI pageText;
    public Button btnNext;

    [Header("Video ve Infografik Arayuzu")]
    public VideoPlayer videoPlayer;
    public Image infographicDisplay; 

    [Header("Oyun Yonetimi")]
    public int activeModuleIndex = 0;
    public bool allModulesFinished = false;

    [Header("Test Kilidi Ayarlari")]
    public Button btn_SideMenuTest; 
    public GameObject kilitIkonu; 

    // Sınıfa simülasyondan dönüş bilgisi (global flag hızlı sıfırlansa bile test kilidini yönetebilmek için)
    private bool returnedFromSimulationThisSession = false;

    void Start()
    {
        InitialState();

        if (CoreGameManager.Instance != null && CoreGameManager.Instance.isReturningFromSimulation)
        {
            returnedFromSimulationThisSession = true;
            StartTestPhase();

            GameObject welcomeObj = GameObject.Find("Welcome_Tutorial_Canvas");
            if (welcomeObj == null) welcomeObj = GameObject.Find("Welcome_Tutorial_Canvas");
            if (welcomeObj != null) Destroy(welcomeObj);

            // Kritik: bu flag true kalırsa bir sonraki modül sahnesinde UIManager karşılama panelini yok edebilir.
            // Dönüş akışını yerel bool ile takip ediyoruz; global flag'i hemen temizle.
            ResetSimulationFlag();
        }
    }

    void InitialState()
    {
        panelModulSecim.SetActive(true);
        panel_SideMenu.SetActive(false);
        panel_MainContentArea.SetActive(false);
        HideAllContent();
    }

    public void StartModule(int moduleIndex)
    {
        if (moduleIndex >= 0 && moduleIndex < modules.Length)
        {
            currentModuleData = modules[moduleIndex];
            activeModuleIndex = moduleIndex;
            CoreGameManager.Instance.activeModuleIndex = moduleIndex;
            if (videoPlayer != null) videoPlayer.clip = currentModuleData.videoClip;
            if (infographicDisplay != null) infographicDisplay.sprite = currentModuleData.infographicSprite;
            currentSlideIndex = 0;
            UpdateSlide();
            panelModulSecim.SetActive(false);
            panel_SideMenu.SetActive(true);
            panel_MainContentArea.SetActive(true);
            CheckTestLock();
            GoToPresentation();
        }
    }

    void CheckTestLock()
    {
        if (returnedFromSimulationThisSession || (CoreGameManager.Instance != null && CoreGameManager.Instance.isReturningFromSimulation))
        {
            btn_SideMenuTest.interactable = true;
            if (kilitIkonu != null) kilitIkonu.SetActive(false);
        }
        else
        {
            btn_SideMenuTest.interactable = false;
            if (kilitIkonu != null) kilitIkonu.SetActive(true);
        }
    }

    public void GoToPresentation()
    {
        if (videoPlayer != null) videoPlayer.Stop();
        ShowContent(panelSunum);
    }

    public void GoToVideo()
    {
        ShowContent(panelVideo);
        if (videoPlayer != null) videoPlayer.Play();
    }

    public void GoToInfographic()
    {
        if (videoPlayer != null) videoPlayer.Stop();
        ShowContent(panelInfografik);
    }

    public void StartTestPhase()
    {
        if (videoPlayer != null) videoPlayer.Stop();
        panelModulSecim.SetActive(false);
        panel_SideMenu.SetActive(true);
        panel_MainContentArea.SetActive(true);
        ShowContent(panelTest);
    }

    public void BackToModuleSelection()
    {
        if (videoPlayer != null) videoPlayer.Stop();
        InitialState();
    }

    public void PassTest()
    {
        CoreGameManager.Instance.CompleteCurrentModule();
        InitialState();
    }

    private void ShowContent(GameObject contentPanelToShow)
    {
        HideAllContent();
        if (contentPanelToShow != null) contentPanelToShow.SetActive(true);
    }

    private void HideAllContent()
    {
        if (panelSunum != null) panelSunum.SetActive(false);
        if (panelVideo != null) panelVideo.SetActive(false);
        if (panelInfografik != null) panelInfografik.SetActive(false);
        if (panelTest != null) panelTest.SetActive(false);
    }

    public void NextSlide()
    {
        if (currentModuleData == null || currentModuleData.pdfSlides.Length == 0) return;
        if (currentSlideIndex < currentModuleData.pdfSlides.Length - 1)
        {
            currentSlideIndex++;
            UpdateSlide();
        }
        else
        {
            GoToVideo();
        }
    }

    public void PreviousSlide()
    {
        if (currentSlideIndex > 0)
        {
            currentSlideIndex--;
            UpdateSlide();
        }
    }

    private void UpdateSlide()
    {
        if (currentModuleData == null || currentModuleData.pdfSlides.Length == 0) return;
        if (slideDisplay != null) slideDisplay.sprite = currentModuleData.pdfSlides[currentSlideIndex];
        if (pageText != null) pageText.text = "Sayfa " + (currentSlideIndex + 1) + " / " + currentModuleData.pdfSlides.Length;
        if (btnNext != null)
        {
            TMPro.TextMeshProUGUI btnText = btnNext.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (currentSlideIndex == currentModuleData.pdfSlides.Length - 1)
            {
                btnText.text = ">";
                btnText.color = Color.green;
            }
            else
            {
                btnText.color = Color.white;
            }
        }
    }

    public void GoToSimulationScene()
    {
        if (currentModuleData == null)
            return;

        // Inspector'daki alan yanlış/eskimiş kalabiliyor (örn. "uygulama_yedek"). guncellendi
        // Önce modül index'ine göre egitim_modulX sahnesini tercih et; yoksa ModuleData'daki isme düş.
        string preferredScene = $"egitim_modul{activeModuleIndex + 1}";
        string fallbackScene = currentModuleData.simulationSceneName;

        string sceneToLoad =
            !string.IsNullOrEmpty(preferredScene) && Application.CanStreamedLevelBeLoaded(preferredScene)
                ? preferredScene
                : fallbackScene;

        if (string.IsNullOrEmpty(sceneToLoad))
            return;

        if (CoreGameManager.Instance != null)
            CoreGameManager.Instance.isReturningFromSimulation = false;

        AkilliKonumlandirici.SahneDegistir(sceneToLoad);
    }

    private void ResetSimulationFlag()
    {
        if (CoreGameManager.Instance != null) CoreGameManager.Instance.isReturningFromSimulation = false;
    }
}
