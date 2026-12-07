using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    [DefaultExecutionOrder(-100)]
    public sealed class PineForestEnvironment : MonoBehaviour
    {
        [SerializeField] private bool buildOnStart;
        [SerializeField] private bool addNavigationCollider = true;
        [SerializeField] private Vector3 playerStart = new Vector3(23.16f, 4f, 47.56f);
        private PineForestRenderer forest;

        public PineForestRenderer Forest => forest;

        public void ConfigureStandalone(bool enable)
        {
            buildOnStart = enable;
        }

        public void AttachForestRenderer(PineForestRenderer renderer) => forest = renderer;

        private void Awake()
        {
            if (Application.isPlaying && buildOnStart)
                BuildEnvironment();
        }

        private void LateUpdate()
        {
            if (forest != null)
                forest.RenderForCamera(ResolveCamera());
        }

        private void Update()
        {
            if (forest != null)
                forest.RenderForCamera(ResolveCamera());
        }

        private void OnGUI()
        {
            if (forest != null && Event.current.type == EventType.Repaint)
                forest.RenderForCamera(ResolveCamera());
        }

        private static Camera ResolveCamera() => Camera.main != null
            ? Camera.main
            : UnityEngine.Object.FindFirstObjectByType<Camera>();

        public void BuildEnvironment()
        {
            if (forest != null)
                return;
            ApplyForestLighting(transform);
            forest = gameObject.AddComponent<PineForestRenderer>();
            forest.Build(transform, addNavigationCollider);
            CreateWalker(forest.BenchmarkCameraPosition, forest.BenchmarkCameraRotation,
                forest.BenchmarkCameraFieldOfView, playerStart);
        }

        private void CreateWalker(Vector3 sourceCameraPosition, Quaternion sourceCameraRotation,
            float fieldOfView, Vector3 fallbackPosition)
        {
            // Blender cameras look down local -Z, while Unity cameras look along
            // local +Z. Carry Blender's converted camera basis into Unity's view basis.
            sourceCameraRotation = sourceCameraRotation *
                Quaternion.AngleAxis(-90f, Vector3.right) *
                Quaternion.AngleAxis(180f, Vector3.up);
            Vector3 position = sourceCameraPosition.sqrMagnitude > 0f
                ? sourceCameraPosition
                : fallbackPosition;
            if (forest.TryGetGroundHeight(position.x, position.z, out float groundHeight))
                position.y = groundHeight + .05f;
            GameObject player = new GameObject("Forest explorer");
            player.transform.SetParent(transform, false);
            player.transform.localPosition = position;
            Vector3 cameraAngles = sourceCameraRotation.eulerAngles;
            player.transform.rotation = Quaternion.Euler(0f, cameraAngles.y, 0f);
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .36f;
            controller.center = Vector3.up * .9f;
            controller.stepOffset = .35f;
            controller.slopeLimit = 52f;
            player.AddComponent<PineForestWalkController>();

            GameObject cameraObject = new GameObject("First person camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.58f, 0f);
            cameraObject.transform.localRotation = Quaternion.Inverse(player.transform.rotation) * sourceCameraRotation;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = fieldOfView > 0f ? fieldOfView : 51.3f;
            camera.farClipPlane = 400f;
            camera.nearClipPlane = .04f;
            cameraObject.AddComponent<AudioListener>();
            forest.PrepareForCamera(camera);
        }

        internal static void ApplyForestLighting(Transform parent)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.49f, .56f, .58f);
            RenderSettings.ambientEquatorColor = new Color(.37f, .43f, .40f);
            RenderSettings.ambientGroundColor = new Color(.20f, .21f, .16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.43f, .54f, .52f);
            RenderSettings.fogDensity = .008f;

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skybox = new Material(skyShader)
                {
                    name = "Pine Forest evening sky",
                    hideFlags = HideFlags.DontSave
                };
                skybox.SetColor("_SkyTint", new Color(.74f, .79f, .72f));
                skybox.SetColor("_GroundColor", new Color(.17f, .19f, .15f));
                skybox.SetFloat("_AtmosphereThickness", .72f);
                skybox.SetFloat("_SunSize", .035f);
                RenderSettings.skybox = skybox;
                DynamicGI.UpdateEnvironment();
            }

            var sunObject = new GameObject("Pine Forest sun");
            sunObject.transform.SetParent(parent, false);
            sunObject.transform.rotation = Quaternion.Euler(36f, -34f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .82f, .58f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .82f;
            sun.shadowBias = .06f;
            RenderSettings.sun = sun;
        }
    }
}
