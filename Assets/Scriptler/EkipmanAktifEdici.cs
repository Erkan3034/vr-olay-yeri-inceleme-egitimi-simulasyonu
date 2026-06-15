using UnityEngine;

public class EkipmanAktifEdici : MonoBehaviour
{
    [Header("Bu Ekipmanýn Þart Adý")]
    public string ekipmanAdi = "Cimbiz";

    public void EkipmaniKullan()
    {
        if (PlayerState.Instance != null)
        {
            // Beyne "Cimbiz" kelimesini kaydet
            PlayerState.Instance.NesneAktifEt(ekipmanAdi);
            Debug.Log(ekipmanAdi + " artýk aktif!");

            // Ýstersen burada cýmbýzý ele yapýþtýrabilir 
            // veya masadan yok edebilirsin.
        }
    }
}