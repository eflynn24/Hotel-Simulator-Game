using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DesertLantern.Editor
{
    internal static class CaretakerFieldImport
    {
        private const string Template = "Assets/Resources/Characters/Caretaker/Caretaker.fbx";
        [Serializable] private sealed class Wardrobe { public MaterialInput[] materials; }
        [Serializable] private sealed class MaterialInput
        {
            public string name, alpha, albedo, normal;
            public float[] color;
            public float roughness, metallic;
        }

        [MenuItem("Tools/Humanoid/Configure Field Caretaker")]
        public static void Configure()
        {
            const string folder = "Assets/Resources/Characters/CaretakerField";
            string path = folder + "/CaretakerField.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                throw new InvalidOperationException("Caretaker FBX missing at " + path);
            var guide = (ModelImporter)AssetImporter.GetAtPath(Template);
            HumanDescription anatomy = importer.humanDescription;
            anatomy.human = guide.humanDescription.human;
            HumanoidJointProfile.Apply(anatomy.human);
            importer.humanDescription = anatomy;
            var wardrobe = JsonUtility.FromJson<Wardrobe>(File.ReadAllText(folder + "/materials.json"));
            string materialFolder = folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(materialFolder))
                AssetDatabase.CreateFolder(folder, "Materials");
            foreach (MaterialInput entry in wardrobe.materials)
            {
                string materialPath = materialFolder + "/" + entry.name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.color = new Color(entry.color[0], entry.color[1], entry.color[2], entry.color[3]).gamma;
                material.mainTexture = Texture(entry.albedo, false);
                var normal = Texture(entry.normal, true);
                material.SetTexture("_BumpMap", normal);
                if (normal != null)
                    material.EnableKeyword("_NORMALMAP");
                else
                    material.DisableKeyword("_NORMALMAP");
                material.SetFloat("_Glossiness", 1 - entry.roughness);
                material.SetFloat("_Metallic", entry.metallic);
                bool skinDetail = entry.name == "Skin details";
                bool cutout = !skinDetail && entry.alpha != "OPAQUE";
                material.SetFloat("_Mode", skinDetail ? 2 : cutout ? 1 : 0);
                material.SetFloat("_Cutoff", .35f);
                material.SetOverrideTag("RenderType", skinDetail ? "Transparent" : cutout ? "TransparentCutout" : "");
                material.SetFloat("_SrcBlend", skinDetail ? 5 : 1);
                material.SetFloat("_DstBlend", skinDetail ? 10 : 0);
                material.SetFloat("_ZWrite", skinDetail ? 0 : 1);
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                if (skinDetail) material.EnableKeyword("_ALPHABLEND_ON");
                if (cutout) material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = skinDetail ? 3000 : cutout ? 2450 : -1;
                EditorUtility.SetDirty(material);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), entry.name), material);
            }
            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();

            Texture2D Texture(string file, bool normal)
            {
                if (string.IsNullOrEmpty(file)) return null;
                string texturePath = folder + "/Textures/" + file;
                var settings = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                settings.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                settings.sRGBTexture = !normal;
                settings.maxTextureSize = file.StartsWith("Skin-", StringComparison.Ordinal) ? 2048 : 1024;
                settings.alphaIsTransparency = !normal;
                var web = settings.GetPlatformTextureSettings("WebGL");
                web.maxTextureSize = file.StartsWith("Skin-", StringComparison.Ordinal) ? 1024 : 512;
                web.overridden = true;
                web.textureCompression = TextureImporterCompression.Compressed;
                web.crunchedCompression = true;
                settings.SetPlatformTextureSettings(web);
                settings.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
        }
    }
}
