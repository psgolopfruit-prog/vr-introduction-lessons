using System;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace VrLessons.Editor
{
    public static class LessonProject
    {
        private const string Root = "Assets/VrLessons";
        private const string Generated = Root + "/Generated";
        private const string ScenePath = Root + "/VrLessons.unity";

        [InitializeOnLoadMethod]
        private static void OnImport()
        {
            if (!Application.isBatchMode && !File.Exists(ScenePath))
                EditorApplication.delayCall += SetUp;
        }

        [MenuItem("VR Lessons/Open or create lesson scene")]
        public static void SetUp()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!File.Exists(ScenePath))
            {
                ConfigureOpenXR();
                CreateScene();
            }
            else
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        [MenuItem("VR Lessons/Configure OpenXR for Windows")]
        public static void ConfigureOpenXR()
        {
            const BuildTargetGroup group = BuildTargetGroup.Standalone;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget settings))
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            }

            if (!settings.HasSettingsForBuildTarget(group))
                settings.CreateDefaultSettingsForBuildTarget(group);
            if (!settings.HasManagerSettingsForBuildTarget(group))
                settings.CreateDefaultManagerSettingsForBuildTarget(group);

            var general = settings.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            var manager = general.AssignedSettings;
            bool hasLoader = false;
            foreach (var loader in manager.activeLoaders)
                hasLoader |= loader is OpenXRLoader;
            if (!hasLoader && !XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group))
                throw new InvalidOperationException("Could not assign the OpenXR loader for Windows.");

            FeatureHelpers.RefreshFeatures(group);
            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            var touch = openXR.GetFeature<OculusTouchControllerProfile>();
            if (touch == null)
                throw new InvalidOperationException("Oculus Touch Controller Profile was not found.");

            touch.enabled = true;
            EditorUtility.SetDirty(touch);
            EditorUtility.SetDirty(openXR);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(settings);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            AssetDatabase.SaveAssets();
        }

        private static void CreateScene()
        {
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(0.65f, 0.68f, 0.73f);

            var lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(47f, -36f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;

            var environment = new GameObject("Practice Area").transform;
            var floor = Material("Floor", new Color(0.28f, 0.34f, 0.42f));
            var platform = Material("Platform", new Color(0.45f, 0.51f, 0.59f));
            var blue = Material("Blue", new Color(0.11f, 0.62f, 0.85f));
            var orange = Material("Orange", new Color(0.96f, 0.45f, 0.12f));
            var green = Material("Green", new Color(0.25f, 0.71f, 0.49f));
            Primitive("Floor", PrimitiveType.Cube, environment, new Vector3(0f, -0.10f, 2f),
                new Vector3(8f, 0.2f, 9f), floor);
            Primitive("Table", PrimitiveType.Cube, environment, new Vector3(0f, 0.46f, 2.25f),
                new Vector3(1.8f, 0.92f, 0.65f), platform);
            Primitive("Cube", PrimitiveType.Cube, environment, new Vector3(-0.50f, 1.08f, 2.25f),
                Vector3.one * 0.32f, blue);
            Primitive("Sphere", PrimitiveType.Sphere, environment, new Vector3(0f, 1.09f, 2.25f),
                Vector3.one * 0.34f, orange);
            Primitive("Cylinder", PrimitiveType.Cylinder, environment, new Vector3(0.50f, 1.09f, 2.25f),
                new Vector3(0.30f, 0.17f, 0.30f), green);

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            CreatePlayer(blue, orange);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static void CreatePlayer(Material leftColor, Material rightColor)
        {
            var player = new GameObject("XR Origin");
            player.SetActive(false);
            var offset = Child("Camera Offset", player.transform, Vector3.zero);
            var cameraObject = Child("Main Camera", offset, new Vector3(0f, 1.65f, 0f)).gameObject;
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.34f, 0.47f, 0.61f);
            cameraObject.AddComponent<AudioListener>();

            var origin = player.AddComponent<XROrigin>();
            origin.Origin = player;
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = offset.gameObject;
            origin.CameraYOffset = 1.65f;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            PoseDriver(camera.transform, "<XRHMD>", "centerEyePosition", "centerEyeRotation");

            CreateHand(offset, "Left", -1, leftColor);
            CreateHand(offset, "Right", 1, rightColor);
            player.SetActive(true);
        }

        private static void PoseDriver(Transform target, string path, string position, string rotation)
        {
            var driver = target.gameObject.AddComponent<TrackedPoseDriver>();
            driver.positionInput = PoseInput("Position", path + "/" + position, "Vector3");
            driver.rotationInput = PoseInput("Rotation", path + "/" + rotation, "Quaternion");
            driver.trackingStateInput = PoseInput("Tracking State", path + "/trackingState", "Integer");
        }

        private static InputActionProperty PoseInput(string name, string binding, string controlType)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding,
                expectedControlType: controlType));
        }

        private static void CreateHand(Transform parent, string side, int mirror, Material color)
        {
            var controller = Child(side + " Controller", parent, Vector3.zero);
            string binding = "<XRController>{" + side + "Hand}";
            PoseDriver(controller, binding, "devicePosition", "deviceRotation");
            var model = Child(side + " Hand", controller, Vector3.forward * 0.025f);
            const float palmDepth = 0.085f;
            Primitive("Palm", PrimitiveType.Cube, model, new Vector3(0f, 0f, 0.018f),
                new Vector3(0.074f, 0.031f, palmDepth), color, false);

            var thumb = Child("Thumb", model, new Vector3(-mirror * 0.037f, -0.004f, 0.016f));
            thumb.localRotation = Quaternion.Euler(0f, -mirror * 40f, 0f);
            AddPhalanx(thumb, 0.031f, 0.016f, color);
            var thumbTip = Child("Tip", thumb, Vector3.forward * 0.031f);
            AddPhalanx(thumbTip, 0.021f, 0.014f, color);

            string[] fingers = { "Index", "Middle", "Ring", "Little" };
            float[] lengths = { 0.068f, 0.075f, 0.066f, 0.051f };
            for (int i = 0; i < fingers.Length; i++)
            {
                var finger = Child(fingers[i], model, new Vector3(mirror * (i - 1.5f) * 0.018f, 0f, 0.057f));
                float baseLength = lengths[i] * 0.43f;
                float middleLength = lengths[i] * 0.32f;
                AddPhalanx(finger, baseLength, 0.015f, color);
                var middle = Child("Middle Joint", finger, Vector3.forward * baseLength);
                AddPhalanx(middle, middleLength, 0.014f, color);
                var tip = Child("Tip", middle, Vector3.forward * middleLength);
                AddPhalanx(tip, lengths[i] - baseLength - middleLength, 0.012f, color);
            }

            var animator = model.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = HandAnimator(side);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            controller.gameObject.AddComponent<HandPresence>().Configure(animator, binding);
            model.gameObject.SetActive(false);
        }

        private static void AddPhalanx(Transform parent, float length, float width, Material color)
        {
            Primitive("Segment", PrimitiveType.Capsule, parent, Vector3.forward * (length * 0.5f),
                new Vector3(width, (length + 0.003f) * 0.5f, width), color, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static AnimatorController HandAnimator(string side)
        {
            string path = Generated + "/" + side + " Hand.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null)
                return controller;

            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Grip", AnimatorControllerParameterType.Float);
            controller.AddParameter("Trigger", AnimatorControllerParameterType.Float);
            AddBlendLayer(controller, side, "Grip", 0, new[] { "Middle", "Ring", "Little" });
            controller.AddLayer("Trigger");
            AddBlendLayer(controller, side, "Trigger", 1, new[] { "Index", "Thumb" });
            var layers = controller.layers;
            layers[1].defaultWeight = 1f;
            controller.layers = layers;
            return controller;
        }

        private static void AddBlendLayer(AnimatorController controller, string side, string parameter,
            int layer, string[] fingers)
        {
            var state = controller.CreateBlendTreeInController(parameter, out BlendTree tree, layer);
            state.writeDefaultValues = false;
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = parameter;
            tree.useAutomaticThresholds = false;
            tree.AddChild(PoseClip(side, parameter, fingers, false), 0f);
            tree.AddChild(PoseClip(side, parameter, fingers, true), 1f);
            controller.layers[layer].stateMachine.defaultState = state;
        }

        private static AnimationClip PoseClip(string side, string parameter, string[] fingers, bool curled)
        {
            string name = side + " " + parameter + (curled ? " Closed" : " Open");
            string path = Generated + "/" + name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null)
                return existing;

            var clip = new AnimationClip { name = name };
            foreach (string finger in fingers)
            {
                if (finger == "Thumb")
                {
                    float spread = side == "Left" ? 40f : -40f;
                    SetRotation(clip, finger, Quaternion.Euler(curled ? 28f : 0f, spread, 0f));
                    SetRotation(clip, finger + "/Tip", Quaternion.Euler(curled ? 34f : 0f, 0f, 0f));
                    continue;
                }

                SetRotation(clip, finger, Quaternion.Euler(curled ? 63f : 0f, 0f, 0f));
                SetRotation(clip, finger + "/Middle Joint", Quaternion.Euler(curled ? 74f : 0f, 0f, 0f));
                SetRotation(clip, finger + "/Middle Joint/Tip", Quaternion.Euler(curled ? 53f : 0f, 0f, 0f));
            }
            clip.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void SetRotation(AnimationClip clip, string path, Quaternion rotation)
        {
            for (int axis = 0; axis < 4; axis++)
            {
                string property = "m_LocalRotation." + "xyzw"[axis];
                clip.SetCurve(path, typeof(Transform), property, AnimationCurve.Constant(0f, 1f, rotation[axis]));
            }
        }

        private static Material Material(string name, Color color)
        {
            string path = Generated + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var material = new Material(Shader.Find("Standard")) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Child(string name, Transform parent, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool collider = true)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }
    }
}
