using System.Linq;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Player;
using ProjectNexus.Waves;
using ProjectNexus.Weapons;
using ProjectNexus.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using M = ProjectNexus.EditorTools.MaterialLibrary;

namespace ProjectNexus.EditorTools
{
    /// <summary>Places the player, services, wave director, pickups and UI into the generated arena.</summary>
    public static class GameplayBuilder
    {
        public const int ViewModelLayer = 12;
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/PF_Player.prefab";
        private const string VolumePath = "Assets/_Project/Settings/VOL_ArenaHD.asset";
        private const string CinematicVolumePath = "Assets/_Project/Settings/VOL_ArenaNexus.asset";

        public static void Build(Transform[] gates, SoundLibrary library, GameContent content)
        {
            var services = new GameObject("Services");
            var audio = new GameObject("Audio").AddComponent<AudioService>();
            audio.transform.SetParent(services.transform);
            AssetUtil.Set(audio, "_library", library);
            AssetUtil.Set(audio, "_music", SoundId.MusicCombat);
            AssetUtil.Set(audio, "_playAmbience", true);

            var effects = new GameObject("Effects").AddComponent<EffectsService>();
            effects.transform.SetParent(services.transform);
            AssetUtil.Set(effects, "_tracerMaterial", PrefabBuilder.Additive("MAT_Tracer", new Color(1.6f, 1.6f, 1.6f, 1f)));
            AssetUtil.Set(effects, "_particleMaterial", PrefabBuilder.Additive("MAT_Spark", new Color(2f, 2f, 2f, 1f)));
            AssetUtil.Set(effects, "_ringMaterial", PrefabBuilder.Additive("MAT_Ring", new Color(2f, 2f, 2f, 1f)));

            var projectiles = new GameObject("Projectiles").AddComponent<ProjectileSystem>();
            projectiles.transform.SetParent(services.transform);
            AssetUtil.Set(projectiles, "_prefab", PrefabBuilder.BuildProjectile());
            AssetUtil.Set(projectiles, "_effects", effects);

            var factory = new GameObject("Enemies").AddComponent<EnemyFactory>();
            factory.transform.SetParent(services.transform);

            var spawnGates = gates.Select(BuildGate).ToArray();
            var director = new GameObject("WaveDirector").AddComponent<WaveDirector>();
            director.transform.SetParent(services.transform);
            AssetUtil.Set(director, "_waves", content.WaveSet);
            AssetUtil.Set(director, "_factory", factory);
            AssetUtil.Set(director, "_gates", spawnGates);
            AssetUtil.Set(director, "_audio", audio);

            var player = BuildPlayer(content);
            var controller = player.GetComponent<PlayerController>();
            var health = player.GetComponent<PlayerHealth>();
            var weapons = player.GetComponent<WeaponController>();
            AssetUtil.Set(controller, "_audio", audio);
            AssetUtil.Set(health, "_audio", audio);
            AssetUtil.Set(weapons, "_audio", audio);
            AssetUtil.Set(weapons, "_effects", effects);

            var pickups = new[]
            {
                BuildPickup("Health_N", content.HealthPickup, new Vector3(0f, 0f, 24f), health, weapons, audio),
                BuildPickup("Health_W", content.HealthPickup, new Vector3(-24f, 0f, 2f), health, weapons, audio),
                BuildPickup("Ammo_C", content.AmmoPickup, new Vector3(-9f, 0f, -3f), health, weapons, audio),
                BuildPickup("Ammo_E", content.AmmoPickup, new Vector3(26f, 1.2f, 0f), health, weapons, audio),
            };

            var anchors = new[]
            {
                new Vector3(0f, 2f, 26f), new Vector3(-26f, 2f, 0f), new Vector3(23f, 3.2f, 3f), new Vector3(9f, 2f, -24f),
            };
            var anchorRoot = new GameObject("ShieldNodeAnchors").transform;
            var anchorTransforms = anchors.Select((position, i) =>
            {
                var node = Shapes.Node(anchorRoot, $"Anchor_{i}", Vector3.zero);
                node.position = position;
                return node;
            }).ToArray();

            var run = new GameObject("RunController").AddComponent<RunController>();
            AssetUtil.Set(run, "_player", controller);
            AssetUtil.Set(run, "_playerHealth", health);
            AssetUtil.Set(run, "_weapons", weapons);
            AssetUtil.Set(run, "_playerAim", player.transform.Find("Aim"));
            AssetUtil.Set(run, "_waves", director);
            AssetUtil.Set(run, "_factory", factory);
            AssetUtil.Set(run, "_projectiles", projectiles);
            AssetUtil.Set(run, "_effects", effects);
            AssetUtil.Set(run, "_audio", audio);
            AssetUtil.Set(run, "_pickups", pickups);
            AssetUtil.Set(run, "_shieldNodeAnchors", anchorTransforms);
            AssetUtil.Set(run, "_upgrades", content.Upgrades);

            BuildPostProcessing();
            UiBuilder.Gameplay(run, audio);
        }

