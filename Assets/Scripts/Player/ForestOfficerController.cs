using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Controls the Forest Rescue Officer in third-person: WASD movement, Shift sprint,
    /// smooth mouse-orbit third-person camera with obstacle avoidance, and limb animation.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ForestOfficerController : MonoBehaviour
    {
        [Header("Movement")]
        public float WalkSpeed = 6.2f;
        public float RunSpeed = 11.5f;
        public float RotationSmoothTime = 0.10f;
        public float Gravity = -20f;

        [Header("Third-Person Camera")]
        public Camera PlayerCamera;
        public float MouseSensitivity = 2.6f;
        public float CameraDistance = 6.8f;
        public float CameraHeight = 2.2f;
        public float MinPitch = -18f;
        public float MaxPitch = 62f;
        public LayerMask CameraCollisionMask = ~0;

        [Header("Interaction")]
        public float InteractRange = 6f;

        private CharacterController _controller;
        private HumanoidVisualRig _rig;
        private float _yaw;
        private float _pitch = 18f;
        private float _verticalVelocity;
        private float _turnVelocity;
        private float _animTime;
        private Vector3 _currentCamPos;
        private bool _camInitialized;

        public bool ControlsEnabled { get; set; } = true;
        public bool IsRunning { get; private set; }
        public float CurrentSpeed { get; private set; }

        public void Initialize(Camera cam)
        {
            PlayerCamera = cam;
            _controller = GetComponent<CharacterController>();
            if (_controller == null)
            {
                _controller = gameObject.AddComponent<CharacterController>();
            }
            _controller.height = 1.85f;
            _controller.radius = 0.42f;
            _controller.center = new Vector3(0f, 0.92f, 0f);
            _controller.stepOffset = 0.45f;

            _rig = GetComponentInChildren<HumanoidVisualRig>();
            if (_rig == null)
            {
                ProceduralModelFactory.CreateOfficerModel(transform);
                _rig = GetComponentInChildren<HumanoidVisualRig>();
            }

            _yaw = transform.eulerAngles.y;
            _camInitialized = false;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _rig = GetComponentInChildren<HumanoidVisualRig>();
        }

        private void Update()
        {
            if (_controller == null) return;

            bool gameplayActive = ControlsEnabled &&
                                  (GameManager.Instance == null || GameManager.Instance.IsGameplayActive);

            if (!gameplayActive)
            {
                CurrentSpeed = 0f;
                IsRunning = false;
                AnimateOfficer(0f);
                return;
            }

            HandleMovement();
            HandleInteractionInput();
        }

        private void LateUpdate()
        {
            if (PlayerCamera == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            {
                // Keep camera gently aimed while paused or in menus without accepting mouse look
                PositionCamera(false);
                return;
            }

            PositionCamera(ControlsEnabled);
        }

        private void HandleMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = new Vector3(h, 0f, v).normalized;

            IsRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float targetSpeed = inputDir.magnitude > 0.05f ? (IsRunning ? RunSpeed : WalkSpeed) : 0f;

            if (inputDir.magnitude >= 0.05f)
            {
                float camYaw = PlayerCamera != null ? PlayerCamera.transform.eulerAngles.y : _yaw;
                float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;
                float smoothAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnVelocity, RotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                Vector3 motion = moveDir * targetSpeed;

                if (_controller.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
                _verticalVelocity += Gravity * Time.deltaTime;
                motion.y = _verticalVelocity;

                _controller.Move(motion * Time.deltaTime);
                CurrentSpeed = targetSpeed;
            }
            else
            {
                if (_controller.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
                _verticalVelocity += Gravity * Time.deltaTime;
                _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                CurrentSpeed = 0f;
            }

            // Prevent falling into deep river channel accidentally
            if (transform.position.y < -0.25f && Mathf.Abs(transform.position.x - (-85f)) < 9f)
            {
                // Push back to nearest bank if wading into water
                float pushX = transform.position.x < -85f ? -96f : -74f;
                _controller.enabled = false;
                transform.position = new Vector3(pushX, 0.2f, transform.position.z);
                _controller.enabled = true;
            }

            AnimateOfficer(CurrentSpeed);
        }

        private void PositionCamera(bool acceptMouseLook)
        {
            if (acceptMouseLook)
            {
                _yaw += Input.GetAxis("Mouse X") * MouseSensitivity;
                _pitch -= Input.GetAxis("Mouse Y") * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch, MinPitch, MaxPitch);
            }

            Quaternion camRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = transform.position + Vector3.up * CameraHeight;
            Vector3 desiredPos = pivot - (camRot * Vector3.forward) * CameraDistance;

            // Keep camera out of buildings/ground
            Vector3 dir = desiredPos - pivot;
            float dist = dir.magnitude;
            if (dist > 0.1f && Physics.SphereCast(pivot, 0.28f, dir.normalized, out RaycastHit hit, dist, CameraCollisionMask, QueryTriggerInteraction.Ignore))
            {
                // Ignore officer's own collider
                if (!hit.collider.transform.IsChildOf(transform) && hit.collider.transform != transform)
                {
                    desiredPos = pivot + dir.normalized * Mathf.Max(1.4f, hit.distance - 0.2f);
                }
            }

            if (desiredPos.y < 0.6f) desiredPos.y = 0.6f;

            if (!_camInitialized)
            {
                _currentCamPos = desiredPos;
                _camInitialized = true;
            }
            else
            {
                _currentCamPos = Vector3.Lerp(_currentCamPos, desiredPos, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }

            PlayerCamera.transform.position = _currentCamPos;
            PlayerCamera.transform.LookAt(pivot + Vector3.up * 0.15f);
        }

        private void AnimateOfficer(float speed)
        {
            if (_rig == null) return;

            if (speed < 0.1f)
            {
                if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.Lerp(_rig.LeftLeg.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.Lerp(_rig.RightLeg.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.Lerp(_rig.LeftArm.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.Lerp(_rig.RightArm.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                return;
            }

            float freq = IsRunning ? 12.5f : 7.5f;
            float amp = IsRunning ? 36f : 22f;
            _animTime += Time.deltaTime * freq;
            float swing = Mathf.Sin(_animTime) * amp;

            if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 0f);
            if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0f, 0f);
        }

        private void HandleInteractionInput()
        {
            if (!Input.GetKeyDown(KeyCode.E)) return;

            // Check nearby safe zones, location signs, or enclosure gates for situational briefing
            LocationManager lm = LocationManager.Instance;
            string locName = lm != null ? lm.CurrentPlayerLocationName : "Chennai Sector";

            if (RescueToolsController.Instance != null)
            {
                RescueToolsController.Instance.TryContextInteract(transform.position, InteractRange, locName);
            }
        }
    }
}
