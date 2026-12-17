using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoApprovedMenuItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IDragHandler, IBeginDragHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        // Pixel positions measured from the selected home item in reference A.
        private static readonly Vector4[] HomeTrailPixels =
        {
            new Vector4(1, 23, 5, 5), new Vector4(0, 36, 6, 5), new Vector4(0, 49, 6, 6),
            new Vector4(13, 23, 6, 6), new Vector4(13, 36, 6, 5), new Vector4(13, 50, 3, 2),
            new Vector4(26, 23, 5, 5), new Vector4(26, 37, 4, 4),
            new Vector4(44, 23, 3, 3), new Vector4(44, 37, 3, 3),
            new Vector4(59, 5, 3, 4), new Vector4(59, 23, 3, 3)
        };
        public static int HomeTrailPixelCount => HomeTrailPixels.Length;
        public static Vector4 HomeTrailPixel(int index) => HomeTrailPixels[index];

        public TMP_Text Label { get; private set; }
        public TMP_Text Value { get; private set; }
        public GameObject Left { get; private set; }
        public GameObject Right { get; private set; }
        public GameObject Rule { get; private set; }
        public GameObject Dash { get; private set; }
        public GameObject Track { get; private set; }
        public GameObject Trail { get; private set; }
        public GameObject Check { get; private set; }
        public RectTransform Keycap { get; private set; }
        public TMP_Text KeyText { get; private set; }
        public GameObject KeyReturn { get; private set; }
        public LuoMenuItemData Data { get; private set; }
        private LuoApprovedMenuView view;
        private bool dragging;
        private ScrollRect dragScroll;
        private float homeFocus;
        private int lastFocusFrame = -1;
        private RectTransform[] trailRects;
        private Vector2[] trailPositions;
        private Graphic[] trailGraphics;

        public void Bind(LuoApprovedMenuView owner, LuoMenuItemData data)
        {
            view = owner;
            Data = data;
            Label = transform.Find("Label").GetComponent<TMP_Text>();
            Value = transform.Find("Value").GetComponent<TMP_Text>();
            Left = transform.Find("Left").gameObject;
            Right = transform.Find("Right").gameObject;
            Rule = transform.Find("Rule").gameObject;
            Dash = transform.Find("Dash").gameObject;
            Track = transform.Find("Track").gameObject;
            Trail = transform.Find("Trail").gameObject;
            Check = transform.Find("Check")?.gameObject;
            if (Check != null) Check.SetActive(data.showCheck && data.isChecked);
            Keycap = (RectTransform)transform.Find("Keycap");
            KeyText = Keycap.Find("KeyText").GetComponent<TMP_Text>();
            KeyReturn = Keycap.Find("KeyReturn").gameObject;
            Keycap.gameObject.SetActive(false);
            Label.text = data.label ?? string.Empty;
            Label.textWrappingMode = TextWrappingModes.NoWrap;
            Value.text = data.value ?? string.Empty;
            Value.textWrappingMode = TextWrappingModes.NoWrap;
            Left.SetActive(data.previous != null && !data.navigationOnly);
            Right.SetActive(data.next != null && !data.navigationOnly);
            Value.gameObject.SetActive(!string.IsNullOrEmpty(data.value));
            Track.SetActive(data.slider != null);
            Trail.SetActive(false);
        }

        public void Highlight(bool focused, bool home = false, bool row = false, bool footer = false, bool popup = false)
        {
            if (home)
            {
                float target = focused ? 1 : 0;
                if (view != null && view.ReducedMotion) homeFocus = target;
                else if (lastFocusFrame != Time.frameCount)
                    homeFocus = Mathf.MoveTowards(homeFocus, target, Time.unscaledDeltaTime / (focused ? .18f : .14f));
                lastFocusFrame = Time.frameCount;
            }
            float focus = 1 - Mathf.Pow(1 - homeFocus, 3);
            var disabled = view != null && view.HighContrast ? LuoApprovedMenuView.AccessibleDisabled : LuoApprovedMenuView.Disabled;
            var color = Data != null && (!Data.enabled || Data.muted) ? disabled :
                focused || Data?.accent == true ? (home ? LuoApprovedMenuView.HomeOrange : LuoApprovedMenuView.Orange) : LuoApprovedMenuView.White;
            if (home && (Data == null || Data.enabled))
                color = Color.Lerp(LuoApprovedMenuView.White, LuoApprovedMenuView.HomeOrange, focus);
            if (Label != null)
            {
                Label.color = color;
                bool useBold = home && focus > .5f && view?.HomeBoldFont != null;
                LuoApprovedMenuView.SetTextFont(Label, useBold ? view.HomeBoldFont : view?.RegularFont);
                Label.fontSize = home ? Mathf.Lerp(32, 67, focus) : footer ? (Data?.accent == true ? 28 : 22) :
                    popup ? 27 : 30;
                Label.fontStyle = FontStyles.Normal;
                Label.characterSpacing = 0;
                Label.rectTransform.localScale = Vector3.one;
            }
            if (Value != null)
            {
                Value.color = color; Value.fontSize = Data?.slider != null ? 27 : 30;
                LuoApprovedMenuView.SetTextFont(Value, view?.RegularFont);
                Value.characterSpacing = 0;
                Value.rectTransform.localScale = Vector3.one;
            }
            if (Keycap != null && Keycap.gameObject.activeSelf)
            {
                Keycap.Find("Frame").GetComponent<Graphic>().color = color;
                KeyText.color = color;
                KeyReturn.GetComponent<Graphic>().color = color;
            }
            foreach (var go in new[] { Left, Right, Dash })
                if (go != null && go.TryGetComponent<Graphic>(out var graphic))
                    graphic.color = row && go != Dash && !focused && Data?.enabled == true
                        ? new Color(.78f, .78f, .78f, 1) : color;
            if (Dash != null) Dash.SetActive(false);
            if (Check != null && Check.activeSelf)
                Check.GetComponent<Graphic>().color = Data?.enabled == false ? disabled : LuoApprovedMenuView.Orange;
            if (Trail != null)
            {
                Trail.SetActive(home && homeFocus > .001f);
                if (Trail.activeSelf) UpdateTrail(focus);
            }
        }

        private void UpdateTrail(float focus)
        {
            if (trailRects == null)
            {
                int count = Trail.transform.childCount;
                trailRects = new RectTransform[count];
                trailPositions = new Vector2[count];
                trailGraphics = new Graphic[count];
                for (int i = 0; i < count; i++)
                {
                    trailRects[i] = (RectTransform)Trail.transform.GetChild(i);
                    trailPositions[i] = trailRects[i].anchoredPosition;
                    trailGraphics[i] = trailRects[i].GetComponent<Graphic>();
                }
            }
            for (int i = 0; i < trailRects.Length; i++)
            {
                float position = i / (float)Mathf.Max(1, trailRects.Length - 1);
                float alpha = Mathf.Clamp01(focus * 1.6f - position * .6f);
                trailRects[i].anchoredPosition = trailPositions[i] + Vector2.left * (1 - alpha) * 12;
                var color = LuoApprovedMenuView.HomeOrange;
                color.a = alpha;
                trailGraphics[i].color = color;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            view?.PointerEnter(this, eventData.position);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragging) { dragging = false; return; }
            if (view != null && view.IsChoicePopupItem(this))
            {
                if (eventData.button != PointerEventData.InputButton.Left) return;
                if (!IsOverLabel(eventData))
                {
                    view.CloseOverlay();
                    return;
                }
            }
            view?.PointerFocus(this);
            if (Data == null || !Data.enabled) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out var p);
            float x = p.x - ((RectTransform)transform).rect.xMin;
            float width = ((RectTransform)transform).rect.width;
            if (Data.slider != null) { SetSlider(x, width); return; }
            if (!Data.navigationOnly && Data.previous != null && x > width * .57f && x < width * .72f) Data.previous();
            else if (!Data.navigationOnly && Data.next != null && x > width * .87f) Data.next();
            else if (Data.options != null) view.OpenOptions(this);
            else if (Data.activate != null) Data.activate();
            else if (Data.next != null) Data.next();
        }

        private bool IsOverLabel(PointerEventData eventData)
        {
            if (Label == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    Label.rectTransform, eventData.position, eventData.pressEventCamera, out var point)) return false;
            Label.ForceMeshUpdate();
            Bounds bounds = Label.textBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0) return false;
            const float padding = 3;
            return point.x >= bounds.min.x - padding && point.x <= bounds.max.x + padding &&
                   point.y >= bounds.min.y - padding && point.y <= bounds.max.y + padding;
        }

        private void SetSlider(float x, float width)
        {
            if (Data?.slider == null || !Data.enabled) return;
            float fraction = Mathf.InverseLerp(405, 613, x);
            Data.fraction = fraction;
            Data.slider(fraction);
            Value.text = Data.format != null ? Data.format(fraction) : Mathf.RoundToInt(fraction * 100) + "%";
            if (Track != null) Track.transform.Find("Knob").GetComponent<RectTransform>().anchorMin =
                new Vector2(fraction, .5f);
            if (Track != null) Track.transform.Find("Knob").GetComponent<RectTransform>().anchorMax =
                new Vector2(fraction, .5f);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            dragScroll = Data?.slider == null ? GetComponentInParent<ScrollRect>() : null;
            if (dragScroll != null) dragScroll.OnInitializePotentialDrag(eventData);
        }
        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = Data?.slider != null || dragScroll != null;
            if (dragScroll != null) dragScroll.OnBeginDrag(eventData);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            if (dragScroll != null) { dragScroll.OnDrag(eventData); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out var p);
            SetSlider(p.x - ((RectTransform)transform).rect.xMin, ((RectTransform)transform).rect.width);
        }
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragScroll != null) dragScroll.OnEndDrag(eventData);
            dragScroll = null;
            dragging = false;
        }
    }

    public sealed class LuoMenuItemData
    {
        public string label, value, title, description, keyHint, placeholderLabel;
        public Sprite image;
        public bool artwork, compareTaa, compact, navigationOnly, accent, muted, enabled = true;
        public bool showCheck, isChecked;
        public Action activate, previous, next;
        public Action previewPrevious, previewNext;
        public int previewIndex, previewCount;
        public bool usePlaceholder;
        public Action<float> slider;
        public Func<float, string> format;
        public float fraction;
        public string[] options;
        public Action<int> choose;
        public int optionIndex;
    }
}
