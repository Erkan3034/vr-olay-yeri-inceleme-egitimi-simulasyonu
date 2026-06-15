using UnityEditor;
using UnityEngine;
using TMPro;

public class NumeratorRenkAyarla
{
    [MenuItem("Araclar/Numaratör Renk Düzeltici")]
    public static void Duzelt()
    {
        // 1. Materyal rengini URP/Built-in uyumlu hale getir
        Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SariNumerator.mat");
        if (yellowMat != null)
        {
            Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpShader != null) 
            {
                yellowMat.shader = urpShader;
                yellowMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0f)); // Tam sarı
            }
            yellowMat.color = new Color(1f, 0.85f, 0f); // Standard için tam sarı
            EditorUtility.SetDirty(yellowMat);
        }

        // 2. Prefabı bulup kesin siyah yazıya zorla
        string prefabPath = "Assets/Prefabs/Modeller/OlayYeri_Numerator.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            TextMeshPro[] texts = prefab.GetComponentsInChildren<TextMeshPro>(true);
            foreach (var txt in texts)
            {
                txt.color = Color.black; // Kesin Siyah
                EditorUtility.SetDirty(txt);
            }
        }
        
        // 3. Sahnedeki kopyayı bulup kesin siyah yap
        GameObject sahnedeOlan = GameObject.Find("OlayYeri_Numerator");
        if (sahnedeOlan != null)
        {
            TextMeshPro[] texts = sahnedeOlan.GetComponentsInChildren<TextMeshPro>(true);
            foreach (var txt in texts)
            {
                txt.color = Color.black; // Kesin Siyah
                EditorUtility.SetDirty(txt);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Renkler (Sarı yüzey ve Siyah yazı) tüm sahne ve prefab için kesinleştirildi!");
    }
}
