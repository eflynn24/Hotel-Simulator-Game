using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DesertLantern.Editor
{
    internal sealed class MotelCharacterImport : AssetPostprocessor
    {
        private static bool IsTurn(string name) => name.Contains("|Turn ") || name.StartsWith("Turn ");
        private static bool IsSeated(string name) => name.Contains("Sit (") || name.Contains("Drive car");
        private static bool UseFeetAsRoot(string name) => !IsSeated(name) && !name.EndsWith("|Run", StringComparison.Ordinal);
        private static bool IsMotionLibrary(string path) => path.EndsWith("/MotelMotion.fbx", StringComparison.Ordinal);

        private bool InCharacterLibrary => assetPath.StartsWith("Assets/Resources/Characters/", StringComparison.Ordinal);
        private bool IsMotelCharacter => InCharacterLibrary && assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        private const string CaretakerPath = "Assets/Resources/Characters/Caretaker/Caretaker.fbx";
        private bool IsAuthoredGait => assetPath.Contains("/Characters/Gait/");

        public override uint GetVersion() => 9;

        private void OnPreprocessTexture()
        {
            if (!InCharacterLibrary)
                return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!name.EndsWith("-Albedo", StringComparison.Ordinal) && !name.EndsWith("-Normal", StringComparison.Ordinal))
                return;

            var importer = (TextureImporter)assetImporter;
            var web = importer.GetPlatformTextureSettings("WebGL");
            int limit = name == "Skin-Albedo" || name == "Outfit-Albedo" || name == "Hooded jacket-Albedo"
                ? 1024 : 512;
            web.maxTextureSize = Mathf.Min(web.overridden ? web.maxTextureSize : importer.maxTextureSize, limit);
            web.overridden = true;
            web.textureCompression = TextureImporterCompression.Compressed;
            web.crunchedCompression = true;
            web.compressionQuality = 85;
            importer.SetPlatformTextureSettings(web);
        }

        private void OnPreprocessModel()
        {
            if (!IsMotelCharacter)
                return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            if (!IsAuthoredGait || importer.sourceAvatar == null)
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = IsAuthoredGait || IsMotionLibrary(assetPath);
            HumanDescription avatar = importer.humanDescription;
            // IK must solve using the imported limb lengths.
            if (IsAuthoredGait)
            {
                context.DependsOnSourceAsset(CaretakerPath);
                importer.preserveHierarchy = true;
                if (importer.sourceAvatar == null)
                {
                    var caretaker = (ModelImporter)AssetImporter.GetAtPath(CaretakerPath);
                    avatar.human = caretaker.humanDescription.human;
                    avatar.skeleton = Array.Empty<SkeletonBone>();
                }
            }
            avatar.armStretch = 0;
            avatar.legStretch = 0;
            importer.humanDescription = avatar;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.importBlendShapes = assetPath.EndsWith("/CaretakerField/CaretakerField.fbx", StringComparison.Ordinal);
            if (importer.importBlendShapes)
                importer.importBlendShapeNormals = ModelImporterNormals.None;
            if (IsAuthoredGait)
            {
                var range = Path.GetFileNameWithoutExtension(assetPath) switch
                {
                    "CaretakerIdle" => ("Relaxed Idle", 120),
                    "CmuWalk" => ("Captured Walk", 134),
                    "CmuRun" => ("Captured Run", 91),
                    _ => throw new InvalidOperationException("Missing authored gait range for " + assetPath),
                };
                importer.clipAnimations = new[] { new ModelImporterClipAnimation
                {
                    takeName = "Scene",
                    name = range.Item1,
                    lastFrame = range.Item2,
                    loopTime = true,
                    loopPose = true,
                    lockRootRotation = true,
                    lockRootHeightY = true,
                    lockRootPositionXZ = true,
                    keepOriginalOrientation = true,
                    keepOriginalPositionY = true,
                    keepOriginalPositionXZ = true,
                } };
                return;
            }
            var clips = importer.defaultClipAnimations;
            if (clips.Length == 0)
                return;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                bool turn = IsTurn(clip.name);
                clip.loopTime = !turn;
                clip.loopPose = !turn;
                clip.lockRootRotation = !turn;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.heightFromFeet = UseFeetAsRoot(clip.name);
                clip.keepOriginalPositionY = !clip.heightFromFeet;
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }

        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsMotelCharacter)
                return;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            bool turn = IsTurn(clip.name);
            settings.loopTime = !turn;
            settings.heightFromFeet = !IsAuthoredGait && UseFeetAsRoot(clip.name);
            settings.keepOriginalPositionY = !settings.heightFromFeet;
            settings.loopBlend = !turn;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }
    }
}
