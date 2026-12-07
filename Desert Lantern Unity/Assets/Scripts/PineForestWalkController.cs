using UnityEngine;

namespace DesertLantern
{
    public sealed class PineForestWalkController : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float lookSensitivity = 2.2f;
        private CharacterController character;
        private float verticalSpeed;
        private float pitch;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            if (Camera.main != null)
                pitch = Camera.main.transform.localEulerAngles.x;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                Cursor.lockState = CursorLockMode.None;
            if (Input.GetMouseButtonDown(0))
                Cursor.lockState = CursorLockMode.Locked;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float yaw = Input.GetAxis("Mouse X") * lookSensitivity;
                float vertical = Input.GetAxis("Mouse Y") * lookSensitivity;
                transform.Rotate(Vector3.up, yaw, Space.Self);
                pitch = Mathf.Clamp(pitch - vertical, -84f, 84f);
                if (Camera.main != null)
                    Camera.main.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector3 input = Vector3.ClampMagnitude(
                transform.right * Input.GetAxisRaw("Horizontal") +
                transform.forward * Input.GetAxisRaw("Vertical"), 1f);
            if (character.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -1.5f;
            else
                verticalSpeed -= 18f * Time.deltaTime;
            Vector3 movement = input * walkSpeed + Vector3.up * verticalSpeed;
            character.Move(movement * Time.deltaTime);
        }
    }
}
