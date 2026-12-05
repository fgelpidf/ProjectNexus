using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Puts a pack robot, with its animator, under an enemy's model node.</summary>
    internal static class RobotSkin
    {
        public sealed class Robot
        {
            public Renderer[] Renderers;
            public Animator Animator;
            public Bounds Bounds;
        }

        public static Robot Mech(Transform model, string role, float height, Color tint) =>
            Build(model, PackArt.Load(PackArt.Mech), role, height, tint, MechController());

        public static Robot Sentry(Transform model, string role, float height, Color tint) =>
            Build(model, PackArt.Load(PackArt.Sentry), role, height, tint, SentryController());

        private static Robot Build(Transform model, GameObject prefab, string role, float height, Color tint,
            RuntimeAnimatorController controller)
        {
            // A holder carries the placement, because posing a clip with root curves overwrites the model's own transform.
            var holder = Shapes.Node(model, "Robot", Vector3.zero);
            var instance = PackArt.Scenery(prefab, holder);
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = Core.GameLayers.Enemy;
                child.gameObject.isStatic = false;
            }

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var renderers = instance.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var bounds = Measure(renderers);
            holder.localScale = Vector3.one * (height / bounds.size.y);
            bounds = Measure(renderers);
            holder.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            foreach (var renderer in renderers)
            {
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select((m, i) => PackArt.Variant(m, $"MAT_Robot_{role}_{i}",
                        copy => copy.SetColor("_BaseColor", tint)))
                    .ToArray();
            }

            return new Robot { Renderers = renderers, Animator = animator, Bounds = Measure(renderers) };
        }

        private static Bounds Measure(Renderer[] renderers)
        {
            var bounds = PackArt.Posed(renderers[0]);
            foreach (var renderer in renderers)
                bounds.Encapsulate(PackArt.Posed(renderer));
            return bounds;
        }

        // Idle and walk, switched on the planar speed the brain reports.
        private static AnimatorController MechController()
        {
            var idle = PackArt.Looping(PackArt.Clip(PackArt.MechAnimations + "A_ISO_Mech_Idle_01.fbx", "A_MechISO_Idle"), "AN_MechIdle");
            var walk = PackArt.Looping(
                PackArt.Clip(PackArt.MechAnimations + "A_ISO_Mech_WalkForward_01.fbx", "A_MechISO_WalkForward"), "AN_MechWalk");

            var controller = PackArt.Controller("AC_Mech");
            Parameters(controller);
            var machine = controller.layers[0].stateMachine;
            var still = machine.AddState("Idle");
            still.motion = idle;
            var moving = machine.AddState("Walk");
            moving.motion = walk;
            moving.speedParameterActive = true;
            moving.speedParameter = "Pace";
            Switch(still, moving, AnimatorConditionMode.Greater, 0.3f);
            Switch(moving, still, AnimatorConditionMode.Less, 0.2f);
            return controller;
        }

        // The sentry has a single stride clip: it runs at the pace of the movement and freezes when standing.
        private static AnimatorController SentryController()
        {
            var stride = PackArt.Looping(PackArt.Clip(PackArt.SentryModel, "SentryRobotAction"), "AN_SentryWalk");
            var controller = PackArt.Controller("AC_Sentry");
            Parameters(controller);
            var state = controller.layers[0].stateMachine.AddState("Walk");
            state.motion = stride;
            state.speedParameterActive = true;
            state.speedParameter = "Pace";
            return controller;
        }

        private static void Parameters(AnimatorController controller)
        {
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Pace", AnimatorControllerParameterType.Float);
        }

        private static void Switch(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.15f;
            transition.AddCondition(mode, threshold, "Speed");
        }
    }
}
