using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

/// <summary>
/// Modul 3 XR event'lerini otomatik setup eder.
/// Manuel Inspector bindings'e gerek KALMAZ - tüm bindings programmatic.
/// Scene load'ında çalışır, tüm interactable'ları bağlar.
/// </summary>
public class Modul3EventBindingSetup : MonoBehaviour
{
    [Header("Scene Objects (Auto-Find, Optional)")]
    public GameObject weaponObject;
    public GameObject magazineObject;
    public GameObject weaponBoxPlacementZone;
    public GameObject brushObject;
    public GameObject fingerprintAreaObject;
    public GameObject[] cardObjects;
    public GameObject powderBowlObject;

    [Header("Debug")]
    public bool debugMode = true;

    private WeaponSafetyStation weaponStation;
    private FingerprintDusting fingerprintDusting;

    private void Start()
    {
        ValidateRequiredTags();
        SetupEventBindings();
    }

    private void ValidateRequiredTags()
    {
        // Tag kontrolü yapmak yerine sadece uyar - tag eksikse event binding kısmen çalışmaz
        Debug.Log("[Modul3EventBindingSetup] 📋 Tag kontrol atlandı (opsiyonel)");
        Debug.LogWarning("[Modul3EventBindingSetup] For full functionality, create these tags:\n" +
            "Edit → Project Settings → Tags and Layers\n" +
            "Add: Brush, Tape, Magazine, BeyazKart, SiyahKart\n" +
            "Then tag your scene objects accordingly.");
    }

    private void SetupEventBindings()
    {
        if (debugMode)
            Debug.Log("[Modul3EventBindingSetup] Event bindings kuruluyor...");

        // Auto-find scene objects if not assigned
        AutoDiscoverObjects();
        
        // Auto-create card objects if they don't exist
        EnsureCardObjectsExist();

        // Setup each binding
        SetupWeaponInteractionEvents();
        SetupMagazineEvents();
        SetupWeaponBoxPlacementEvents();
        SetupBrushGrabEvents();
        SetupFingerprintDustingZoneEvents();
        SetupPowderBowlEvents();
        SetupTapePlacementEvents();
        SetupCardPlacementEvents();

        if (debugMode)
            Debug.Log("[Modul3EventBindingSetup] ✅ Tüm event bindings kuruldu!");
    }

    // ============================================================
    // BINDING 1: Silah Grip - İlk Dokunuş
    // ============================================================
    private void SetupWeaponInteractionEvents()
    {
        if (weaponObject == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] weaponObject null - binding skip");
            return;
        }

