using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tüm fotoğraf görev alanlarını (hologramları) yönetir.
/// Sadece kamera ele alındığında görünmelerini, ve sadece "sıradaki" tamamlanmamış görevin görünmesini sağlar.
/// </summary>
public class FotografGorevYoneticisi : MonoBehaviour
{
    [Header("Fotoğraf Görev Alanları (Sırayla)")]
    [Tooltip("Örn: Geniş Açı, Sopa, Kan, Mermi")]
    public FotografGorevAlani[] fotoAlanlari;

    private bool makineEldeMi = false;

    private void OnEnable()
    {
        FotografMakinesi.OnMakineAlindi += MakineAlindi;
        FotografMakinesi.OnMakineBirakildi += MakineBirakildi;
        ModularTaskManager.OnGorevTamamlandi += GorevKontrol;
        
        GizleTumAlanlar();
    }

    private void Start()
    {
        if (fotoAlanlari == null || fotoAlanlari.Length == 0)
        {
            Debug.LogWarning("[FotografGorevYoneticisi] DİKKAT: Fotoğraf alanları dizisi (Array) boş! Lütfen Inspector'dan küpleri atayın.");
        }
        else
        {
            GizleTumAlanlar();
        }
    }

    private void OnDisable()
    {
        FotografMakinesi.OnMakineAlindi -= MakineAlindi;
        FotografMakinesi.OnMakineBirakildi -= MakineBirakildi;
        ModularTaskManager.OnGorevTamamlandi -= GorevKontrol;
    }

    private void GizleTumAlanlar()
    {
        if (fotoAlanlari == null) return;
        foreach (var alan in fotoAlanlari)
        {
            if (alan != null)
                alan.gameObject.SetActive(false);
        }
    }

    private void MakineAlindi(FotografMakinesi makine)
    {
        makineEldeMi = true;
        GuncelAlaniGoster();
    }

    private void MakineBirakildi(FotografMakinesi makine)
    {
        makineEldeMi = false;
        GizleTumAlanlar();
    }

    private void GorevKontrol(int gorevIndex)
    {
        // Eğer makine oyuncunun elindeyse ve bir fotoğraf görevi daha yeni bittiyse,
        // eski alanı kapatıp hemen sıradakini aç.
        if (makineEldeMi)
        {
            GuncelAlaniGoster();
        }
    }

    private void GuncelAlaniGoster()
    {
        GizleTumAlanlar();

        if (ModularTaskManager.Instance == null) return;

        // Foto alanları içinde, TAMAMLANMAMIŞ ilk görevi bul ve sadece onu aktif et
        foreach (var alan in fotoAlanlari)
        {
            if (alan != null && !ModularTaskManager.Instance.GorevTamamlandiMi(alan.gorevIndex))
            {
                alan.gameObject.SetActive(true);
                return; // Bulduğumuz ilk tamamlanmamış alanı açtık, çıkalım. (Sırayı korur)
            }
        }
    }
}
