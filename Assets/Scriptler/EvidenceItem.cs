using UnityEngine;
using System.Collections.Generic;

public class EvidenceItem : MonoBehaviour
{
    [Header("1. Dokunma Şartları (Hafıza Kontrolü)")]
    [Tooltip("Delili doğru almak için oyuncunun hafızasında neler aktif olmalı? (Örn: Eldiven, Cimbiz)")]
    public List<string> gerekenSartlar = new List<string>() { "Eldiven" };

    [Header("2. Fiziksel Temas Ayarları")]
    [Tooltip("Bu delile fiziksel olarak HANGİ ETİKETE (Tag) sahip aletler çarptığında kontrol tetiklensin?")]
    public List<string> tetikleyiciEtiketler = new List<string>(); // Yeni esnek listemiz!

    public UIManager uiManager;

    // 1. YÖNTEM: Lazerle uzaktan tıklandığında (veya boş elle tutulduğunda)
    public void CheckProcedures()
    {
        ProseduruDenetle();
    }

    // 2. YÖNTEM: Fiziksel bir obje çarptığında
    private void OnTriggerEnter(Collider other)
    {
        // Çarpan objenin etiketi, Inspector'da bizim belirlediğimiz "Tetikleyici Etiketler" listesinde var mı?
        if (tetikleyiciEtiketler.Contains(other.tag))
        {
            ProseduruDenetle();
        }
    }

    // Kontrol kodları
    private void ProseduruDenetle()
    {
        bool ihlalVar = false;
        string eksikOlanSart = "";

        if (PlayerState.Instance == null) return;

        foreach (string sart in gerekenSartlar)
        {
            if (!PlayerState.Instance.SartSaglaniyorMu(sart))
            {
                ihlalVar = true;
                eksikOlanSart = sart;
                break;
            }
        }

        if (ihlalVar)
        {
            uiManager.UyariGoster("<color=red><b>DİKKAT!!!</b></color>\nProsedür ihlali! Eksik ekipman: " + eksikOlanSart, true);
        }
        else
        {
            uiManager.UyariGoster("<color=green><b>TEBRİKLER</b></color>\nDelile doğru prosedürle dokundun.", false);
        }
    }
}