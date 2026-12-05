using System.Linq;
using ProjectNexus.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>Access to the free third-party art, shared by the game and the demo generators.</summary>
    internal static class PackArt
    {
        public const string Corridor = "Assets/ThirdParty/ModularSciFiCorridor/Prefabs/";
        public const string Kit = "Assets/ThirdParty/ModularKit/Prefabs/";
        public const string HandsModel = "Assets/ThirdParty/EasyFpsArt/Model_Animations_Textures/main character/FPS_Character.fbx";
        public const string Rifle = "Assets/ThirdParty/ScarRifle/Prefabs/WEAPON/AR/SCAR_L/AR_SCARL.3.prefab";
        public const string Mech = "Assets/ThirdParty/MechRobot/Prefabs/Mech/P_ISO_Mech.prefab";
        public const string MechAnimations = "Assets/ThirdParty/MechRobot/Animations/Mech/";
        public const string Sentry = "Assets/ThirdParty/SentryRobot/Prefabs/SentryRobot.prefab";
        public const string SentryModel = "Assets/ThirdParty/SentryRobot/Art/Meshes/SentryRobot.fbx";

        /// <summary>Folder for materials and controllers the project derives from the packs.</summary>
        public const string Derived = "Assets/_Project/Art/Skin";

        private static readonly string[] Required =
        {
            Corridor + "Wall12.prefab", Corridor + "Floor2.prefab", Corridor + "Box1.prefab", Corridor + "WallDoor.prefab",
            Kit + "Wall_Simple_01.prefab", Kit + "Floor_01.prefab", Kit + "Roof_02.prefab", Kit + "Fan_01.prefab",
            HandsModel, Rifle, Mech, Sentry,
        };

        /// <summary>The packs are not versioned: without them the generators keep the primitive look.</summary>
        public static bool Available => Required.All(path => AssetDatabase.LoadAssetAtPath<GameObject>(path) != null);

        public static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new System.InvalidOperationException($"Pack asset missing: {path}");

        public static GameObject Spawn(GameObject prefab, Transform parent)
        {
            // Unpacked, so missing third-party scripts can be removed from the copy.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            instance.transform.position = Vector3.zero;
            instance.transform.SetParent(parent, false);
            return instance;
        }

        /// <summary>A pack module used purely as scenery: no scripts, no colliders.</summary>
        public static GameObject Scenery(GameObject prefab, Transform parent)
        {
            var instance = Spawn(prefab, parent);
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
                child.gameObject.isStatic = true;
            }

            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            return instance;
        }

        /// <summary>Places a module so that the minimum corner of its bounds lands on <paramref name="corner"/>.</summary>
        public static GameObject Place(GameObject prefab, Transform parent, Vector3 corner, Quaternion rotation, Vector3 scale)
        {
            var instance = Scenery(prefab, parent);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale, scale);
            instance.transform.rotation = rotation * instance.transform.rotation;
            instance.transform.position += corner - Bounds(instance).min;
            return instance;
        }

        /// <summary>Stretches a module to fill a world-space box.</summary>
        public static void Fill(GameObject prefab, Transform parent, Bounds box)
        {
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(parent, false);
            var size = Bounds(Scenery(prefab, holder)).size;
            holder.localScale = new Vector3(box.size.x / size.x, box.size.y / size.y, box.size.z / size.z);
            holder.position += box.center - Bounds(holder.gameObject).center;
        }

        public static Bounds Bounds(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(instance.transform.position, Vector3.one);
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>World bounds of what is actually drawn, measured on the posed vertices of skinned meshes.</summary>
        public static Bounds Posed(Renderer renderer)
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

        /// <summary>A copy of a pack material under the project, so tinting never edits the pack.</summary>
        public static Material Variant(Material source, string name, System.Action<Material> change)
        {
            AssetUtil.EnsureFolder(Derived);
            var path = $"{Derived}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = source.shader;
                material.CopyPropertiesFromMaterial(source);
            }

            change(material);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // The kit ships as a clean white showroom: darker, rougher walls and blue strips bring it to the corridor's mood.
        public static void WeatherKit()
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

        public static AnimationClip Clip(string source, string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .FirstOrDefault(c => c.name == name || c.name.Contains(name));
            if (clip == null)
                Debug.LogWarning($"[PROJECT NEXUS] Animation '{name}' not found in {source}.");
            return clip;
        }

        /// <summary>A looping copy of a pack clip, owned by the project.</summary>
        public static AnimationClip Looping(AnimationClip source, string name)
        {
            if (source == null)
                return null;

            AssetUtil.EnsureFolder(Derived);
            var path = $"{Derived}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            EditorUtility.CopySerialized(source, clip);
            clip.name = name;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        public static AnimatorController Controller(string name)
        {
            AssetUtil.EnsureFolder(Derived);
            return AnimatorController.CreateAnimatorControllerAtPath($"{Derived}/{name}.controller");
        }

        /// <summary>
        /// The hand rig of the first-person view: textured, without its sword and free arm, idling, and holding the
        /// given rifle in place of the pack's own gun. A null rifle keeps the pack gun.
        /// </summary>
        public static GameObject Hands(Transform parent, AnimationClip idle, RuntimeAnimatorController controller,
            GameObject rifle, Transform view)
        {
            var instance = Spawn(Load(HandsModel), parent);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterials.All(m => m != null && m.name == "Sword_Material"))
                    renderer.gameObject.SetActive(false);
                if (renderer is SkinnedMeshRenderer skin)
                    skin.updateWhenOffscreen = true;
            }

            Retexture(instance);
            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            var placed = instance.transform.localPosition;
            if (idle != null)
                idle.SampleAnimation(animator.gameObject, 0f);
            instance.transform.localPosition = placed;

            if (rifle != null)
                Rearm(instance, rifle, view);

            // The sword arm has nothing to hold once the sword is gone and the gun sits in the right hand.
            var freeArm = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "LeftShoulder");
            if (freeArm != null)
                freeArm.gameObject.AddComponent<CollapsedBone>().Apply();

            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = GameplayBuilder.ViewModelLayer;
            return instance;
        }

        // The model file carries blank embedded materials; the textured ones sit in the folder next to it.
        private static void Retexture(GameObject instance)
        {
            var folder = $"{System.IO.Path.GetDirectoryName(HandsModel)?.Replace((char)92, '/')}/Materials";
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m == null ? m : AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{m.name}.mat") ?? m)
                    .ToArray();
                foreach (var material in renderer.sharedMaterials)
                    Matte(material, 0.35f);
            }
        }

        // The converted specular materials come out lacquered; gloves and sleeves are matte.
        private static void Matte(Material material, float smoothness)
        {
            if (material == null || material.name != "Hands_Material")
                return;

            material.SetFloat("_SmoothnessRemapMax", smoothness);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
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
            foreach (var child in weapon.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            foreach (var collider in weapon.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            foreach (var child in weapon.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = GameplayBuilder.ViewModelLayer;
            weapon.transform.rotation = view.rotation * Quaternion.Euler(0f, -7f, 0f);
            weapon.transform.position += bounds.center - Bounds(weapon).center;
            weapon.transform.SetParent(anchor, true);
            foreach (var renderer in packGun)
                renderer.enabled = false;
        }

        private static Transform Dominant(SkinnedMeshRenderer skin) => skin.sharedMesh.boneWeights
            .GroupBy(w => w.boneIndex0)
            .OrderByDescending(g => g.Count())
            .Select(g => skin.bones[g.Key])
            .First();
    }
}
