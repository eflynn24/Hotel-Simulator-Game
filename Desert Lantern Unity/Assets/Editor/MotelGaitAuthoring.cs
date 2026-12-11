using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DesertLantern.Editor
{
    internal static class MotelGaitAuthoring
    {
        internal static AnimationClip Gait(string asset)
        {
            string path = $"Assets/Resources/Characters/Gait/{asset}.fbx";
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .SingleOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal) && clip.humanMotion)
                ?? throw new InvalidOperationException($"No usable Humanoid clip was imported from {path}.");
        }

        [MenuItem("Tools/Humanoid/Rebuild Gait Blend Tree")]
        public static void Rebuild()
        {
            const string modelPath = "Assets/Resources/Characters/Caretaker/Caretaker.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            HumanDescription description = importer.humanDescription;
            HumanoidJointProfile.Apply(description.human);
            importer.humanDescription = description;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().Single();
            foreach (string asset in new[] { "CaretakerIdle", "CmuWalk", "CmuRun" })
            {
                var gaitImporter = (ModelImporter)AssetImporter.GetAtPath($"Assets/Resources/Characters/Gait/{asset}.fbx");
                gaitImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                gaitImporter.animationType = ModelImporterAnimationType.Human;
                gaitImporter.sourceAvatar = avatar;
                gaitImporter.SaveAndReimport();
            }
            const string path = "Assets/Resources/Characters/MotelHumanoid.controller";
            var tree = AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>()
                .Single(candidate => candidate.name == "Ground speed");
            var motions = tree.children;
            motions[0].motion = Gait("CaretakerIdle");
            motions[1].motion = Gait("CmuWalk");
            motions[2].motion = Gait("CmuRun");
            motions[1].threshold = 1.5f;
            motions[2].threshold = 3.5f;
            motions[1].timeScale = motions[1].threshold / 1.282f;
            motions[2].timeScale = motions[2].threshold / 3.133f;
            tree.children = motions;
            EditorUtility.SetDirty(tree);
            UpdateDrivingGrip();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Humanoid/Rebuild Steering Grip")]
        public static void UpdateDrivingGrip()
        {
            const string characters = "Assets/Resources/Characters/";
            const string gripPath = characters + "Gait/SteeringGrip.anim";
            var drive = AssetDatabase.LoadAllAssetsAtPath(characters + "MotelMotion.fbx").OfType<AnimationClip>()
                .Single(clip => clip.name == "Armature|Drive car");
            var donor = Gait("CmuRun");
            var grip = UnityEngine.Object.Instantiate(drive);
            grip.name = "Steering Grip";
            // Keep the seated body clip and replace its finger tracks with the authored closed hand.
            foreach (EditorCurveBinding finger in AnimationUtility.GetCurveBindings(donor))
            {
                if (finger.type != typeof(Animator) ||
                    !(finger.propertyName.StartsWith("LeftHand.", StringComparison.Ordinal) ||
                      finger.propertyName.StartsWith("RightHand.", StringComparison.Ordinal)))
                    continue;
                float pose = AnimationUtility.GetEditorCurve(donor, finger).Evaluate(0);
                AnimationUtility.SetEditorCurve(grip, finger, AnimationCurve.Constant(0, drive.length, pose));
            }

            var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(gripPath);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(grip, gripPath);
                saved = grip;
            }
            else
            {
                EditorUtility.CopySerialized(grip, saved);
                UnityEngine.Object.DestroyImmediate(grip);
            }
            var tree = AssetDatabase.LoadAllAssetsAtPath(characters + "MotelHumanoid.controller").OfType<BlendTree>()
                .Single(candidate => candidate.name == "Passenger and driver");
            var motions = tree.children;
            motions[1].motion = saved;
            tree.children = motions;
            EditorUtility.SetDirty(tree);
            AssetDatabase.SaveAssets();
        }
    }
}
