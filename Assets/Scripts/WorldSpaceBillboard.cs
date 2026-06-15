using UnityEngine;

public class WorldSpaceBillboard : MonoBehaviour
{
    [SerializeField] private bool lockToYAxis = true;
    [SerializeField] private Vector3 additionalEulerOffset = new Vector3(0f, 180f, 0f);

    private Camera cachedCamera;

    private void LateUpdate()
    {
        if (cachedCamera == null)
        {
            cachedCamera = Camera.main;
            if (cachedCamera == null)
                return;
        }

        Vector3 targetPosition = cachedCamera.transform.position;
        if (lockToYAxis)
            targetPosition.y = transform.position.y;

        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion lookRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = lookRotation * Quaternion.Euler(additionalEulerOffset);
    }
}
