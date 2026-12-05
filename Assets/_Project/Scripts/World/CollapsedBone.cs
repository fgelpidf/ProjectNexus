using UnityEngine;

namespace ProjectNexus.World
{
    /// <summary>
    /// Folds a bone, and every vertex weighted to it or its children, into its joint. Used on a first-person rig
    /// to put away a limb the held weapon does not need. Applied after the animator has written the pose.
    /// </summary>
    [ExecuteAlways]
    public sealed class CollapsedBone : MonoBehaviour
    {
        private void LateUpdate() => Apply();

        public void Apply() => transform.localScale = Vector3.zero;
    }
}
