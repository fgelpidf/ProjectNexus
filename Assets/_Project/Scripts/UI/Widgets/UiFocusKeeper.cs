using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Keeps a keyboard focus visible on its screen: a click on the background never loses it.</summary>
    public sealed class UiFocusKeeper : MonoBehaviour
    {
        [SerializeField] private Selectable _fallback;

        private GameObject _last;

        private void OnEnable() => _last = null;

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null)
                return;

            var selected = events.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy)
            {
                if (selected.transform.IsChildOf(transform))
                    _last = selected;
                return;
            }

            var target = _last != null && _last.activeInHierarchy ? _last : _fallback != null ? _fallback.gameObject : null;
            if (target != null && target.activeInHierarchy && !events.alreadySelecting)
                events.SetSelectedGameObject(target);
        }
    }
}
