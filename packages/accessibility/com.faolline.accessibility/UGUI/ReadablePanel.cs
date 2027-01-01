using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility
{
    /// <summary>Makes the graphic of this GameObject follow the player's background opacity.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ReadablePanel : MonoBehaviour
    {
        private ReadingSettings _listened;

        private void OnEnable()
        {
            _listened = ReadingSettings.Current;
            _listened.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (_listened != null) _listened.Changed -= Apply;
            _listened = null;
        }

        private void Apply() => CanvasPanelOpacity.Apply(GetComponent<Graphic>(), _listened.BackgroundOpacity);
    }
}
