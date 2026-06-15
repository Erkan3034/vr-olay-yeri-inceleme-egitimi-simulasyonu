using UnityEngine;

/// <summary>
/// Modul 3: Aktif goreve gore yesil hologram benzeri isaretleri gosterir ve yakar.
/// Bos birakilan referanslar yok sayilir; Unity Editor'den nesneleri atayin.
/// </summary>
public class Modul3HologramGuide : MonoBehaviour
{
    public static bool LegacyOkGizlensin;

    [Header("Baglantilar (otomatik bulunabilir)")]
    public SwabMechanic swabReferans;
    public FingerprintDusting parmakIziReferans;
    public WeaponSafetyStation silahReferans;

    [Header("Gorev 1 - Kan numunesi")]
    public GameObject holoKanLekesi;
    public GameObject holoSwapCubugu;
    public GameObject holoDeneyTupu;

    [Header("Gorev 2 - Parmak izi")]
    public GameObject holoParmakIziAlani;
    public GameObject holoManyetikFirca;
    public GameObject holoTozKabi;

    [Header("Gorev 3 - Silah")]
    public GameObject holoDelilKutusu;
    public GameObject holoTabanca;

    [Header("Pulse")]
    public float pulseHizi = 2.2f;
    public float olcekCarpani = 1.08f;
    public float minAlpha = 0.35f;
    public float maxAlpha = 0.95f;

    private float _zaman;
    private GameObject[] _tumHoloObjeler;
    private Vector3[] _baslangicScale;

    private void OnEnable()
    {
        LegacyOkGizlensin = true;
    }

    private void OnDisable()
    {
        LegacyOkGizlensin = false;
    }

    private void Awake()
    {
        _tumHoloObjeler = new[]
        {
            holoKanLekesi, holoSwapCubugu, holoDeneyTupu,
            holoParmakIziAlani, holoManyetikFirca, holoTozKabi,
            holoDelilKutusu, holoTabanca
        };

        _baslangicScale = new Vector3[_tumHoloObjeler.Length];
        for (int i = 0; i < _tumHoloObjeler.Length; i++)
        {
            var g = _tumHoloObjeler[i];
            _baslangicScale[i] = g != null ? g.transform.localScale : Vector3.one;
        }
    }

    private void Start()
    {
        if (swabReferans == null)
            swabReferans = FindObjectOfType<SwabMechanic>();
        if (parmakIziReferans == null)
            parmakIziReferans = FindObjectOfType<FingerprintDusting>();
        if (silahReferans == null)
            silahReferans = FindObjectOfType<WeaponSafetyStation>();
    }

    private void KapatHepsi()
    {
        if (_tumHoloObjeler == null) return;
        foreach (var g in _tumHoloObjeler)
        {
            if (g != null)
                g.SetActive(false);
        }
    }

    private void Update()
    {
        var mgr = ModularTaskManager.Instance;
        if (mgr == null)
        {
            KapatHepsi();
            return;
        }

        _zaman += Time.deltaTime;
        float t = Mathf.Sin(_zaman * pulseHizi) * 0.5f + 0.5f;

        int idx = mgr.AktifGorevIndex;
        KapatHepsi();

        if (idx == 0)
            GuncelleKan(t);
        else if (idx == 1)
            GuncelleParmakIzi(t);
        else if (idx == 2)
            GuncelleSilah(t);
    }

    private void GuncelleKan(float t)
    {
        var sw = swabReferans;
        if (sw == null)
        {
            UcObje(holoKanLekesi, holoSwapCubugu, holoDeneyTupu, t);
            return;
        }

        switch (sw.mevcutDurum)
        {
            case SwabMechanic.SwapDurumu.Kuru:
                // Sira: once swap al -> sonra kan -> sonra tup
                if (!sw.eldeMi)
                {
                    PulseObje(holoSwapCubugu, true, t);
                }
                else
                {
                    PulseObje(holoKanLekesi, true, t);
                }
                break;
            case SwabMechanic.SwapDurumu.Islak:
            case SwabMechanic.SwapDurumu.Kuruyor:
                // Kuruma devam ederken sadece swap elde (kullanici beklesin); tup son adim
                PulseObje(holoSwapCubugu, true, t);
                break;
            case SwabMechanic.SwapDurumu.Kurumus:
                PulseObje(holoDeneyTupu, true, t);
                break;
            default:
                break;
        }
    }

    private void GuncelleParmakIzi(float t)
    {
        var fp = parmakIziReferans;
        if (fp == null)
        {
            UcObje(holoParmakIziAlani, holoManyetikFirca, holoTozKabi, t);
            return;
        }

        // Sira: once fircayi al -> sonra iz alanina sur -> sonra toz kabina gotur
        if (fp.mevcutDurum == FingerprintDusting.ParmakIziDurumu.Tozlandi)
        {
            PulseObje(holoTozKabi, true, t);
            return;
        }
        
        if (!fp.fircaEldeMi)
        {
            PulseObje(holoManyetikFirca, true, t);
            return;
        }

        if (fp.mevcutDurum == FingerprintDusting.ParmakIziDurumu.Gizli)
        {
            PulseObje(holoParmakIziAlani, true, t);
            return;
        }

        // diger durumlarda hologram kapali kalsin
    }

    private void GuncelleSilah(float t)
    {
        // Sira: once silahi al -> sonra kutuya degdir
        var ws = silahReferans;
        if (ws == null)
        {
            PulseObje(holoTabanca, true, t);
            PulseObje(holoDelilKutusu, true, t);
            return;
        }

        if (!ws.silahEldeMi)
        {
            PulseObje(holoTabanca, true, t);
            return;
        }

        PulseObje(holoDelilKutusu, true, t);
    }

    private void UcObje(GameObject a, GameObject b, GameObject c, float t)
    {
        PulseObje(a, true, t);
        PulseObje(b, true, t);
        PulseObje(c, true, t);
    }

    private void PulseObje(GameObject go, bool acik, float t)
    {
        if (go == null) return;
        go.SetActive(acik);
        if (!acik) return;

        float olcek = Mathf.Lerp(1f, olcekCarpani, t);
        go.transform.localScale = GetBaseScale(go) * olcek;

        var rend = go.GetComponentInChildren<Renderer>(true);
        if (rend != null)
        {
            Color c = rend.material.color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
            rend.material.color = c;
        }
    }

    private Vector3 GetBaseScale(GameObject go)
    {
        if (_tumHoloObjeler == null || _baslangicScale == null) return go.transform.localScale;
        for (int i = 0; i < _tumHoloObjeler.Length; i++)
        {
            if (_tumHoloObjeler[i] == go)
                return _baslangicScale[i];
        }
        return go.transform.localScale;
    }
}
