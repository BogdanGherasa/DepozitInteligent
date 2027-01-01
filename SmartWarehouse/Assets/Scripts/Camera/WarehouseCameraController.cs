using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Camera))]
public class WarehouseCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WarehouseBuilder warehouseBuilder;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 0.2f;
    [SerializeField] private float minPitch = 25f;
    [SerializeField] private float maxPitch = 90f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 0.12f;
    [SerializeField] private float minZoom = 3f;

    [Header("Default View")]
    [SerializeField] private float defaultPitch = 55f;
    [SerializeField] private float defaultYaw = 0f;

    private Camera warehouseCamera;
    private WarehouseMap currentMap;

    private Vector3 target;
    private float yaw;
    private float pitch;
    private float distance;
    private float maxZoom;
    private float defaultZoom;
    private void Awake()
    {
        warehouseCamera = GetComponent<Camera>();
        warehouseCamera.orthographic = true;
    }

    private void LateUpdate()
    {
        if (warehouseBuilder == null ||
            warehouseBuilder.Map == null)
        {
            return;
        }

        // Recenter when the warehouse is regenerated
        if (currentMap != warehouseBuilder.Map)
        {
            currentMap = warehouseBuilder.Map;
            ResetView();
        }

        HandleInput();
        ApplyCameraTransform();
    }

    private void HandleInput()
    {
        Vector2 movement = Vector2.zero;
        Vector2 mouseDelta = Vector2.zero;

        float scroll = 0f;
        bool rotating = false;
        bool reset = false;
        bool fastMovement = false;

#if ENABLE_INPUT_SYSTEM

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
                movement.y += 1f;

            if (keyboard.sKey.isPressed)
                movement.y -= 1f;

            if (keyboard.dKey.isPressed)
                movement.x += 1f;

            if (keyboard.aKey.isPressed)
                movement.x -= 1f;

            reset = keyboard.rKey.wasPressedThisFrame;

            fastMovement =
                keyboard.leftShiftKey.isPressed;
        }

        if (mouse != null)
        {
            rotating = mouse.rightButton.isPressed;
            mouseDelta = mouse.delta.ReadValue();
            scroll = mouse.scroll.ReadValue().y;
        }

#elif ENABLE_LEGACY_INPUT_MANAGER

        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        rotating = Input.GetMouseButton(1);
        mouseDelta = Input.mousePositionDelta;
        scroll = Input.mouseScrollDelta.y;

        reset = Input.GetKeyDown(KeyCode.R);
        fastMovement = Input.GetKey(KeyCode.LeftShift);

#endif

        if (reset)
        {
            ResetView();
            return;
        }

        MoveCamera(movement, fastMovement);

        // Ignore mouse input when interacting with UI
        bool pointerOverUI =
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();

        if (!pointerOverUI)
        {
            if (rotating)
                RotateCamera(mouseDelta);

            if (Mathf.Abs(scroll) > 0.001f)
                ZoomCamera(Mathf.Sign(scroll));
        }
    }

    private void MoveCamera(
        Vector2 movement,
        bool fastMovement)
    {
        if (EventSystem.current != null)
        {
            GameObject selected =
                EventSystem.current.currentSelectedGameObject;

            if (selected != null)
            {
                TMP_InputField input =
                    selected.GetComponentInParent<TMP_InputField>();

                if (input != null && input.isFocused)
                    return;
            }
        }

        movement = Vector2.ClampMagnitude(movement, 1f);

        Quaternion horizontalRotation =
            Quaternion.Euler(0f, yaw, 0f);

        Vector3 direction = horizontalRotation *
            new Vector3(movement.x, 0f, movement.y);

        float speed = moveSpeed;

        if (fastMovement)
            speed *= 2f;

        target += direction * speed *
            Time.unscaledDeltaTime;

        // Keep the camera inside the warehouse area
        target.x = Mathf.Clamp(
            target.x, -2f, currentMap.Width + 1f);

        target.z = Mathf.Clamp(
            target.z, -2f, currentMap.Height + 1f);
    }

    private void RotateCamera(Vector2 mouseDelta)
    {
        yaw += mouseDelta.x * rotationSpeed;

        pitch -= mouseDelta.y * rotationSpeed;

        pitch = Mathf.Clamp(
            pitch, minPitch, maxPitch);
    }

    private void ZoomCamera(float scroll)
    {
        float size = warehouseCamera.orthographicSize;

        size *= Mathf.Exp(-scroll * zoomSpeed);

        warehouseCamera.orthographicSize =
            Mathf.Clamp(size, minZoom, maxZoom);
    }

    private void ApplyCameraTransform()
    {
        Quaternion rotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 position = target -
            rotation * Vector3.forward * distance;

        transform.SetPositionAndRotation(
            position, rotation);
    }

    public void ResetView()
    {
        if (currentMap == null)
            return;

        target = new Vector3(
            (currentMap.Width - 1) * 0.5f,
            0f,
            (currentMap.Height - 1) * 0.5f
        );

        yaw = defaultYaw;
        pitch = Mathf.Clamp(
            defaultPitch, minPitch, maxPitch);

        distance = Mathf.Max(
            currentMap.Width,
            currentMap.Height
        ) + 10f;

        float horizontalSize =
            currentMap.Width /
            (2f * Mathf.Max(0.1f, warehouseCamera.aspect));

        float verticalSize = currentMap.Height * 0.5f;

        defaultZoom = Mathf.Max(
            minZoom,
            Mathf.Max(horizontalSize, verticalSize) * 1.4f
        );

        maxZoom = defaultZoom * 2.5f;

        warehouseCamera.orthographicSize = defaultZoom;

        ApplyCameraTransform();
    }
}