using UnityEngine;

namespace DesertLantern
{
    [RequireComponent(typeof(Camera))]
    internal sealed class RoadsideColorGrade : MonoBehaviour
    {
        private Camera sceneCamera;
        private Material grade;
        private int samples;

        private void Awake() => sceneCamera = GetComponent<Camera>();

        public void SetOcclusion(int nextSamples)
        {
            if (samples == nextSamples)
                return;
            samples = nextSamples;
            if (samples > 0)
                sceneCamera.depthTextureMode |= DepthTextureMode.DepthNormals;
            else
                sceneCamera.depthTextureMode &= ~DepthTextureMode.DepthNormals;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (grade == null)
            {
                Shader shader = Resources.Load<Shader>("Lobby/RoadsideGrade");
                if (shader != null && shader.isSupported)
                    grade = new Material(shader);
            }
            if (grade != null)
            {
                float slope = Mathf.Tan(sceneCamera.fieldOfView * Mathf.Deg2Rad * .5f);
                grade.SetVector("_ViewScale", new Vector4(slope * sceneCamera.aspect, slope, 1f / sceneCamera.aspect, 0f));
                grade.SetFloat("_OcclusionSamples", samples);
            }
            Graphics.Blit(source, destination, grade);
        }

        private void OnDisable() => SetOcclusion(0);

        private void OnDestroy()
        {
            if (grade != null)
                Destroy(grade);
        }
    }
}
