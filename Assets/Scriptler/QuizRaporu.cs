using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir sorunun detaylı sonucunu tutan sınıf.
/// </summary>
[System.Serializable]
public class QuizSoruDetayi
{
    public string SoruMetni;
    public string VerilenCevap;
    public string DogruCevap;
    public bool BasariDurumu;
}

/// <summary>
/// Tüm sınavın detaylı raporunu tutan sınıf.
/// </summary>
[System.Serializable]
public class QuizRaporu
{
    public string KullaniciID;
    public string KullaniciAdi;
    public string ModulAdi;
    public int ToplamSoru;
    public int DogruSayisi;
    public int FinalPuan;
    public string Tarih;
    public List<QuizSoruDetayi> SoruDetaylari;

    public QuizRaporu()
    {
        SoruDetaylari = new List<QuizSoruDetayi>();
        Tarih = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public string ToJSON()
    {
        return JsonUtility.ToJson(this, true);
    }
}
