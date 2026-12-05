using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.World
{
    /// <summary>
    /// Draws the first-person weapon over the finished scene with its own depth and field of view,
    /// so it never clips into walls. HDRP has no camera stacking.
    /// </summary>
    [System.Serializable]
    public sealed class ViewModelPass : CustomPass
    {
        public LayerMask layer;
        public float fieldOfView = 55f;

        /// <summary>Disabled camera that only supplies the weapon's projection.</summary>
        public Camera view;

        protected override void AggregateCullingParameters(ref ScriptableCullingParameters cullingParameters, HDCamera hdCamera) =>
            cullingParameters.cullingMask |= (uint)layer.value;

        protected override void Execute(CustomPassContext ctx)
        {
            if (view == null || ctx.hdCamera.camera.cameraType != CameraType.Game)
                return;

            view.fieldOfView = fieldOfView;
            var depth = new RenderStateBlock(RenderStateMask.Depth)
            {
                depthState = new DepthState(true, CompareFunction.LessEqual),
            };
            CustomPassUtils.RenderFromCamera(ctx, view, ctx.cameraColorBuffer, ctx.cameraDepthBuffer, ClearFlag.Depth,
                layer, overrideRenderState: depth);
        }
    }
}
