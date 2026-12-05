using System.Collections.Generic;
using System.Linq;
using ProjectNexus.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Builds the cinematic demo scene from the manifest: an industrial corridor ending in a terminal room.
    /// A role without assets is left empty and reported, never replaced by primitive shapes.
    /// </summary>
    public static class DemoBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Demo/SCN_Demo_Corridor.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/Demo";
        private const string VolumePath = "Assets/_Project/Settings/VOL_Demo.asset";

        private const float CorridorScale = 1.3f;
        private const float SegmentLength = 3.9f;
        private const int Segments = 5;
        private const float RoomStart = SegmentLength * Segments + 1.3f;
        private const float RoomHeight = 3.9f;

        // Height of the pack's floor surface above the bottom of a scaled corridor profile.
        private const float ProfileBottom = -0.74f;

        public static readonly Color ElectricBlue = new Color(0.12f, 0.52f, 1f);
        public static readonly Color Orange = new Color(1f, 0.46f, 0.1f);

        [MenuItem("Project Nexus/Demo/Build Scene")]
        public static void Build() => Build(DemoManifest.Default, ScenePath);

        /// <summary>Writes the scene and returns the roles that had to be left empty.</summary>
        public static List<string> Build(IReadOnlyDictionary<string, string[]> slots, string scenePath)
        {
            var missing = DemoManifest.MissingSlots(slots);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetUtil.EnsureFolder(Prefabs);

            if (!missing.Contains("Corridor"))
            {
                Corridor(slots);
                Room(slots);
            }

            if (!missing.Contains("Props"))
                Props(slots);
            if (!missing.Contains("Robot"))
                Robots(slots);

            var view = Camera();
            if (!missing.Contains("Hands"))
                ViewModel(slots, view);

            Lighting();
            if (!missing.Contains("Materials"))
                DemoEffects.Surfaces();
            if (!missing.Contains("Smoke"))
                DemoEffects.Smoke();
            if (!missing.Contains("Sparks"))
                DemoEffects.Sparks();

            AssetUtil.EnsureFolder(System.IO.Path.GetDirectoryName(scenePath)?.Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log(missing.Count == 0
                ? $"[PROJECT NEXUS] Demo scene built: {scenePath}."
                : $"[PROJECT NEXUS] Demo scene built with MISSING roles: {string.Join(", ", missing)}.");
            return missing;
        }

        private static void Corridor(IReadOnlyDictionary<string, string[]> slots)
        {
            var root = new GameObject("Corridor").transform;
            var segment = Asset(slots, "Corridor", "/Profile1.prefab");
            for (var i = 0; segment != null && i < Segments; i++)
                Profile(segment, root, i * SegmentLength);

            var door = Asset(slots, "Corridor", "/ProfileDoor.prefab");
            if (door == null)
                return;

            Profile(door, root, -1.365f);
            var passage = Profile(door, root, SegmentLength * Segments);
            // The room entrance is the same frame with its door leaves open.
            foreach (var renderer in passage.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterials.Any(m => m != null && (m.name == "Door" || m.name == "DoorGlass")))
                    renderer.enabled = false;
            }
        }

        private static GameObject Profile(GameObject prefab, Transform parent, float z)
        {
            var instance = Spawn(prefab, parent);
            instance.transform.localScale *= CorridorScale;
            var bounds = Bounds(instance);
            instance.transform.position += new Vector3(-bounds.center.x, ProfileBottom - bounds.min.y, z - bounds.min.z);
            return instance;
        }

        private static void Room(IReadOnlyDictionary<string, string[]> slots)
        {
            var root = new GameObject("TerminalRoom").transform;
            var grate = Asset(slots, "Corridor", "/Floor2.prefab");
            var panel = Asset(slots, "Corridor", "/Wall12.prefab");
            var wall = Asset(slots, "Corridor", "/Wall_Simple_01.prefab");
            var roof = Asset(slots, "Corridor", "/Roof_02.prefab");
            var stretch = new Vector3(1f, RoomHeight / 3f, 1f);

            // Worn grating from the corridor pack: 4 x 6 plates cover the 9 x 9 m floor.
            for (var x = 0; grate != null && x < 4; x++)
            {
                for (var z = 0; z < 6; z++)
                    Place(grate, root, new Vector3(-4.5f + x * 2.25f, -0.12f, RoomStart + z * 1.5f), Quaternion.identity,
                        new Vector3(2.25f / 1.92f, 1f, 1f));
            }

            for (var x = 0; x < 3; x++)
            {
                var left = -4.5f + x * 3f;
                for (var z = 0; roof != null && z < 3; z++)
                    Place(roof, root, new Vector3(left, RoomHeight, RoomStart + z * 3f), Quaternion.Euler(0f, 0f, 180f), Vector3.one);

                if (wall == null)
                    continue;

                Place(wall, root, new Vector3(left, 0f, RoomStart + 9f), Quaternion.Euler(0f, 90f, 0f), stretch);
                // The corridor frame fills the middle of the entrance wall.
                if (x != 1)
                    Place(wall, root, new Vector3(left, 0f, RoomStart - 0.25f), Quaternion.Euler(0f, 270f, 0f), stretch);
            }

            for (var z = 0; wall != null && z < 3; z++)
            {
                Place(wall, root, new Vector3(-4.75f, 0f, RoomStart + z * 3f), Quaternion.Euler(0f, 180f, 0f), stretch);
                Place(wall, root, new Vector3(4.5f, 0f, RoomStart + z * 3f), Quaternion.identity, stretch);
            }

            // Worn metal panels dress the lower walls; the clean kit walls stay visible above them.
            var low = new Vector3(1f, 1.2f, 1f);
            for (var i = 0; panel != null && i < 3; i++)
            {
                Place(panel, root, new Vector3(-4.5f, 0f, RoomStart + i * 3f), Quaternion.identity, low);
                Place(panel, root, new Vector3(4.38f, 0f, RoomStart + i * 3f), Quaternion.Euler(0f, 180f, 0f), low);
                Place(panel, root, new Vector3(-4.5f + i * 3f, 0f, RoomStart + 8.88f), Quaternion.Euler(0f, 90f, 0f), low);
            }

            Weather();
        }

        // The kit ships as a clean white showroom: darker, rougher walls and blue strips bring it to the corridor's mood.
        private static void Weather()
        {
            Tune("Diffuse_01", material =>
            {
                material.SetColor("_BaseColor", new Color(0.2f, 0.22f, 0.25f));
                material.SetFloat("_SmoothnessRemapMax", 0.45f);
            });
            foreach (var neon in new[] { "Neon_01", "Neon_02", "Neon_03" })
            {
                Tune(neon, material =>
                {
                    // The kit authors emission as LDR colour times a physical intensity; both are replaced.
                    material.SetFloat("_UseEmissiveIntensity", 0f);
                    material.SetTexture("_EmissiveColorMap", null);
                    material.SetTexture("_BaseColorMap", null);
                    material.SetColor("_BaseColor", new Color(0.02f, 0.05f, 0.09f));
                    material.SetColor("_EmissiveColor", new Color(0.1f, 0.55f, 1.4f));
                    material.SetFloat("_EmissiveExposureWeight", 0f);
                });
            }
        }

        private static void Tune(string name, System.Action<Material> change)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/ThirdParty/ModularKit/Meshes/Materials/{name}.mat");
            if (material == null)
                return;

            change(material);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
        }

        private static void Props(IReadOnlyDictionary<string, string[]> slots)
        {
            var root = new GameObject("Props").transform;
            var crate = Asset(slots, "Props", "/Box1.prefab");
            var case_ = Asset(slots, "Props", "/Box3.prefab");
            var fan = Asset(slots, "Props", "/Fan_01.prefab");

            if (crate != null)
            {
                Stand(crate, root, new Vector3(-1.05f, 0f, 7.2f), 82f, 0.9f);
                Stand(crate, root, new Vector3(-3.4f, 0f, RoomStart + 2.2f), 24f, 1.4f);
                Stand(crate, root, new Vector3(3.2f, 0f, RoomStart + 6.8f), -38f, 1.4f);
            }

            if (case_ != null)
            {
                Stand(case_, root, new Vector3(1.1f, 0f, 13.4f), -74f, 0.9f);
                Stand(case_, root, new Vector3(-2.6f, 0f, RoomStart + 3.4f), 56f, 1.3f);
                Stand(case_, root, new Vector3(2.9f, 0f, RoomStart + 2f), 11f, 1.3f);
            }

            if (fan == null)
                return;

            var instance = Spawn(fan, root);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(instance);
            instance.transform.position = new Vector3(0f, RoomHeight - 0.02f, RoomStart + 4.5f);
            instance.transform.localScale *= 1.5f;
            AssetUtil.Set(instance.AddComponent<AmbientMotion>(), "_degreesPerSecond", new Vector3(0f, 140f, 0f));
        }

        private static void Robots(IReadOnlyDictionary<string, string[]> slots)
        {
            var root = new GameObject("Robots").transform;
            var mech = Asset(slots, "Robot", "/P_ISO_Mech.prefab");
            if (mech != null)
            {
                Stand(mech, root, new Vector3(0.7f, 0f, RoomStart + 4.6f), 192f, 2.5f, model => Animate(model, "AC_DemoMech",
                    "Assets/ThirdParty/MechRobot/Animations/Mech/A_ISO_Mech_Idle_01.fbx", "Idle"));
                Glow(root, "MechEyes", new Vector3(0.7f, 1.9f, RoomStart + 3.4f), Orange, 2500f, 3f);
            }

            var sentry = Asset(slots, "Robot", "/SentryRobot.prefab");
            if (sentry != null)
            {
                // A second, smaller unit waits down the corridor.
                Stand(sentry, root, new Vector3(-0.55f, 0f, 15.6f), 172f, 1.15f, model => Animate(model, "AC_DemoSentry",
                    "Assets/ThirdParty/SentryRobot/Art/Meshes/SentryRobot.fbx", "SentryRobot"));
                Glow(root, "SentryEyes", new Vector3(-0.55f, 1.2f, 14.6f), ElectricBlue, 3500f, 2.5f);
            }
        }

        private static Camera Camera()
        {
            var cameraObject = new GameObject("DemoCamera", typeof(UnityEngine.Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            camera.fieldOfView = 62f;
            camera.cullingMask = ~(1 << GameplayBuilder.ViewModelLayer);
            GameplayBuilder.SolidBackground(camera);
            cameraObject.GetComponent<HDAdditionalCameraData>().antialiasing =
                HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;

            // The four first viewpoints are also the fixed capture points.
            var positions = new[]
            {
                new Vector3(0.25f, 1.65f, 0.9f), new Vector3(-0.45f, 1.55f, 9.5f), new Vector3(0f, 1.7f, RoomStart - 0.2f),
                new Vector3(-2.2f, 1.6f, RoomStart + 1.4f), new Vector3(2.6f, 1.9f, RoomStart + 1.8f),
            };
            var targets = new[]
            {
                new Vector3(0f, 1.45f, 12f), new Vector3(0.3f, 1.35f, 19.5f), new Vector3(0.4f, 1.4f, RoomStart + 5f),
                new Vector3(0.7f, 1.3f, RoomStart + 4.8f), new Vector3(-1.4f, 1.1f, RoomStart + 6f),
            };
            var path = cameraObject.AddComponent<CameraPath>();
            AssetUtil.Set(path, "_positions", positions);
            AssetUtil.Set(path, "_targets", targets);
            cameraObject.transform.SetPositionAndRotation(positions[0], Quaternion.LookRotation(targets[0] - positions[0]));
            return camera;
        }

        private static void ViewModel(IReadOnlyDictionary<string, string[]> slots, Camera camera)
        {
            var rig = Asset(slots, "Hands", "/FPS_Character.fbx");
            if (rig == null)
                return;

            var viewObject = new GameObject("ViewModelCamera", typeof(UnityEngine.Camera));
            viewObject.transform.SetParent(camera.transform, false);
            var view = viewObject.GetComponent<UnityEngine.Camera>();
            view.cullingMask = 1 << GameplayBuilder.ViewModelLayer;
            view.nearClipPlane = 0.02f;
            view.farClipPlane = 10f;
            view.enabled = false;
            var volume = camera.gameObject.AddComponent<CustomPassVolume>();
            volume.isGlobal = true;
            volume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
            var pass = (ViewModelPass)volume.AddPassOfType(typeof(ViewModelPass));
            pass.layer = 1 << GameplayBuilder.ViewModelLayer;
            pass.view = view;

            // Soft fill that travels with the camera, so gloves and receiver stay readable in dark corners.
            var fill = LightingUtil.Point("ViewModelFill", Vector3.zero, new Color(0.95f, 0.93f, 0.9f), 420f, 1.3f);
            fill.transform.SetParent(camera.transform, false);
            fill.transform.localPosition = new Vector3(-0.25f, 0.15f, 0.15f);

            var key = LightingUtil.Point("ViewModelKey", Vector3.zero, new Color(1f, 0.72f, 0.48f), 180f, 1.3f);
            key.transform.SetParent(camera.transform, false);
            key.transform.localPosition = new Vector3(0.6f, 0.2f, 0.45f);

            var instance = Spawn(rig, viewObject.transform);
            instance.transform.SetLocalPositionAndRotation(new Vector3(0.12f, -1.565f, 0.2f), Quaternion.identity);
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = GameplayBuilder.ViewModelLayer;
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterials.All(m => m != null && m.name == "Sword_Material"))
                    renderer.gameObject.SetActive(false);
            }

            Retexture(instance, AssetDatabase.GetAssetPath(rig));
            Animate(instance, "AC_DemoHands", AssetDatabase.GetAssetPath(rig), "Character_Idle");
            var rifle = Asset(slots, "Weapon", "/AR_SCARL.3.prefab");
            if (rifle != null)
                Rearm(instance, rifle, viewObject.transform);
            // The sword arm has nothing to hold once the sword is gone and the rifle sits in the right hand.
            var freeArm = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "LeftShoulder");
            if (freeArm != null)
                freeArm.gameObject.AddComponent<CollapsedBone>().Apply();
            PrefabUtility.SaveAsPrefabAssetAndConnect(instance, $"{Prefabs}/PF_DemoViewModel.prefab", InteractionMode.AutomatedAction);
        }

        // The model file carries blank embedded materials; the textured ones sit in the folder next to it.
        private static void Retexture(GameObject instance, string modelPath)
        {
            var folder = $"{System.IO.Path.GetDirectoryName(modelPath)?.Replace((char)92, '/')}/Materials";
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m == null ? m : AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{m.name}.mat") ?? m)
                    .ToArray();
                foreach (var material in renderer.sharedMaterials)
                    Matte(material, 0.35f);
            }
        }

        // The hand pack's low-detail gun is hidden and the realistic rifle takes its place, riding the same bone.
        private static void Rearm(GameObject hands, GameObject rifle, Transform view)
        {
            var packGun = hands.GetComponentsInChildren<Renderer>()
                .Where(r => r.sharedMaterials.All(m => m != null && m.name == "Gun_Material"))
                .ToArray();
            if (packGun.Length == 0)
                return;

            var bounds = Posed(packGun[0]);
            foreach (var renderer in packGun)
                bounds.Encapsulate(Posed(renderer));
            var anchor = packGun[0] is SkinnedMeshRenderer skin ? Dominant(skin) : packGun[0].transform.parent;

            var weapon = Spawn(rifle, view);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(weapon);
            foreach (var child in weapon.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = GameplayBuilder.ViewModelLayer;
            weapon.transform.rotation = view.rotation * Quaternion.Euler(0f, -7f, 0f);
            weapon.transform.position += bounds.center - Bounds(weapon).center;
            weapon.transform.SetParent(anchor, true);
            foreach (var renderer in packGun)
                renderer.enabled = false;
        }

        private static Bounds Posed(Renderer renderer)
        {
            if (!(renderer is SkinnedMeshRenderer skin))
                return renderer.bounds;

            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var vertices = mesh.vertices;
            var bounds = new Bounds(skin.transform.TransformPoint(vertices[0]), Vector3.zero);
            foreach (var vertex in vertices)
                bounds.Encapsulate(skin.transform.TransformPoint(vertex));
            Object.DestroyImmediate(mesh);
            return bounds;
        }

        private static Transform Dominant(SkinnedMeshRenderer skin) => skin.sharedMesh.boneWeights
            .GroupBy(w => w.boneIndex0)
            .OrderByDescending(g => g.Count())
            .Select(g => skin.bones[g.Key])
            .First();

        // The converted specular materials come out lacquered; gloves and sleeves are matte.
        private static void Matte(Material material, float smoothness)
        {
            if (material == null || material.name != "Hands_Material")
                return;

            material.SetFloat("_SmoothnessRemapMax", smoothness);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
        }

        private static void Lighting()
        {
            var profile = LightingUtil.Volume(VolumePath);
            foreach (var component in profile.components.ToArray())
            {
                profile.components.Remove(component);
                Object.DestroyImmediate(component, true);
            }

            var exposure = LightingUtil.Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(LightingUtil.Exposure);
            var environment = LightingUtil.Add<VisualEnvironment>(profile);
            environment.skyType.Override((int)SkyType.Gradient);
            var sky = LightingUtil.Add<GradientSky>(profile);
            sky.top.Override(new Color(0.07f, 0.11f, 0.18f));
            sky.middle.Override(new Color(0.06f, 0.08f, 0.12f));
            sky.bottom.Override(new Color(0.04f, 0.04f, 0.05f));
            sky.skyIntensityMode.Override(SkyIntensityMode.Exposure);
            sky.exposure.Override(LightingUtil.Exposure);
            var fog = LightingUtil.Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.meanFreePath.Override(22f);
            fog.baseHeight.Override(0f);
            fog.maximumHeight.Override(8f);
            fog.albedo.Override(new Color(0.55f, 0.68f, 0.85f));
            fog.depthExtent.Override(40f);
            var occlusion = LightingUtil.Add<ScreenSpaceAmbientOcclusion>(profile);
            occlusion.intensity.Override(1.6f);
            occlusion.radius.Override(1.2f);
            LightingUtil.Add<ScreenSpaceReflection>(profile).enabled.Override(true);
            LightingUtil.Add<ContactShadows>(profile).enable.Override(true);
            LightingUtil.Add<HDShadowSettings>(profile).maxShadowDistance.Override(40f);
            var bloom = LightingUtil.Add<Bloom>(profile);
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.68f);
            LightingUtil.Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var color = LightingUtil.Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.1f);
            color.contrast.Override(18f);
            color.saturation.Override(6f);
            var split = LightingUtil.Add<SplitToning>(profile);
            split.shadows.Override(new Color(0.38f, 0.49f, 0.62f));
            split.highlights.Override(new Color(0.62f, 0.52f, 0.42f));
            var vignette = LightingUtil.Add<Vignette>(profile);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);
            LightingUtil.Add<FilmGrain>(profile).intensity.Override(0.15f);
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var lights = new GameObject("Lights").transform;
            for (var i = 0; i < Segments; i++)
            {
                var z = (i + 0.5f) * SegmentLength;
                // Alternating key colours give the blue and orange contrast along the corridor.
                var warm = i % 2 == 1;
                Ceiling(lights, $"Corridor_{i}", new Vector3(0f, 2.75f, z), warm ? Orange : ElectricBlue, warm ? 52000f : 70000f, 8f);
                Glow(lights, $"Floor_{i}", new Vector3(i % 2 == 0 ? 1.15f : -1.15f, 0.3f, z + 1.4f),
                    warm ? ElectricBlue : Orange, 5500f, 3f);
                Glow(lights, $"Fill_{i}", new Vector3(0f, 2.75f, z + 0.9f), new Color(0.62f, 0.72f, 0.86f), 5000f, 4.5f);
            }

            Ceiling(lights, "Room_Key", new Vector3(0.2f, 3.5f, RoomStart + 3f), new Color(0.75f, 0.86f, 1f), 130000f, 10f);
            Ceiling(lights, "Room_Rim", new Vector3(-1.6f, 3.6f, RoomStart + 6.8f), ElectricBlue, 90000f, 8f);
            Ceiling(lights, "Room_Warm", new Vector3(2.4f, 3.6f, RoomStart + 5.6f), Orange, 70000f, 8f);
            Glow(lights, "Room_Blue", new Vector3(-3.8f, 1.8f, RoomStart + 7.6f), ElectricBlue, 48000f, 9f);
            Glow(lights, "Room_Orange", new Vector3(3.8f, 1.2f, RoomStart + 7.8f), Orange, 44000f, 9f);
            // Kept behind the start so it never blows out the hands and weapon.
            Glow(lights, "Entrance", new Vector3(0.9f, 2.7f, -0.9f), ElectricBlue, 6000f, 5f);

            Probe("Probe_Corridor", new Vector3(0f, 1.5f, SegmentLength * Segments * 0.5f), new Vector3(3.6f, 3.4f, SegmentLength * Segments));
            Probe("Probe_Room", new Vector3(0f, 1.9f, RoomStart + 4.5f), new Vector3(9.4f, 4.2f, 9.6f));

            var haze = new GameObject("RoomHaze").AddComponent<LocalVolumetricFog>();
            haze.transform.position = new Vector3(0f, 0.7f, RoomStart + 4.5f);
            haze.parameters.size = new Vector3(9f, 1.4f, 9f);
            haze.parameters.meanFreePath = 11f;
            haze.parameters.albedo = new Color(0.6f, 0.72f, 0.9f);
        }

        private static void Ceiling(Transform parent, string name, Vector3 position, Color color, float lumen, float range)
        {
            var light = LightingUtil.Spot(name, position, Quaternion.Euler(90f, 0f, 0f), color, lumen, range, 130f);
            light.transform.SetParent(parent, true);
            light.shadows = LightShadows.Soft;
            var data = light.GetComponent<HDAdditionalLightData>();
            data.volumetricDimmer = 1.4f;
            data.useContactShadow.useOverride = true;
            data.useContactShadow.@override = true;
        }

        private static void Glow(Transform parent, string name, Vector3 position, Color color, float lumen, float range)
        {
            var light = LightingUtil.Point(name, position, color, lumen, range);
            light.transform.SetParent(parent, true);
        }

        private static void Probe(string name, Vector3 position, Vector3 size)
        {
            var probe = new GameObject(name).AddComponent<ReflectionProbe>();
            probe.transform.position = position;
            probe.size = size;
            probe.boxProjection = true;
            var data = probe.gameObject.AddComponent<HDAdditionalReflectionData>();
            data.mode = ProbeSettings.Mode.Realtime;
            data.realtimeMode = ProbeSettings.RealtimeMode.OnEnable;
            data.influenceVolume.shape = InfluenceShape.Box;
            data.influenceVolume.boxSize = size;
        }

        // A looping controller owned by the project: pack clips are not all marked as looping.
        private static void Animate(GameObject target, string name, string clipSource, string clipName)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(clipSource).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .FirstOrDefault(c => c.name == clipName || c.name.Contains(clipName));
            if (clip == null)
            {
                Debug.LogWarning($"[PROJECT NEXUS] Animation '{clipName}' not found in {clipSource}.");
                return;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{Prefabs}/{name}.controller");
            var machine = controller.layers[0].stateMachine;
            var state = machine.AddState("Loop");
            state.motion = clip;
            var loop = state.AddTransition(state);
            loop.hasExitTime = true;
            loop.exitTime = 1f;
            loop.duration = 0.05f;

            var animator = target.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = target.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            // Poses the saved scene, so editor previews and the first frame match the running animation.
            clip.SampleAnimation(animator.gameObject, 0f);
        }

        /// <summary>
        /// Places a model on the floor at a position, scaled to a height in metres. A holder carries the placement,
        /// because posing a clip with root curves overwrites the transform of the model itself.
        /// </summary>
        private static void Stand(GameObject prefab, Transform parent, Vector3 floorPoint, float yaw, float height,
            System.Action<GameObject> pose = null)
        {
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(parent, false);
            var instance = Spawn(prefab, holder);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(instance);
            pose?.Invoke(instance);
            holder.rotation = Quaternion.Euler(0f, yaw, 0f);
            holder.localScale = Vector3.one * (height / Bounds(instance).size.y);
            var bounds = Bounds(instance);
            holder.position += floorPoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        /// <summary>Places a module so that the minimum corner of its bounds lands on <paramref name="corner"/>.</summary>
        private static void Place(GameObject prefab, Transform parent, Vector3 corner, Quaternion rotation, Vector3 scale)
        {
            var instance = Spawn(prefab, parent);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale, scale);
            instance.transform.rotation = rotation * instance.transform.rotation;
            instance.transform.position += corner - Bounds(instance).min;
        }

        private static GameObject Spawn(GameObject prefab, Transform parent)
        {
            // Unpacked, so missing third-party scripts can be removed from the copy.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            instance.transform.position = Vector3.zero;
            instance.transform.SetParent(parent, false);
            return instance;
        }

        private static GameObject Asset(IReadOnlyDictionary<string, string[]> slots, string role, string suffix) => slots[role]
            .Where(path => path.EndsWith(suffix))
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .FirstOrDefault(asset => asset != null);

        private static Bounds Bounds(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(instance.transform.position, Vector3.one);
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }
}
