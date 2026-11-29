using UnityEngine;

namespace DesertLantern
{
    [RequireComponent(typeof(Camera))]
    internal sealed class RoadsideColorGrade : MonoBehaviour
    {
        private Material grade;

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (grade == null)
            {
                Shader shader = Resources.Load<Shader>("Lobby/RoadsideGrade");
                if (shader != null && shader.isSupported)
                    grade = new Material(shader);
            }
            Graphics.Blit(source, destination, grade);
        }

        private void OnDestroy()
        {
            if (grade != null)
                Destroy(grade);
        }
    }
}
