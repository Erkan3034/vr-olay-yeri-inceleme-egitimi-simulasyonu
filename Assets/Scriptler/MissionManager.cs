using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MissionManager : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI boardText;   // نص اللوحة الرئيسي
    public GameObject ileriButton;    // كائن زر "إيليري"
    public GameObject tamamButton;   // كائن زر "تمام"
    public GameObject fullCanvas;    // اللوحة كاملة لإخفائها

    void Start()
    {
        // إعداد البداية: نص الترحيب وزر إيليري فقط
        boardText.text = "Modül 1'e hoş geldiniz. Bu modülde, derste öğrendiklerinizi gerçek hayattan bir vaka üzerinde test ediyoruz!";
        ileriButton.SetActive(true);
        tamamButton.SetActive(false);
    }

    // هذه الدالة تعمل عند ضغط زر "İleri"
    public void ShowNextInstruction()
    {
        boardText.text = "Neler olduğunu sormak için tam şurada duran polislerin yanına gidin.";
        ileriButton.SetActive(false); // إخفاء زر إيليري
        tamamButton.SetActive(true);  // إظهار زر تمام
    }

    // هذه الدالة تعمل عند ضغط زر "Tamam"
    public void CloseCanvas()
    {
        fullCanvas.SetActive(false); // إخفاء كل شيء
        Debug.Log("بدء المهمة: توجه نحو الشرطة.");
    }
}