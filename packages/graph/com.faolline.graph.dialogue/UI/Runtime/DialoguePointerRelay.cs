using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>Forwards clicks and taps on a Canvas dialogue area. Added by <see cref="CanvasDialogueView"/>.</summary>
    [AddComponentMenu("")]
    internal sealed class DialoguePointerRelay : MonoBehaviour, IPointerClickHandler
    {
        internal Action Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
