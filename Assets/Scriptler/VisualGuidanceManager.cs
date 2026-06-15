using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.SceneManagement;

public class VisualGuidanceManager : MonoBehaviour
{
    [Header("Yonlendirme Oku")]
    public GameObject arrowObject;
    public float bobSpeed = 3f;
    public float bobHeight = 0.15f;
    private Vector3 arrowStartPos;

    [Header("Serit Hedef Alani Parlamasi")]
    public GameObject targetAreaMesh;
    public XRGrabInteractable tapeGrab;
    public float pulseSpeed = 2.0f;

    [Header("Gorev Bildirimleri")]
    [TextArea(2, 4)]
    public string[] gorevYonlendirmeMesajlari;

    private int lastKnownTaskIndex = -1;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        lastKnownTaskIndex = -1;
    }

    private void Start()
    {
        if (arrowObject != null) arrowStartPos = arrowObject.transform.localPosition;

        if (targetAreaMesh != null) targetAreaMesh.SetActive(false);

        if (tapeGrab != null)
        {
            tapeGrab.selectEntered.AddListener(x => SetTapeHighlight(true));
            tapeGrab.selectExited.AddListener(x => SetTapeHighlight(false));

            ModularTaskManager manager = ModularTaskManager.Instance;
            if (manager != null)
            {
                tapeGrab.selectEntered.AddListener(x =>
                {
                    if (manager.AktifGorevIndex >= 4) SetTapeHighlight(false);
                });
            }
        }
    }

    private void Update()
    {
        var uim = FindObjectOfType<UIManager>();

        if (arrowObject != null)
        {
            if (uim != null && uim.welcomePanel != null && uim.welcomePanel.activeSelf)
            {
                if (arrowObject.activeSelf) arrowObject.SetActive(false);
            }
            else if (Modul3HologramGuide.LegacyOkGizlensin)
            {
                if (arrowObject.activeSelf) arrowObject.SetActive(false);
            }
            else if (ModularTaskManager.Instance != null && ModularTaskManager.Instance.AktifGorevIndex == 0)
            {
                if (!arrowObject.activeSelf) arrowObject.SetActive(true);
                float newY = arrowStartPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
                arrowObject.transform.localPosition = new Vector3(arrowStartPos.x, newY, arrowStartPos.z);
            }
            else
            {
                if (arrowObject.activeSelf) arrowObject.SetActive(false);
            }
        }

        if (targetAreaMesh != null && targetAreaMesh.activeSelf)
        {
            var renderer = targetAreaMesh.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                Color c = renderer.sharedMaterial.color;
                c.a = 0.15f + Mathf.PingPong(Time.time * pulseSpeed, 0.4f);
                renderer.sharedMaterial.color = c;
            }
        }

        if (ModularTaskManager.Instance != null && uim != null && uim.welcomePanel != null && !uim.welcomePanel.activeSelf)
        {
            int currentIndex = ModularTaskManager.Instance.AktifGorevIndex;
            if (currentIndex != lastKnownTaskIndex)
            {
                string yonlendirmeMesaji = GuncelGorevMesajiniGetir(currentIndex);
                if (!string.IsNullOrEmpty(yonlendirmeMesaji))
                {
                    uim.ShowSuccess(yonlendirmeMesaji);

                    if (ModularTaskManager.Instance.audioSource != null
                        && ModularTaskManager.Instance.varsayilanTamamlanmaSesi != null)
                    {
                        ModularTaskManager.Instance.audioSource.PlayOneShot(ModularTaskManager.Instance.varsayilanTamamlanmaSesi);
                    }
                }

                lastKnownTaskIndex = currentIndex;
            }
        }
    }

    private string GuncelGorevMesajiniGetir(int currentIndex)
    {
        string activeSceneName = SceneManager.GetActiveScene().name;

        if (gorevYonlendirmeMesajlari != null
            && currentIndex >= 0
            && currentIndex < gorevYonlendirmeMesajlari.Length
            && !string.IsNullOrWhiteSpace(gorevYonlendirmeMesajlari[currentIndex]))
        {
            return gorevYonlendirmeMesajlari[currentIndex];
        }

        if (activeSceneName != "egitim_modul1")
            return null;

        if (currentIndex == 0)
            return "Temiz alana girmek icin once GALOSUNUZU giyin.";
        if (currentIndex == 1)
            return "Harika! Nefes guvenliginiz icin simdi MASKEnizi takin.";
        if (currentIndex == 2)
            return "Cok iyi. Biyolojik deliller icin artik ELDIVENinizi giyebilirsiniz.";
        if (currentIndex == 3)
            return "Tum ekipmanlar giyildi! Masadaki SERIDI tut ve hedef alana cek.";

        return null;
    }

    public void SetTapeHighlight(bool state)
    {
        if (targetAreaMesh != null)
        {
            targetAreaMesh.SetActive(state);
        }
    }
}
