
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TurretWorldFacingCamera : MonoBehaviour
{
    private Camera targetCamera;

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;

            if (targetCamera == null)
                targetCamera = FindFirstObjectByType<Camera>();
        }

        if (targetCamera == null)
            return;

        // World Space Canvas располагается параллельно плоскости камеры.
        // Масштаб задаётся только в Inspector префаба.
        transform.rotation = targetCamera.transform.rotation;
    }
}
