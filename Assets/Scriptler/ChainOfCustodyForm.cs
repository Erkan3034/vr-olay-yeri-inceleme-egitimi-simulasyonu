using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Zincirleme Kayıt Formu (Chain of Custody).
/// VR'da sanal klavye veya direkt input ile doldurulabilen dijital form.
/// Form tamamlandığında modül biter ve kapı açılır.
/// 
/// KULLANIM:
/// 1. World Space Canvas objesi oluşturun.
/// 2. İçine TMP_InputField'lar ekleyin (Memur Adı, Tarih/Saat, Açıklama).
/// 3. Bu scripti Canvas'a ekleyin.
/// 4. Mevcut VirtualKeyboard.cs ile entegre çalışır.
/// </summary>
public class ChainOfCustodyForm : MonoBehaviour
{
    [Header("========== FORM ALANLARI ==========")]
    [Tooltip("Toplayan Memur adı input alanı")]
    public TMP_InputField memurAdiInput;

    [Tooltip("Tarih/Saat input alanı (otomatik doldurulabilir)")]
    public TMP_InputField tarihSaatInput;

    [Tooltip("Açıklama/Notlar input alanı (opsiyonel)")]
    public TMP_InputField aciklamaInput;

    [Header("========== UI ELEMANLARI ==========")]
    [Tooltip("Form paneli (Canvas)")]
    public GameObject formPaneli;

    [Tooltip("Gönder butonu")]
    public Button gonderButonu;

    [Tooltip("Durum metni (form geçerli/geçersiz)")]
    public TextMeshProUGUI durumText;

    [Tooltip("Form başarılı olduğunda panel rengi yeşile döner")]
    public Image formArkaPlan;

    [Header("========== FORM AYARLARI ==========")]
    [Tooltip("Tarih/Saat alanı otomatik doldurulsun mu?")]
    public bool TarihOtomatikDoldur = true;

    [Tooltip("Memur adı minimum karakter sayısı")]
    public int MinMemurAdiUzunlugu = 3;

    [Header("========== GÖREV ENTEGRASYONU ==========")]
    [Tooltip("Form tamamlama görevi index'i")]
    public int GorevIndex = -1;

    [Header("========== ÖN KOŞULLAR ==========")]
    [Tooltip("Form doldurulmadan önce tüm mühürlemelerin tamamlanmış olması gerekiyor mu?")]
    public bool MuhurKontrolYap = false;

    [Tooltip("Mühürleme görevlerinin index'leri (tamamlanmış olmalı)")]
    public int[] MuhurGorevIndexleri;

    // Durum
    private bool formTamamlandi = false;

    void Start()
    {
        // Tarih/saat otomatik doldurma
        if (TarihOtomatikDoldur && tarihSaatInput != null)
        {
            tarihSaatInput.text = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        }

        // Gönder butonuna listener ekle
        if (gonderButonu != null)
        {
            gonderButonu.onClick.AddListener(FormuGonder);
        }

        // Durum textini güncelle
        DurumGuncelle("Form doldurulmayı bekliyor...", Color.yellow);
    }

    /// <summary>
    /// Gönder butonuna basıldığında çağrılır.
    /// </summary>
    public void FormuGonder()
    {
        if (formTamamlandi) return;

        // Validasyon
        string hata = FormDogrula();
        if (!string.IsNullOrEmpty(hata))
        {
            DurumGuncelle(hata, Color.red);
            if (ModularTaskManager.Instance != null)
                ModularTaskManager.Instance.DirekHataVer(hata, -5);
            return;
        }

        // Mühür ön koşul kontrolü
        if (MuhurKontrolYap && MuhurGorevIndexleri != null && ModularTaskManager.Instance != null)
        {
            foreach (int muhurIndex in MuhurGorevIndexleri)
            {
                if (!ModularTaskManager.Instance.GorevTamamlandiMi(muhurIndex))
                {
                    string muhurHata = "Tüm poşetler mühürlenmeden form doldurulamaz!";
                    DurumGuncelle(muhurHata, Color.red);
                    ModularTaskManager.Instance.DirekHataVer(muhurHata, -5);
                    return;
                }
            }
        }

        // FORM BAŞARILI
        formTamamlandi = true;

        // Görsel geri bildirim — panel yeşile döner
        DurumGuncelle("Zincirleme kayıt tamamlandı!", Color.green);
        if (formArkaPlan != null)
            formArkaPlan.color = new Color(0.1f, 0.6f, 0.1f, 0.9f);

        // Gönder butonunu devre dışı bırak
        if (gonderButonu != null)
            gonderButonu.interactable = false;

        // Görev tamamla
        if (GorevIndex >= 0 && ModularTaskManager.Instance != null)
            ModularTaskManager.Instance.GorevTamamla(GorevIndex);

        // Rapor verilerine form bilgisini ekle
        if (ModularTaskManager.Instance != null)
        {
            SimulasyonRaporu rapor = ModularTaskManager.Instance.AktifRaporuAl();
            if (rapor != null && memurAdiInput != null)
            {
                rapor.KullaniciID = memurAdiInput.text; // Form'dan gerçek ismi al
            }
        }

        Debug.Log("[ChainOfCustodyForm] Form başarıyla tamamlandı! Memur: "
            + (memurAdiInput != null ? memurAdiInput.text : "N/A")
            + " Tarih: " + (tarihSaatInput != null ? tarihSaatInput.text : "N/A"));
    }

    private string FormDogrula()
    {
        // Memur adı kontrolü
        if (memurAdiInput == null || string.IsNullOrWhiteSpace(memurAdiInput.text))
            return "Toplayan Memur adı boş bırakılamaz!";

        if (memurAdiInput.text.Trim().Length < MinMemurAdiUzunlugu)
            return "Memur adı en az " + MinMemurAdiUzunlugu + " karakter olmalıdır!";

        // Tarih kontrolü
        if (tarihSaatInput == null || string.IsNullOrWhiteSpace(tarihSaatInput.text))
            return "Tarih/Saat alanı boş bırakılamaz!";

        return null; // Hata yok
    }

    private void DurumGuncelle(string mesaj, Color renk)
    {
        if (durumText != null)
        {
            durumText.text = mesaj;
            durumText.color = renk;
        }
    }
}