        private static SpawnGate BuildGate(Transform gate)
        {
            var light = LightingUtil.Point("Warning", Vector3.zero, M.Red, 360000f, 14f);
            light.transform.SetParent(gate, false);
            light.transform.localPosition = new Vector3(0f, 3f, 0f);
            light.enabled = false;
            var component = gate.gameObject.AddComponent<SpawnGate>();
            AssetUtil.Set(component, "_warning", light);
            return component;
        }

        private static Pickup BuildPickup(string name, PickupDefinition definition, Vector3 position,
            PlayerHealth health, WeaponController weapons, AudioService audio)
        {
            var root = new GameObject($"Pickup_{name}");
            root.transform.position = position;
            var isHealth = definition.kind == PickupKind.Health;
            var glow = isHealth ? M.GlowCyan : M.GlowAmber;
            var pad = PackArt.Available ? M.Lit("MAT_PickupPad", new Color(0.05f, 0.07f, 0.09f), 0.8f, 0.6f) : M.Trim;
            Shapes.Part(root.transform, "Pad", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(1.4f, 0.03f, 1.4f), pad);
            var model = Shapes.Node(root.transform, "Model", new Vector3(0f, 0.9f, 0f));
            if (isHealth)
            {
                // A cross for health and a box of rounds for ammo: readable without relying on colour.
                Shapes.Part(model, "H", PrimitiveType.Cube, Vector3.zero, new Vector3(0.6f, 0.2f, 0.2f), glow);
                Shapes.Part(model, "V", PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 0.6f, 0.2f), glow);
            }
            else
            {
                if (PackArt.Available)
                    PackArt.Fill(PackArt.Load(PackArt.Corridor + "Box1.prefab"), model,
                        new Bounds(model.position, new Vector3(0.6f, 0.34f, 0.45f)));
                else
                    Shapes.Part(model, "Crate", PrimitiveType.Cube, Vector3.zero, new Vector3(0.55f, 0.3f, 0.35f), M.Cover);
                for (var i = -1; i <= 1; i++)
                    Shapes.Part(model, "Round", PrimitiveType.Capsule, new Vector3(i * 0.16f, 0.28f, 0f), new Vector3(0.1f, 0.14f, 0.1f), glow);
            }

            var pickup = root.AddComponent<Pickup>();
            AssetUtil.Set(pickup, "_definition", definition);
            AssetUtil.Set(pickup, "_model", model);
            AssetUtil.Set(pickup, "_health", health);
            AssetUtil.Set(pickup, "_weapons", weapons);
            AssetUtil.Set(pickup, "_audio", audio);
            return pickup;
        }

