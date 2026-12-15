using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Controller and keyboard input for the crest menu.
    ///
    /// Reads the game's own action set (InControl based, so every supported
    /// controller and every rebinding works) and maps Submit/Cancel through
    /// Platform.GetMenuAction exactly like the game's menus do. Plain keys act as
    /// a fallback when the game's input is unavailable.
    ///
    ///  - D-pad / stick / arrows: move between cards and the back element. The
    ///    layout is read from the screen (rows by position), so the grid can
    ///    change in the prefab without code changes. Both axes wrap around.
    ///  - LB / RB (also LT / RT and [ / ] - the game's pane switching), Q / E,
    ///    mouse wheel: previous / next variant of the current crest.
    ///  - Submit: choose the current crest and variant (or go back on Back).
    ///  - Cancel: go back to the profile menu.
    ///
    /// Actions triggered by a mouse button are ignored: on keyboard the game maps
    /// Attack and Cast to Cancel, and Attack is usually bound to the left mouse
    /// button, so every click would leave the menu. The game's own input module
    /// has the same exception. Clicks are handled by the menu's pointer events.
    ///
    /// The game's EventSystem navigation is switched off while the menu is open
    /// (see <see cref="CrestSelectionScreen"/>), so input is never handled twice.
    /// </summary>
    internal sealed class CrestSelectionInput : MonoBehaviour
    {
        /// <summary>Ignore Submit right after opening: it is the press that started the new game.</summary>
        private const float SubmitGraceSeconds = 0.25f;

        /// <summary>One variant step per wheel notch, also for smooth-scrolling touchpads.</summary>
        private const float WheelRepeatSeconds = 0.15f;

        private CrestMenuView view;
        private float openedAt;
        private float nextWheelAt;
        private float preferredX;
        private bool hasPreferredX;

        public event Action SubmitPressed;
        public event Action CancelPressed;

        public void Initialize(CrestMenuView menuView)
        {
            view = menuView;
            openedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (view == null)
            {
                return;
            }
            try
            {
                HandleInput();
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Crest menu input error: " + e);
                enabled = false;
            }
        }

        private void HandleInput()
        {
            HeroActions actions = GetMenuActions();
            Platform.MenuActions menuAction = GetMenuAction(actions);

            if (menuAction == Platform.MenuActions.Cancel || Input.GetKeyDown(KeyCode.Escape))
            {
                Raise(CancelPressed);
                return;
            }

            bool submit = menuAction == Platform.MenuActions.Submit || Input.GetKeyDown(KeyCode.Return);
            if (submit && Time.unscaledTime - openedAt > SubmitGraceSeconds)
            {
                Raise(SubmitPressed);
                return;
            }

            if (WasPressed(actions != null ? actions.PaneLeft : null, KeyCode.Q))
            {
                view.ChangeVariant(-1);
                return;
            }
            if (WasPressed(actions != null ? actions.PaneRight : null, KeyCode.E))
            {
                view.ChangeVariant(1);
                return;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && Time.unscaledTime >= nextWheelAt)
            {
                nextWheelAt = Time.unscaledTime + WheelRepeatSeconds;
                view.ChangeVariant(wheel < 0f ? 1 : -1);
                return;
            }

            bool left = WasPressed(actions != null ? actions.Left : null, KeyCode.LeftArrow);
            bool right = WasPressed(actions != null ? actions.Right : null, KeyCode.RightArrow);
            bool up = WasPressed(actions != null ? actions.Up : null, KeyCode.UpArrow);
            bool down = WasPressed(actions != null ? actions.Down : null, KeyCode.DownArrow);

            if (left != right)
            {
                MoveHorizontal(right ? 1 : -1);
            }
            else if (up != down)
            {
                MoveVertical(down ? 1 : -1);
            }
        }

        private static HeroActions GetMenuActions()
        {
            GameManager gameManager = GameManager.instance;
            if (gameManager == null || gameManager.inputHandler == null)
            {
                return null;
            }
            return gameManager.inputHandler.inputActions;
        }

        /// <summary>
        /// Submit/Cancel exactly as the game's menus resolve them (on keyboard Jump
        /// also submits, Attack and Cast also cancel), minus mouse-button presses.
        /// </summary>
        private static Platform.MenuActions GetMenuAction(HeroActions actions)
        {
            if (actions == null)
            {
                return Platform.MenuActions.None;
            }
            bool submit = WasPressedByKeyOrPad(actions.MenuSubmit);
            bool cancel = WasPressedByKeyOrPad(actions.MenuCancel);

            Platform platform = Platform.Current;
            if (platform != null)
            {
                return platform.GetMenuAction(submit, cancel,
                    WasPressedByKeyOrPad(actions.Jump),
                    WasPressedByKeyOrPad(actions.Attack),
                    WasPressedByKeyOrPad(actions.Cast));
            }
            if (submit)
            {
                return Platform.MenuActions.Submit;
            }
            return cancel ? Platform.MenuActions.Cancel : Platform.MenuActions.None;
        }

        private static bool WasPressed(InControl.PlayerAction action, KeyCode fallbackKey)
        {
            return WasPressedByKeyOrPad(action) || Input.GetKeyDown(fallbackKey);
        }

        /// <summary>
        /// True when the action was pressed this frame by a key or a controller.
        /// Presses that come from a mouse binding belong to the pointer.
        /// </summary>
        private static bool WasPressedByKeyOrPad(InControl.PlayerAction action)
        {
            return action != null && action.WasPressed &&
                   action.LastInputType != InControl.BindingSourceType.MouseBindingSource;
        }

        private static void Raise(Action action)
        {
            if (action != null)
            {
                action();
            }
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------

        private void MoveHorizontal(int step)
        {
            List<List<GameObject>> rows = BuildRows();
            int row, column;
            if (!Locate(rows, view.FocusedElement, out row, out column))
            {
                FocusFirst(rows);
                return;
            }
            List<GameObject> current = rows[row];
            GameObject target = current[(column + step + current.Count) % current.Count];
            view.Focus(target);
            if (!view.BackFocused)
            {
                preferredX = CenterOf(target).x;
                hasPreferredX = true;
            }
        }

        private void MoveVertical(int step)
        {
            List<List<GameObject>> rows = BuildRows();
            GameObject focused = view.FocusedElement;
            int row, column;
            if (!Locate(rows, focused, out row, out column))
            {
                FocusFirst(rows);
                return;
            }

            // Remember the column of the last card, so leaving the back element
            // returns to the column the player came from.
            if (!view.BackFocused || !hasPreferredX)
            {
                preferredX = CenterOf(focused).x;
                hasPreferredX = true;
            }

            List<GameObject> target = rows[((row + step) % rows.Count + rows.Count) % rows.Count];
            GameObject best = null;
            float bestDistance = float.MaxValue;
            foreach (GameObject candidate in target)
            {
                float distance = Mathf.Abs(CenterOf(candidate).x - preferredX);
                if (distance < bestDistance - 0.5f)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            view.Focus(best);
        }

        private void FocusFirst(List<List<GameObject>> rows)
        {
            if (rows.Count > 0 && rows[0].Count > 0)
            {
                view.Focus(rows[0][0]);
            }
        }

        private static bool Locate(List<List<GameObject>> rows, GameObject element, out int row, out int column)
        {
            for (row = 0; row < rows.Count; row++)
            {
                column = rows[row].IndexOf(element);
                if (column >= 0)
                {
                    return true;
                }
            }
            row = -1;
            column = -1;
            return false;
        }

        /// <summary>
        /// Groups the visible cards and the back element into rows (top to bottom),
        /// each sorted left to right. Elements share a row when their centres are
        /// vertically closer than a quarter of the smallest element height.
        /// </summary>
        private List<List<GameObject>> BuildRows()
        {
            List<GameObject> items = new List<GameObject>();
            foreach (CrestCardEntry card in view.Cards)
            {
                if (card.Root != null && card.Root.activeInHierarchy)
                {
                    items.Add(card.Root);
                }
            }
            if (view.BackButton != null && view.BackButton.activeInHierarchy)
            {
                items.Add(view.BackButton);
            }

            float tolerance = float.MaxValue;
            foreach (GameObject item in items)
            {
                RectTransform rect = item.transform as RectTransform;
                if (rect != null)
                {
                    tolerance = Mathf.Min(tolerance, Mathf.Abs(rect.rect.height * rect.lossyScale.y) * 0.25f);
                }
            }
            if (tolerance == float.MaxValue || tolerance < 0.01f)
            {
                tolerance = 0.01f;
            }

            items.Sort((a, b) => CenterOf(b).y.CompareTo(CenterOf(a).y));

            List<List<GameObject>> rows = new List<List<GameObject>>();
            float rowY = 0f;
            foreach (GameObject item in items)
            {
                float y = CenterOf(item).y;
                if (rows.Count == 0 || Mathf.Abs(y - rowY) > tolerance)
                {
                    rows.Add(new List<GameObject>());
                    rowY = y;
                }
                rows[rows.Count - 1].Add(item);
            }
            foreach (List<GameObject> row in rows)
            {
                row.Sort((a, b) => CenterOf(a).x.CompareTo(CenterOf(b).x));
            }
            return rows;
        }

        private static Vector2 CenterOf(GameObject element)
        {
            RectTransform rect = element.transform as RectTransform;
            if (rect == null)
            {
                return element.transform.position;
            }
            return rect.TransformPoint(rect.rect.center);
        }
    }
}
