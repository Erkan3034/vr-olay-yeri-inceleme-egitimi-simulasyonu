using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.Rendering;
using UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.Receiver.Rendering;
using UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.State;

/// <summary>
/// XRIT: ColorMaterialPropertyAffordanceReceiver, MaterialPropertyBlockHelper hedefinde boş materyal
/// slotu olduğunda ilk Update'te NullReferenceException üretir. Start() tüm Awake/OnEnable'lardan
/// sonra ve ilk Update'ten önce çalışır; geçersiz helper/receiver çiftlerini kapatır.
/// </summary>
[DefaultExecutionOrder(-32000)]
public sealed class XriAffordanceMaterialSanity : MonoBehaviour
{
    static bool s_Subscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (s_Subscribed)
            return;
        s_Subscribed = true;
        SceneManager.sceneLoaded += (_, __) => Sanitize();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject(nameof(XriAffordanceMaterialSanity));
        go.hideFlags = HideFlags.HideInHierarchy;
        go.AddComponent<XriAffordanceMaterialSanity>();

        // Kritik: bazı sahnelerde affordance provider Update'i aynı frame'de koşup patlayabiliyor.
        // Bu yüzden Start() beklemeden hemen bir kez daha sanitize et.
        Sanitize();
    }

    void Awake()
    {
        // Ek güvence: objemiz sahneye girer girmez de çalıştır.
        Sanitize();
    }

    void Start()
    {
        Sanitize();
        Destroy(gameObject);
    }

    static void Sanitize()
    {
        var helpers = FindObjectsOfType<MaterialPropertyBlockHelper>(true);
        foreach (var h in helpers)
        {
            if (h == null)
                continue;

            var receivers = h.GetComponents<ColorMaterialPropertyAffordanceReceiver>();
            bool helperValid = IsHelperValid(h);

            foreach (var recv in receivers)
            {
                if (recv == null)
                    continue;

                if (!helperValid || !HasRequiredColorProperty(h, recv))
                    recv.enabled = false;
            }

            if (!helperValid || AnyReceiverDisabled(receivers))
            {
                var provider = h.GetComponentInParent<BaseAffordanceStateProvider>();
                if (provider != null)
                    provider.enabled = false;

                h.enabled = false;
            }
        }
    }

    static bool IsHelperValid(MaterialPropertyBlockHelper h)
    {
        var r = h.rendererTarget;
        if (r == null)
            return false;

        var mats = r.sharedMaterials;
        int idx = h.materialIndex;
        if (mats == null || idx < 0 || idx >= mats.Length)
            return false;

        return mats[idx] != null;
    }

    static bool HasRequiredColorProperty(MaterialPropertyBlockHelper h, ColorMaterialPropertyAffordanceReceiver receiver)
    {
        var rendererTarget = h.rendererTarget;
        if (rendererTarget == null)
            return false;

        var mats = rendererTarget.sharedMaterials;
        int idx = h.materialIndex;
        if (mats == null || idx < 0 || idx >= mats.Length)
            return false;

        var material = mats[idx];
        if (material == null)
            return false;

        string propertyName = receiver.colorPropertyName;
        if (string.IsNullOrWhiteSpace(propertyName))
            return false;

        return material.HasProperty(propertyName);
    }

    static bool AnyReceiverDisabled(ColorMaterialPropertyAffordanceReceiver[] receivers)
    {
        foreach (var receiver in receivers)
        {
            if (receiver != null && !receiver.enabled)
                return true;
        }

        return false;
    }
}
