using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class BoxLogic : MonoBehaviour
{
    [Header("Görsel Objeler")]
    public GameObject kutuIcindekiSilah; 
    public GameObject yerdekiSilah;      
    public Transform socketTransform;    

    [Header("Kapak Kapanma Ayarı")]
    public GameObject kutuKapagi;      // Hareket edecek olan tek kapak objesi
    public Vector3 kapaliPozisyon;     // Kapanınca olacağı Position (X,Y,Z)
    public Vector3 kapaliAcilar;       // Kapanınca olacağı Rotation (X,Y,Z)

    private bool oyunHazir = false;

    void Start()
    {
        if (yerdekiSilah != null) yerdekiSilah.SetActive(true);
        if (kutuIcindekiSilah != null) kutuIcindekiSilah.SetActive(false);

        Invoke(nameof(OyunuHazirla), 0.5f);
    }

    void OyunuHazirla()
    {
        oyunHazir = true;
    }

    public void SilahKutuyaGirdi(SelectEnterEventArgs args)
    {
        if (!oyunHazir || args == null || args.interactableObject == null) return;

        if (yerdekiSilah != null)
            yerdekiSilah.SetActive(false);

        if (kutuIcindekiSilah != null)
        {
            kutuIcindekiSilah.SetActive(true);
            if (socketTransform != null)
            {
                kutuIcindekiSilah.transform.position = socketTransform.position;
                kutuIcindekiSilah.transform.rotation = socketTransform.rotation;
            }
        }
    }

    // --- ETİKET VE KAPAK FONKSİYONU ---
    public void EtiketYapistirildi(SelectEnterEventArgs args)
    {
        if (!oyunHazir) return;

        // Kapağı belirlediğimiz kapalı koordinatlara ışınla
        if (kutuKapagi != null)
        {
            // Kutunun dünya içindeki yerine göre değil, kutuya olan yerel (local) konumuna göre değiştiriyoruz ki hata olmasın.
            kutuKapagi.transform.localPosition = kapaliPozisyon;
            kutuKapagi.transform.localEulerAngles = kapaliAcilar;
        }

        Debug.Log("📦 Etiket yapıştı, kapak pozisyon değiştirerek kapandı!");
    }
}