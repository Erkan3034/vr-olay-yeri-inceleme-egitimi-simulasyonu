using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

[System.Serializable]
public class Soru
{
    [TextArea(2, 5)] public string soruMetni;
    public string[] secenekler = new string[4];
    public int dogruCevapIndeksi;
}

[System.Serializable]
public class ModulTesti
{
    public string modulAdi; 
    public List<Soru> sorular; 
}

public class QuizManager : MonoBehaviour
{
    [Header("Tum Modullerin Sinavlari")]
    public List<ModulTesti> tumTestler; 

    [Header("UI Baglantilari")]
    public GameObject quizPaneli;
    public GameObject sonucPaneli;
    public TextMeshProUGUI soruText;
    public Button[] secenekButonlari;
    public TextMeshProUGUI sonucText;

    private int mevcutSoruIndeksi = 0;
    private int dogruCevapSayisi = 0;
    private List<Soru> aktifSorular;
    private int aktifModulIndex = 0;

    private QuizRaporu aktifRapor;

    public void TestiBaslat()
    {
        if (CoreGameManager.Instance != null)
        {
            aktifModulIndex = CoreGameManager.Instance.activeModuleIndex;
        }

        if (tumTestler != null && aktifModulIndex < tumTestler.Count)
        {
            aktifSorular = tumTestler[aktifModulIndex].sorular;
        }

        mevcutSoruIndeksi = 0;
        dogruCevapSayisi = 0;
        
        aktifRapor = new QuizRaporu();
        aktifRapor.ModulAdi = (tumTestler != null && aktifModulIndex < tumTestler.Count) ? tumTestler[aktifModulIndex].modulAdi : "Bilinmeyen Modul";
        aktifRapor.KullaniciID = (CoreGameManager.Instance != null) ? CoreGameManager.Instance.userID : "Guest";
        aktifRapor.KullaniciAdi = (CoreGameManager.Instance != null) ? CoreGameManager.Instance.userName : "Bilinmeyen";
        if (aktifSorular != null) aktifRapor.ToplamSoru = aktifSorular.Count;

        if (quizPaneli != null) quizPaneli.SetActive(true);
        if (sonucPaneli != null) sonucPaneli.SetActive(false);
        SoruyuEkranaBas();
    }

    void SoruyuEkranaBas()
    {
        if (aktifSorular != null && mevcutSoruIndeksi < aktifSorular.Count)
        {
            Soru siradakiSoru = aktifSorular[mevcutSoruIndeksi];
            if (soruText != null) soruText.text = siradakiSoru.soruMetni;

            for (int i = 0; i < secenekButonlari.Length; i++)
            {
                if (secenekButonlari[i] != null)
                {
                    secenekButonlari[i].GetComponentInChildren<TextMeshProUGUI>().text = siradakiSoru.secenekler[i];
                    secenekButonlari[i].onClick.RemoveAllListeners();

                    int secilenIndex = i;
                    secenekButonlari[i].onClick.AddListener(() => CevapVer(secilenIndex));
                }
            }
        }
        else
        {
            TestiBitir();
        }
    }

    public void CevapVer(int secilenIndex)
    {
        if (aktifSorular == null || mevcutSoruIndeksi >= aktifSorular.Count) return;

        Soru suankiSoru = aktifSorular[mevcutSoruIndeksi];
        bool dogruMu = (secilenIndex == suankiSoru.dogruCevapIndeksi);

        if (dogruMu) dogruCevapSayisi++;

        if (aktifRapor != null)
        {
            QuizSoruDetayi detay = new QuizSoruDetayi();
            detay.SoruMetni = suankiSoru.soruMetni;
            detay.VerilenCevap = suankiSoru.secenekler[secilenIndex];
            detay.DogruCevap = suankiSoru.secenekler[suankiSoru.dogruCevapIndeksi];
            detay.BasariDurumu = dogruMu;
            aktifRapor.SoruDetaylari.Add(detay);
        }

        mevcutSoruIndeksi++;
        SoruyuEkranaBas();
    }

    void TestiBitir()
    {
        if (quizPaneli != null) quizPaneli.SetActive(false);
        if (sonucPaneli != null) sonucPaneli.SetActive(true);

        int toplamSoru = (aktifSorular != null && aktifSorular.Count > 0) ? aktifSorular.Count : 1;
        int yuzlukPuan = (dogruCevapSayisi * 100) / toplamSoru;
        
        if (aktifRapor != null)
        {
            aktifRapor.FinalPuan = yuzlukPuan;
            aktifRapor.DogruSayisi = dogruCevapSayisi;
            aktifRapor.ToplamSoru = (aktifSorular != null) ? aktifSorular.Count : 0;

            if (FirebaseDatabaseManager.Instance != null)
            {
                FirebaseDatabaseManager.Instance.SendQuizReport(aktifRapor);
            }
        }

        if (sonucText != null)
        {
            string modulIsmi = (tumTestler != null && aktifModulIndex < tumTestler.Count) ? tumTestler[aktifModulIndex].modulAdi : "SINAV";
            string renk = yuzlukPuan >= 70 ? "#00FF00" : "#FF6600";
            sonucText.text = $"<size=120%><color=#FFA500>{modulIsmi.ToUpper()}</color></size>\n\n" +
                             $"<size=150%>SKOR: <color={renk}>{yuzlukPuan}</color> / 100</size>\n" +
                             $"<size=80%>Dogru: {dogruCevapSayisi} | Yanlis: {toplamSoru - dogruCevapSayisi}</size>\n\n" +
                             $"<size=60%><color=#808080>v Veriler buluta basariyla kaydedildi</color></size>";
        }

        if (PlayerState.Instance != null)
        {
            PlayerState.sonTestPuani = yuzlukPuan;
            string modulIsmi = (tumTestler != null && aktifModulIndex < tumTestler.Count) ? tumTestler[aktifModulIndex].modulAdi : "Unknown";
            PlayerState.sonCozulenModul = modulIsmi;
        }
    }
}
