using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class VirtualKeyboard : MonoBehaviour
{
    public TMP_InputField targetInputField;
    public KriminalAIController aiController;

    void Awake()
    {
        Debug.Log("[VK] Awake çalıştı. GameObject: " + gameObject.name);
    }

    void Start()
    {
        Debug.Log("[VK] Start çalıştı.");
        Debug.Log("[VK] targetInputField: " + (targetInputField != null ? targetInputField.gameObject.name : "NULL"));
        Debug.Log("[VK] aiController: " + (aiController != null ? aiController.gameObject.name : "NULL"));

        BindAllButtons();
    }

    private void BindAllButtons()
    {
        // Bu script'in takılı olduğu GameObject'in TÜM alt objelerindeki butonları bul
        Button[] buttons = GetComponentsInChildren<Button>(true);
        Debug.Log("[VK] GetComponentsInChildren ile bulunan toplam Button sayısı: " + buttons.Length);

        int boundCount = 0;

        foreach (Button btn in buttons)
        {
            string btnName = btn.gameObject.name;

            if (!btnName.StartsWith("Key_"))
            {
                Debug.Log("[VK] Atlandı (Key_ ile başlamıyor): " + btnName);
                continue;
            }

            string keyVal = btnName.Substring(4);
            Debug.Log("[VK] Buton bulundu: " + btnName + " → keyVal: " + keyVal);

            // Eski dinleyicileri temizle
            btn.onClick.RemoveAllListeners();

            if (keyVal == "Space")
            {
                btn.onClick.AddListener(OnSpacePress);
                Debug.Log("[VK] SPACE bağlandı");
            }
            else if (keyVal == "Backspace")
            {
                btn.onClick.AddListener(OnBackspacePress);
                Debug.Log("[VK] BACKSPACE bağlandı");
            }
            else if (keyVal == "Enter")
            {
                btn.onClick.AddListener(OnEnterPress);
                Debug.Log("[VK] ENTER/GONDER bağlandı");
            }
            else
            {
                string captured = keyVal;
                btn.onClick.AddListener(delegate { OnKeyPress(captured); });
                Debug.Log("[VK] Karakter tuşu bağlandı: " + captured);
            }

            boundCount++;
        }

        Debug.Log("[VK] ========== TOPLAM BAĞLANAN TUŞ: " + boundCount + " ==========");

        if (boundCount == 0)
        {
            Debug.LogError("[VK] HİÇBİR TUŞ BAĞLANAMADI! Butonlar bu GameObject'in altında olmayabilir.");
            Debug.LogError("[VK] Bu script şu obje üzerinde: " + gameObject.name);
            Debug.LogError("[VK] Çocuk sayısı: " + transform.childCount);
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                Debug.LogError("[VK]   Çocuk[" + i + "]: " + child.name + " (Button var mı: " + (child.GetComponent<Button>() != null) + ")");
            }
        }
    }

    public void OnKeyPress(string character)
    {
        Debug.Log("[VK] >>> OnKeyPress çağrıldı. Karakter: '" + character + "'");

        if (targetInputField == null)
        {
            Debug.LogError("[VK] targetInputField NULL! Yazılamaz.");
            return;
        }

        string onceki = targetInputField.text;
        
        int pos = targetInputField.caretPosition;
        targetInputField.text = targetInputField.text.Insert(pos, character);
        targetInputField.caretPosition = pos + character.Length;
        
        // Force focus back to InputField so caret keeps blinking
        targetInputField.ActivateInputField();

        Debug.Log("[VK] Metin güncellendi: '" + onceki + "' → '" + targetInputField.text + "'");
    }

    public void OnSpacePress()
    {
        Debug.Log("[VK] >>> OnSpacePress çağrıldı.");
        if (targetInputField != null)
        {
            int pos = targetInputField.caretPosition;
            targetInputField.text = targetInputField.text.Insert(pos, " ");
            targetInputField.caretPosition = pos + 1;
            targetInputField.ActivateInputField();
            Debug.Log("[VK] Boşluk eklendi. Metin: '" + targetInputField.text + "'");
        }
        else
        {
            Debug.LogError("[VK] targetInputField NULL!");
        }
    }

    public void OnBackspacePress()
    {
        Debug.Log("[VK] >>> OnBackspacePress çağrıldı.");
        if (targetInputField != null && targetInputField.text.Length > 0)
        {
            int pos = targetInputField.caretPosition;
            if (pos > 0)
            {
                targetInputField.text = targetInputField.text.Remove(pos - 1, 1);
                targetInputField.caretPosition = pos - 1;
                targetInputField.ActivateInputField();
                Debug.Log("[VK] Karakter silindi. Metin: '" + targetInputField.text + "'");
            }
        }
    }

    public void OnEnterPress()
    {
        if (aiController == null)
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }

            // AI sistemi yoksa ve Login ekranındaysak, doğrudan Login tetikleyelim
            CoreGameManager cgm = FindObjectOfType<CoreGameManager>();
            if (cgm != null)
            {
                Debug.Log("[VK] TAMAM tuşuna basıldı, Login işlemi tetikleniyor.");
                cgm.LoginUser();
            }
            else
            {
                Debug.Log("[VK] aiController NULL ve CoreGameManager bulunamadı! Enter tuşu atlandı.");
            }
            return;
        }

        if (targetInputField == null)
        {
            Debug.LogError("[VK] targetInputField NULL!");
            return;
        }

        Debug.Log("[VK] Gönderilecek metin: '" + targetInputField.text + "'");
        aiController.SendInputFromKeyboard();
        Debug.Log("[VK] SendInputFromKeyboard çağrıldı başarıyla.");
    }
}
