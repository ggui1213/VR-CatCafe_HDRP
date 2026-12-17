using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatCafe.Day1.EditorTools
{
    /// <summary>
    /// Import rules for the Microsoft Rocketbox people and animations.
    /// Sitting clips are moved into "seat space": the origin is the seat and +Z is where the guest looks once seated.
    /// The walk is made to walk on the spot. Faces and bone lengths are left to each person.
    /// </summary>
    public class PeopleImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/CatCafeDay1/People/";
        const string Hip = "Bip01";

        bool IsPerson => assetPath.StartsWith(Folder) && !IsClip;
        bool IsClip => assetPath.StartsWith(Folder + "Animations/");

        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!IsPerson && !IsClip) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = IsClip;
            importer.importCameras = importer.importLights = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            if (IsClip) importer.materialImportMode = ModelImporterMaterialImportMode.None;
        }

        void OnPreprocessAnimation()
        {
            if (!IsClip) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) clip.loopTime = !assetPath.Contains("sit_down") && !assetPath.Contains("stand_up");
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.Contains("_normal")) importer.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("_mask")) importer.sRGBTexture = false;
            if (assetPath.Contains("_opacity"))
            {
                importer.alphaIsTransparency = true;
                importer.mipMapsPreserveCoverage = true; // keeps thin hair from vanishing at a distance
                importer.alphaTestReferenceValue = 0.4f;
            }
        }

        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsClip) return;
            var animated = root.GetComponentsInChildren<Transform>().ToDictionary(t => AnimationUtility.CalculateTransformPath(t, root.transform), t => t);
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                bool body = animated.TryGetValue(binding.path, out var bone) && !bone.name.EndsWith("Nub") && !bone.name.EndsWith("Footsteps") && (bone.name == "Bip01 Head" || !IsUnderHead(bone));
                bool keep = body && (binding.propertyName.StartsWith("m_LocalRotation") || binding.path == Hip && binding.propertyName.StartsWith("m_LocalPosition"));
                if (!keep) AnimationUtility.SetEditorCurve(clip, binding, null);
            }

            if (assetPath.Contains("_walk_")) WalkOnTheSpot(clip);
            if (assetPath.Contains("_sit_down_")) MoveToSeatSpace(clip);
        }

        static bool IsUnderHead(Transform t)
        {
            for (t = t.parent; t; t = t.parent) if (t.name == "Bip01 Head") return true;
            return false;
        }

        static EditorCurveBinding Binding(string property) => EditorCurveBinding.FloatCurve(Hip, typeof(Transform), property);
        static AnimationCurve[] Curves(AnimationClip clip, string property, string axes) => axes.Select(a => AnimationUtility.GetEditorCurve(clip, Binding(property + "." + a))).ToArray();

        static void WalkOnTheSpot(AnimationClip clip)
        {
            var z = AnimationUtility.GetEditorCurve(clip, Binding("m_LocalPosition.z"));
            float perSecond = (z.Evaluate(clip.length) - z.Evaluate(0f)) / clip.length;
            Rebuild(clip, (position, rotation, t) => (position + Vector3.back * (perSecond * t), rotation));
        }

        static void MoveToSeatSpace(AnimationClip clip)
        {
            // The clip starts beside the chair and ends seated facing +X. Turn it so it ends facing +Z with the hips over the origin.
            var p = Curves(clip, "m_LocalPosition", "xz");
            var end = new Vector3(p[0].Evaluate(clip.length), 0f, p[1].Evaluate(clip.length));
            var turn = Quaternion.Euler(0f, -90f, 0f);
            Rebuild(clip, (position, rotation, t) => (turn * (position - end), turn * rotation));
        }

        static void Rebuild(AnimationClip clip, System.Func<Vector3, Quaternion, float, (Vector3, Quaternion)> change)
        {
            var p = Curves(clip, "m_LocalPosition", "xyz");
            var r = Curves(clip, "m_LocalRotation", "xyzw");
            var result = Enumerable.Range(0, 7).Select(_ => new AnimationCurve()).ToArray();
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            var last = Quaternion.identity;
            for (int i = 0; i <= frames; i++)
            {
                float t = clip.length * i / frames;
                var (position, rotation) = change(new Vector3(p[0].Evaluate(t), p[1].Evaluate(t), p[2].Evaluate(t)),
                    new Quaternion(r[0].Evaluate(t), r[1].Evaluate(t), r[2].Evaluate(t), r[3].Evaluate(t)).normalized, t);
                if (i > 0 && Quaternion.Dot(last, rotation) < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                last = rotation;
                for (int k = 0; k < 3; k++) result[k].AddKey(new Keyframe(t, position[k]));
                for (int k = 0; k < 4; k++) result[3 + k].AddKey(new Keyframe(t, rotation[k]));
            }
            string[] names = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int c = 0; c < 7; c++)
            {
                for (int i = 0; i < result[c].length; i++) result[c].SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(clip, Binding(names[c]), result[c]);
            }
        }
    }
}
