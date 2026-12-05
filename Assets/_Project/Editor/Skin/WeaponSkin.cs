using System.Linq;
using ProjectNexus.Weapons;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// The three first-person weapons as hands holding a pack gun. Kick, reload dip and switching stay procedural in
    /// <see cref="WeaponView"/>.
    /// </summary>
    internal static class WeaponSkin
    {
        // Where the hand rig sits relative to the view-model camera.
        private static readonly Vector3 RigPosition = new Vector3(0.12f, -1.565f, 0.2f);

        public enum Gun
        {
            Assault,
            Shotgun,
            Energy,
        }

        public static WeaponView Build(Transform viewCamera, string name, Gun gun, Color flashColour, float kick, float kickPitch)
        {
            var view = Shapes.Node(viewCamera, name, new Vector3(0.24f, -0.24f, 0.5f), GameplayBuilder.ViewModelLayer);
            var holder = Shapes.Node(view, "Rig", Vector3.zero, GameplayBuilder.ViewModelLayer);
            holder.position = viewCamera.TransformPoint(RigPosition);

            var idle = PackArt.Looping(PackArt.Clip(PackArt.HandsModel, "Character_Idle"), "AN_HandsIdle");
            var rifle = gun == Gun.Shotgun ? null : PackArt.Load(PackArt.Rifle);
            var hands = PackArt.Hands(holder, idle, Controller(idle), rifle, viewCamera);
            var weapon = hands.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("AR_SCARL"));
            if (gun == Gun.Energy && weapon != null)
                Charge(weapon.gameObject);

            foreach (var renderer in hands.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            var barrel = weapon != null
                ? weapon.GetComponentsInChildren<Renderer>()
                : hands.GetComponentsInChildren<Renderer>()
                    .Where(r => r.sharedMaterials.All(m => m != null && m.name == "Gun_Material")).ToArray();
            var bounds = PackArt.Posed(barrel[0]);
            foreach (var renderer in barrel)
                bounds.Encapsulate(PackArt.Posed(renderer));
            var tip = viewCamera.InverseTransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.center.z));
            var far = Mathf.Max(viewCamera.InverseTransformPoint(bounds.min).z, viewCamera.InverseTransformPoint(bounds.max).z);
            var muzzle = Shapes.Node(view, "Muzzle", Vector3.zero, GameplayBuilder.ViewModelLayer);
            muzzle.position = viewCamera.TransformPoint(new Vector3(tip.x, tip.y + bounds.extents.y * 0.3f, far));

            var flash = Flash(muzzle, gun, flashColour);
            var component = view.gameObject.AddComponent<WeaponView>();
            AssetUtil.Set(component, "_muzzle", muzzle);
            AssetUtil.Set(component, "_flash", flash);
            AssetUtil.Set(component, "_kickDistance", kick);
            AssetUtil.Set(component, "_kickPitch", kickPitch);
            return component;
        }

        private static AnimatorController Controller(AnimationClip idle)
        {
            var controller = PackArt.Controller("AC_Hands");
            controller.layers[0].stateMachine.AddState("Idle").motion = idle;
            return controller;
        }

        // The energy rifle is the same frame in a cold violet finish with a charge light along the receiver.
        private static void Charge(GameObject weapon)
        {
            var index = 0;
            foreach (var renderer in weapon.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Violet(m, $"MAT_Energy_{index++}")).ToArray();
            }

            var light = LightingUtil.Point("Charge", Vector3.zero, MaterialLibrary.Violet, 120f, 0.7f);
            light.transform.SetParent(weapon.transform, false);
            light.transform.position = PackArt.Bounds(weapon).center + new Vector3(-0.12f, 0.06f, 0f);
            light.gameObject.layer = GameplayBuilder.ViewModelLayer;
        }

        // The pack's weapon shader has no tint, so the finish is a plain lit material carrying its textures.
        private static Material Violet(Material source, string name)
        {
            var material = MaterialLibrary.Lit(name, new Color(0.72f, 0.66f, 0.95f), 0.65f, 0.55f);
            if (source == null)
                return material;

            if (source.HasProperty("_MainTex"))
                material.SetTexture("_BaseColorMap", source.GetTexture("_MainTex"));
            if (source.HasProperty("_BumpMap"))
                material.SetTexture("_NormalMap", source.GetTexture("_BumpMap"));
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(material);
            return material;
        }

        private static GameObject Flash(Transform muzzle, Gun gun, Color colour)
        {
            var size = gun == Gun.Shotgun ? 0.42f : 0.3f;
            var flash = Shapes.Node(muzzle, "Flash", Vector3.zero, GameplayBuilder.ViewModelLayer);
            var texture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/ThirdParty/EasyFpsArt/MuzzelFlash/Textures/Muzzle0{(int)gun + 1}.png");
            var material = PrefabBuilder.Additive($"MAT_Flash_{gun}", colour);
            material.SetTexture("_BaseMap", texture != null ? texture : ProjectEffects.Disc());
            // Two quads: one facing the player and one along the barrel, so the burst has depth.
            foreach (var euler in new[] { Vector3.zero, new Vector3(0f, 80f, 0f) })
            {
                var quad = Shapes.Part(flash, "Burst", PrimitiveType.Quad, Vector3.zero, Vector3.one * size, material, euler,
                    GameplayBuilder.ViewModelLayer);
                quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // The tint is over-bright for the sprite; the light takes its hue only and stays out of the fog.
            var light = LightingUtil.Point("Flash Light", Vector3.zero, colour / colour.maxColorComponent, 14000f, 6f);
            light.transform.SetParent(flash, false);
            light.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().affectsVolumetric = false;
            light.gameObject.layer = GameplayBuilder.ViewModelLayer;
            flash.gameObject.SetActive(false);
            return flash.gameObject;
        }

        /// <summary>Fill and key lights that travel with the camera so the hands stay readable.</summary>
        public static void Lights(Transform camera)
        {
            var fill = LightingUtil.Point("ViewModelFill", Vector3.zero, new Color(0.95f, 0.93f, 0.9f), 700f, 1.3f);
            fill.transform.SetParent(camera, false);
            fill.transform.localPosition = new Vector3(-0.25f, 0.15f, 0.15f);
            var key = LightingUtil.Point("ViewModelKey", Vector3.zero, new Color(1f, 0.72f, 0.48f), 380f, 1.3f);
            key.transform.SetParent(camera, false);
            key.transform.localPosition = new Vector3(0.6f, 0.2f, 0.45f);
        }
    }
}
