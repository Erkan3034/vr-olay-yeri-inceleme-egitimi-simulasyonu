
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class LoginCanvasRebuilder : MonoBehaviour
{
    [MenuItem("Tools/Rebuild Login Canvas")]
    public static void RebuildLoginCanvas()
    {
        // Find the canvas
        GameObject canvasObj = GameObject.Find("LoginCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("LoginCanvas not found!");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(canvasObj, "Rebuild Login Canvas");

        // ===== STEP 1: Delete ALL existing children =====
        while (canvasObj.transform.childCount > 0)
        {
            Undo.DestroyObjectImmediate(canvasObj.transform.GetChild(0).gameObject);
        }

        // ===== STEP 2: Fix Canvas settings =====
        RectTransform canvasRT = canvasObj.GetComponent<RectTransform>();
        canvasRT.sizeDelta = new Vector2(800, 500);
        canvasRT.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        canvasRT.localRotation = Quaternion.identity;

        // Remove old Image on the canvas itself
        Image canvasImage = canvasObj.GetComponent<Image>();
        if (canvasImage != null)
        {
            canvasImage.enabled = false;
        }

        // Ensure Canvas is WorldSpace
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.WorldSpace;
        }

        // ===== STEP 3: Create Background Panel =====
        GameObject bgPanel = new GameObject("Login_Panel_BG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgPanel.transform.SetParent(canvasObj.transform, false);
        bgPanel.layer = LayerMask.NameToLayer("UI");
        RectTransform bgRT = bgPanel.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImage = bgPanel.GetComponent<Image>();
        // Dark semi-transparent background (glassmorphism base)
        bgImage.color = new Color(0.05f, 0.08f, 0.15f, 0.85f);
        bgImage.raycastTarget = true;
        Sprite glassTex = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI_Glass_BG.png");
        if (glassTex != null) bgImage.sprite = glassTex;

        // ===== STEP 4: Create Header Text =====
        GameObject headerObj = new GameObject("Login_Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        headerObj.transform.SetParent(canvasObj.transform, false);
        headerObj.layer = LayerMask.NameToLayer("UI");
        RectTransform headerRT = headerObj.GetComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0.1f, 0.7f);
        headerRT.anchorMax = new Vector2(0.9f, 0.95f);
        headerRT.offsetMin = Vector2.zero;
        headerRT.offsetMax = Vector2.zero;
        TextMeshProUGUI headerTMP = headerObj.GetComponent<TextMeshProUGUI>();
        headerTMP.text = "KRİMİNAL EĞİTİM MERKEZİ";
        headerTMP.fontSize = 48;
        headerTMP.fontStyle = FontStyles.Bold;
        headerTMP.alignment = TextAlignmentOptions.Center;
        headerTMP.color = Color.white;
        headerTMP.enableAutoSizing = false;

        // ===== STEP 5: Create Subtitle =====
        GameObject subObj = new GameObject("Login_Subtitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        subObj.transform.SetParent(canvasObj.transform, false);
        subObj.layer = LayerMask.NameToLayer("UI");
        RectTransform subRT = subObj.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0.15f, 0.58f);
        subRT.anchorMax = new Vector2(0.85f, 0.7f);
        subRT.offsetMin = Vector2.zero;
        subRT.offsetMax = Vector2.zero;
        TextMeshProUGUI subTMP = subObj.GetComponent<TextMeshProUGUI>();
        subTMP.text = "Olay Yeri İnceleme Simülasyonu";
        subTMP.fontSize = 22;
        subTMP.alignment = TextAlignmentOptions.Center;
        subTMP.color = new Color(0.7f, 0.8f, 1f, 0.8f);

        // ===== STEP 6: Create Input Field =====
        // Input Field BG
        GameObject inputObj = new GameObject("Login_InputField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
        inputObj.transform.SetParent(canvasObj.transform, false);
        inputObj.layer = LayerMask.NameToLayer("UI");
        RectTransform inputRT = inputObj.GetComponent<RectTransform>();
        inputRT.anchorMin = new Vector2(0.15f, 0.38f);
        inputRT.anchorMax = new Vector2(0.85f, 0.55f);
        inputRT.offsetMin = Vector2.zero;
        inputRT.offsetMax = Vector2.zero;
        Image inputImage = inputObj.GetComponent<Image>();
        inputImage.color = new Color(0.15f, 0.18f, 0.25f, 0.9f);

        // TextArea (viewport)
        GameObject textArea = new GameObject("TextArea", typeof(RectTransform));
        textArea.transform.SetParent(inputObj.transform, false);
        textArea.layer = LayerMask.NameToLayer("UI");
        RectTransform textAreaRT = textArea.GetComponent<RectTransform>();
        textAreaRT.anchorMin = Vector2.zero;
        textAreaRT.anchorMax = Vector2.one;
        textAreaRT.offsetMin = new Vector2(20, 5);
        textAreaRT.offsetMax = new Vector2(-20, -5);

        // Placeholder
        GameObject placeholderObj = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        placeholderObj.transform.SetParent(textArea.transform, false);
        placeholderObj.layer = LayerMask.NameToLayer("UI");
        RectTransform phRT = placeholderObj.GetComponent<RectTransform>();
        phRT.anchorMin = Vector2.zero;
        phRT.anchorMax = Vector2.one;
        phRT.offsetMin = Vector2.zero;
        phRT.offsetMax = Vector2.zero;
        TextMeshProUGUI phTMP = placeholderObj.GetComponent<TextMeshProUGUI>();
        phTMP.text = "Kursiyer İsmi Giriniz...";
        phTMP.fontSize = 28;
        phTMP.fontStyle = FontStyles.Italic;
        phTMP.alignment = TextAlignmentOptions.MidlineLeft;
        phTMP.color = new Color(0.5f, 0.55f, 0.65f, 0.7f);

        // Input Text
        GameObject inputTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        inputTextObj.transform.SetParent(textArea.transform, false);
        inputTextObj.layer = LayerMask.NameToLayer("UI");
        RectTransform textRT = inputTextObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;
        TextMeshProUGUI textTMP = inputTextObj.GetComponent<TextMeshProUGUI>();
        textTMP.text = "";
        textTMP.fontSize = 28;
        textTMP.alignment = TextAlignmentOptions.MidlineLeft;
        textTMP.color = Color.white;

        // Wire up TMP_InputField
        TMP_InputField inputField = inputObj.GetComponent<TMP_InputField>();
        inputField.textViewport = textAreaRT;
        inputField.textComponent = textTMP;
        inputField.placeholder = phTMP;
        inputField.fontAsset = textTMP.font;
        inputField.pointSize = 28;

        // ===== STEP 7: Create Start Button =====
        GameObject btnObj = new GameObject("Start_Button_New", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(canvasObj.transform, false);
        btnObj.layer = LayerMask.NameToLayer("UI");
        RectTransform btnRT = btnObj.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.25f, 0.1f);
        btnRT.anchorMax = new Vector2(0.75f, 0.3f);
        btnRT.offsetMin = Vector2.zero;
        btnRT.offsetMax = Vector2.zero;
        Image btnImage = btnObj.GetComponent<Image>();
        btnImage.color = new Color(0.1f, 0.4f, 0.9f, 0.9f);

        // Button Text
        GameObject btnTextObj = new GameObject("Button_Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        btnTextObj.layer = LayerMask.NameToLayer("UI");
        RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
        btnTextRT.anchorMin = Vector2.zero;
        btnTextRT.anchorMax = Vector2.one;
        btnTextRT.offsetMin = Vector2.zero;
        btnTextRT.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTMP = btnTextObj.GetComponent<TextMeshProUGUI>();
        btnTMP.text = "EĞİTİMİ BAŞLAT";
        btnTMP.fontSize = 36;
        btnTMP.fontStyle = FontStyles.Bold;
        btnTMP.alignment = TextAlignmentOptions.Center;
        btnTMP.color = Color.white;

        // Button hover colors
        Button btn = btnObj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.1f, 0.4f, 0.9f, 0.9f);
        colors.highlightedColor = new Color(0.2f, 0.5f, 1f, 1f);
        colors.pressedColor = new Color(0.05f, 0.3f, 0.7f, 1f);
        colors.selectedColor = new Color(0.15f, 0.45f, 0.95f, 1f);
        btn.colors = colors;

        // ===== STEP 8: Set sibling order =====
        bgPanel.transform.SetSiblingIndex(0);
        headerObj.transform.SetSiblingIndex(1);
        subObj.transform.SetSiblingIndex(2);
        inputObj.transform.SetSiblingIndex(3);
        btnObj.transform.SetSiblingIndex(4);

        EditorUtility.SetDirty(canvasObj);

        Debug.Log("Login Canvas rebuilt successfully! Now wire up references in CoreGameManager and UIManager.");
    }
}
