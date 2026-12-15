#if ENABLE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM_PACKAGE
#define USE_INPUT_SYSTEM
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Controls;
#endif

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using RidahFPS.Controllers;
namespace RidahFPS.Controllers
{
    public class RidahSimpleCameraController : MonoBehaviour
    {
        #region Singleton

        public static RidahSimpleCameraController instance { get; private set; }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                //DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        #endregion

        [SerializeField]
        private PlayerInput playerInput;

        class CameraState
        {
            public float yaw;
            public float pitch;
            public float roll;
            public float x;
            public float y;
            public float z;

            public void SetFromTransform(Transform t)
            {
                pitch = t.eulerAngles.x;
                yaw = t.eulerAngles.y;
                roll = t.eulerAngles.z;
                x = t.position.x;
                y = t.position.y;
                z = t.position.z;
            }

            public void Translate(Vector3 translation)
            {
                // Keep gravity roll for rendering, but let Movement apply the
                // gravity frame to the local input axes explicitly.
                Vector3 rotatedTranslation = Quaternion.Euler(pitch, yaw, 0f) * translation;

                x += rotatedTranslation.x;
                y += rotatedTranslation.y;
                z += rotatedTranslation.z;
            }

            public void LerpTowards(CameraState target, float positionLerpPct, float rotationLerpPct)
            {
                yaw = Mathf.Lerp(yaw, target.yaw, rotationLerpPct);
                pitch = Mathf.Lerp(pitch, target.pitch, rotationLerpPct);
                roll = Mathf.Lerp(roll, target.roll, rotationLerpPct);
                
                x = Mathf.Lerp(x, target.x, positionLerpPct);
                y = Mathf.Lerp(y, target.y, positionLerpPct);
                z = Mathf.Lerp(z, target.z, positionLerpPct);
            }

            public void UpdateTransform(Transform t)
            {
                t.eulerAngles = new Vector3(pitch, yaw, roll);
                t.position = new Vector3(x, y, z);
            }
        }
        
        CameraState m_TargetCameraState = new CameraState();
        CameraState m_InterpolatingCameraState = new CameraState();
        Camera cam;
        float initialFarClipPlane;
        float initialNearClipPlane;

        [Header("Movement Settings")]
        [Tooltip("Exponential boost factor on translation, controllable by mouse wheel.")]
        public float boost = 3.5f;

        [Tooltip("Time it takes to interpolate camera position 99% of the way to the target."), Range(0.001f, 1f)]
        public float positionLerpTime = 0.2f;

