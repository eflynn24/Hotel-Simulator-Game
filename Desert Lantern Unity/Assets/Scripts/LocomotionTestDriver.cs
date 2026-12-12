using UnityEngine;

namespace DesertLantern
{
    /// <summary>Small, isolated movement harness used only by LocomotionTest.unity.</summary>
    public sealed class LocomotionTestDriver : MonoBehaviour
    {
        [SerializeField] private Vector3 spawn = new(-11f, 0f, -8f);
        private MotelWalker actor;
        private Camera testCamera;
        private float yaw;
        private float pitch = 11f;

        private void Start()
        {
            actor = new MotelWalker(transform, "Caretaker", spawn);
            var cameraObject = new GameObject("Locomotion review camera");
            testCamera = cameraObject.AddComponent<Camera>();
            testCamera.nearClipPlane = .06f;
            testCamera.farClipPlane = 450f;
            testCamera.fieldOfView = 58f;
            cameraObject.AddComponent<AudioListener>();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (actor == null || testCamera == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.1f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 1.5f, -10f, 42f);
            }

            Vector2 keys = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            Vector3 direction = Quaternion.Euler(0, yaw, 0) * new Vector3(keys.x, 0, keys.y);
            float speed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
                ? MotelWalker.RunSpeed : MotelWalker.WalkSpeed;
            actor.Move(Vector3.ClampMagnitude(direction, 1) * speed, Time.deltaTime);

            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0);
            Vector3 focus = actor.Position + Vector3.up * 1.12f;
            Vector3 desired = focus + orbit * new Vector3(0, .2f, -5.1f);
            testCamera.transform.position = Vector3.Lerp(testCamera.transform.position, desired,
                1 - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            testCamera.transform.rotation = Quaternion.LookRotation(focus - testCamera.transform.position, Vector3.up);
        }

        private void OnGUI()
        {
            GUI.color = new Color(.08f, .13f, .11f, .9f);
            GUI.Box(new Rect(16, 16, 350, 94), GUIContent.none);
            GUI.color = new Color32(241, 231, 205, 255);
            GUI.Label(new Rect(28, 24, 330, 28), "LOCOMOTION REVIEW · FRONT / SIDE / REAR", new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            });
            GUI.Label(new Rect(28, 51, 330, 46), "WASD / arrows: walk · Shift: run · Click: rotate camera\nEscape: release cursor · walk each lane in both directions");
            GUI.color = Color.white;
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            actor?.Dispose();
            if (testCamera != null) Destroy(testCamera.gameObject);
        }
    }
}