        weaponStation = weaponObject.GetComponent<WeaponSafetyStation>();
        if (weaponStation == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] WeaponSafetyStation component bulunamadı");
            return;
        }

        // XR Grab Interactable'dan bağla (varsa)
        var grabInteractable = weaponObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener((args) => weaponStation.OnWeaponInteractionStarted());
            grabInteractable.selectExited.AddListener((args) => weaponStation.OnWeaponReleased());
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] Weapon grip event bağlandı");
        }
        else
        {
            Debug.LogWarning("[Modul3EventBindingSetup] XRGrabInteractable bulunamadı - custom trigger zone gerekli");
        }
    }

    // ============================================================
    // BINDING 2: Sarjör Çıkarma
    // ============================================================
    private void SetupMagazineEvents()
    {
        if (magazineObject == null || weaponStation == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] Magazine/WeaponStation null - binding skip");
            return;
        }

        // Tag magazine for later use (if tag system exists)
        try
        {
            magazineObject.tag = "Magazine";
        }
        catch
        {
            // Tag doesn't exist - will fallback to name-based detection
        }

        // Option A: Magazine'in XR Grab event'i (released/dropped)
        var magazineGrab = magazineObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
        if (magazineGrab != null)
        {
            magazineGrab.selectExited.AddListener((args) =>
            {
                // Sarjör bırakıldı - çıkarma tetikle
                weaponStation.SarjoruCikar();
            });
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] Magazine drop event bağlandı");
        }

        // Option B: Custom trigger zone (magazine-specific drop area)
        var magazineTrigger = magazineObject.GetComponent<Collider>();
        if (magazineTrigger != null && magazineTrigger.isTrigger)
        {
            SetupMagazineDropZoneTrigger();
        }
    }

    private void SetupMagazineDropZoneTrigger()
    {
        // Magazine'in drop zone'u var mı kontrol et
        var dropZone = GameObject.Find("MagazineDropZone");
        if (dropZone != null)
        {
            var dropZoneCollider = dropZone.GetComponent<Collider>();
            if (dropZoneCollider != null && dropZoneCollider.isTrigger)
            {
                // Dinamik script ekle
                if (dropZone.GetComponent<MagazineDropZoneTrigger>() == null)
                {
                    var script = dropZone.AddComponent<MagazineDropZoneTrigger>();
                    script.weaponStation = weaponStation;
                    if (debugMode)
                        Debug.Log("[Modul3EventBindingSetup] MagazineDropZoneTrigger script eklendi");
                }
            }
        }
    }

    // ============================================================
    // BINDING 3: Silahı Kutuya Koyma - Box Placement
    // ============================================================
    private void SetupWeaponBoxPlacementEvents()
    {
        if (weaponBoxPlacementZone == null || weaponStation == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] WeaponBoxPlacementZone/WeaponStation null - binding skip");
            return;
        }

        // Box placement zone trigger script'i ekle
        var existingScript = weaponBoxPlacementZone.GetComponent<WeaponBoxPlacementTrigger>();
        if (existingScript == null)
        {
            var script = weaponBoxPlacementZone.AddComponent<WeaponBoxPlacementTrigger>();
            script.weaponStation = weaponStation;
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] WeaponBoxPlacementTrigger script eklendi");
        }
    }

    // ============================================================
    // BINDING 4: Brush Grab - Fırça Takma
    // ============================================================
    private void SetupBrushGrabEvents()
    {
        if (brushObject == null || fingerprintAreaObject == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] Brush/FingerprintArea null - binding skip");
            return;
        }

        // Tag brush for later use (if tag system exists)
        try
        {
            brushObject.tag = "Brush";
        }
        catch
        {
            // Tag doesn't exist - will fallback to name-based detection
        }

        fingerprintDusting = fingerprintAreaObject.GetComponent<FingerprintDusting>();
        if (fingerprintDusting == null)
            fingerprintDusting = fingerprintAreaObject.GetComponentInParent<FingerprintDusting>();
        if (fingerprintDusting == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] FingerprintDusting component bulunamadı");
            return;
        }

        // Brush'ın XR Grab event'i (root'ta veya child'ta olabilir)
        var brushGrab = brushObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
        if (brushGrab == null)
            brushGrab = brushObject.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>(true);
        if (brushGrab != null)
        {
            brushGrab.selectEntered.AddListener((args) => fingerprintDusting.RegisterBrushGrab(brushObject.transform));
            brushGrab.selectExited.AddListener((args) => fingerprintDusting.RegisterBrushRelease());
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] Brush grab event bağlandı");
        }
        else
        {
            Debug.LogWarning("[Modul3EventBindingSetup] Brush XRGrabInteractable bulunamadi (child dahil) - elde mi takibi calismaz");
        }
    }

    // ============================================================
    // BINDING 5: Tozlama - Fingerprint Dusting Zone
    // ============================================================
    private void SetupFingerprintDustingZoneEvents()
    {
        if (fingerprintAreaObject == null || fingerprintDusting == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] FingerprintArea/FingerprintDusting null - binding skip");
            return;
        }

        // Fingerprint area'daki trigger zone'u bul/oluştur
        var dustingZone = fingerprintAreaObject.GetComponent<Collider>();
        if (dustingZone == null)
        {
            // Zone yoksa var olan child collider'ı ara
            var childCollider = fingerprintAreaObject.GetComponentInChildren<Collider>();
            if (childCollider != null)
                dustingZone = childCollider;
        }

        if (dustingZone != null)
        {
            // Zone collider trigger degilse otomatik ac (kullanici her yere surse bile tepki gelsin)
            if (!dustingZone.isTrigger)
                dustingZone.isTrigger = true;

            var script = fingerprintAreaObject.GetComponent<FingerprintDustingZoneTrigger>();
            if (script == null)
            {
                script = fingerprintAreaObject.AddComponent<FingerprintDustingZoneTrigger>();
                script.fingerprint = fingerprintDusting;
                if (debugMode)
                    Debug.Log("[Modul3EventBindingSetup] FingerprintDustingZoneTrigger script eklendi");
            }
        }
    }

    // ============================================================
    // BINDING 5.5: Toz Kabı - Firca teslimi
    // ============================================================
    private void SetupPowderBowlEvents()
    {
        if (powderBowlObject == null)
        {
            if (debugMode)
                Debug.LogWarning("[Modul3EventBindingSetup] powderBowlObject null - binding skip");
            return;
        }

        // Collider yoksa ekle
        var col = powderBowlObject.GetComponent<Collider>();
        if (col == null)
        {
            col = powderBowlObject.AddComponent<BoxCollider>();
        }
        col.isTrigger = true;

        var trig = powderBowlObject.GetComponent<PowderBowlCompleteTrigger>();
        if (trig == null)
            trig = powderBowlObject.AddComponent<PowderBowlCompleteTrigger>();

        // Fingerprint referansini bul
        if (trig.fingerprint == null)
            trig.fingerprint = fingerprintDusting != null ? fingerprintDusting : FindObjectOfType<FingerprintDusting>();

        if (debugMode)
            Debug.Log("[Modul3EventBindingSetup] PowderBowlCompleteTrigger hazir");
    }

    // ============================================================
    // BINDING 6: Bant Yapıştırma
    // ============================================================
    private void SetupTapePlacementEvents()
    {
        if (fingerprintAreaObject == null || fingerprintDusting == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] FingerprintArea/FingerprintDusting null - binding skip");
            return;
        }

        // Tape placement zone ara
        var tapeZone = GameObject.Find("TapePlacementZone");
        if (tapeZone == null)
        {
            // Zone yoksa oluştur (fingerprint area'nın child'ı olarak)
            tapeZone = new GameObject("TapePlacementZone");
            tapeZone.transform.parent = fingerprintAreaObject.transform;
            tapeZone.transform.localPosition = Vector3.zero;

            var collider = tapeZone.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(0.3f, 0.3f, 0.1f);
        }

        var script = tapeZone.GetComponent<TapePlacementZoneTrigger>();
        if (script == null)
        {
            script = tapeZone.AddComponent<TapePlacementZoneTrigger>();
            script.fingerprint = fingerprintDusting;
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] TapePlacementZoneTrigger script eklendi");
        }
    }

    // ============================================================
    // BINDING 7: Karta Yerleştirme
    // ============================================================
    private void SetupCardPlacementEvents()
    {
        if (fingerprintDusting == null)
        {
            Debug.LogWarning("[Modul3EventBindingSetup] FingerprintDusting null - binding skip");
            return;
        }

        // Tüm card'ları ara (tag varsa kullan, yoksa Find'i kullan)
        if (cardObjects == null || cardObjects.Length == 0)
        {
            try
            {
                cardObjects = GameObject.FindGameObjectsWithTag("BeyazKart");
                var siyahKartlar = GameObject.FindGameObjectsWithTag("SiyahKart");
                
                var allCards = new List<GameObject>(cardObjects);
                allCards.AddRange(siyahKartlar);
                cardObjects = allCards.ToArray();
            }
            catch
            {
                // Tags don't exist yet - fallback to auto-created cards
                if (debugMode)
                    Debug.Log("[Modul3EventBindingSetup] Tags not found - using auto-created cards");
            }
        }

        if (cardObjects == null || cardObjects.Length == 0)
        {
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] Card objects empty - will be auto-created in EnsureCardObjectsExist()");
            return;
        }

        foreach (var card in cardObjects)
        {
            if (card == null) continue;

            var script = card.GetComponent<CardPlacementZoneTrigger>();
            if (script == null)
            {
                script = card.AddComponent<CardPlacementZoneTrigger>();
                script.fingerprint = fingerprintDusting;
                if (debugMode)
                    Debug.Log($"[Modul3EventBindingSetup] CardPlacementZoneTrigger '{card.name}' eklendi");
            }
        }
    }

    // ============================================================
    // AUTO-DISCOVERY
    // ============================================================
    private void AutoDiscoverObjects()
    {
        if (weaponObject == null)
            weaponObject = GameObject.Find("Weapon") ?? GameObject.Find("Tabanca");

        if (magazineObject == null)
            magazineObject = GameObject.Find("Magazine") ?? GameObject.Find("Sarjor");

        if (weaponBoxPlacementZone == null)
            weaponBoxPlacementZone = GameObject.Find("WeaponBoxPlacementZone") ?? GameObject.Find("DelilKutusu");

        if (brushObject == null)
            brushObject = GameObject.Find("Brush") ?? GameObject.Find("Firca");

        if (fingerprintAreaObject == null)
            fingerprintAreaObject = GameObject.Find("FingerprintArea") ?? GameObject.Find("ParmakIziAlani");

        if (powderBowlObject == null)
            powderBowlObject = GameObject.Find("PowderBowl") ?? GameObject.Find("TozKabi");

        if (debugMode)
        {
            Debug.Log($"[Modul3EventBindingSetup] Auto-discovery: Weapon={weaponObject?.name}, Magazine={magazineObject?.name}, Brush={brushObject?.name}");
        }
    }

    // ============================================================
    // AUTO-CREATE CARD OBJECTS
    // ============================================================
    private void EnsureCardObjectsExist()
    {
        // Check if we already have cards
        if (cardObjects != null && cardObjects.Length >= 2)
        {
            if (cardObjects[0] != null && cardObjects[1] != null)
            {
                if (debugMode)
                    Debug.Log("[Modul3EventBindingSetup] Card objects already assigned");
                return;
            }
        }

        // Try to find existing cards in scene
        var whiteCard = GameObject.Find("WhiteCard") ?? GameObject.Find("BeyazKart");
        var blackCard = GameObject.Find("BlackCard") ?? GameObject.Find("SiyahKart");

        // If cards don't exist, create them
        if (whiteCard == null)
        {
            whiteCard = CreateCard("WhiteCard", "BeyazKart", new Vector3(-0.5f, 1f, 2f), Color.white);
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] WhiteCard GameObject oluşturuldu");
        }

        if (blackCard == null)
        {
            blackCard = CreateCard("BlackCard", "SiyahKart", new Vector3(0.5f, 1f, 2f), Color.black);
            if (debugMode)
                Debug.Log("[Modul3EventBindingSetup] BlackCard GameObject oluşturuldu");
        }

        // Assign to array
        cardObjects = new GameObject[] { whiteCard, blackCard };
        
        if (debugMode)
            Debug.Log("[Modul3EventBindingSetup] Card objects assigned to array");
    }

    private GameObject CreateCard(string name, string tag, Vector3 position, Color color)
    {
        // Create main card object
        GameObject card = new GameObject(name);
        card.transform.position = position;
        
        // Try to assign tag (if tag system exists)
        try
        {
            card.tag = tag;
        }
        catch
        {
            // Tag doesn't exist - name will be used as fallback
            if (debugMode)
                Debug.LogWarning($"[Modul3EventBindingSetup] Tag '{tag}' not found - will use name-based detection");
        }

        // Add visual representation (plane mesh)
        GameObject cardVisuals = new GameObject("Visuals");
        cardVisuals.transform.parent = card.transform;
        cardVisuals.transform.localPosition = Vector3.zero;

        var meshFilter = cardVisuals.AddComponent<MeshFilter>();
        var meshRenderer = cardVisuals.AddComponent<MeshRenderer>();

        // Create simple plane mesh
        Mesh planeMesh = new Mesh();
        planeMesh.vertices = new Vector3[]
        {
            new Vector3(-0.1f, -0.15f, 0),
            new Vector3(0.1f, -0.15f, 0),
            new Vector3(0.1f, 0.15f, 0),
            new Vector3(-0.1f, 0.15f, 0)
        };
        planeMesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
        planeMesh.RecalculateNormals();

        meshFilter.mesh = planeMesh;

        // Create material
        Material cardMaterial = new Material(Shader.Find("Standard"));
        cardMaterial.color = color;
        meshRenderer.material = cardMaterial;

        // Add collider
        var collider = card.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.2f, 0.3f, 0.01f);
        collider.isTrigger = true;

        if (debugMode)
            Debug.Log($"[Modul3EventBindingSetup] {name} oluşturuldu: Position={position}, Color={color}");

        return card;
    }
}

