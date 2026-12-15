using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Mouse-over feedback for an element of the crest menu: a short scale-up
    /// and, optionally, a brighter highlight graphic. Only properties that the
    /// prefab's Animators never touch are used (element scale, the detail
    /// panel's frame), so it never fights the tile animations.
    /// </summary>
    internal sealed class CrestHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float TransitionSeconds = 0.08f;

        private float hoverScale = 1f;
        private Graphic highlight;
        private float highlightAlpha;

        private Vector3 baseScale;
        private float baseAlpha;
        private bool ready;
        private bool hovered;
        private float progress;

        /// <param name="scale">Scale factor while hovered.</param>
        /// <param name="highlightGraphic">Optional graphic whose alpha is raised while hovered.</param>
        /// <param name="hoveredAlpha">Alpha of <paramref name="highlightGraphic"/> while hovered.</param>
        public void Setup(float scale, Graphic highlightGraphic = null, float hoveredAlpha = 0f)
        {
            hoverScale = scale;
            baseScale = transform.localScale;
            highlight = highlightGraphic;
            highlightAlpha = hoveredAlpha;
            if (highlight != null)
            {
                baseAlpha = highlight.color.a;
            }
            ready = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
        }

        private void OnDisable()
        {
            hovered = false;
            progress = 0f;
            Apply();
        }

        private void Update()
        {
            float target = hovered ? 1f : 0f;
            if (progress == target)
            {
                return;
            }
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / TransitionSeconds);
            Apply();
        }

        private void Apply()
        {
            if (!ready)
            {
                return;
            }
            float eased = progress * progress * (3f - 2f * progress);
            transform.localScale = baseScale * Mathf.Lerp(1f, hoverScale, eased);
            if (highlight != null)
            {
                Color color = highlight.color;
                color.a = Mathf.Lerp(baseAlpha, highlightAlpha, eased);
                highlight.color = color;
            }
        }
    }
}