        private static GameObject BuildPlayer(GameContent content)
        {
            var root = new GameObject("PF_Player") { layer = GameLayers.Player, tag = "Player" };
            var body = root.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.4f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 50f;
            body.skinWidth = 0.04f;

            Shapes.Node(root.transform, "Aim", new Vector3(0f, 1.25f, 0f), GameLayers.Player);

            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 58.7f;
            camera.cullingMask = ~(1 << ViewModelLayer);
            SolidBackground(camera);

            // Supplies the weapon's projection; ViewModelPass draws it over the scene so it never clips into walls.
            var viewObject = new GameObject("ViewModelCamera", typeof(Camera));
            viewObject.transform.SetParent(cameraObject.transform, false);
            var viewCamera = viewObject.GetComponent<Camera>();
            viewCamera.cullingMask = 1 << ViewModelLayer;
            viewCamera.nearClipPlane = 0.02f;
            viewCamera.farClipPlane = 10f;
            viewCamera.fieldOfView = 55f;
            viewCamera.enabled = false;
            var passVolume = cameraObject.AddComponent<CustomPassVolume>();
            passVolume.isGlobal = true;
            passVolume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
            var pass = (ViewModelPass)passVolume.AddPassOfType(typeof(ViewModelPass));
            pass.layer = 1 << ViewModelLayer;
            pass.view = viewCamera;

            var views = PackArt.Available
                ? SkinnedViews(cameraObject.transform, viewObject.transform)
                : new[] { BuildRifle(viewObject.transform), BuildShotgun(viewObject.transform), BuildEnergyRifle(viewObject.transform) };

            var input = root.AddComponent<PlayerInputReader>();
            var controller = root.AddComponent<PlayerController>();
            AssetUtil.Set(controller, "_definition", content.Player);
            AssetUtil.Set(controller, "_camera", camera);
            AssetUtil.Set(controller, "_inputReader", input);
            var health = root.AddComponent<PlayerHealth>();
            AssetUtil.Set(health, "_definition", content.Player);
            var weapons = root.AddComponent<WeaponController>();
            AssetUtil.Set(weapons, "_player", controller);
            AssetUtil.Set(weapons, "_loadout", content.Weapons);
            AssetUtil.Set(weapons, "_views", views);

            var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root, PlayerPrefabPath, InteractionMode.AutomatedAction);
            if (prefab == null)
                throw new System.InvalidOperationException("Player prefab could not be saved.");
            root.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -28f), Quaternion.identity);
            return root;
        }

        private static WeaponView[] SkinnedViews(Transform camera, Transform viewCamera)
        {
            WeaponSkin.Lights(camera);
            return new[]
            {
                WeaponSkin.Build(viewCamera, "View_AssaultRifle", WeaponSkin.Gun.Assault, new Color(3f, 1.9f, 0.8f), 0.05f, 3f),
                WeaponSkin.Build(viewCamera, "View_Shotgun", WeaponSkin.Gun.Shotgun, new Color(3.2f, 1.6f, 0.5f), 0.12f, 9f),
                WeaponSkin.Build(viewCamera, "View_EnergyRifle", WeaponSkin.Gun.Energy, new Color(1.8f, 0.8f, 3.4f), 0.08f, 6f),
            };
        }

        private static WeaponView BuildRifle(Transform parent)
        {
            var view = View(parent, "View_AssaultRifle", new Vector3(0.24f, -0.24f, 0.5f), out var model);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.13f, 0.46f), M.Weapon);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.34f), new Vector3(0.055f, 0.055f, 0.28f), M.Trim);
            Part(model, PrimitiveType.Cube, new Vector3(0f, -0.13f, 0.06f), new Vector3(0.06f, 0.17f, 0.09f), M.Trim, new Vector3(12f, 0f, 0f));
            Part(model, PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.16f), new Vector3(0.06f, 0.13f, 0.07f), M.Trim, new Vector3(-18f, 0f, 0f));
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0.095f, -0.02f), new Vector3(0.04f, 0.045f, 0.2f), M.Trim);
            Part(model, PrimitiveType.Cube, new Vector3(-0.052f, 0.02f, 0.05f), new Vector3(0.008f, 0.025f, 0.3f), M.GlowCyan);
            return Finish(view, model, new Vector3(0f, 0.015f, 0.5f), M.GlowAmber, 0.09f, 0.05f, 4f);
        }

        private static WeaponView BuildShotgun(Transform parent)
        {
            var view = View(parent, "View_Shotgun", new Vector3(0.25f, -0.25f, 0.48f), out var model);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0f, -0.03f), new Vector3(0.13f, 0.14f, 0.34f), M.Weapon);
            foreach (var side in new[] { -0.032f, 0.032f })
                Part(model, PrimitiveType.Cylinder, new Vector3(side, 0.02f, 0.32f), new Vector3(0.058f, 0.2f, 0.058f), M.Trim, new Vector3(90f, 0f, 0f));
            Part(model, PrimitiveType.Cube, new Vector3(0f, -0.065f, 0.25f), new Vector3(0.11f, 0.06f, 0.18f), M.Weapon);
            Part(model, PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.2f), new Vector3(0.07f, 0.14f, 0.08f), M.Trim, new Vector3(-20f, 0f, 0f));
            Part(model, PrimitiveType.Cube, new Vector3(-0.068f, 0f, -0.03f), new Vector3(0.008f, 0.03f, 0.26f), M.GlowAmber);
            return Finish(view, model, new Vector3(0f, 0.02f, 0.54f), M.GlowAmber, 0.16f, 0.14f, 10f);
        }

        private static WeaponView BuildEnergyRifle(Transform parent)
        {
            var view = View(parent, "View_EnergyRifle", new Vector3(0.24f, -0.24f, 0.52f), out var model);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0f, -0.04f), new Vector3(0.11f, 0.14f, 0.4f), M.Weapon);
            foreach (var side in new[] { -0.045f, 0.045f })
                Part(model, PrimitiveType.Cube, new Vector3(side, 0.01f, 0.4f), new Vector3(0.025f, 0.075f, 0.52f), M.Weapon);
            Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0.36f), new Vector3(0.04f, 0.24f, 0.04f), M.GlowViolet, new Vector3(90f, 0f, 0f));
            for (var i = 0; i < 3; i++)
                Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0.22f + i * 0.16f), new Vector3(0.12f, 0.008f, 0.12f), M.GlowViolet, new Vector3(90f, 0f, 0f));
            Part(model, PrimitiveType.Cube, new Vector3(0f, -0.11f, -0.15f), new Vector3(0.065f, 0.14f, 0.08f), M.Trim, new Vector3(-18f, 0f, 0f));
            return Finish(view, model, new Vector3(0f, 0.01f, 0.68f), M.GlowViolet, 0.14f, 0.1f, 8f);
        }

        private static GameObject View(Transform parent, string name, Vector3 position, out Transform model)
        {
            var view = Shapes.Node(parent, name, position, ViewModelLayer);
            view.localRotation = Quaternion.Euler(0f, -2f, 0f);
            view.localScale = Vector3.one * 0.78f;
            model = view;
            return view.gameObject;
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            var part = Shapes.Part(parent, type.ToString(), type, position, scale, material, euler, ViewModelLayer);
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static WeaponView Finish(GameObject view, Transform model, Vector3 muzzle, Material flashMaterial,
            float flashSize, float kick, float kickPitch)
        {
            var muzzleNode = Shapes.Node(model, "Muzzle", muzzle, ViewModelLayer);
            var flash = Shapes.Node(muzzleNode, "Flash", Vector3.zero, ViewModelLayer);
            Part(flash, PrimitiveType.Cube, Vector3.zero, new Vector3(flashSize, flashSize * 0.18f, flashSize * 0.4f), flashMaterial);
            Part(flash, PrimitiveType.Cube, Vector3.zero, new Vector3(flashSize * 0.18f, flashSize, flashSize * 0.4f), flashMaterial);
            Part(flash, PrimitiveType.Sphere, Vector3.zero, Vector3.one * flashSize * 0.45f, flashMaterial);
            var light = LightingUtil.Point("Flash Light", Vector3.zero, flashMaterial.GetColor("_BaseColor") * 2.5f, 60000f, 7f);
            light.transform.SetParent(flash, false);
            light.gameObject.layer = ViewModelLayer;
            flash.gameObject.SetActive(false);

            var component = view.AddComponent<WeaponView>();
            AssetUtil.Set(component, "_muzzle", muzzleNode);
            AssetUtil.Set(component, "_flash", flash.gameObject);
            AssetUtil.Set(component, "_kickDistance", kick);
            AssetUtil.Set(component, "_kickPitch", kickPitch);
            return component;
        }

        /// <summary>The arena is an enclosed deck: the camera clears to the palette's background colour.</summary>
        public static void SolidBackground(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = M.Navy;
            var data = camera.gameObject.AddComponent<HDAdditionalCameraData>();
            data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            data.backgroundColorHDR = M.Navy.linear;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        private static void BuildPostProcessing()
        {
            if (PackArt.Available)
            {
                Place(CinematicProfile());
                return;
            }

            var profile = LightingUtil.Volume(VolumePath);
            if (profile.components.Count == 0)
            {
                var exposure = LightingUtil.Add<Exposure>(profile);
                exposure.mode.Override(ExposureMode.Fixed);
                exposure.fixedExposure.Override(LightingUtil.Exposure);
                var environment = LightingUtil.Add<VisualEnvironment>(profile);
                environment.skyType.Override((int)SkyType.Gradient);
                var sky = LightingUtil.Add<GradientSky>(profile);
                sky.top.Override(new Color(0.34f, 0.42f, 0.53f));
                sky.middle.Override(new Color(0.3f, 0.37f, 0.46f));
                sky.bottom.Override(new Color(0.22f, 0.25f, 0.3f));
                sky.skyIntensityMode.Override(SkyIntensityMode.Exposure);
                // One stop above the camera exposure: ambient fill that keeps silhouettes readable.
                sky.exposure.Override(LightingUtil.Exposure + 1f);
                var fog = LightingUtil.Add<Fog>(profile);
                fog.enabled.Override(true);
                fog.enableVolumetricFog.Override(true);
                fog.meanFreePath.Override(70f);
                fog.baseHeight.Override(0f);
                fog.maximumHeight.Override(16f);
                fog.albedo.Override(new Color(0.6f, 0.75f, 0.9f));
                var occlusion = LightingUtil.Add<ScreenSpaceAmbientOcclusion>(profile);
                occlusion.intensity.Override(1.2f);
                LightingUtil.Add<ScreenSpaceReflection>(profile).enabled.Override(true);
                LightingUtil.Add<ContactShadows>(profile).enable.Override(true);
                LightingUtil.Add<HDShadowSettings>(profile).maxShadowDistance.Override(70f);
                var bloom = LightingUtil.Add<Bloom>(profile);
                bloom.intensity.Override(0.22f);
                bloom.scatter.Override(0.6f);
                LightingUtil.Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
                var color = LightingUtil.Add<ColorAdjustments>(profile);
                color.postExposure.Override(0.15f);
                color.contrast.Override(12f);
                var vignette = LightingUtil.Add<Vignette>(profile);
                vignette.intensity.Override(0.22f);
                vignette.smoothness.Override(0.45f);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }

            Place(profile);
        }

        private static void Place(VolumeProfile profile)
        {
            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // The demo's grade, with thinner fog and more ambient fill so enemies read at arena distances.
        private static VolumeProfile CinematicProfile()
        {
            var profile = LightingUtil.Volume(CinematicVolumePath);
            if (profile.components.Count > 0)
                return profile;

            var exposure = LightingUtil.Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(LightingUtil.Exposure);
            var environment = LightingUtil.Add<VisualEnvironment>(profile);
            environment.skyType.Override((int)SkyType.Gradient);
            var sky = LightingUtil.Add<GradientSky>(profile);
            sky.top.Override(new Color(0.17f, 0.22f, 0.31f));
            sky.middle.Override(new Color(0.16f, 0.18f, 0.23f));
            sky.bottom.Override(new Color(0.12f, 0.11f, 0.11f));
            sky.skyIntensityMode.Override(SkyIntensityMode.Exposure);
            sky.exposure.Override(LightingUtil.Exposure + 0.25f);
            var fog = LightingUtil.Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.meanFreePath.Override(48f);
            fog.baseHeight.Override(0f);
            fog.maximumHeight.Override(14f);
            fog.albedo.Override(new Color(0.62f, 0.66f, 0.74f));
            fog.depthExtent.Override(70f);
            var occlusion = LightingUtil.Add<ScreenSpaceAmbientOcclusion>(profile);
            occlusion.intensity.Override(1.4f);
            occlusion.radius.Override(1.2f);
            LightingUtil.Add<ScreenSpaceReflection>(profile).enabled.Override(true);
            LightingUtil.Add<ContactShadows>(profile).enable.Override(true);
            LightingUtil.Add<HDShadowSettings>(profile).maxShadowDistance.Override(60f);
            var bloom = LightingUtil.Add<Bloom>(profile);
            bloom.intensity.Override(0.26f);
            bloom.scatter.Override(0.65f);
            LightingUtil.Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var color = LightingUtil.Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.2f);
            color.contrast.Override(14f);
            color.saturation.Override(6f);
            var split = LightingUtil.Add<SplitToning>(profile);
            split.shadows.Override(new Color(0.4f, 0.49f, 0.6f));
            split.highlights.Override(new Color(0.61f, 0.52f, 0.43f));
            var vignette = LightingUtil.Add<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);
            LightingUtil.Add<FilmGrain>(profile).intensity.Override(0.1f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
