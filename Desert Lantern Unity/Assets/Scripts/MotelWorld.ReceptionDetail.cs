using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private static readonly Color LobbyCream = new Color32(222, 211, 189, 255);
        private static readonly Color LobbyTeal = new Color32(69, 100, 94, 255);
        private static readonly Color LobbyWalnut = new Color32(99, 69, 47, 255);
        private static readonly Color LobbyHoney = new Color32(172, 128, 80, 255);
        private static readonly Color LobbyClay = new Color32(173, 101, 71, 255);
        private readonly Dictionary<(Material, Color?, float), Material> importedFinishes = new Dictionary<(Material, Color?, float), Material>();

        private Material LobbySurface(string finish, Color pigment, Vector2 scale, float strength, float seams, float variation = .7f)
        {
            string path = "Lobby/Finishes/" + finish + "/";
            var surface = new Material(Resources.Load<Shader>("Lobby/RoomFinish")) { name = "Reception " + finish };
            surface.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "Albedo"));
            surface.SetTexture("_NormalTex", Resources.Load<Texture2D>(path + "Normal"));
            surface.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(path + "Surface"));
            surface.SetColor("_Tint", pigment);
            surface.SetVector("_Scale", new Vector4(scale.x, scale.y, 0f, 0f));
            surface.SetFloat("_NormalStrength", strength);
            surface.SetFloat("_Grain", seams);
            surface.SetFloat("_Variation", variation);
            materials.Add(surface);
            return surface;
        }

        private Transform ImportedLobbyModel(string asset, string name, Vector3 position, Vector3 scale, float heading = 0f)
        {
            GameObject model = Resources.Load<GameObject>("Lobby/Imported/" + asset);
            if (model == null)
                throw new System.InvalidOperationException("Missing GLB reception model " + asset);
            Transform placement = Node(name, position);
            placement.localRotation = Quaternion.Euler(0f, heading, 0f);
            placement.localScale = scale;
            Object.Instantiate(model, placement);
            SetImportedFinishes(placement, asset, "", null, 0f);
            return placement;
        }

        private void TintImportedParts(Transform model, string match, Color pigment, float emission = 0f) =>
            SetImportedFinishes(model, null, match, pigment, emission);

        private void SetImportedFinishes(Transform model, string asset, string match, Color? pigment, float emission)
        {
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] finishes = renderer.sharedMaterials;
                for (int i = 0; i < finishes.Length; i++)
                {
                    Material source = finishes[i];
                    if (source == null || !source.name.Contains(match))
                        continue;
                    var key = (source, pigment, emission);
                    if (!importedFinishes.TryGetValue(key, out Material tinted))
                    {
                        tinted = AdaptLobbyMaterial(asset, source, pigment, emission);
                        materials.Add(tinted);
                        importedFinishes.Add(key, tinted);
                    }
                    finishes[i] = tinted;
                }
                renderer.sharedMaterials = finishes;
            }
        }

        private static Material AdaptLobbyMaterial(string asset, Material source, Color? pigment, float emission)
        {
            // Keep the model's authored UVs and texture maps on the reception's built-in pipeline shader.
            if (source.name == "Glass")
            {
                var glass = new Material(Resources.Load<Shader>("Lobby/Glazing")) { name = source.name };
                if (asset == "SashWindow")
                {
                    glass.SetFloat("_Window", 1f);
                    glass.SetTexture("_Sky", Resources.Load<Texture2D>("Exterior/DaySky"));
                }
                return glass;
            }

            Material finish;
            if (source.HasProperty("baseColorTexture"))
            {
                finish = new Material(Resources.Load<Shader>("Lobby/PhotographedProp"));
                string path = "Lobby/Imported/Textures/" + asset + "/";
                string albedo = (asset, source.name) switch
                {
                    ("WalnutCounter", "Walnut") => "walnut",
                    ("WalnutCounter", "Marble") => "marble",
                    ("RetroWorkstation", "Plastic" or "Plastic_Trim" or "Plastic_Dark") => "plastic",
                    ("RetroWorkstation", "Keycap_Top") => "keylegend",
                    ("RetroWorkstation", "Screen") => "screen",
                    ("WoodSlatBlind", "Wood_Slat") => "slat",
                    ("WoodSlatBlind", "Tape") => "tape",
                    ("SashWindow" or "StaffDoor", "Paint_White") => "white",
                    ("SashWindow", "Stone") => "stone",
                    ("Fluorescent", _) => "mounted_fluorescent_lights_diff",
                    _ => null
                };
                if (albedo != null)
                    finish.SetTexture("_MainTex", Resources.Load<Texture2D>(path + albedo));
                string normalMap = asset == "Fluorescent" ? "mounted_fluorescent_lights_nor_gl" : albedo + "_normal";
                if (albedo != null && Resources.Load<Texture2D>(path + normalMap) is Texture2D normal)
                {
                    finish.SetTexture("_NormalTex", normal);
                    finish.SetFloat("_PackedNormal", 1f);
                    finish.SetFloat("_NormalStrength", .42f * source.GetFloat("normalTexture_scale"));
                }
                if (asset == "Fluorescent")
                    finish.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(path + "mounted_fluorescent_lights_metal-mounted_fluorescent_lights_rough"));
                finish.SetFloat("_GltfFinish", 1f);
                finish.SetFloat("_Roughness", source.GetFloat("roughnessFactor"));
                finish.SetFloat("_Metalness", source.GetFloat("metallicFactor") * .56f);
                finish.SetColor("_Tint", source.color);
            }
            else
                finish = new Material(source);

            if (pigment.HasValue)
                finish.SetColor("_Tint", pigment.Value);
            if (emission > 0f)
                finish.SetColor("_EmissionColor", pigment.GetValueOrDefault(Color.white) * emission);
            finish.name = source.name;
            return finish;
        }

        private TextMeshPro LobbyLettering(string caption, Vector3 place, float emSize, Color color, float heading = 0f)
        {
            var lettering = Node(caption, place).gameObject.AddComponent<TextMeshPro>();
            lettering.transform.localRotation = Quaternion.Euler(0f, heading, 0f);
            lettering.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            lettering.text = caption;
            lettering.fontSize = emSize * 10f;
            lettering.color = color;
            lettering.alignment = TextAlignmentOptions.Center;
            lettering.textWrappingMode = TextWrappingModes.NoWrap;
            lettering.enableAutoSizing = false;
            lettering.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lettering;
        }

        private void BuildReceptionFrontWindow(Material facadeFinish)
        {
            const float x = -8.14f, z = 4.10f;
            Box("Front window knee wall", new Vector3(x, .51f, z), new Vector3(1.86f, 1.02f, .20f), facadeFinish, SolidLayer);
            Box("Front window lintel", new Vector3(x, 2.56f, z), new Vector3(1.86f, .80f, .20f), facadeFinish, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
                Box("Front window masonry jamb", new Vector3(x + side * .806f, 1.59f, z),
                    new Vector3(.248f, 1.14f, .20f), facadeFinish, SolidLayer);
            Box("Front window collision", new Vector3(x, 1.59f, z), new Vector3(1.36f, 1.14f, .16f),
                dark, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            Transform sash = ImportedLobbyModel("SashWindow", "Courtyard-facing reception sash",
                new Vector3(x, 1.01f, z), new Vector3(1.08f, .64f, .74f));
            TintImportedParts(sash, "Paint_White", LobbyCream);
        }

        private void BuildReceptionArchitecture(Material walnut, Material doorTrim)
        {
            // Keep visual joinery independent of the window and wall collision volumes.
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -11.86f : -7.46f;
                Box("Crown molding", new Vector3(x, 2.81f, 6.82f), new Vector3(.12f, .105f, 5.28f), walnut);
                Box("Crown bead", new Vector3(x, 2.75f, 6.82f), new Vector3(.087f, .025f, 5.28f), doorTrim);
                Box("Base shoe", new Vector3(x, .025f, 6.82f), new Vector3(.085f, .048f, 5.28f), doorTrim);
            }
            Box("Rear crown molding", new Vector3(-9.66f, 2.81f, 9.36f), new Vector3(4.54f, .105f, .12f), walnut);
            Box("Rear crown bead", new Vector3(-9.66f, 2.75f, 9.35f), new Vector3(4.54f, .025f, .087f), doorTrim);
            Box("Entrance head casing", new Vector3(-9.75f, 2.34f, 4.22f), new Vector3(1.36f, .10f, .072f), walnut);
            for (int side = -1; side <= 1; side += 2)
                Box("Entrance jamb casing", new Vector3(-9.75f + side * .66f, 1.17f, 4.22f),
                    new Vector3(.092f, 2.30f, .077f), walnut);
            Transform windows = ImportedLobbyModel("SashWindow", "East courtyard sash", new Vector3(-7.34f, 1.10f, 6.38f),
                new Vector3(.93f, .60f, .64f), -90f);
            TintImportedParts(windows, "Paint_White", LobbyCream);

            windows = ImportedLobbyModel("SashWindow", "West picture window sash", new Vector3(-11.97f, .73f, 6.27f),
                new Vector3(1.65f, .88f, .68f), 90f);
            TintImportedParts(windows, "Paint_White", LobbyCream);
            // Mount blinds over the upper band and leave the outside view open below.
            Transform slats = ImportedLobbyModel("WoodSlatBlind", "Individual wood window slats",
                new Vector3(-11.84f, 1.75f, 6.27f), new Vector3(1.65f, .47f, .72f), 90f);
            TintImportedParts(slats, "Wood_Slat", LobbyHoney);

            Transform staffDoor = ImportedLobbyModel("StaffDoor", "Paneled staff door",
                new Vector3(-7.90f, .008f, 9.40f), new Vector3(.86f, 1.04f, .60f), 180f);
            TintImportedParts(staffDoor, "Paint_White", LobbyTeal);
            TintImportedParts(staffDoor, "Chrome", LobbyHoney);
            LobbyLettering("STAFF", new Vector3(-7.90f, 1.84f, 9.32f), .065f, LobbyCream);

            ImportedLobbyModel("WallPlates", "Switches, dimmer and duplex outlet",
                new Vector3(-10.90f, 1.12f, 4.237f), Vector3.one * .84f);
            ImportedLobbyModel("WallPlates", "Workstation sockets",
                new Vector3(-10.30f, .30f, 9.469f), Vector3.one * .86f, 180f);
        }

        private void BuildReceptionGrille(Material woodFinish)
        {
            var point = new Vector3(-7.438f, 2.49f, 5.00f);
            Box("Painted return grille frame", point, new Vector3(.048f, .25f, .58f), woodFinish);
            Box("Recessed ventilation opening", point + Vector3.left * .026f, new Vector3(.010f, .198f, .52f), dark);
            for (int slot = 0; slot < 7; slot++)
                Box("Vent louver", point + new Vector3(-.036f, -.079f + slot * .026f, 0f),
                    new Vector3(.019f, .014f, .52f), woodFinish);
        }
    }
}
