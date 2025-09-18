using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class TouchManipulator : MonoBehaviour
{
    private bool m_isDragging = false;
    private int m_draggingFingerId = -1;

    private float m_initialPinchDistance;
    private Vector3 m_initialScale;

    private float m_initialRotationAngle;

    private Camera m_mainCam;

    [SerializeField] private LayerMask m_interactableLayer;

    private Vector3 m_dragOffset;
    private Plane m_dragPlane;

    private void Awake()
    {
        m_mainCam = Camera.main;
        Debug.Log("TouchManipulator Awake - Main Camera found: " + (m_mainCam != null));
    }

    private void Update()
    {
        if (Touchscreen.current == null)
        {
            Debug.Log("No touchscreen detected");
            return;
        }

        var touches = Touchscreen.current.touches;
        var activeCount = 0;
        var activeTouches = new TouchControl[2];

        foreach (var touch in touches)
        {
            if (!touch.press.isPressed || activeCount >= 2) continue;
            activeTouches[activeCount] = touch;
            activeCount++;
        }

        Debug.Log($"Active touches: {activeCount}");

        switch (activeCount)
        {
            case 1:
                Debug.Log("Single touch detected");
                HandleDrag(activeTouches[0]);
                m_initialPinchDistance = 0; // reset pinch state
                break;

            case 2:
                Debug.Log("Two touches detected - pinch or rotate");
                HandlePinchRotate(activeTouches[0], activeTouches[1]);
                m_isDragging = false;
                m_draggingFingerId = -1;
                break;

            default:
                Debug.Log(activeCount == 0 ? "No active touches" : "More than two touches detected, ignoring");

                m_isDragging = false;
                m_draggingFingerId = -1;
                m_initialPinchDistance = 0;
                break;
        }
    }


    private void HandleDrag(TouchControl touch)
    {
        Debug.Log($"HandleDrag Started ");
        
        var screenPos = touch.position.ReadValue();
        var fingerId = touch.touchId.ReadValue();
        var ray = m_mainCam.ScreenPointToRay(screenPos);

        if (!m_isDragging || m_draggingFingerId != fingerId)
        {
            // Start dragging only if ray hits the object collider the first time
            if (Physics.Raycast(ray, out var hit, Mathf.Infinity, m_interactableLayer))
            {
                if (hit.transform == this.transform)
                {
                    m_isDragging = true;
                    m_draggingFingerId = fingerId;

                    // Set up the drag plane facing camera through object position
                    m_dragPlane = new Plane(-m_mainCam.transform.forward, transform.position);

                    // Calculate offset between hit point and object position
                    m_dragOffset = transform.position - hit.point;

                    Debug.Log($"Drag started on {hit.transform.name} with offset {m_dragOffset}");
                }
            }
        }

        if (!m_isDragging || m_draggingFingerId != fingerId) return;
        // Use the dragPlane to find world position of finger
        if (!m_dragPlane.Raycast(ray, out float enter)) return;
        var hitPoint = ray.GetPoint(enter);
        var targetPos = hitPoint + m_dragOffset;

        // Move the object directly (or smooth if you prefer)
        // transform.position = targetPos;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 30f);

        Debug.Log($"Dragging to {targetPos}");
    }

    private void HandlePinchRotate(TouchControl touch0, TouchControl touch1)
    {
        Debug.Log($"HandlePinchRotate Started ");
        
        Vector2 pos0 = touch0.position.ReadValue();
        Vector2 pos1 = touch1.position.ReadValue();

        Vector2 delta0 = touch0.delta.ReadValue();
        Vector2 delta1 = touch1.delta.ReadValue();

        float currentDistance = Vector2.Distance(pos0, pos1);

        if (m_initialPinchDistance == 0)
        {
            // Gesture start
            m_initialPinchDistance = currentDistance;
            m_initialScale = transform.localScale;
            return;
        }

        var distanceDelta = Mathf.Abs(currentDistance - m_initialPinchDistance);

        // Check if both fingers move in the same direction (rotation gesture)
        var dir0 = delta0.normalized;
        var dir1 = delta1.normalized;
        var alignment = Vector2.Dot(dir0, dir1); // 1 = perfect same direction, -1 = opposite

        if (alignment > 0.85f && distanceDelta < 10f) // pan-like gesture
        {
            // ROTATE
            var avgDeltaX = (delta0.x + delta1.x) / 2f;
            var rotationSpeed = 0.6f;
            transform.Rotate(Vector3.up, -avgDeltaX * rotationSpeed, Space.World);
        }
        else
        {
            // SCALE
            var scaleFactor = currentDistance / m_initialPinchDistance;
            var newScale = m_initialScale * scaleFactor;
            transform.localScale = Vector3.Lerp(transform.localScale, newScale, Time.deltaTime * 10f);
        }
    }
}

