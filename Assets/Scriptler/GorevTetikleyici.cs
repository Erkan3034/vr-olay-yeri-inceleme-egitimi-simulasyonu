using UnityEngine;

/// <summary>
/// Sahnedeki objelere (trigger collider, butonlar, soketler) eklenen hafif tetikleyici.
/// Bir etkileşim gerçekleştiğinde ModularTaskManager'a "bu görev tamamlandı" sinyali gönderir.
/// 
/// KULLANIM ÖRNEKLERİ:
/// 1. Trigger Zone: Objeye BoxCollider (isTrigger=true) ekle, bu scripti ekle, GorevIndex'i ayarla.
/// 2. XR Grab: XR Interactable eventine TetikleDisaridan() fonksiyonunu bağla.
/// 3. Buton: UI Button OnClick eventine TetikleDisaridan() bağla.
/// 4. Soket: XRSocketInteractor OnSelectEntered eventine TetikleDisaridan() bağla.
/// </summary>
public class GorevTetikleyici : MonoBehaviour
{
    [Header("Görev Bağlantısı")]
    [Tooltip("ModularTaskManager'daki görev listesinde bu görevin sırası (0'dan başlar)")]
    public int GorevIndex = 0;

    [Header("Tetikleme Ayarları")]
    [Tooltip("Hangi Tag'e sahip objeler bu trigger'ı tetikleyebilir? (Boş bırakılırsa her obje tetikler)")]
    public string TetikleyiciTag = "";

    [Tooltip("Tetiklendikten sonra bu objeyi devre dışı bırak")]
    public bool TetiklendiktenSonraKapat = true;

    [Tooltip("Oyuncunun fiziksel olarak trigger zone'a girmesiyle mi tetiklensin?")]
    public bool TriggerIleTetikle = true;

    [Tooltip("VR Lazer tıklaması veya XR event ile dışarıdan mı tetiklensin?")]
    public bool DisaridanTetiklenebilir = false;

    [Header("Ek Hata Kontrolü (Opsiyonel)")]
    [Tooltip("Bu tetikleyici sıra dışı çağrılırsa hata mı versin?")]
    public bool SiraKontrolYap = false;

    [Tooltip("Sıra hatası durumunda verilecek ceza")]
    public int SiraHatasiCezasi = -5;

    [Tooltip("Sıra hatası mesajı")]
    public string SiraHatasiMesaji = "Bu görevi yapmak için önce sıradaki görevleri tamamlamalısınız!";

    private bool tetiklendi = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!TriggerIleTetikle || tetiklendi) return;

        if (!string.IsNullOrEmpty(TetikleyiciTag))
        {
            if (!other.CompareTag(TetikleyiciTag)) return;
        }

        IsleGoreveGonder();
    }

    /// <summary>
    /// XR Interactable eventleri, UI butonları veya soketler tarafından çağrılır.
    /// Inspector'da Unity Event'e bu fonksiyonu sürükle-bırak yapın.
    /// </summary>
    public void TetikleDisaridan()
    {
        if (!DisaridanTetiklenebilir || tetiklendi) return;
        IsleGoreveGonder();
    }

    private void IsleGoreveGonder()
    {
        if (ModularTaskManager.Instance == null)
        {
            Debug.LogError("[GorevTetikleyici] ModularTaskManager sahnede bulunamadı! "
                + gameObject.name + " objesindeki tetikleyici çalışamıyor.");
            return;
        }

        if (SiraKontrolYap)
        {
            int aktifIndex = ModularTaskManager.Instance.AktifGorevIndex;
            if (GorevIndex > aktifIndex)
            {
                ModularTaskManager.Instance.DirekHataVer(SiraHatasiMesaji, SiraHatasiCezasi);
                Debug.Log("[GorevTetikleyici] Sıra hatası! Denenen: " + GorevIndex + " Beklenen: " + aktifIndex);
                return;
            }
        }

        ModularTaskManager.Instance.GorevTamamla(GorevIndex);
        tetiklendi = true;

        Debug.Log("[GorevTetikleyici] Görev " + GorevIndex + " tetiklendi: " + gameObject.name);

        if (TetiklendiktenSonraKapat)
            gameObject.SetActive(false);
    }

    /// <summary>
    /// Sahne yeniden yüklendiğinde tetikleyiciyi sıfırlar.
    /// </summary>
    public void Sifirla()
    {
        tetiklendi = false;
    }
}
