using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class LuoLevelCardSnap : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField] private Vector2 panelSize = new Vector2(640f, 360f);
        [SerializeField] private float panelSpacing = 88f;
        [SerializeField] private float snapDuration = 0.24f;
        [SerializeField, Range(0.5f, 1f)] private float sideScale = 0.84f;
        [SerializeField, Range(0f, 1f)] private float sideAlpha = 0.56f;
        [SerializeField, Range(0f, 30f)] private float sideRotationDegrees = 12f;
        [SerializeField] private int startingPanel;
        private bool reduceMotion;

        private Coroutine snapRoutine;
        private bool dragging;
        private float lastViewportWidth = -1f;

        public event Action<int> PanelSelected;

        public RectTransform Content
        {
            get { ResolveReferences(); return content; }
        }

        public int NumberOfPanels => content != null ? content.childCount : 0;

        public RectTransform[] Panels
        {
            get
            {
                if (content == null) return Array.Empty<RectTransform>();
                var result = new RectTransform[content.childCount];
                for (int i = 0; i < result.Length; i++) result[i] = content.GetChild(i) as RectTransform;
                return result;
            }
        }

        public int StartingPanel
        {
            get => startingPanel;
            set => startingPanel = Mathf.Max(0, value);
        }

        public void SetReduceMotion(bool enabled)
        {
            if (reduceMotion == enabled) return;
            reduceMotion = enabled;
            CancelSnapAnimation();
            if (scrollRect != null) scrollRect.StopMovement();
            UpdateVisuals();
        }

        private void Awake()
        {
            ResolveReferences();
            ConfigureScrollRect();
        }

        private void OnEnable()
        {
            ResolveReferences();
            ConfigureScrollRect();
            if (scrollRect != null) scrollRect.onValueChanged.AddListener(OnScrollValueChanged);
            Canvas.ForceUpdateCanvases();
            RefreshLayout(true);
        }

        private void OnDisable()
        {
            if (scrollRect != null) scrollRect.onValueChanged.RemoveListener(OnScrollValueChanged);
            CancelSnapAnimation();
        }

        private void OnDestroy()
        {
            PanelSelected = null;
        }

        private void Update()
        {
            if (viewport == null) return;
            float width = viewport.rect.width;
            if (width > 1f && Mathf.Abs(width - lastViewportWidth) > 1f)
                RefreshLayout(true);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = true;
            if (snapRoutine != null) StopCoroutine(snapRoutine);
            snapRoutine = null;
            if (scrollRect != null) scrollRect.StopMovement();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            dragging = false;
            SnapToNearestPanel();
        }

        public GameObject Add(GameObject panelTemplate, int index)
        {
            if (panelTemplate == null || Content == null) return null;
            var panel = Instantiate(panelTemplate, content, false);
            panel.SetActive(true);
            panel.transform.SetSiblingIndex(Mathf.Clamp(index, 0, content.childCount - 1));
            ConfigurePanel(panel.transform as RectTransform);
            RefreshLayout(false);
            return panel;
        }

        public void Remove(int index)
        {
            if (content == null || index < 0 || index >= content.childCount) return;
            CancelSnapAnimation();
            if (scrollRect != null) scrollRect.StopMovement();
            var target = content.GetChild(index).gameObject;
            if (Application.isPlaying) DestroyImmediate(target);
            else DestroyImmediate(target);
            startingPanel = Mathf.Clamp(startingPanel, 0, Mathf.Max(0, content.childCount - 1));
            RefreshLayout(false);
        }

        public void Clear()
        {
            if (content == null) return;
            CancelSnapAnimation();
            if (scrollRect != null) scrollRect.StopMovement();
            for (int i = content.childCount - 1; i >= 0; i--) DestroyImmediate(content.GetChild(i).gameObject);
            startingPanel = 0;
            RefreshLayout(false);
        }

        public void ConfigureLayout(Vector2 size, float spacing)
        {
            panelSize = new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
            panelSpacing = Mathf.Max(0f, spacing);
            RefreshLayout(false);
        }

        public void RefreshLayout(bool snapToSelected = false)
        {
            ResolveReferences();
            if (scrollRect == null || viewport == null || content == null) return;

            Canvas.ForceUpdateCanvases();
            float viewportWidth = viewport.rect.width;
            if (viewportWidth < 1f) viewportWidth = Mathf.Max(panelSize.x, Screen.width * 0.66f);
            lastViewportWidth = viewportWidth;

            var contentRect = content;
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;

            float sidePadding = Mathf.Max(0f, (viewportWidth - panelSize.x) * 0.5f);
            float totalWidth = NumberOfPanels == 0
                ? viewportWidth
                : sidePadding * 2f + NumberOfPanels * panelSize.x + Mathf.Max(0, NumberOfPanels - 1) * panelSpacing;
            contentRect.sizeDelta = new Vector2(totalWidth, 0f);

            for (int i = 0; i < content.childCount; i++)
            {
                var card = content.GetChild(i) as RectTransform;
                if (card == null) continue;
                ConfigurePanel(card);
                card.anchorMin = card.anchorMax = new Vector2(0f, 0.5f);
                card.pivot = new Vector2(0.5f, 0.5f);
                card.sizeDelta = panelSize;
                card.anchoredPosition = new Vector2(sidePadding + panelSize.x * 0.5f + i * (panelSize.x + panelSpacing), 0f);
            }

            if (scrollRect != null) scrollRect.StopMovement();
            if (snapToSelected && NumberOfPanels > 0) GoToPanel(Mathf.Clamp(startingPanel, 0, NumberOfPanels - 1), true);
            UpdateVisuals();
        }

        public void GoToPanel(int index)
        {
            GoToPanel(index, false);
        }

        public void GoToPanel(int index, bool instant)
        {
            if (NumberOfPanels == 0 || content == null || viewport == null) return;
            int targetIndex = Mathf.Clamp(index, 0, NumberOfPanels - 1);
            startingPanel = targetIndex;
            if (snapRoutine != null) StopCoroutine(snapRoutine);
            snapRoutine = null;
            if (instant || reduceMotion || !Application.isPlaying || snapDuration <= 0f)
            {
                SetPanelPosition(targetIndex);
                UpdateVisuals();
                PanelSelected?.Invoke(targetIndex);
                return;
            }
            snapRoutine = StartCoroutine(SnapRoutine(targetIndex));
        }

        public void GoToPreviousPanel() => GoToPanel(startingPanel - 1);
        public void GoToNextPanel() => GoToPanel(startingPanel + 1);

        private IEnumerator SnapRoutine(int targetIndex)
        {
            if (content == null || viewport == null || targetIndex < 0 || targetIndex >= content.childCount)
                yield break;

            var target = content.GetChild(targetIndex) as RectTransform;
            if (target == null) yield break;
            float targetX = viewport.rect.width * 0.5f - target.anchoredPosition.x;
            float minimumX = Mathf.Min(0f, viewport.rect.width - content.rect.width);
            targetX = Mathf.Clamp(targetX, minimumX, 0f);
            float startX = content.anchoredPosition.x;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                float eased = t * t * (3f - 2f * t);
                content.anchoredPosition = new Vector2(Mathf.LerpUnclamped(startX, targetX, eased), content.anchoredPosition.y);
                UpdateVisuals();
                yield return null;
            }
            content.anchoredPosition = new Vector2(targetX, content.anchoredPosition.y);

            if (scrollRect != null) scrollRect.StopMovement();
            startingPanel = targetIndex;
            snapRoutine = null;
            UpdateVisuals();
            PanelSelected?.Invoke(targetIndex);
        }

        private void SnapToNearestPanel()
        {
            if (NumberOfPanels == 0 || content == null || viewport == null) return;
            float center = viewport.rect.width * 0.5f;
            int nearest = 0;
            float shortest = float.MaxValue;
            for (int i = 0; i < content.childCount; i++)
            {
                var panel = content.GetChild(i) as RectTransform;
                if (panel == null) continue;
                float distance = Mathf.Abs(panel.anchoredPosition.x + content.anchoredPosition.x - center);
                if (distance >= shortest) continue;
                shortest = distance;
                nearest = i;
            }
            GoToPanel(nearest);
        }

        private void OnScrollValueChanged(Vector2 _)
        {
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (content == null || viewport == null || panelSize.x <= 0f) return;
            float center = viewport.rect.width * 0.5f;
            for (int i = 0; i < content.childCount; i++)
            {
                var panel = content.GetChild(i) as RectTransform;
                if (panel == null) continue;
                if (reduceMotion)
                {
                    panel.localScale = Vector3.one;
                    panel.localRotation = Quaternion.identity;
                    var reducedMotionGroup = panel.GetComponent<CanvasGroup>();
                    if (reducedMotionGroup != null) reducedMotionGroup.alpha = 1f;
                    continue;
                }
                float distance = (panel.anchoredPosition.x + content.anchoredPosition.x - center) / panelSize.x;
                float amount = Mathf.Clamp01(Mathf.Abs(distance));
                float scale = Mathf.Lerp(1f, sideScale, amount);
                panel.localScale = new Vector3(scale, scale, 1f);
                panel.localRotation = Quaternion.Euler(0f, Mathf.Clamp(-distance * sideRotationDegrees, -sideRotationDegrees, sideRotationDegrees), 0f);
                var group = panel.GetComponent<CanvasGroup>();
                if (group != null) group.alpha = Mathf.Lerp(1f, sideAlpha, amount);
            }
        }

        private void ConfigurePanel(RectTransform panel)
        {
            if (panel == null) return;
            if (panel.GetComponent<CanvasGroup>() == null) panel.gameObject.AddComponent<CanvasGroup>();
        }

        private void CancelSnapAnimation()
        {
            if (snapRoutine != null) StopCoroutine(snapRoutine);
            snapRoutine = null;
            dragging = false;
        }

        private void SetPanelPosition(int index)
        {
            if (content == null || viewport == null || index < 0 || index >= content.childCount) return;
            var panel = content.GetChild(index) as RectTransform;
            if (panel == null) return;
            float targetX = viewport.rect.width * 0.5f - panel.anchoredPosition.x;
            float minimumX = Mathf.Min(0f, viewport.rect.width - content.rect.width);
            content.anchoredPosition = new Vector2(Mathf.Clamp(targetX, minimumX, 0f), content.anchoredPosition.y);
            startingPanel = index;
        }

        private void ConfigureScrollRect()
        {
            if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
            if (scrollRect == null) return;
            if (viewport == null) viewport = scrollRect.viewport;
            if (content == null) content = scrollRect.content;
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.inertia = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
        }

        private void ResolveReferences()
        {
            if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                if (viewport == null) viewport = scrollRect.viewport;
                if (content == null) content = scrollRect.content;
            }
        }
    }
}
