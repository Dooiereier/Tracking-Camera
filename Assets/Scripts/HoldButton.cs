namespace TrackingCamera
{
    using System;
    using UnityEngine;
    using UnityEngine.EventSystems;

    /// <summary>Added to a button of the panel: tells when it is pressed and let go. The panel itself only knows clicks.</summary>
    internal sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private bool _held;

        public Action Pressed { get; set; }

        public Action Released { get; set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _held = true;
                Pressed?.Invoke();
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        // Hidden or out of focus while held: the pointer-up never comes.
        private void OnDisable() => Release();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                Release();
            }
        }

        private void Release()
        {
            if (_held)
            {
                _held = false;
                Released?.Invoke();
            }
        }
    }
}
