using UnityEngine;
using TMPro;

[ExecuteInEditMode]
public class NumeratorYoneticisi : MonoBehaviour
{
    [Header("Numaratör Numarası")]
    [Tooltip("Bu sayıyı değiştirdiğinizde numaratör üzerindeki yazılar otomatik güncellenir.")]
    public string Numara = "1";

    [HideInInspector]
    public TextMeshPro[] yaziBilesenleri;

    void OnValidate()
    {
        GorseliGuncelle();
    }

    public void GorseliGuncelle()
    {
        if (yaziBilesenleri == null) return;
        foreach (var textMesh in yaziBilesenleri)
        {
            if (textMesh != null)
            {
                textMesh.text = Numara;
            }
        }
    }
}
