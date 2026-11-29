using System;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Drop-down hosting a <see cref="GraphBrowser"/> under a button ("Open graph…", the tab bar's "+"). Picking a
    /// graph invokes the callback and closes the drop-down.
    /// </summary>
    internal sealed class GraphPickerWindow : EditorWindow
    {
        private Action<BaseGraph> _onChosen;

        /// <summary>Shows the picker under <paramref name="anchorWorldBound"/> (a UI Toolkit element's worldBound).</summary>
        public static void Show(Rect anchorWorldBound, EditorWindow owner, Action<BaseGraph> onChosen)
        {
            var picker = CreateInstance<GraphPickerWindow>();
            picker._onChosen = onChosen;
            var screen = GUIUtility.GUIToScreenRect(anchorWorldBound);
            if (owner != null)
                screen = new Rect(owner.position.x + anchorWorldBound.x, owner.position.y + anchorWorldBound.y,
                                  anchorWorldBound.width, anchorWorldBound.height);
            picker.ShowAsDropDown(screen, new Vector2(560f, 360f));
        }

        private void CreateGUI()
        {
            rootVisualElement.style.paddingLeft = 6f;
            rootVisualElement.style.paddingRight = 6f;
            rootVisualElement.style.paddingTop = 6f;
            rootVisualElement.style.paddingBottom = 6f;
            var browser = new GraphBrowser();
            browser.GraphChosen += graph =>
            {
                var callback = _onChosen;
                Close();
                callback?.Invoke(graph);
            };
            rootVisualElement.Add(browser);
            browser.schedule.Execute(browser.FocusSearch);
        }
    }
}
