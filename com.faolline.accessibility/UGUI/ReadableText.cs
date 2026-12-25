using TMPro;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>Makes the TextMeshPro text of this GameObject follow the player's text size.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ReadableText : MonoBehaviour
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

        private void Apply() => CanvasTextScale.Apply(GetComponent<TMP_Text>(), _listened.TextScale);
    }
}
