using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.45f, 0f);

    [Header("Órbita en tercera persona")]
    [SerializeField] private float distance = 5.0f;
    [SerializeField] private float minDistance = 2.5f;
    [SerializeField] private float maxDistance = 9.0f;
    [SerializeField] private float yaw = 180f;
    [SerializeField] private float pitch = 18f;
    [SerializeField] private float minPitch = 5f;
    [SerializeField] private float maxPitch = 40f;

    [Header("Controles (clic derecho + rueda)")]
    [SerializeField] private float mouseSensitivity = 0.2f;
    [SerializeField] private float zoomSensitivity = 0.5f;
    [SerializeField] private float smoothSpeed = 12f;

    private void Start()
    {
        if (target != null)
        {
            yaw = target.eulerAngles.y;
            SnapToTarget();
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        ReadCameraInput();

        Vector3 pivot = target.position + lookOffset;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPosition = pivot - rotation * Vector3.forward * distance;

        transform.position = Vector3.Lerp(transform.position, desiredPosition, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
        transform.LookAt(pivot);
    }

    private void ReadCameraInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
        }

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomSensitivity, minDistance, maxDistance);
        }
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        Vector3 pivot = target.position + lookOffset;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = pivot - rotation * Vector3.forward * distance;
        transform.LookAt(pivot);
    }
}
