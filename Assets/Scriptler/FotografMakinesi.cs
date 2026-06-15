using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections;
using System;

public class FotografMakinesi : MonoBehaviour
{
    [Header("Gerekli Bileşenler")]
    public XRGrabInteractable grabInteractable;
    public Light flasIsigi;
    public AudioSource makineHoparloru; 

    // Olay yeri görev alanlarının (veya başka sistemlerin) fotoğraf dinleyebilmesi için Global Event:
    public static event Action<FotografMakinesi, Texture2D> OnFotografCekildi;
    public static event Action<FotografMakinesi> OnMakineAlindi;
    public static event Action<FotografMakinesi> OnMakineBirakildi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { OnFotografCekildi = null; OnMakineAlindi = null; OnMakineBirakildi = null; }

    [Header("Fotoğraf Ayarları")]
    public Camera makineKamerasi;
    public GameObject fotografPrefab;
    public Transform oyuncuKafasi;
    public AudioClip deklansorSesi; 

    [Header("İnce Ayarlar")]
    public float fotografUzakligi = 3.5f;
    public float flasSuresi = 0.2f;
    public float ekrandaKalmaSuresi = 3.0f;

    void Start()
    {
        if (oyuncuKafasi == null)
            oyuncuKafasi = Camera.main != null ? Camera.main.transform : null;
    }

    void OnEnable()
    {
        if (flasIsigi == null)
        {
            flasIsigi = GetComponentInChildren<Light>(true);
            if (flasIsigi != null)
                Debug.Log("[FotografMakinesi] Flas isigi otomatik bulundu: " + flasIsigi.name);
            else
                Debug.LogWarning("[FotografMakinesi] Flas isigi bulunamadi! Lutfen Inspector'dan atayin.");
        }

        grabInteractable.activated.AddListener(FotografCek);
        grabInteractable.selectEntered.AddListener(MakineAlindi);
        grabInteractable.selectExited.AddListener(MakineBirakildi);
    }

    void OnDisable()
    {
        grabInteractable.activated.RemoveListener(FotografCek);
        grabInteractable.selectEntered.RemoveListener(MakineAlindi);
        grabInteractable.selectExited.RemoveListener(MakineBirakildi);
    }

    void MakineAlindi(SelectEnterEventArgs arg)
    {
        OnMakineAlindi?.Invoke(this);
    }

    void MakineBirakildi(SelectExitEventArgs arg)
    {
        OnMakineBirakildi?.Invoke(this);
    }

    void FotografCek(ActivateEventArgs arg)
    {
        if (makineHoparloru != null && deklansorSesi != null)
        {
            makineHoparloru.PlayOneShot(deklansorSesi);
        }

        if (flasIsigi != null) 
        {
            if (makineKamerasi != null)
            {
                flasIsigi.transform.rotation = makineKamerasi.transform.rotation;
            }
            StartCoroutine(FlasPatlat());
        }
        
        StartCoroutine(FotografOlustur());
    }

    IEnumerator FotografOlustur()
    {
        yield return new WaitForEndOfFrame();

        // --- YÜKSEK KALİTE FOTOĞRAF GÜNCELLEMESİ ---
        int fotoGenislik = 1920;
        int fotoYukseklik = 1080;
        
        // Anti-aliasing (köşe yumuşatma) 4x olarak ayarlı
        RenderTexture geciciRT = RenderTexture.GetTemporary(fotoGenislik, fotoYukseklik, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        
        RenderTexture eskiTarget = makineKamerasi.targetTexture;
        makineKamerasi.targetTexture = geciciRT;

        RenderTexture aktifRender = RenderTexture.active;
        RenderTexture.active = geciciRT;

        makineKamerasi.Render();

        Texture2D dondurulmusAn = new Texture2D(fotoGenislik, fotoYukseklik, TextureFormat.RGB24, false);
        dondurulmusAn.filterMode = FilterMode.Bilinear; // Pikselleri yumusatir
        dondurulmusAn.anisoLevel = 4; // Kenar keskinliğini artirir

        dondurulmusAn.ReadPixels(new Rect(0, 0, fotoGenislik, fotoYukseklik), 0, 0);
        dondurulmusAn.Apply();

        makineKamerasi.targetTexture = eskiTarget;
        RenderTexture.active = aktifRender;
        RenderTexture.ReleaseTemporary(geciciRT);

        if (oyuncuKafasi == null) oyuncuKafasi = Camera.main.transform;

        Vector3 spawnPozisyonu = oyuncuKafasi.position + (oyuncuKafasi.forward * fotografUzakligi);

        GameObject yeniFoto = Instantiate(fotografPrefab, spawnPozisyonu, Quaternion.identity);
        yeniFoto.transform.LookAt(oyuncuKafasi);
        yeniFoto.transform.Rotate(0, 180, 0);

        yeniFoto.GetComponent<Renderer>().material.mainTexture = dondurulmusAn;

        Destroy(yeniFoto, ekrandaKalmaSuresi);

        // Sisteme "Fotoğraf Çekildi ve Görsel Hazır!" sinyali gönder. 
        // İlgili görev tetikleyicisi (FotografGorevAlani) bunu yakalayacak.
        OnFotografCekildi?.Invoke(this, dondurulmusAn);
    }

    IEnumerator FlasPatlat()
    {
        flasIsigi.enabled = true;
        yield return new WaitForSeconds(flasSuresi);
        flasIsigi.enabled = false;
    }
}