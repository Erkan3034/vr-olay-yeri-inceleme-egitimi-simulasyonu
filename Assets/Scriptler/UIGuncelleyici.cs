using UnityEngine;
using TMPro;

[ExecuteInEditMode]
public class UIGuncelleyici : MonoBehaviour
{
    void OnEnable()
    {
        var texts = FindObjectsOfType<TextMeshProUGUI>(true);
        foreach(var t in texts)
        {
            if(t.name.Contains("AnaMetin") || t.name.Contains("Content"))
            {
                if (t.transform.IsChildOf(GameObject.Find("Karsilama_Canvas").transform) && t.name.Contains("AnaMetin"))
                {
                    t.text = "Alan güvenli. Şimdi sıra delilleri tespit edip belgelemede.\nYere numaralar yerleştir ve fotoğraflarını çek.";
                }
            }
        }
        Debug.Log("UI Güncellendi");
    }
}
