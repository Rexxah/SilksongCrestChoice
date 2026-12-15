using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Forwards pointer and selection events of a menu element (crest card,
    /// detail panel, variant control or back button) to <see cref="CrestMenuView"/>.
    /// The prefab ships without custom scripts, so this component is added at runtime.
    /// </summary>
    internal sealed class CrestMenuEvents : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IPointerClickHandler
    {
        public Action PointerEntered;
        public Action PointerExited;
        public Action Selected;

        /// <summary>Left click; the argument is the click count (2 = double click).</summary>
        public Action<int> Clicked;

        public void OnPointerEnter(PointerEventData eventData)
        {
            Invoke(PointerEntered);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Invoke(PointerExited);
        }

        public void OnSelect(BaseEventData eventData)
        {
            Invoke(Selected);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Clicked == null || (eventData != null && eventData.button != PointerEventData.InputButton.Left))
            {
                return;
            }
            int clickCount = eventData != null ? Mathf.Max(1, eventData.clickCount) : 1;
            Invoke(() => Clicked(clickCount));
        }

        private static void Invoke(Action action)
        {
            if (action == null)
            {
                return;
            }
            try
            {
                action();
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Crest menu event failed: " + e);
            }
        }
    }
}
