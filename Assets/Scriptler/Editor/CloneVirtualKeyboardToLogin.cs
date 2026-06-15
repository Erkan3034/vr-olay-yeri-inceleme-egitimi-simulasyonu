
using UnityEngine;
using UnityEditor;

public class CloneVirtualKeyboardToLogin : MonoBehaviour
{
    [MenuItem("Tools/Clone Virtual Keyboard")]
    public static void CloneKeyboard()
    {
        // 1. Bul
        GameObject sourceKeyboardArea = GameObject.Find("Virtual_Keyboard_Area");
        GameObject sourceControlKeys = GameObject.Find("Control_Keys");
        GameObject loginCanvas = GameObject.Find("LoginCanvas");

        if (sourceKeyboardArea == null || sourceControlKeys == null || loginCanvas == null)
        {
            Debug.LogError("Gerekli objeler bulunamadı!");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(loginCanvas, "Clone Keyboard");

        // 2. Kopyala
        GameObject newKeyboardArea = Instantiate(sourceKeyboardArea, loginCanvas.transform);
        newKeyboardArea.name = "Virtual_Keyboard_Area";
        
        GameObject newControlKeys = Instantiate(sourceControlKeys, loginCanvas.transform);
        newControlKeys.name = "Control_Keys";

        // 3. Script Ekle
        VirtualKeyboard vk = loginCanvas.GetComponent<VirtualKeyboard>();
        if (vk == null)
        {
            vk = loginCanvas.AddComponent<VirtualKeyboard>();
        }

        // 4. Input Field'i bağla
        GameObject loginInput = GameObject.Find("Login_InputField");
        if (loginInput != null)
        {
            vk.targetInputField = loginInput.GetComponent<TMPro.TMP_InputField>();
        }

        // 5. Eski AI bağımsızlıkları korumak adına VirtualKeyboard.cs'i AI bağımlılığından güvenli hale getirmek lazım (opsiyonel ama Start/Awake'de patlamasın)
        // Login panelinde enter'a basılınca "Eğitimi Başlat" tetiklenebilir veya boş kalabilir.
        
        // 6. Düzenle (Pozisyonlar vs.)
        RectTransform vkRT = newKeyboardArea.GetComponent<RectTransform>();
        vkRT.anchoredPosition3D = new Vector3(0, -150, 0); 
        vkRT.localScale = Vector3.one;

        RectTransform ckRT = newControlKeys.GetComponent<RectTransform>();
        ckRT.anchoredPosition3D = new Vector3(0, -380, 0);
        ckRT.localScale = Vector3.one;

        EditorUtility.SetDirty(loginCanvas);
        Debug.Log("Sanal klavye LoginCanvas'a başarıyla klonlandı.");
    }
}
