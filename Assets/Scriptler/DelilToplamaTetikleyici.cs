using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Delil toplama tetikleyicisi.
/// Modul 3'teki fiziksel etkilesimleri ilgili mekanik scriptlerine baglar.
/// </summary>
public class DelilToplamaTetikleyici : MonoBehaviour
{
    [Header("Tetikleyici Tipi")]
    public TetikleyiciTipi tetikleyiciTipi = TetikleyiciTipi.Yok;

    [Header("Baglantili Mekanik Scriptler")]
    public SwabMechanic swabMechanic;
    public FingerprintDusting fingerprintDusting;
    public WeaponSafetyStation weaponSafetyStation;

    [Header("Ek Ayarlar")]
    public string kartTag = "";
    public bool tetiklendiktenSonraKapat = false;

    private bool tetiklendi = false;
    private XRGrabInteractable xrGrabInteractable;

    public enum TetikleyiciTipi
    {
        Yok,
        KanLekesi_SwabAlgila,
        Tup_SwabAlgila,
        Silah_SarjorCikar,
        SilahKutusu_TabancaAlgila,
        ParmakIzi_FircaAlgila,
        ParmakIzi_BantAlgila,
        IzKarti_BantAlgila,
        TozKabina_FircaAlgila
    }

    private void OnEnable()
    {
        if (tetikleyiciTipi != TetikleyiciTipi.Silah_SarjorCikar) return;

        xrGrabInteractable = GetComponent<XRGrabInteractable>();
        if (xrGrabInteractable != null)
            xrGrabInteractable.selectEntered.AddListener(HandleSelectEntered);
    }

    private void OnDisable()
    {
        if (xrGrabInteractable != null)
            xrGrabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (tetiklendi) return;

        switch (tetikleyiciTipi)
        {
            case TetikleyiciTipi.KanLekesi_SwabAlgila:
                if (other.CompareTag("SwapCubugu"))
                {
                    SwabMechanic swab = ResolveSwab(other);
                    if (swab != null && swab.mevcutDurum == SwabMechanic.SwapDurumu.Kuru)
                    {
                        swab.KanaSurt();
                        LogBasari("Swap kana suruldu");
                    }
                }
                break;

            case TetikleyiciTipi.Tup_SwabAlgila:
                if (other.CompareTag("SwapCubugu"))
                {
                    SwabMechanic swab = ResolveSwab(other);
                    if (swab != null)
                        swab.TupeKoy();
                }
                break;

            case TetikleyiciTipi.SilahKutusu_TabancaAlgila:
                bool isWeapon = false;
                try { isWeapon = other.CompareTag("Silah") || other.CompareTag("Tabanca"); } catch { isWeapon = false; }

                if (!isWeapon)
                {
                    isWeapon = other.GetComponentInParent<WeaponSafetyStation>() != null
                        || other.name.ToLowerInvariant().Contains("silah")
                        || other.name.ToLowerInvariant().Contains("weapon");
                }

                if (isWeapon && weaponSafetyStation != null)
                    weaponSafetyStation.TabancayiKutula();
                break;

            case TetikleyiciTipi.ParmakIzi_FircaAlgila:
                if (other.CompareTag("ManyetikFirca"))
                {
                    FingerprintDusting fp = fingerprintDusting != null ? fingerprintDusting : GetComponent<FingerprintDusting>();
                    if (fp != null && fp.fircaEldeMi)
                    {
                        fp.FircaIleTozla();
                        LogBasari("Parmak izi tozlandi");
                    }
                }
                break;

            case TetikleyiciTipi.TozKabina_FircaAlgila:
                if (other.CompareTag("ManyetikFirca"))
                {
                    FingerprintDusting fp = fingerprintDusting != null ? fingerprintDusting : FindObjectOfType<FingerprintDusting>();
                    if (fp != null && fp.fircaEldeMi)
                    {
                        fp.TozFircasiTozKabinaUlasti();
                        LogBasari("Firca toz kabina ulasti");
                    }
                }
                break;

            case TetikleyiciTipi.ParmakIzi_BantAlgila:
                if (other.CompareTag("Bant"))
                {
                    FingerprintDusting fp = fingerprintDusting != null ? fingerprintDusting : GetComponent<FingerprintDusting>();
                    if (fp != null)
                    {
                        fp.BantYapistir();
                        LogBasari("Bant yapistirildi");
                    }
                }
                break;

            case TetikleyiciTipi.IzKarti_BantAlgila:
                if (other.CompareTag("Bant") && fingerprintDusting != null && !string.IsNullOrEmpty(kartTag))
                {
                    fingerprintDusting.KartaYerlestir(kartTag);
                    LogBasari("Bant karta yerlestirildi");
                }
                break;
        }
    }

    public void DisaridanTetikle()
    {
        if (tetiklendi) return;

        if (tetikleyiciTipi == TetikleyiciTipi.Silah_SarjorCikar && weaponSafetyStation != null)
        {
            weaponSafetyStation.SarjoruCikar();
            LogBasari("Sarjor cikarildi");
        }
    }

    private SwabMechanic ResolveSwab(Collider other)
    {
        SwabMechanic swab = other.GetComponent<SwabMechanic>();
        if (swab == null) swab = other.GetComponentInParent<SwabMechanic>();
        if (swab == null) swab = swabMechanic;
        return swab;
    }

    private void HandleSelectEntered(SelectEnterEventArgs args)
    {
        DisaridanTetikle();
    }

    private void LogBasari(string mesaj)
    {
        Debug.Log("[DelilToplamaTetikleyici] " + mesaj + " - " + gameObject.name);

        if (tetiklendiktenSonraKapat)
        {
            tetiklendi = true;
            Invoke(nameof(ObjeyiKapat), 0.1f);
        }
    }

    private void ObjeyiKapat()
    {
        gameObject.SetActive(false);
    }

    public void Sifirla()
    {
        tetiklendi = false;
    }
}
