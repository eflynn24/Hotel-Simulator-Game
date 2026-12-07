using UnityEngine;

namespace DesertLantern
{
    [DefaultExecutionOrder(10000)]
    public sealed class NativeForestEnvironment : MonoBehaviour
    {
        public Terrain terrain;
        public Material asphalt, gravel;
        public string buildId;
        public float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x,0,z)) + terrain.transform.position.y;

        private void Start()
        {
            Debug.Log($"FOREST_RUNTIME build={buildId} scene={gameObject.scene.name} terrain={terrain.terrainData.size} " +
                $"vegetationLodGroups={GetComponentsInChildren<LODGroup>().Length} instancing={SystemInfo.supportsInstancing} gpu={SystemInfo.graphicsDeviceName}");
#if DEVELOPMENT_BUILD
            Physics.SyncTransforms();
            int onPavement = 0, samples = 0;
            foreach (Vector3 sample in ForestLayout.Sample(ForestLayout.Road, 8))
            {
                if (Mathf.Abs(sample.x) > 157) continue;
                samples++;
                if (Physics.Raycast(sample + Vector3.up * 10, Vector3.down, out RaycastHit hit, 20, 1 << 9) &&
                    hit.collider.name.Contains("two lane pavement")) onPavement++;
            }
            int legacy = 0;
            foreach (GameObject child in gameObject.scene.GetRootGameObjects())
                foreach (Transform node in child.GetComponentsInChildren<Transform>(true))
                {
                    string name = node.name.ToLowerInvariant();
                    if (name.Contains("desert floor") || name.Contains("desert ridge") || name.Contains("cactus") ||
                        name.Contains("saguaro") || name.Contains("ruin") || name.Contains("sandstone basin"))
                        legacy++;
                }
            Debug.Log($"FOREST_AUDIT scene={gameObject.scene.path} legacy={legacy} pavement={onPavement}/{samples} aa={QualitySettings.antiAliasing}");
#endif
        }

#if DEVELOPMENT_BUILD
        private int reviewView = -1;
        private Camera gameplayCamera;
        private Vector3 shotPosition, shotTarget;
        private float shotFov;

        // Called by the local browser capture script. The live game and HUD stay active.
        public void SetReviewView(string requested)
        {
            if (!int.TryParse(requested, out int index)) return;
            reviewView = index;
            gameplayCamera = GameObject.Find("Follow Camera")?.GetComponent<Camera>();
            if (gameplayCamera == null || index < 0) return;
            shotFov = 62;
            (shotPosition, shotTarget) = index switch
            {
                0 => (At(5, -14, 2.25f), new Vector3(3, 2.45f, 5)),
                1 => (At(7, -10, 2.5f), At(11, -42, 1.5f)),
                2 => (At(-10, -42.4f, 1.8f), At(16, -30, 2.8f)),
                3 => (At(-52, 23, 1.9f), At(-81, 51, 3.2f)),
                _ => DetailView(index)
            };
            Debug.Log($"FOREST_VIEW {index} position={shotPosition} target={shotTarget}");
        }

        private (Vector3, Vector3) DetailView(int index)
        {
            if (index == 5)
            {
                Vector3 fern = At(-32, -23, 0);
                foreach (Transform candidate in GetComponentsInChildren<Transform>())
                    if (candidate.name.StartsWith("Fern ·") && (candidate.position - fern).sqrMagnitude < 20)
                    {
                        fern = candidate.position;
                        break;
                    }
                shotFov = 55;
                return (At(fern.x + 1.25f, fern.z + 1.65f, .85f), fern + Vector3.up * .13f);
            }
            LODGroup tree = null;
            Vector3 center = At(-36, -15, 0);
            float best = float.MaxValue;
            foreach (var candidate in GetComponentsInChildren<LODGroup>())
            {
                if (!candidate.name.StartsWith("Tree ·")) continue;
                float distance = (candidate.transform.position - center).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                tree = candidate;
            }
            Vector3 trunk = tree.transform.position;
            shotFov = 69;
            return (At(trunk.x + 3.8f, trunk.z - 4.7f, 1.7f), trunk + Vector3.up * 6.2f);
        }

        private Vector3 At(float x, float z, float above) => new(x, Ground(x,z) + above, z);

        private void LateUpdate()
        {
            if (reviewView < 0 || gameplayCamera == null) return;
            gameplayCamera.transform.SetPositionAndRotation(shotPosition, Quaternion.LookRotation(shotTarget - shotPosition));
            gameplayCamera.fieldOfView = shotFov;
        }
#endif
    }
}
