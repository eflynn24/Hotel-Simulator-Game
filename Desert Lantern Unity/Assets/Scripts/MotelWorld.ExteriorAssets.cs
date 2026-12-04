using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        [Serializable]
        private sealed class ExteriorMaterialSet
        {
            public ExteriorMaterialData[] surfaces;
        }

        [Serializable]
        private sealed class ExteriorMaterialData
        {
            public string name, albedo, normal, surface, emissionMap;
            public Color color, emission;
            public float metal, roughness;
        }

        private readonly Dictionary<(string Library, string Asset, string Surface, Color32? Tint), Material> importedModelMaterials = new();
        private readonly Dictionary<(string Library, string Asset), ExteriorMaterialSet> importedModelBindings = new();
        private readonly List<(Material Material, Color Emission)> exteriorEmitters = new();
        private readonly List<Material> exteriorGroundFinishes = new();

        private Transform ExteriorModel(string asset, Vector3 position, Vector3 size, float heading = 0f,
            Color32? paint = null, string paintRole = "Paint", float cull = .012f) =>
            BoundModel("Exterior", asset, position, size, heading, paint, paintRole, cull);

        private Transform BoundModel(string library, string asset, Vector3 position, Vector3 size, float heading,
            Color32? paint, string paintRole, float cull)
        {
            Transform placement = Node(asset, position);
            placement.localRotation = Quaternion.Euler(0f, heading, 0f);
            placement.localScale = size;
            GameObject prefab = Resources.Load<GameObject>(library + "/Models/" + asset);
            if (prefab == null)
                throw new InvalidOperationException("Missing imported model " + library + "/" + asset);

            Transform model = UnityEngine.Object.Instantiate(prefab, placement).transform;
            if (!importedModelBindings.TryGetValue((library, asset), out ExteriorMaterialSet binding))
            {
                TextAsset json = Resources.Load<TextAsset>(library + "/Bindings/" + asset);
                binding = JsonUtility.FromJson<ExteriorMaterialSet>(json.text);
                importedModelBindings.Add((library, asset), binding);
            }

            MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer renderer in renderers)
            {
                Material[] slots = renderer.sharedMaterials;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string role = slots[slot].name;
                    ExteriorMaterialData data = Array.Find(binding.surfaces, candidate => candidate.name == role);
                    if (data != null)
                        slots[slot] = BoundMaterial(library, asset, data, role == paintRole ? paint : null);
                }
                renderer.sharedMaterials = slots;
                if (asset is "Rocks" or "Shrub" or "Curb" or "Meter" or "Disconnect" or "Shower" or "RumpledLinen")
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (cull > 0)
            {
                var lod = placement.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cull, renderers) });
                lod.RecalculateBounds();
            }
            return placement;
        }

        private Material BoundMaterial(string library, string asset, ExteriorMaterialData data, Color32? paint)
        {
            var key = (library, asset, data.name, paint);
            if (importedModelMaterials.TryGetValue(key, out Material material))
                return material;

            if (asset == "Shower" && data.name == "Glass")
            {
                material = new Material(Resources.Load<Shader>("Lobby/Glazing")) { name = data.name };
                materials.Add(material);
                importedModelMaterials.Add(key, material);
                return material;
            }
            material = new Material(Resources.Load<Shader>("Lobby/PhotographedProp")) { name = data.name };
            string directory = library + "/Maps/" + asset + "/";
            if (!string.IsNullOrEmpty(data.albedo))
                material.SetTexture("_MainTex", Resources.Load<Texture2D>(directory + data.albedo));
            if (!string.IsNullOrEmpty(data.normal))
            {
                material.SetTexture("_NormalTex", Resources.Load<Texture2D>(directory + data.normal));
                material.SetFloat("_PackedNormal", 1f);
                material.SetFloat("_NormalStrength", .75f);
            }
            else
                material.SetFloat("_NormalStrength", 0f);
            if (!string.IsNullOrEmpty(data.surface))
                material.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(directory + data.surface));

            Color tint = paint.HasValue ? (Color)paint.Value : data.color.gamma;
            material.SetColor("_Tint", tint);
            if (asset == "RumpledLinen")
                material.SetTexture("_MainTex", Resources.Load<Texture2D>("GuestRooms/Finishes/Linen/Albedo"));
            material.SetFloat("_Metalness", data.metal * .60f);
            material.SetFloat("_Roughness", Mathf.Max(.19f, data.roughness));
            // Preserve the baked occlusion channel on the scanned rock and plant sets.
            material.SetFloat("_GltfFinish", string.IsNullOrEmpty(data.surface) ? 1f : 0f);
            if (data.name is "Lamp_Warm" or "Lens_Warm")
                exteriorEmitters.Add((material, new Color(1f, .65f, .27f)));
            else if (data.emission.maxColorComponent > 0f)
            {
                material.SetColor("_EmissionColor", data.emission.gamma * .46f);
                if (!string.IsNullOrEmpty(data.emissionMap))
                    material.SetTexture("_EmissionMap", Resources.Load<Texture2D>(directory + data.emissionMap));
            }
            materials.Add(material);
            importedModelMaterials.Add(key, material);
            return material;
        }

        private void UpdateExteriorLights(float daylight)
        {
            Shader.SetGlobalFloat("_DesertGlassDaylight", daylight);
            foreach (Material pavement in exteriorGroundFinishes)
                pavement.SetFloat("_Night", 1f - daylight);
            foreach (var fixture in exteriorEmitters)
                fixture.Material.SetColor("_EmissionColor", fixture.Emission * Mathf.Lerp(1.5f, .025f, daylight));
            if (roadsideGlow == null)
                return;
            roadsideGlow.intensity = Mathf.Lerp(2.5f, .06f, daylight);
            neonHalo.SetFloat("_Intensity", Mathf.Lerp(1.0f, .20f, daylight));
            float voltage = Mathf.Lerp(.66f, 1f, 1f - daylight);
            neonLetters.color = new Color(1f, .86f, .58f) * new Color(voltage, voltage, voltage, 1);
            foreach (var number in exteriorRoomNumbers)
                number.color = Color.Lerp(new Color(1f, .72f, .39f), new Color(.99f, .88f, .69f), daylight);
        }

        private Material ExteriorFinish(string asset, Color pigment, Vector2 scale, float strength)
        {
            string path = "Exterior/Finishes/" + asset + "/";
            var surface = new Material(Resources.Load<Shader>("Exterior/SiteSurface")) { name = "Exterior " + asset };
            surface.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "Albedo"));
            surface.SetTexture("_NormalTex", Resources.Load<Texture2D>(path + "Normal"));
            surface.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(path + "Surface"));
            surface.SetColor("_Tint", pigment);
            surface.SetVector("_Scale", new Vector4(scale.x, scale.y, 0f, 0f));
            surface.SetFloat("_NormalStrength", strength);
            if (asset is "Asphalt" or "Concrete")
            {
                surface.SetFloat("_LotLighting", 1f);
                exteriorGroundFinishes.Add(surface);
            }
            materials.Add(surface);
            return surface;
        }
    }
}
