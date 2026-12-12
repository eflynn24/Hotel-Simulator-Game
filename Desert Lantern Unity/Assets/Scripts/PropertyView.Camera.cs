using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const int CameraCollisionLayers = (1 << MotelWorld.SolidLayer) | (1 << MotelWorld.GroundLayer);
        private readonly RaycastHit[] cameraHits = new RaycastHit[24];
        private Vector3 previousMouse;
        private Vector2 pointerDownPosition;
        private bool orbitDragging, suppressWorldClick, manualWalking, vehicleFirstPerson;
        private float yaw, pitch = 13f, firstPersonPitch, orbitRecenterAt;
        private float orbitDistance = 4.8f;

        private bool InsideCamera => Driving ? vehicleFirstPerson : firstPerson;

        private void UpdateCameraInput(float delta)
        {
            Vector3 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                pointerDownPosition = mouse;
                orbitDragging = false;
                suppressWorldClick = false;
            }

            orbitDragging = Input.GetMouseButton(0) && (orbitDragging ||
                ((Vector2)mouse - pointerDownPosition).sqrMagnitude > 25f);
            suppressWorldClick |= orbitDragging;
            bool rightDrag = Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1);
            if (orbitDragging || rightDrag)
            {
                Vector3 offset = mouse - previousMouse;
                float sensitivity = cameraSensitivity * 720f / Mathf.Max(480, Screen.height);
                yaw += offset.x * .22f * sensitivity;
                if (InsideCamera)
                    firstPersonPitch = Mathf.Clamp(firstPersonPitch - offset.y * .18f * sensitivity, -68f, 68f);
                else
                    pitch = Mathf.Clamp(pitch - offset.y * .18f * sensitivity, -8f, 54f);
                orbitRecenterAt = Time.unscaledTime + 3f;
            }
            else if (!InsideCamera && (Driving || !manualWalking) && Time.unscaledTime >= orbitRecenterAt)
            {
                Quaternion heading = Driving ? playerCar.Heading : caretaker.Orientation;
                yaw = Mathf.LerpAngle(yaw, heading.eulerAngles.y, 1 - Mathf.Exp(-4.5f * delta));
            }

            Vector2 pointer = new(mouse.x, Screen.height - mouse.y);
            if (!InsideCamera && !navigationPanel.Contains(pointer))
                orbitDistance = Mathf.Clamp(orbitDistance - Input.mouseScrollDelta.y * .63f, 1.65f, 10f);
            previousMouse = mouse;
        }

        private void PlaceCamera(float blend)
        {
            bool inside = !Driving && (AtEvergreen || AtUpscaleHotel || InsideOffice(caretaker.Position) || MotelWorld.InsideUtility(caretaker.Position) ||
                MotelWorld.InteriorRoom(caretaker.Position) != NoRoom);
            UpdateMotelSounds(inside, Time.unscaledDeltaTime);
            if (colorGrade != null && colorGrade.enabled)
                colorGrade.SetOcclusion(inside && ambientOcclusion ? (graphicsQuality == 2 ? 8 : 4) : 0);
            if (computerOpen)
            {
                PlaceReceptionCamera(blend);
                caretaker.HideForCloseCamera(true);
                return;
            }

            leavingComputer = Mathf.Max(0, leavingComputer - Time.unscaledDeltaTime);
            view.nearClipPlane = .065f;
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, cameraFieldOfView, blend);
            Quaternion orbit = Quaternion.Euler(InsideCamera ? firstPersonPitch : pitch, yaw, 0);
            Vector3 focus = Driving
                ? playerCar.Position + Vector3.up * 1.36f
                // The rendered body mesh follows pelvis and shoulder animation. Track the
                // controller root so gait sway never feeds back into the orbit camera.
                : caretaker.Position + Vector3.up * (caretaker.UpperBodyHeight - caretaker.SeatBlend * .40f);
            Vector3 desired = InsideCamera
                ? caretaker.EyePosition
                : ConstrainCamera(focus, focus + orbit * Vector3.back * (orbitDistance + (Driving ? 1.5f : 0)));
            Transform cameraTransform = view.transform;
            Vector3 next = Vector3.Lerp(cameraTransform.position, desired, blend);
            if (!InsideCamera)
                next = ConstrainCamera(focus, next);

            cameraTransform.SetPositionAndRotation(next, Quaternion.Slerp(cameraTransform.rotation, orbit, blend));
            caretaker.HideForCloseCamera(InsideCamera || (!Driving && (next - focus).sqrMagnitude < .85f * .85f));
        }

        private Vector3 ConstrainCamera(Vector3 focus, Vector3 destination)
        {
            Vector3 offset = destination - focus;
            float distance = offset.magnitude;
            if (distance < .001f)
                return focus;
            Vector3 direction = offset / distance;
            int hits = Physics.SphereCastNonAlloc(focus, .20f, direction, cameraHits, distance,
                CameraCollisionLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = cameraHits[i];
                if (Driving && playerCar.OwnsCollider(hit.collider))
                    continue;
                distance = Mathf.Min(distance, Mathf.Max(.02f, hit.distance - .06f));
            }
            return focus + direction * distance;
        }
    }
}
