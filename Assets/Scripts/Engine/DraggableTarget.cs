using UnityEngine;

namespace RobotArm.Engine
{
    [RequireComponent(typeof(SphereCollider))]
    public class DraggableTarget : MonoBehaviour
    {
        [SerializeField] private float scrollDepthSpeed = 1.5f;

        private Camera _cam;
        private Plane _dragPlane;
        private Vector3 _dragOffset;
        private bool _isDragging;

        private void Awake()
        {
            _cam = Camera.main;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void OnMouseDown()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            _dragPlane = new Plane(-_cam.transform.forward, transform.position);
            Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
            if (_dragPlane.Raycast(ray, out float enter))
            {
                _dragOffset = transform.position - ray.GetPoint(enter);
                _isDragging = true;
            }
        }

        private void OnMouseDrag()
        {
            if (!_isDragging || _cam == null) return;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                transform.position += _cam.transform.forward * (scroll * scrollDepthSpeed * 0.25f);
                _dragPlane = new Plane(-_cam.transform.forward, transform.position);
            }

            Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
            if (_dragPlane.Raycast(ray, out float enter))
                transform.position = ray.GetPoint(enter) + _dragOffset;
        }

        private void OnMouseUp()
        {
            _isDragging = false;
        }
#endif
    }
}