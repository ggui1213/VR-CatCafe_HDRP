using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace CatCafe.Day1.EditorTools
{
    /// <summary>Turns the imported Rocketbox models into guest prefabs: HDRP materials, animator and face.</summary>
    public static class PeopleBuilder
    {
        const string Folder = PeopleImporter.Folder;
        const float SitSpeed = 1.25f;

        public static GuestBody[] Build(string prefabFolder)
        {
            if (!AssetDatabase.IsValidFolder(Folder + "Materials")) AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Materials");
            var women = BuildAnimator("f");
            var men = BuildAnimator("m");
            return Directory.GetFiles(Folder, "*.fbx").OrderBy(f => f)
                .Select(f => BuildPerson(f.Replace('\\', '/'), Path.GetFileName(f).StartsWith("Female") ? women : men, prefabFolder)).ToArray();
        }

        static AnimationClip Clip(string sex, string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Folder}Animations/{sex}_{name}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

        static AnimatorController BuildAnimator(string sex)
        {
            string path = $"{Folder}{(sex == "f" ? "Women" : "Men")}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = "Walk Speed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var states = controller.layers[0].stateMachine;

            AnimatorState Add(string state, string clip, float speed = 1f)
            {
                var s = states.AddState(state);
                s.motion = Clip(sex, clip);
                s.speed = speed;
                s.writeDefaultValues = false;
                return s;
            }

            Add("Idle", "idle_breathe_01");
            var walk = Add("Walk", "walk_neutral_01");
            walk.speedParameter = "Walk Speed";
            walk.speedParameterActive = true;
            Add("SitDown", "sit_down_table_left", SitSpeed);
            Add("SitIdle", "sit_table_idle_neutral_01");
            Add("SitWait", "sit_table_idle_waiting_01");
            Add("SitLook", "sit_table_idle_look_around");
            Add("StandUp", "sit_stand_up_table_left", SitSpeed);
            return controller;
        }

        static GuestBody BuildPerson(string modelPath, AnimatorController controller, string prefabFolder)
        {
            string sex = Path.GetFileName(modelPath).StartsWith("Female") ? "f" : "m";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            var map = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (string name in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().Select(m => m.name).ToArray())
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), BuildMaterial(name));
                changed = true;
            }
            foreach (var entry in map) BuildMaterial(entry.Key.name);
            if (changed) importer.SaveAndReimport();

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var body = go.AddComponent<GuestBody>();
            body.animator = animator;
            body.face = go.GetComponentInChildren<SkinnedMeshRenderer>();
            body.face.updateWhenOffscreen = true;
            body.neck = Find(go, "Bip01 Neck");
            body.head = Find(go, "Bip01 Head");
            body.headForward = Quaternion.Inverse(body.head.rotation) * Vector3.forward;

            var hip = Find(go, "Bip01");
            var pose = new Pose(hip.localPosition, hip.localRotation);
            Clip(sex, "sit_down_table_left").SampleAnimation(go, 0f);
            body.sitFrom = new Vector3(hip.position.x, 0f, hip.position.z);
            var stand = Clip(sex, "sit_stand_up_table_left");
            stand.SampleAnimation(go, stand.length);
            body.standTo = new Vector3(hip.position.x, 0f, hip.position.z);
            hip.SetLocalPositionAndRotation(pose.position, pose.rotation);
            body.stride = sex == "f" ? 1.22f : 1.01f; // metres per second at which the feet do not slide
            animator.runtimeAnimatorController = controller;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{prefabFolder}/{go.name}.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<GuestBody>();
        }

        static Transform Find(GameObject go, string name) => go.GetComponentsInChildren<Transform>().First(t => t.name == name);

        static Material BuildMaterial(string name)
        {
            string path = $"{Folder}Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = !material;
            if (isNew) material = new Material(Shader.Find("HDRP/Lit"));

            Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}Textures/{name}_{suffix}");
            bool hair = name.EndsWith("opacity");
            material.SetTexture("_BaseColorMap", hair ? Map("color.png") : Map("color.jpg"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_NormalMap", Map("normal.png"));
            material.SetTexture("_MaskMap", Map("mask.png"));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_SmoothnessRemapMin", 0.2f);
            material.SetFloat("_SmoothnessRemapMax", 0.8f);
            if (hair)
            {
                material.SetFloat("_AlphaCutoffEnable", 1f);
                material.SetFloat("_AlphaCutoff", 0.4f);
                material.SetFloat("_DoubleSidedEnable", 1f);
            }
            HDMaterial.ValidateMaterial(material);
            if (isNew) AssetDatabase.CreateAsset(material, path);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
