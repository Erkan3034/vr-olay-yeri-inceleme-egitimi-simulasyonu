using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using System.Linq;

public class VRPlayerManager : MonoBehaviour
{
    public static VRPlayerManager Instance;

    [Header("XR Runtime Mode")]
    [SerializeField] private bool allowEditorSimulatorWithoutHmd = true;
    [SerializeField] private bool keepSinglePersistentEventSystem = true;
    [SerializeField] private bool verboseLogging = true;

    private GameObject persistentXrRoot;
    private XRInteractionManager persistentInteractionManager;
    private InputActionManager persistentInputActionManager;
    private EventSystem persistentEventSystem;
    private XRDeviceSimulator persistentDeviceSimulator;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            GameObject duplicateRoot = transform.root.gameObject;
            duplicateRoot.SetActive(false);
            Destroy(duplicateRoot);
            return;
        }

        Instance = this;
        persistentXrRoot = transform.root.gameObject;
        DontDestroyOnLoad(persistentXrRoot);

        CachePersistentSupportObjects();
        SanitizeSupportObjects();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static void PrepareForSceneTransition()
    {
        if (Instance == null)
            return;

        Instance.CancelAllActiveInteractions();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CachePersistentSupportObjects();
        SanitizeSupportObjects();
        RelocatePersistentRigToSpawnPoint(scene);
        RefreshInputActions();
        EnsureLocomotionActive();
        StartCoroutine(PostSceneSanityPass());
        StartCoroutine(RefreshEditorSimulatorAfterSceneLoad());
    }

    private void Start()
    {
        StartCoroutine(DelayedStartupSanityPass());
    }

    private IEnumerator PostSceneSanityPass()
    {
        yield return null;
        yield return new WaitForSeconds(0.05f);

        CachePersistentSupportObjects();
        SanitizeSupportObjects();
        RefreshInputActions();
        EnsureLocomotionActive();
    }

    private IEnumerator DelayedStartupSanityPass()
    {
        yield return new WaitForSeconds(0.25f);
        CachePersistentSupportObjects();
        SanitizeSupportObjects();
        RefreshInputActions();
        EnsureLocomotionActive();
    }

    private IEnumerator RefreshEditorSimulatorAfterSceneLoad()
    {
        if (!ShouldUseEditorSimulator())
            yield break;

        yield return null;
        yield return new WaitForSeconds(0.1f);

        if (persistentDeviceSimulator == null)
            yield break;

        GameObject simulatorObject = persistentDeviceSimulator.gameObject;
        if (simulatorObject == null)
            yield break;

        simulatorObject.SetActive(false);
        yield return null;
        simulatorObject.SetActive(true);

        CachePersistentSupportObjects();
        RefreshInputActions();
        Log("Editor simulatoru sahne yuklemesi sonrasinda yeniden baslatildi.");
    }

    private void CachePersistentSupportObjects()
    {
        if (persistentXrRoot == null)
            persistentXrRoot = transform.root.gameObject;

        persistentInteractionManager = KeepPersistentReference(
            persistentInteractionManager,
            FindPreferredComponent<XRInteractionManager>());

        persistentInputActionManager = KeepPersistentReference(
            persistentInputActionManager,
            FindPreferredComponent<InputActionManager>());

        if (keepSinglePersistentEventSystem)
        {
            persistentEventSystem = KeepPersistentReference(
                persistentEventSystem,
                FindPreferredEventSystem());
        }

        if (ShouldUseEditorSimulator())
        {
            persistentDeviceSimulator = KeepPersistentReference(
                persistentDeviceSimulator,
                FindPreferredSimulator());
        }
        else
        {
            persistentDeviceSimulator = null;
        }
    }

    private T KeepPersistentReference<T>(T current, T fallback) where T : Component
    {
        T chosen = current != null ? current : fallback;
        if (chosen == null)
            return null;

        DontDestroyOnLoad(chosen.gameObject);
        return chosen;
    }

    private void SanitizeSupportObjects()
    {
        DisableDuplicateXrOrigins();
        DisableDuplicateInteractionManagers();
        DisableDuplicateInputActionManagers();
        DisableDuplicateEventSystems();
        SanitizeSimulators();
    }

    private void DisableDuplicateXrOrigins()
    {
        XROrigin[] origins = FindObjectsOfType<XROrigin>(true);
        foreach (XROrigin origin in origins)
        {
            if (origin == null)
                continue;

            if (IsPersistentObject(origin.gameObject))
                continue;

            if (origin.gameObject.activeSelf)
            {
                origin.gameObject.SetActive(false);
                Log($"Scene-local XR Origin devre disi birakildi: {origin.gameObject.name}");
            }
        }
    }

    private void DisableDuplicateInteractionManagers()
    {
        XRInteractionManager[] managers = FindObjectsOfType<XRInteractionManager>(true);
        foreach (XRInteractionManager manager in managers)
        {
            if (manager == null)
                continue;

            if (persistentInteractionManager == null)
            {
                persistentInteractionManager = KeepPersistentReference(
                    persistentInteractionManager,
                    manager);
                continue;
            }

            if (manager == persistentInteractionManager)
                continue;

            if (manager.gameObject.activeSelf)
            {
                manager.gameObject.SetActive(false);
                Log($"Fazla XR Interaction Manager kapatildi: {manager.gameObject.name}");
            }
        }
    }

    private void DisableDuplicateInputActionManagers()
    {
        InputActionManager[] managers = FindObjectsOfType<InputActionManager>(true);
        foreach (InputActionManager manager in managers)
        {
            if (manager == null)
                continue;

            if (persistentInputActionManager == null)
            {
                persistentInputActionManager = KeepPersistentReference(
                    persistentInputActionManager,
                    manager);
                continue;
            }

            if (manager == persistentInputActionManager)
                continue;

            if (manager.gameObject.activeSelf)
            {
                manager.gameObject.SetActive(false);
                Log($"Fazla Input Action Manager kapatildi: {manager.gameObject.name}");
            }
        }
    }

    private void DisableDuplicateEventSystems()
    {
        EventSystem[] eventSystems = FindObjectsOfType<EventSystem>(true);
        EventSystem keep = keepSinglePersistentEventSystem ? persistentEventSystem : null;

        foreach (EventSystem eventSystem in eventSystems)
        {
            if (eventSystem == null)
                continue;

            if (keep == null)
            {
                keep = eventSystem;
                if (keepSinglePersistentEventSystem)
                    persistentEventSystem = KeepPersistentReference(persistentEventSystem, eventSystem);
                continue;
            }

            if (eventSystem == keep)
                continue;

            if (eventSystem.gameObject.activeSelf)
            {
                eventSystem.gameObject.SetActive(false);
                Log($"Fazla EventSystem kapatildi: {eventSystem.gameObject.name}");
            }
        }
    }

    private void SanitizeSimulators()
    {
        bool useEditorSimulator = ShouldUseEditorSimulator();
        XRDeviceSimulator[] simulators = FindObjectsOfType<XRDeviceSimulator>(true);

        if (!useEditorSimulator)
        {
            foreach (XRDeviceSimulator simulator in simulators)
            {
                if (simulator != null && simulator.gameObject.activeSelf)
                {
                    simulator.gameObject.SetActive(false);
                    Log($"Gercek cihaz modu: XR Device Simulator kapatildi: {simulator.gameObject.name}");
                }
            }

            DisableSimulatorUiClones();
            return;
        }

        if (persistentDeviceSimulator == null && simulators.Length > 0)
        {
            persistentDeviceSimulator = KeepPersistentReference(
                persistentDeviceSimulator,
                simulators[0]);
        }

        foreach (XRDeviceSimulator simulator in simulators)
        {
            if (simulator == null)
                continue;

            if (persistentDeviceSimulator != null && simulator == persistentDeviceSimulator)
            {
                if (!simulator.gameObject.activeSelf)
                    simulator.gameObject.SetActive(true);
                continue;
            }

            if (simulator.gameObject.activeSelf)
            {
                simulator.gameObject.SetActive(false);
                Log($"Fazla XR Device Simulator kapatildi: {simulator.gameObject.name}");
            }
        }
    }

    private void DisableSimulatorUiClones()
    {
        Transform[] transforms = FindObjectsOfType<Transform>(true);
        foreach (Transform tr in transforms)
        {
            if (tr == null || tr.gameObject == null)
                continue;

            string name = tr.gameObject.name;
            if (!name.StartsWith("XR Device Simulator UI"))
                continue;

            if (tr.gameObject.activeSelf)
            {
                tr.gameObject.SetActive(false);
                Log($"Simulator UI kapatildi: {name}");
            }
        }
    }

    private void RelocatePersistentRigToSpawnPoint(Scene scene)
    {
        if (persistentXrRoot == null)
            return;

        bool classroomScene = scene.name == "sinif_egitimi";
        bool returningToClassroom =
            classroomScene &&
            CoreGameManager.Instance != null &&
            CoreGameManager.Instance.isReturningFromSimulation;

        GameObject spawnPoint = null;

        if (classroomScene)
        {
            if (!returningToClassroom)
            {
                Log("Sinif ilk acilis akisi korunuyor; otomatik spawn uygulanmadi.");
                return;
            }

            spawnPoint = GameObject.Find("Classrom_SpawnPoint");
            if (spawnPoint == null)
                spawnPoint = GameObject.Find("Classroom_SpawnPoint");
        }
        else
        {
            spawnPoint = GameObject.Find("PlayerSpawnPoint");
        }

        if (spawnPoint == null)
            spawnPoint = GameObject.Find("PlayerSpawnPoint");

        if (spawnPoint == null)
            spawnPoint = GameObject.Find("Classrom_SpawnPoint");

        if (spawnPoint == null)
        {
            Log($"{scene.name} sahnesinde spawn noktasi bulunamadi; XR rig mevcut konumunu korudu.");
            return;
        }

        CharacterController cc = persistentXrRoot != null
            ? persistentXrRoot.GetComponentInChildren<CharacterController>(true)
            : null;

        bool ccWasEnabled = cc != null && cc.enabled;

        try
        {
            if (ccWasEnabled)
                cc.enabled = false;
            var xrOrigin = persistentXrRoot.GetComponent<XROrigin>();
            if (xrOrigin != null && xrOrigin.Camera != null)
            {
                persistentXrRoot.transform.rotation = spawnPoint.transform.rotation;

                Vector3 cameraWorldPosition = xrOrigin.Camera.transform.position;
                Vector3 originPosition = persistentXrRoot.transform.position;
                Vector3 horizontalOffset = cameraWorldPosition - originPosition;
                horizontalOffset.y = 0f;

                persistentXrRoot.transform.position = spawnPoint.transform.position - horizontalOffset;
            }
            else
            {
                persistentXrRoot.transform.position = spawnPoint.transform.position;
                persistentXrRoot.transform.rotation = spawnPoint.transform.rotation;
            }

            SnapPersistentRigToGround(spawnPoint.transform.position, cc);
        }
        finally
        {
            if (ccWasEnabled && cc != null)
                cc.enabled = true;
        }
    }

    private void SnapPersistentRigToGround(Vector3 spawnReference, CharacterController cc)
    {
        if (persistentXrRoot == null)
            return;

        float floorY = spawnReference.y;
        Vector3 rayOrigin = spawnReference + Vector3.up * 0.5f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            floorY = hit.point.y;

        float bottomOffset = GetCharacterControllerBottomOffsetWorld(cc);

        Vector3 correctedPosition = persistentXrRoot.transform.position;
        correctedPosition.y = floorY - bottomOffset;
        persistentXrRoot.transform.position = correctedPosition;

        Log($"Spawn floor snap uygulandi. floorY={floorY:F3}, bottomOffset={bottomOffset:F3}, rootY={correctedPosition.y:F3}");
    }

    private float GetCharacterControllerBottomOffsetWorld(CharacterController cc)
    {
        if (cc == null)
            return 0f;

        float scaledCenterY = cc.center.y * cc.transform.lossyScale.y;
        float scaledHeight = cc.height * cc.transform.lossyScale.y;
        return scaledCenterY - (scaledHeight * 0.5f);
    }

    private void RefreshInputActions()
    {
        if (persistentInputActionManager == null)
            return;

        persistentInputActionManager.DisableInput();
        persistentInputActionManager.EnableInput();
        Log("Input action assetleri yeniden etkinlestirildi.");
    }

    private void CancelAllActiveInteractions()
    {
        if (persistentInteractionManager == null)
            return;

        var interactors = new List<IXRInteractor>();
        persistentInteractionManager.GetRegisteredInteractors(interactors);

        foreach (IXRInteractor interactor in interactors.ToList())
        {
            if (interactor == null)
                continue;

            if (interactor is IXRSelectInteractor selectInteractor)
                persistentInteractionManager.CancelInteractorSelection(selectInteractor);

            if (interactor is IXRHoverInteractor hoverInteractor)
                persistentInteractionManager.CancelInteractorHover(hoverInteractor);
        }

        var interactables = new List<IXRInteractable>();
        persistentInteractionManager.GetRegisteredInteractables(interactables);

        foreach (IXRInteractable interactable in interactables.ToList())
        {
            if (interactable == null)
                continue;

            if (interactable is IXRSelectInteractable selectInteractable)
                persistentInteractionManager.CancelInteractableSelection(selectInteractable);

            if (interactable is IXRHoverInteractable hoverInteractable)
                persistentInteractionManager.CancelInteractableHover(hoverInteractable);
        }

        Log("Sahne gecisi oncesi aktif XR etkilesimleri temizlendi.");
    }

    private void EnsureLocomotionActive()
    {
        if (persistentXrRoot == null)
            return;

        CharacterController cc = persistentXrRoot.GetComponentInChildren<CharacterController>(true);
        if (cc != null && !cc.enabled)
        {
            cc.enabled = true;
            Log("CharacterController yeniden aktif edildi.");
        }

        MonoBehaviour[] allComponents = persistentXrRoot.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour component in allComponents)
        {
            if (component == null)
                continue;

            string typeName = component.GetType().Name;
            if (!typeName.Contains("MoveProvider") &&
                !typeName.Contains("TeleportationProvider") &&
                !typeName.Contains("SnapTurnProvider") &&
                !typeName.Contains("LocomotionSystem") &&
                !typeName.Contains("DynamicMoveProvider") &&
                !typeName.Contains("ContinuousTurnProvider"))
            {
                continue;
            }

            if (!component.enabled)
            {
                component.enabled = true;
                Log($"Locomotion bileseni yeniden aktif edildi: {typeName}");
            }
        }
    }

    private bool ShouldUseEditorSimulator()
    {
#if UNITY_EDITOR
        return allowEditorSimulatorWithoutHmd && !HasConnectedHmd();
#else
        return false;
#endif
    }

    private static bool HasConnectedHmd()
    {
        List<InputDevice> devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);

        foreach (InputDevice device in devices)
        {
            if (!device.isValid)
                continue;

            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked)
                return true;

            return true;
        }

        return false;
    }

    private T FindPreferredComponent<T>() where T : Component
    {
        T[] components = FindObjectsOfType<T>(true);
        if (components == null || components.Length == 0)
            return null;

        foreach (T component in components)
        {
            if (component != null && IsPersistentObject(component.gameObject))
                return component;
        }

        foreach (T component in components)
        {
            if (component != null && component.gameObject.activeInHierarchy)
                return component;
        }

        return components[0];
    }

    private EventSystem FindPreferredEventSystem()
    {
        EventSystem[] systems = FindObjectsOfType<EventSystem>(true);
        if (systems == null || systems.Length == 0)
            return null;

        foreach (EventSystem system in systems)
        {
            if (system != null && IsPersistentObject(system.gameObject))
                return system;
        }

        foreach (EventSystem system in systems)
        {
            if (system != null && system.gameObject.activeInHierarchy)
                return system;
        }

        return systems[0];
    }

    private XRDeviceSimulator FindPreferredSimulator()
    {
        XRDeviceSimulator[] simulators = FindObjectsOfType<XRDeviceSimulator>(true);
        if (simulators == null || simulators.Length == 0)
            return null;

        foreach (XRDeviceSimulator simulator in simulators)
        {
            if (simulator != null && IsPersistentObject(simulator.gameObject))
                return simulator;
        }

        foreach (XRDeviceSimulator simulator in simulators)
        {
            if (simulator != null && simulator.gameObject.activeInHierarchy)
                return simulator;
        }

        return simulators[0];
    }

    private bool IsPersistentObject(GameObject go)
    {
        if (go == null || persistentXrRoot == null)
            return false;

        return go == persistentXrRoot || go.transform.IsChildOf(persistentXrRoot.transform);
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log("[VRPlayerManager] " + message);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
