using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRSocketInteractor))]
public class DokunmaIleYerlesme : MonoBehaviour
{
    private XRSocketInteractor _socket;

    void Awake()
    {
        _socket = GetComponent<XRSocketInteractor>();
        _socket.hoverEntered.AddListener(OnHoverEntered);
        _socket.selectEntered.AddListener(OnSocketSelected);
    }

    void OnDestroy()
    {
        if (_socket != null)
        {
            _socket.hoverEntered.RemoveListener(OnHoverEntered);
            _socket.selectEntered.RemoveListener(OnSocketSelected);
        }
    }

    [Header("Görev ve Bildirim Ayarları")]
    [Tooltip("Hedefe yerleşince çalınacak ses (Assets/Audio_ses klasöründeki accept_sound)")]
    public AudioClip yerlesmeSesi;
    
    [Tooltip("ModularTaskManager'daki görevin sırası (-1 ise görev tamamlamaz)")]
    public int GorevIndex = -1;


    private AudioSource _audioSource;

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        try 
        {
            if (args.interactableObject is IXRSelectInteractable selectInteractable)
            {
                if (selectInteractable.isSelected)
                {
                    var handInteractor = selectInteractable.firstInteractorSelecting;
                    
                    // Eğer objeyi socket tutmuyorsa (yani oyuncunun elindeyse)
                    if (handInteractor != null && handInteractor != (IXRSelectInteractor)_socket)
                    {
                        var manager = _socket.interactionManager;
                        
                        // Eğer socket'te manager tanımlı değilse eli kontrol et
                        if (manager == null && handInteractor is XRBaseInteractor baseInteractor)
                        {
                            manager = baseInteractor.interactionManager;
                        }

                        if (manager != null)
                        {
                            // 1. Oyuncunun elinden objeyi YUMUŞAKÇA düşürtüyoruz
                            manager.SelectCancel(handInteractor, selectInteractable);
                            
                            // 2. XR Sistemini Socket' in objeyi resmen yakalaması için zorluyoruz
                            manager.SelectEnter((IXRSelectInteractor)_socket, selectInteractable);
                        }
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[DokunmaIleYerlesme] OnHoverEntered Hatası: " + ex.Message);
        }
    }

    // Socket objeyi resmen kendi içine aldığında (SelectEnter) bu tetiklenir
    private void OnSocketSelected(SelectEnterEventArgs args)
    {
        try
        {
            // Eğer daha önceden yerleşmişse veya farklı obje girdiyse tekrar tetiklememek için
            // Objenin bizim istediğimiz obje olduğundan emin olabiliriz (tag ile vs. ama şimdilik her objeye açık)
            
            // 1. Ses Çal
            if (yerlesmeSesi != null)
            {
                if (Camera.main != null)
                {
                    AudioSource.PlayClipAtPoint(yerlesmeSesi, Camera.main.transform.position, 1.0f);
                }
                else
                {
                    if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
                    _audioSource.PlayOneShot(yerlesmeSesi);
                }
            }



            // 3. Görev Listesi (ModularTaskManager) Entegrasyonu
            if (GorevIndex >= 0)
            {
                if (ModularTaskManager.Instance != null)
                {
                    ModularTaskManager.Instance.GorevTamamla(GorevIndex);
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[DokunmaIleYerlesme] OnSocketSelected Yerleşme Hatası: " + ex.ToString());
        }
    }
}
