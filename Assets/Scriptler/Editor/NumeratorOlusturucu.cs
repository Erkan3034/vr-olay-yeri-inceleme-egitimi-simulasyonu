using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class NumeratorOlusturucu
{
    [MenuItem("Araclar/Süper Numaratör Oluştur (Düzeltilmiş)")]
    public static void Generate()
    {
        // Eski hatalı olanları temizle
        var eskiler = Object.FindObjectsOfType<NumeratorYoneticisi>();
        foreach (var e in eskiler) Object.DestroyImmediate(e.gameObject);

        // 1. Ana koku olustur
        GameObject root = new GameObject("OlayYeri_Numerator_V2");

        // 2. XR Uyumu icin Rigidbody ve Collider
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.5f;

        // Büyütüldü: 20cm genişlik, 30cm yükseklik, 15cm derinlik
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.2f, 0.3f, 0.15f);
        col.center = new Vector3(0f, 0.15f, 0f);

        XRGrabInteractable grabInfo = root.AddComponent<XRGrabInteractable>();
        grabInfo.movementType = XRBaseInteractable.MovementType.Kinematic;

        // 3. Yonetim Scripti
        NumeratorYoneticisi yonetici = root.AddComponent<NumeratorYoneticisi>();
        yonetici.Numara = "1";

        // 4. Transform Noktalari
        GameObject attachObj = new GameObject("Kavrama_Noktasi");
        attachObj.transform.SetParent(root.transform);
        attachObj.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        attachObj.transform.localRotation = Quaternion.Euler(60f, 0f, 0f); 
        grabInfo.attachTransform = attachObj.transform;

        // 5. Gorsel Root
        GameObject visualRoot = new GameObject("Gorsel");
        visualRoot.transform.SetParent(root.transform);
        visualRoot.transform.localPosition = Vector3.zero;

        // Materyal Oluştur (Kesin Sarı Unlit, ışıktan etkilenmez parlar)
        Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SariNumerator.mat");
        if (yellowMat == null) yellowMat = new Material(Shader.Find("Standard"));
            
        Shader unlitURP = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitURP != null) yellowMat.shader = unlitURP;
        else yellowMat.shader = Shader.Find("Unlit/Color");
        
        yellowMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0f));
        yellowMat.color = new Color(1f, 0.85f, 0f);
        if (!AssetDatabase.Contains(yellowMat)) AssetDatabase.CreateAsset(yellowMat, "Assets/SariNumerator.mat");

        // Taraf 1 (Ön Çadır Yüzü)
        GameObject side1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        side1.name = "Yuzey_On";
        side1.transform.SetParent(visualRoot.transform);
        side1.transform.localPosition = new Vector3(0f, 0.15f, 0.05f);
        side1.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        side1.transform.localScale = new Vector3(0.2f, 0.3f, 0.01f);
        side1.GetComponent<MeshRenderer>().sharedMaterial = yellowMat;
        Object.DestroyImmediate(side1.GetComponent<Collider>());

        // Taraf 2 (Arka Çadır Yüzü)
        GameObject side2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        side2.name = "Yuzey_Arka";
        side2.transform.SetParent(visualRoot.transform);
        side2.transform.localPosition = new Vector3(0f, 0.15f, -0.05f);
        side2.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        side2.transform.localScale = new Vector3(0.2f, 0.3f, 0.01f);
        side2.GetComponent<MeshRenderer>().sharedMaterial = yellowMat;
        Object.DestroyImmediate(side2.GetComponent<Collider>());

        // 6. TMPro Yazilar (Pürüzsüz Scale için doğrudan görselin köküne koyuyoruz)
        GameObject text1 = new GameObject("Yazi_On");
        text1.transform.SetParent(visualRoot.transform);
        text1.transform.position = side1.transform.position + side1.transform.forward * 0.0051f;
        text1.transform.rotation = side1.transform.rotation;
        
        TextMeshPro tmpro1 = text1.AddComponent<TextMeshPro>();
        tmpro1.text = "1";
        tmpro1.color = Color.black; 
        tmpro1.fontSize = 5;
        tmpro1.alignment = TextAlignmentOptions.Center;
        tmpro1.fontStyle = FontStyles.Bold;
        tmpro1.rectTransform.sizeDelta = new Vector2(0.2f, 0.3f);

        GameObject text2 = new GameObject("Yazi_Arka");
        text2.transform.SetParent(visualRoot.transform);
        text2.transform.position = side2.transform.position - side2.transform.forward * 0.0051f;
        text2.transform.rotation = side2.transform.rotation * Quaternion.Euler(0, 180, 0);
        
        TextMeshPro tmpro2 = text2.AddComponent<TextMeshPro>();
        tmpro2.text = "1";
        tmpro2.color = Color.black;
        tmpro2.fontSize = 5;
        tmpro2.alignment = TextAlignmentOptions.Center;
        tmpro2.fontStyle = FontStyles.Bold;
        tmpro2.rectTransform.sizeDelta = new Vector2(0.2f, 0.3f);

        yonetici.yaziBilesenleri = new TextMeshPro[] { tmpro1, tmpro2 };

        // 7. Prefab'a Kaydet
        string prefabPath = "Assets/Prefabs/Modeller/OlayYeri_Numerator_V2.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        // Kullanıcının kolay görmesi için dev modelinin hemen yanına masanın üstüne koy
        root.transform.position = new Vector3(20.91f, 2.23f + 0.15f, 2.34f); 
        
        Debug.Log("Yeni Mükemmel Numaratör başarıyla oluşturuldu: " + prefabPath);
    }
}
