using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoPreviewComparison : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler
    {
        private RectTransform clip, divider, handle;
        private const float InitialSplit = 361f / 746f;
        private float split = InitialSplit;

        private void Awake()
        {
            clip = (RectTransform)transform.Find("LeftClip");
            divider = (RectTransform)transform.Find("Divider");
            handle = (RectTransform)transform.Find("Handle");
            UpdateSplit();
        }

        private void UpdateSplit()
        {
            if (clip == null) return;
            float x = 746f * split;
            clip.sizeDelta = new Vector2(x, 431);
            LuoApprovedMenuView.Place(divider, x - .75f, 0, 1.5f, 431);
            LuoApprovedMenuView.Place(handle, x - 6.5f, 244 - 6.5f, 13, 13);
        }

        private void Move(PointerEventData e)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var point)) return;
            GetComponentInParent<LuoApprovedMenuView>()?.ClosePreviewFocus();
            split = Mathf.Clamp((point.x - rect.rect.xMin) / rect.rect.width, .05f, .95f);
            UpdateSplit();
        }

        public void Adjust(float delta)
        {
            split = Mathf.Clamp(split + delta, .05f, .95f);
            UpdateSplit();
        }

        public void Reset()
        {
            split = InitialSplit;
            SetKeyboardFocus(false);
            UpdateSplit();
        }

        public void SetKeyboardFocus(bool focused)
        {
            if (handle != null) handle.GetComponent<Graphic>().color = focused ? LuoApprovedMenuView.Orange : LuoApprovedMenuView.White;
            if (divider != null) divider.GetComponent<Graphic>().color = focused ? LuoApprovedMenuView.Orange : new Color(1, 1, 1, .85f);
        }

        public void OnPointerClick(PointerEventData e) => Move(e);
        public void OnBeginDrag(PointerEventData e) => Move(e);
        public void OnDrag(PointerEventData e) => Move(e);
    }
}
