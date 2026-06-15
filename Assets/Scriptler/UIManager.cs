using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Karsilama Paneli (Oyun Basi)")]
    public GameObject welcomePanel;
    public TextMeshProUGUI welcomeTitleText;
    public TextMeshProUGUI welcomeInfoText;
    public TMP_InputField nameInputField;
    public string sceneTitle;
    [TextArea(3, 5)] public string sceneInfo;

    [Header("Oyun Ici Bildirim Paneli (3D/Kamera Takip)")]
    public GameObject notificationCanvas;
    public TextMeshProUGUI mesajYazisi;
    public Transform oyuncuKamerasi;

    [Header("Gorev Listesi Paneli")]
    public GameObject gorevListesiPaneli;
    public TextMeshProUGUI[] gorevMaddeleri;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        RebindSceneUiReferences();
        ApplyWelcomeText();
        RefreshTaskListFromCurrentManager();

        if (CoreGameManager.Instance != null && CoreGameManager.Instance.isReturningFromSimulation)
        {
            GameObject welcomeObj = FindWelcomePanelObject();
            if (welcomeObj != null)
                welcomeObj.SetActive(false);
        }

        if (welcomePanel != null)
        {
            if (CoreGameManager.Instance != null && CoreGameManager.Instance.isReturningFromSimulation)
            {
                welcomePanel.SetActive(false);
            }
            else
            {
                welcomePanel.SetActive(true);
                PositionPanelInFrontOfPlayer(welcomePanel.transform, 2.5f);
            }
        }

        if (notificationCanvas != null)
            notificationCanvas.SetActive(false);

        if (gorevListesiPaneli != null)
            gorevListesiPaneli.SetActive(true);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RebindSceneUiReferences();
        ApplyWelcomeText();
        RefreshTaskListFromCurrentManager();

        if (notificationCanvas != null)
            notificationCanvas.SetActive(false);
    }

    private void ApplyWelcomeText()
    {
        oyuncuKamerasi = Camera.main != null ? Camera.main.transform : null;
        AutoFillWelcomeTextIfMissing();

        if (welcomeTitleText != null)
            welcomeTitleText.text = sceneTitle;

        if (welcomeInfoText != null)
            welcomeInfoText.text = sceneInfo;
    }

    private void RebindSceneUiReferences()
    {
        welcomePanel = FindWelcomePanelObject();
        welcomeTitleText = null;
        welcomeInfoText = null;
        nameInputField = null;

        if (welcomePanel != null)
        {
            TextMeshProUGUI[] texts = welcomePanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (texts.Length > 0)
                welcomeTitleText = texts[0];
            if (texts.Length > 1)
                welcomeInfoText = texts[1];

            nameInputField = welcomePanel.GetComponentInChildren<TMP_InputField>(true);
        }

        notificationCanvas = FindSceneObjectByName("NotificationCanvas");
        mesajYazisi = notificationCanvas != null
            ? notificationCanvas.GetComponentInChildren<TextMeshProUGUI>(true)
            : null;

        gorevListesiPaneli = FindSceneObjectByName("GorevCanvas");
        if (gorevListesiPaneli == null)
            gorevListesiPaneli = FindSceneObjectByName("GorevListesiPaneli");

        gorevMaddeleri = gorevListesiPaneli != null
            ? CollectTaskLabels(gorevListesiPaneli)
            : null;
    }

    private GameObject FindWelcomePanelObject()
    {
        GameObject panel = FindSceneObjectByName("Welcome_Tutorial_Canvas");
        if (panel == null)
            panel = FindSceneObjectByName("Welcome_Tutorial");
        if (panel == null)
            panel = FindSceneObjectByName("Karsilama_Canvas");
        return panel;
    }

    private GameObject FindSceneObjectByName(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
            return null;

        Scene activeScene = SceneManager.GetActiveScene();
        GameObject activeObject = GameObject.Find(objectName);
        if (activeObject != null && activeObject.scene == activeScene)
            return activeObject;

        if (activeObject != null && activeObject.scene != activeScene)
            activeObject = null;

        if (activeObject != null)
            return activeObject;

        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform tr in allTransforms)
        {
            if (tr == null || tr.gameObject == null)
                continue;

            if (tr.gameObject.name != objectName)
                continue;

            if (!tr.gameObject.scene.IsValid())
                continue;

            if (tr.gameObject.scene != activeScene)
                continue;

            return tr.gameObject;
        }

        return null;
    }

    private TextMeshProUGUI[] CollectTaskLabels(GameObject panel)
    {
        TextMeshProUGUI[] allTexts = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        List<TextMeshProUGUI> filtered = new List<TextMeshProUGUI>(allTexts.Length);

        foreach (TextMeshProUGUI text in allTexts)
        {
            if (text == null)
                continue;

            string objectName = text.gameObject.name;
            if (objectName.StartsWith("Gorev_") || objectName.Contains("Gorev_"))
                filtered.Add(text);
        }

        if (filtered.Count == 0)
            return allTexts;

        filtered.Sort(CompareTaskLabels);
        return filtered.ToArray();
    }

    private static int CompareTaskLabels(TextMeshProUGUI left, TextMeshProUGUI right)
    {
        int leftIndex = ExtractTaskLabelIndex(left != null ? left.gameObject.name : null);
        int rightIndex = ExtractTaskLabelIndex(right != null ? right.gameObject.name : null);

        if (leftIndex >= 0 && rightIndex >= 0 && leftIndex != rightIndex)
            return leftIndex.CompareTo(rightIndex);

        int leftSibling = left != null ? left.transform.GetSiblingIndex() : 0;
        int rightSibling = right != null ? right.transform.GetSiblingIndex() : 0;
        return leftSibling.CompareTo(rightSibling);
    }

    private static int ExtractTaskLabelIndex(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
            return -1;

        int lastUnderscore = objectName.LastIndexOf('_');
        if (lastUnderscore >= 0 && lastUnderscore < objectName.Length - 1)
        {
            if (int.TryParse(objectName.Substring(lastUnderscore + 1), out int parsedIndex))
                return parsedIndex;
        }

        string digits = string.Empty;
        foreach (char c in objectName)
        {
            if (char.IsDigit(c))
                digits += c;
        }

        return int.TryParse(digits, out int fallbackIndex) ? fallbackIndex : -1;
    }

    public void RefreshTaskListFromCurrentManager()
    {
        if (!ShouldDisplayTaskListForActiveScene())
        {
            GorevListesiniTemizle();
            return;
        }

        if (ModularTaskManager.Instance != null)
            GorevListesiniYenile(ModularTaskManager.Instance);
        else
            GorevListesiniTemizle();
    }

    public void GorevListesiniYenile(ModularTaskManager taskManager)
    {
        RebindSceneUiReferences();

        if (!ShouldDisplayTaskListForActiveScene() || taskManager == null || gorevListesiPaneli == null)
        {
            GorevListesiniTemizle();
            return;
        }

        int targetCount = taskManager.Gorevler != null ? taskManager.Gorevler.Count : 0;
        EnsureTaskSlotCount(targetCount);

        if (gorevMaddeleri == null || gorevMaddeleri.Length == 0)
            return;

        for (int i = 0; i < gorevMaddeleri.Length; i++)
        {
            TextMeshProUGUI taskLabel = gorevMaddeleri[i];
            if (taskLabel == null)
                continue;

            bool shouldShow = i < targetCount;
            taskLabel.gameObject.SetActive(shouldShow);
            if (!shouldShow)
                continue;

            GorevTanimi gorev = taskManager.Gorevler[i];
            ApplyTaskVisual(taskLabel, i, gorev.GorevAdi, gorev.Tamamlandi);
        }
    }

    public void GorevListesiniTemizle()
    {
        if (gorevMaddeleri == null)
            return;

        foreach (TextMeshProUGUI taskLabel in gorevMaddeleri)
        {
            if (taskLabel != null)
                taskLabel.gameObject.SetActive(false);
        }
    }

    private void EnsureTaskSlotCount(int targetCount)
    {
        if (gorevListesiPaneli == null)
            return;

        if (gorevMaddeleri == null || gorevMaddeleri.Length == 0)
            gorevMaddeleri = CollectTaskLabels(gorevListesiPaneli);

        if (gorevMaddeleri == null || gorevMaddeleri.Length == 0 || targetCount <= 0)
            return;

        List<TextMeshProUGUI> taskLabels = new List<TextMeshProUGUI>(gorevMaddeleri);
        TextMeshProUGUI template = null;

        foreach (TextMeshProUGUI label in taskLabels)
        {
            if (label != null)
            {
                template = label;
                break;
            }
        }

        if (template == null)
            return;

        for (int i = taskLabels.Count; i < targetCount; i++)
        {
            GameObject newObject = Instantiate(template.gameObject, template.transform.parent);
            newObject.name = "Gorev_" + i;
            taskLabels.Add(newObject.GetComponent<TextMeshProUGUI>());
        }

        gorevMaddeleri = taskLabels.ToArray();
    }

    private void ApplyTaskVisual(TextMeshProUGUI taskLabel, int taskIndex, string taskName, bool tamamlandi)
    {
        if (taskLabel == null)
            return;

        string baseText = (taskIndex + 1) + ") " + taskName;
        taskLabel.text = tamamlandi
            ? "<s>" + baseText + "</s> <color=green>(OK)</color>"
            : baseText;
        taskLabel.color = tamamlandi ? Color.gray : Color.white;
    }

    private void AutoFillWelcomeTextIfMissing()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "egitim_modul1")
        {
            sceneTitle = "MODUL 1: KORUYUCU EKIPMAN (PPE)";
            sceneInfo = "Olay yerine girmeden once prosedure uygun olarak eldiven, maske ve galos kusanin ve guvenlik seridini cekin.";
            return;
        }

        if (sceneName == "egitim_modul2")
        {
            sceneTitle = "MODUL 2: DELIL TESPITI";
            sceneInfo = "Bu modulde delil tespiti adimlarini uygulayin: cevre guvenligi, fotograf ve isaretleme sureclerini tamamlayin.";
            return;
        }

        if (sceneName == "egitim_modul3")
        {
            sceneTitle = "MODUL 3: DELIL TOPLAMA";
            sceneInfo = "Bu modulde kan numunesi, parmak izi ve silah delil kutulama adimlarini tamamlayin.";
            return;
        }

        if (sceneName == "egitim_modul4")
        {
            sceneTitle = "MODUL 4";
            sceneInfo = "Bu modulde verilen gorevleri tamamlayin.";
            return;
        }

        if (!IsMissingOrPlaceholder(sceneTitle, sceneInfo))
            return;
    }

    private static bool IsMissingOrPlaceholder(string title, string info)
    {
        bool titleMissing = string.IsNullOrWhiteSpace(title) || title.Trim().ToUpperInvariant() == "BASLIK";
        bool infoMissing =
            string.IsNullOrWhiteSpace(info) ||
            info.Trim().ToUpperInvariant().Contains("ACIKLAMA METNI");
        return titleMissing || infoMissing;
    }

    public void StartMission()
    {
        if (welcomePanel != null)
            welcomePanel.SetActive(false);
    }

    public void GoreviTamamlaGorsel(int gorevIndex)
    {
        if (ModularTaskManager.Instance != null)
        {
            GorevListesiniYenile(ModularTaskManager.Instance);
            return;
        }

        if (gorevMaddeleri == null || gorevIndex < 0 || gorevIndex >= gorevMaddeleri.Length)
            return;

        if (gorevMaddeleri[gorevIndex] != null)
        {
            gorevMaddeleri[gorevIndex].text = "<s>" + gorevMaddeleri[gorevIndex].text + "</s> <color=green>(OK)</color>";
            gorevMaddeleri[gorevIndex].color = Color.gray;
        }
    }

    public void UyariGoster(string mesaj, bool hataMi)
    {
        oyuncuKamerasi = Camera.main != null ? Camera.main.transform : null;

        if (mesajYazisi != null)
        {
            mesajYazisi.color = Color.white;
            mesajYazisi.text = hataMi
                ? "<color=red>HATA:</color> " + mesaj
                : "<color=green>BILGI:</color> " + mesaj;
        }
        else
        {
            Debug.LogWarning("[UIManager] mesajYazisi atanmamis.");
        }

        if (notificationCanvas != null && oyuncuKamerasi != null)
        {
            PositionPanelInFrontOfPlayer(notificationCanvas.transform, 2.2f);
            notificationCanvas.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[UIManager] notificationCanvas veya oyuncuKamerasi atanamadigi icin bildirim yerlestirilemedi.");
        }

        CancelInvoke(nameof(UyariKapat));
        Invoke(nameof(UyariKapat), 3.5f);
    }

    public void UyariKapat()
    {
        if (notificationCanvas != null)
            notificationCanvas.SetActive(false);
    }

    public void ShowWarning(string message)
    {
        UyariGoster(message, true);
    }

    public void ShowSuccess(string message)
    {
        UyariGoster(message, false);
    }

    private bool ShouldDisplayTaskListForActiveScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName.StartsWith("egitim_modul");
    }

    private void PositionPanelInFrontOfPlayer(Transform panelTransform, float distance)
    {
        if (panelTransform == null)
            return;

        oyuncuKamerasi = Camera.main != null ? Camera.main.transform : null;
        if (oyuncuKamerasi == null)
            return;

        Vector3 spawnDir = oyuncuKamerasi.forward;
        spawnDir.y = 0f;
        spawnDir.Normalize();

        Vector3 panelPosition = oyuncuKamerasi.position + spawnDir * distance;
        panelPosition.y = oyuncuKamerasi.position.y;
        panelTransform.position = panelPosition;

        Vector3 lookDir = panelPosition - oyuncuKamerasi.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            panelTransform.rotation = Quaternion.LookRotation(lookDir);
    }
}
