using UnityEngine;

namespace TrafficSimulator
{
    public class CameraController : MonoBehaviour
    {
        public float MoveSpeed = 100f;
        public float FastMoveSpeed = 300f;
        public float RotationSpeed = 2f;
        public float ZoomSpeed = 10f;
        public float MinHeight = 10f;
        public float MaxHeight = 1000f;

        public bool UseMouseDrag = true;
        public bool UseEdgeScroll = true;
        public float EdgeScrollSize = 20f;

        private Vector3 _lastMousePosition;
        private bool _isRotating = false;
        private float _yaw = 0f;
        private float _pitch = 45f;
        private float _height = 100f;

        void Start()
        {
            Vector3 euler = transform.eulerAngles;
            _yaw = euler.y;
            _pitch = euler.x;
            _height = transform.position.y;
        }

        void Update()
        {
            HandleKeyboardInput();
            HandleMouseInput();
            HandleZoom();
            UpdateCameraPosition();
        }

        private void HandleKeyboardInput()
        {
            float speed = Input.GetKey(KeyCode.LeftShift) ? FastMoveSpeed : MoveSpeed;
            speed *= Time.deltaTime;

            Vector3 forward = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0, _yaw, 0) * Vector3.right;

            Vector3 movement = Vector3.zero;

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                movement += forward * speed;
            }
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                movement -= forward * speed;
            }
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                movement -= right * speed;
            }
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                movement += right * speed;
            }

            transform.position += movement;
        }

        private void HandleMouseInput()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                _isRotating = true;
                _lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(1) && Input.GetMouseButtonUp(2))
            {
                _isRotating = false;
            }

            if (_isRotating)
            {
                Vector3 delta = Input.mousePosition - _lastMousePosition;
                _yaw += delta.x * RotationSpeed * 0.1f;
                _pitch -= delta.y * RotationSpeed * 0.1f;
                _pitch = Mathf.Clamp(_pitch, 5f, 89f);
                _lastMousePosition = Input.mousePosition;
            }

            if (UseEdgeScroll && !_isRotating)
            {
                float speed = MoveSpeed * Time.deltaTime;
                Vector3 forward = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, _yaw, 0) * Vector3.right;

                if (Input.mousePosition.x < EdgeScrollSize)
                {
                    transform.position -= right * speed;
                }
                if (Input.mousePosition.x > Screen.width - EdgeScrollSize)
                {
                    transform.position += right * speed;
                }
                if (Input.mousePosition.y < EdgeScrollSize)
                {
                    transform.position -= forward * speed;
                }
                if (Input.mousePosition.y > Screen.height - EdgeScrollSize)
                {
                    transform.position += forward * speed;
                }
            }
        }

        private void HandleZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _height -= scroll * ZoomSpeed * _height * 0.1f;
                _height = Mathf.Clamp(_height, MinHeight, MaxHeight);
            }
        }

        private void UpdateCameraPosition()
        {
            Vector3 pos = transform.position;
            pos.y = _height;
            transform.position = pos;

            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
        }
    }
}
