using UnityEngine;

public class SeritGorevi : MonoBehaviour
{
    [Header("Görev Objeleri")]
    public GameObject buyukSeritler; // Gizlediğimiz tüm şeritlerin olduğu klasör
    public UIManager uiManager; // Ekrana mesaj göndermek için

    // Görünmez küpün içine bir obje girdiğinde bu fonksiyon otomatik çalışır
    private void OnTriggerEnter(Collider other)
    {
        // Giren objenin etiketi (Tag) "SeritRulosu" mu diye kontrol et
        if (other.CompareTag("SeritRulosu"))
        {
            // 1. Sihir gerçekleşiyor: Büyük şeritleri görünür yap!
            if(buyukSeritler != null)
            {
                buyukSeritler.SetActive(true);
            }

            // DURUMU PLAYERSTATE'E KAYDET (Modül 2'ye taşınması için)
            if (PlayerState.Instance != null)
            {
                PlayerState.Instance.NesneAktifEt("Serit");
                Debug.Log("Serit çekildi, global hafızaya 'Serit' eklendi!");
            }

            // 2. Oyuncunun elindeki küçük ruloyu yok et (işi bitti)
            Destroy(other.gameObject);

            // 3. Ekranda harika bir başarı mesajı ve yeni görev çıkar
            if (uiManager != null)
            {
                uiManager.UyariGoster("<color=green><b>GÖREV BAŞARILI</b></color>\nÇevre güvenliği sağlandı. Kural 2: Delillere dokunmadan önce masadaki eldivenleri giy.", false);
            }

            // 4. Bu görünmez hedef alanını yok et (görev bir daha tetiklenmesin diye)
            Destroy(gameObject); 
        }
    }
}