// ============================================================
// HELPER TRIGGER SCRIPTS
// ============================================================

public class WeaponBoxPlacementTrigger : MonoBehaviour
{
    public WeaponSafetyStation weaponStation;
    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered || weaponStation == null) return;
        if (weaponStation.KutulamaGorevIndex >= 0
            && ModularTaskManager.Instance != null
            && ModularTaskManager.Instance.AktifGorevIndex != weaponStation.KutulamaGorevIndex)
            return;

        // Weapon GameObject'i kontrol et
        if (other.GetComponentInParent<WeaponSafetyStation>() != null)
        {
            weaponStation.OnWeaponBoxPlacementAttempt();
            hasTriggered = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<WeaponSafetyStation>() != null)
            hasTriggered = false;
    }
}

public class FingerprintDustingZoneTrigger : MonoBehaviour
{
    public FingerprintDusting fingerprint;
    private bool hasTriggered = false;

    public static bool SafeCompareTag(Collider other, string tag)
    {
        try { return other != null && other.CompareTag(tag); }
        catch { return false; } // tag tanimli degilse CompareTag exception atar
    }

    private void OnTriggerStay(Collider other)
    {
        if (fingerprint == null || hasTriggered) return;
        if (!fingerprint.fircaEldeMi) return;
        if (fingerprint.mevcutDurum != FingerprintDusting.ParmakIziDurumu.Gizli) return;
        if (fingerprint.TozlamaGorevIndex >= 0
            && ModularTaskManager.Instance != null
            && ModularTaskManager.Instance.AktifGorevIndex != fingerprint.TozlamaGorevIndex)
            return;

        // Tag kullanmayalim (tag tanimli degilse Unity console spam yapabiliyor).
        // Name-based detection yeterli.
        // Manyetik firca tag'i varsa onu da kabul et (projede var).
        bool manyetikTag = false;
        try { manyetikTag = other.CompareTag("ManyetikFirca"); } catch { manyetikTag = false; }

        if (manyetikTag
            || other.name.Contains("Brush")
            || other.name.Contains("Firca")
            || other.name.Contains("Manyetik"))
        {
            fingerprint.FircaIleTozla();
            hasTriggered = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        bool manyetikTag = false;
        try { manyetikTag = other.CompareTag("ManyetikFirca"); } catch { manyetikTag = false; }

        if (manyetikTag
            || other.name.Contains("Brush")
            || other.name.Contains("Firca")
            || other.name.Contains("Manyetik"))
            hasTriggered = false;
    }
}

public class TapePlacementZoneTrigger : MonoBehaviour
{
    public FingerprintDusting fingerprint;

