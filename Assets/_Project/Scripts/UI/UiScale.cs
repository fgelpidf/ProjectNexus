using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Applies the user's interface size by shrinking the reference resolution.</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class UiScale : MonoBehaviour
    {
        private static readonly Vector2 Reference = new Vector2(1920f, 1080f);

        public void Apply(float scale) => GetComponent<CanvasScaler>().referenceResolution = Reference / Mathf.Max(0.5f, scale);
    }
}
