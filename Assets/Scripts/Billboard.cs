using UnityEngine;

[DisallowMultipleComponent]
public class Billboard : MonoBehaviour
{
    private Camera targetCamera;

    private void Awake()
    {
        FindCamera();
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            FindCamera();

        if (targetCamera == null)
            return;

        // Keep the World Space Canvas parallel to the camera.
        // This preserves readable text and does not modify its scale.
        transform.rotation = Quaternion.LookRotation(
            targetCamera.transform.forward,
            targetCamera.transform.up
        );
    }

    private void FindCamera()
    {
        targetCamera = Camera.main;

        if (targetCamera == null)
            targetCamera = FindFirstObjectByType<Camera>();

        if (targetCamera == null)
        {
            Debug.LogWarning(
                "[Billboard] Не удалось найти камеру для Canvas.",
                this
            );
        }
    }
}