        [Header("Rotation Settings")]
        [Tooltip("X = Change in mouse position.\nY = Multiplicative factor for camera rotation.")]
        public AnimationCurve mouseSensitivityCurve = new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 5f), new Keyframe(1f, 2.5f, 0f, 0f));

        [Tooltip("Time it takes to interpolate camera rotation 99% of the way to the target."), Range(0.001f, 1f)]
        public float rotationLerpTime = 0.01f;

        [Tooltip("Whether or not to invert our Y axis for mouse input to rotation.")]
        public bool invertY = false;

        internal bool noClip = false;
        bool buttonOnce = false;//button press trigger once 
        void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            m_TargetCameraState.SetFromTransform(transform);
            m_InterpolatingCameraState.SetFromTransform(transform);
            cam = GetComponent<Camera>();
            initialFarClipPlane = cam.farClipPlane;
            initialNearClipPlane = cam.nearClipPlane;
        }

        Vector3 GetInputTranslationDirection()
        {
            Vector3 direction = new Vector3();
              if (Input.GetKey(KeyCode.W))
              {
                direction += Vector3.forward;
            }
            if (Input.GetKey(KeyCode.S))
            {
                direction += Vector3.back;
            }
            if (Input.GetKey(KeyCode.A))
            {
                direction += Vector3.left;
            }
            if (Input.GetKey(KeyCode.D))
            {
                direction += Vector3.right;
            }
            if (Input.GetKey(KeyCode.Q))
            {
                direction += Vector3.down;
            }
            if (Input.GetKey(KeyCode.E))
            {
                direction += Vector3.up;
            }
            return direction;
        }
        Vector3 NewInputTranslationDirection()
        {
            var moveLeft = playerInput.actions["Left"].ReadValue<float>() > 0;
            var moveRight = playerInput.actions["Right"].ReadValue<float>() > 0;
            var moveFwd = playerInput.actions["Forward"].ReadValue<float>() > 0;
            var moveBack = playerInput.actions["Back"].ReadValue<float>() > 0;

            Vector3 direction = new Vector3();
            if (moveFwd)
            {
                direction += Vector3.forward;
            }
            if (moveBack)
            {
                direction += Vector3.back;
            }
            if (moveLeft)
            {
                direction += Vector3.left;
            }
            if (moveRight)
            {
                direction += Vector3.right;
            }
            if (Input.GetKey(KeyCode.Q))
            {
                direction += Vector3.down;
            }
            if (Input.GetKey(KeyCode.E))
            {
                direction += Vector3.up;
            }
            return direction;
        }
        void Update()
        {
            if(playerInput.actions["NoClip"].ReadValue<float>() > 0&& buttonOnce)
            {
                LZM.Player.enabled = noClip;
                LZM.Player.gameObject.GetComponentInChildren<PlayerAiming>().enabled = noClip; 
                if (noClip)
                {
                    gameObject.transform.localPosition = Vector3.zero;
                    gameObject.transform.localRotation = Quaternion.Euler(0, 0, 0);
                }
                else
                {
                    // SurfCharacter updates gravity roll gradually, but it is
                    // disabled as noclip starts. Snap the free camera to the
                    // active gravity orientation before capturing its state.
                    Vector3 cameraEuler = transform.eulerAngles;
                    float gravityRoll = LZM.Player != null &&
                        LZM.Player.MoveData.reverseGravity < 0f
                        ? -180f
                        : 0f;
                    transform.rotation = Quaternion.Euler(
                        cameraEuler.x,
                        cameraEuler.y,
                        gravityRoll);
                }
                m_TargetCameraState.SetFromTransform(cam.transform);
                m_InterpolatingCameraState.SetFromTransform(cam.transform);
                noClip = !noClip;
                buttonOnce = false;           
            }
            if (playerInput.actions["NoClip"].ReadValue<float>() < 1 )
            {
                buttonOnce = true;
            }
            if (noClip)
            Movement();
        }
        void Movement()
        {
            Vector3 translation = Vector3.zero;

#if ENABLE_LEGACY_INPUT_MANAGER

            // Exit Sample  
            /*if (Input.GetKey(KeyCode.Escape))
            {
                Application.Quit();
				#if UNITY_EDITOR
				UnityEditor.EditorApplication.isPlaying = false; 
				#endif
            }
            // Hide and lock cursor when right mouse button pressed
            if (Input.GetMouseButtonDown(1))
            {
                Cursor.lockState = CursorLockMode.Locked;
            }

            // Unlock and show cursor when right mouse button released
            if (Input.GetMouseButtonUp(1))
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            // Rotation
            if (Input.GetMouseButton(1))
            {
                var mouseMovement = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y") * (invertY ? 1 : -1));
                
                var mouseSensitivityFactor = mouseSensitivityCurve.Evaluate(mouseMovement.magnitude);

                m_TargetCameraState.yaw += mouseMovement.x * mouseSensitivityFactor;
                m_TargetCameraState.pitch += mouseMovement.y * mouseSensitivityFactor;
            }*/

            var mouseMovement = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y") * (invertY ? 1 : -1));

            var mouseSensitivityFactor = mouseSensitivityCurve.Evaluate(mouseMovement.magnitude);
            float gravityInputSign = LZM.Player != null
                ? LZM.Player.MoveData.reverseGravity
                : 1f;

            m_TargetCameraState.yaw += mouseMovement.x * mouseSensitivityFactor * gravityInputSign;
            m_TargetCameraState.pitch += mouseMovement.y * mouseSensitivityFactor * gravityInputSign;

            // Translation
            translation = NewInputTranslationDirection() * Time.deltaTime;

            // Noclip input follows the player's gravity frame immediately,
            // even if the rendered camera roll is still interpolating.
            // A 180-degree gravity flip reverses local left/right and up/down;
            // forward/back stays on the camera's look axis.
            translation.x *= gravityInputSign;
            translation.y *= gravityInputSign;

            // Speed up movement when shift key held
            if (playerInput.actions["SpeedUp"].ReadValue<float>() > 0)
            {
                translation *= 5.0f;
            }

            // Modify movement by a boost factor (defined in Inspector and modified in play mode through the mouse scroll wheel)
            boost += Input.mouseScrollDelta.y * 0.2f;
            translation *= Mathf.Pow(2.0f, boost);

#elif USE_INPUT_SYSTEM 
            // TODO: make the new input system work
#endif

            m_TargetCameraState.Translate(translation);

            // Framerate-independent interpolation
            // Calculate the lerp amount, such that we get 99% of the way to our target in the specified time
            var positionLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / positionLerpTime) * Time.deltaTime);
            var rotationLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / rotationLerpTime) * Time.deltaTime);
            m_InterpolatingCameraState.LerpTowards(m_TargetCameraState, positionLerpPct, rotationLerpPct);

            m_InterpolatingCameraState.UpdateTransform(transform);

            float scale = 1 + Mathf.Abs(transform.position.y) / 10;
            cam.farClipPlane = initialFarClipPlane * scale;
            cam.nearClipPlane = initialNearClipPlane * scale;
        }
    }
}
