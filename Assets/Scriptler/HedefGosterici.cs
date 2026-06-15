using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections;

[RequireComponent(typeof(XRGrabInteractable))]
public class HedefGosterici : MonoBehaviour
{
    [Header("Görsel Kılavuz Ayarları")]
    [Tooltip("Obje ele alındığında yanıp sönecek olan hedef/yuva objesi (Sahnedeki parlayan hologram)")]
    public GameObject hedefYuvaGorseli;
    
    [Tooltip("Yanıp sönme hızı")]
    public float yanipSonmeHizi = 3f;

    private XRGrabInteractable _interactable;
    private Coroutine _yanipSonmeCoroutine;
    private Material[] _hedefMateryalleri;
    private float[] _baslangicAlphalari;
    private Vector3 _baslangicScale;

    void Awake()
    {
        _interactable = GetComponent<XRGrabInteractable>();
        
        // Tutma ve bırakma olaylarını dinliyoruz
        _interactable.selectEntered.AddListener(OnObjeTutuldu);
        _interactable.selectExited.AddListener(OnObjeBirakildi);
    }

    void Start()
    {
        if (hedefYuvaGorseli != null)
        {
            // Hedef görselin render materyallerini alıp transparanlık için hazırlıyoruz
            Renderer[] renderers = hedefYuvaGorseli.GetComponentsInChildren<Renderer>(true);
            _hedefMateryalleri = new Material[renderers.Length];
            _baslangicAlphalari = new float[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                _hedefMateryalleri[i] = renderers[i].material;
                if (_hedefMateryalleri[i].HasProperty("_Color"))
                {
                    _baslangicAlphalari[i] = _hedefMateryalleri[i].color.a;
                }
                else if (_hedefMateryalleri[i].HasProperty("_BaseColor")) // URP için
                {
                    _baslangicAlphalari[i] = _hedefMateryalleri[i].GetColor("_BaseColor").a;
                }
            }

            _baslangicScale = hedefYuvaGorseli.transform.localScale;

            // Başlangıçta hedef gizli olmalı
            hedefYuvaGorseli.SetActive(false);
        }
        else
        {
            Debug.LogWarning($"[{gameObject.name}] HedefGosterici için bir hedef yuva görseli atanmamış!");
        }
    }

    void OnDestroy()
    {
        if (_interactable != null)
        {
            _interactable.selectEntered.RemoveListener(OnObjeTutuldu);
            _interactable.selectExited.RemoveListener(OnObjeBirakildi);
        }
    }

    private void OnObjeTutuldu(SelectEnterEventArgs arg)
    {
        if (hedefYuvaGorseli == null) return;

        // Eğer objeyi tutan şey bir Socket (Yuva) ise kılavuzu gösterme
        if (arg.interactorObject is XRSocketInteractor) return;

        hedefYuvaGorseli.SetActive(true);

        if (_yanipSonmeCoroutine != null) StopCoroutine(_yanipSonmeCoroutine);
        _yanipSonmeCoroutine = StartCoroutine(YanipSonmeEfekti());
    }

    private void OnObjeBirakildi(SelectExitEventArgs arg)
    {
        if (hedefYuvaGorseli == null) return;

        if (_yanipSonmeCoroutine != null)
        {
            StopCoroutine(_yanipSonmeCoroutine);
            _yanipSonmeCoroutine = null;
        }

        hedefYuvaGorseli.SetActive(false);
    }

    private IEnumerator YanipSonmeEfekti()
    {
        while (true)
        {
            // PingPong ile 0.2 ve 0.8 arasında sürekli gidip gelen bir değer oluşturuyoruz (yumaşak yanıp sönme)
            float alphaCarpani = Mathf.Lerp(0.2f, 0.8f, Mathf.PingPong(Time.time * yanipSonmeHizi, 1f));

            if (_hedefMateryalleri != null)
            {
                for (int i = 0; i < _hedefMateryalleri.Length; i++)
                {
                    Material mat = _hedefMateryalleri[i];
                    if (mat.HasProperty("_Color"))
                    {
                        Color c = mat.color;
                        c.a = _baslangicAlphalari[i] * alphaCarpani;
                        mat.color = c;
                    }
                    else if (mat.HasProperty("_BaseColor")) // URP Desteği
                    {
                        Color c = mat.GetColor("_BaseColor");
                        c.a = _baslangicAlphalari[i] * alphaCarpani;
                        mat.SetColor("_BaseColor", c);
                    }
                }
            }

            // Ayrıca boyutu da hafifçe büyüyüp küçülsün (Nefes alma efekti - Material opaque kalsa bile çalışır)
            float scaleBaslangic = 1.0f;
            float scaleCarpani = Mathf.Lerp(scaleBaslangic, scaleBaslangic * 1.15f, Mathf.PingPong(Time.time * yanipSonmeHizi, 1f));
            hedefYuvaGorseli.transform.localScale = _baslangicScale * scaleCarpani;

            // Performans için bir kare bekle
            yield return null;
        }
    }
}