    private void OnTriggerEnter(Collider other)
    {
        if (fingerprint == null) return;

        // Name-based detection (Tape tag opsiyonel)
        if (other.name.Contains("Tape") || other.name.Contains("Bant"))
        {
            fingerprint.BantYapistir();
            other.gameObject.SetActive(false);
        }
    }
}

public class CardPlacementZoneTrigger : MonoBehaviour
{
    public FingerprintDusting fingerprint;

    private void OnTriggerEnter(Collider other)
    {
        if (fingerprint == null) return;

        // Name-based detection (Tape tag opsiyonel)
        if (other.name.Contains("Tape") || other.name.Contains("Bant"))
        {
            // Bu card'ın tag'ini al ve pass et
            string myTag = gameObject.tag;
            fingerprint.KartaYerlestir(myTag);
            other.gameObject.SetActive(false);
        }
    }
}

public class MagazineDropZoneTrigger : MonoBehaviour
{
    public WeaponSafetyStation weaponStation;

    private void OnTriggerEnter(Collider other)
    {
        if (weaponStation == null) return;

        // Name-based detection (Magazine tag opsiyonel)
        if (other.name.Contains("Magazine") || other.name.Contains("Sarjor"))
        {
            weaponStation.SarjoruCikar();
        }
    }
}
