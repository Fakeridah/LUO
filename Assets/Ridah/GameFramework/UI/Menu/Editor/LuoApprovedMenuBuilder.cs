#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LUO.GameFramework
{
    public static class LuoApprovedMenuBuilder
    {
        private const string Root = "Assets/Ridah/GameFramework";
        private const string Art = Root + "/UI/Menu/Art/Approved";
        private const string FontPath = Root + "/Resources/Menu/LuoApprovedSans.asset";
        private const string BoldFontPath = Art + "/LuoApprovedSansBold.asset";
        private const string ViewPath = Root + "/UI/Menu/Prefabs/LuoApprovedMenuView.prefab";
        private const string ShellPath = Root + "/Resources/Menu/LuoMenuShell.prefab";
        private static TMP_FontAsset font;
        private static readonly Color White = LuoApprovedMenuView.White;
        private static readonly Color Orange = LuoApprovedMenuView.Orange;
        private static readonly Color Line = new Color(1, 1, 1, .23f);
        private static readonly Color RowLine = new Color(1, 1, 1, .025f);
        private static readonly Color Black = new Color(.012f, .012f, .012f, 1);

        [MenuItem("LUO/Menu/Install approved menu view")]
        public static string Build()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/ApprovedPreviewCalibratedTAA.png") == null ||
                AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/ApprovedPreviewCalibratedOFF.png") == null)
                LuoPreviewArtworkBuilder.Build();
            font = GetOrCreateFont(FontPath, "NotoSansCJKsc-Regular.otf", "LuoApprovedSans");
            var bold = GetOrCreateFont(BoldFontPath, "NotoSansCJKsc-Bold.otf", "LuoApprovedSansBold");

            var root = New("LuoApprovedMenuView", null, 0, 0, 1672, 941);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            root.AddComponent<CanvasGroup>();
            var viewComponent = root.AddComponent<LuoApprovedMenuView>();
            viewComponent.SetHomeBoldFont(bold);
            viewComponent.SetRegularFont(font);
            var bg = Graphic(root.transform, "BlackBackground", 0, 0, 1672, 941, Black, false);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            var stage = New("Stage", root.transform, 0, 0, 1672, 941).transform;
            var art = New("HomeArtwork", stage, 0, 0, 1672, 941).AddComponent<RawImage>();
            art.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/ApprovedMenuArtwork.png");
            art.raycastTarget = false;
            var bleedRoot = New("ArtworkBleed", root.transform, 0, 0, 1672, 941);
            bleedRoot.transform.SetSiblingIndex(1);
            var bleedRect = (RectTransform)bleedRoot.transform;
            bleedRect.anchorMin = Vector2.zero; bleedRect.anchorMax = Vector2.one;
            bleedRect.offsetMin = bleedRect.offsetMax = Vector2.zero;
            bleedRoot.AddComponent<LuoMenuArtworkBleed>().Configure(art.texture, (RectTransform)stage);
            var home = New("Home", stage, 0, 0, 1672, 941).transform;
            Mark(home, "Brand", 72, 91, 145, 49, White, LuoMenuMark.Mark.Brand);
            Outline(home, "BrandFrame1", 231, 74, 23, 23, White);
            Outline(home, "BrandFrame2", 244, 64, 22, 22, White);
            Graphic(home, "BrandPixel", 245, 75, 9, 9, Orange);
            int[] stageCenters = { 514, 654, 798, 944, 1090, 1237, 1387, 1536 };
            float[] labelOffsets = { -1, -1, .5f, 1, 2, 1, -.5f, 1.5f };
            for (int i = 0; i < 8; i++)
            {
                float x = stageCenters[i] * 1672f / 1670f;
                var glyph = New("StageGlyph" + i, home, (stageCenters[i] - 38) * 1672f / 1670f, 797, 76 * 1672f / 1670f, 74).transform;
                glyph.gameObject.AddComponent<CanvasRenderer>();
                var stageGlyph = glyph.gameObject.AddComponent<LuoStageGlyph>();
                stageGlyph.Stage = i;
                stageGlyph.Artwork = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/HomeStage" + i.ToString("00") + ".png");
                stageGlyph.color = Color.white; stageGlyph.raycastTarget = false;
                var stageCaption = Text(home, "StageName" + i, new[] { "顶点", "网格", "光栅化", "法线", "深度", "光照", "折射", "呈现" }[i],
                    x - 65 + labelOffsets[i], 866, 130, 36, 20, i == 2 ? Orange : White, false, TextAlignmentOptions.Center);
                LuoApprovedMenuView.SetTextFont(stageCaption, font);
            }
            var secondary = New("Secondary", stage, 0, 0, 1672, 941).transform;
            Mark(secondary, "Brand", 72, 44, 160, 54, White, LuoMenuMark.Mark.Brand);
            Graphic(secondary, "BrandDivider", 275, 47, 2, 44, Line);
            var heading = Text(secondary, "Heading", "", 315, 34, 790, 68, 46, White);
            LuoApprovedMenuView.SetTextFont(heading, font);
            heading.rectTransform.localScale = new Vector3(1.025f, 1, 1);
            var code = Text(secondary, "Code", "", 1240, 40, 376, 45, 18, White, false, TextAlignmentOptions.MidlineRight);
            code.characterSpacing = 61;
            Graphic(secondary, "TabRule", 64, 191, 1548, 1.5f, Line);
            var tabs = New("Tabs", secondary, 77, 124, 1544, 68).transform;
            CreateCatalogBrowser(secondary);
            var list = New("List", secondary, 75, 244, 704, 514);
            var scroll = list.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 55;
            var viewport = New("Viewport", list.transform, 0, 0, 704, 514);
            viewport.AddComponent<RectMask2D>();
            var content = New("Content", viewport.transform, 0, 0, 704, 512);
            scroll.viewport = (RectTransform)viewport.transform; scroll.content = (RectTransform)content.transform;
            Graphic(secondary, "FocusDash", 56, 279, 28, 3, Orange).gameObject.SetActive(false);
            var search = New("Search", secondary, 75, 238, 704, 56);
            Graphic(search.transform, "FieldBackground", 0, 0, 704, 54, new Color(.02f, .02f, .02f, 1), true);
            Graphic(search.transform, "FieldRule", 0, 53, 704, 1.5f, Line);
            var input = search.AddComponent<TMP_InputField>();
            // TMP creates its caret and selection as the first sibling of the text.
            // Keep the opaque background outside that sibling group.
            var textArea = New("TextArea", search.transform, 14, 0, 675, 54);
            textArea.AddComponent<RectMask2D>();
            var inputText = Text(textArea.transform, "Text", "", 0, 0, 675, 54, 27, White, false, TextAlignmentOptions.Left);
            var placeholder = Text(textArea.transform, "Placeholder", "搜索", 0, 0, 675, 54, 25, new Color(.6f,.6f,.6f), false, TextAlignmentOptions.Left);
            input.textComponent = inputText; input.placeholder = placeholder; input.textViewport = (RectTransform)textArea.transform;
            input.customCaretColor = true; input.caretColor = White; input.caretWidth = 2;
            input.selectionColor = new Color(1f, .51f, 0f, .42f);
            search.SetActive(false);
            var preview = New("Preview", secondary, 859, 237, 746, 560).transform;
            var previewArt = New("Artwork", preview, 0, 0, 746, 431).AddComponent<RawImage>();
            string previewPath = Art + "/ApprovedPreviewArtwork.png";
            var previewImporter = AssetImporter.GetAtPath(previewPath) as TextureImporter;
            if (previewImporter != null && previewImporter.wrapMode != TextureWrapMode.Clamp)
            {
                previewImporter.wrapMode = TextureWrapMode.Clamp;
                previewImporter.SaveAndReimport();
            }
            previewArt.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(previewPath);
            previewArt.uvRect = new Rect(0, 0, 1, 1);
            previewArt.raycastTarget = false;
            var image = New("Image", preview, 0, 0, 746, 431).AddComponent<Image>();
            image.preserveAspect = true; image.raycastTarget = false;
            Text(preview, "PlaceholderLabel", "", 100, 180, 545, 60, 24, new Color(.65f,.65f,.65f), false, TextAlignmentOptions.Center);
            var corners = New("Corners", preview, 0, 0, 746, 431).transform;
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 0 : 726, y = i < 2 ? 0 : 411;
                Graphic(corners, "H" + i, x, i < 2 ? y : 429, i % 2 == 0 ? 20 : 19, 2, White);
                Graphic(corners, "V" + i, i % 2 == 0 ? x : 744, y, 2, 20, White);
            }
            Text(preview, "Title", "", 4, 463, 736, 48, 31, White);
            var body = New("Body", preview, 4, 515, 736, 100);
            var bodyScroll = body.AddComponent<ScrollRect>(); bodyScroll.horizontal = false; bodyScroll.vertical = true;
            bodyScroll.movementType = ScrollRect.MovementType.Clamped;
            body.AddComponent<RectMask2D>();
            var bodyText = Text(body.transform, "Content", "", 0, 0, 736, 100, 24, new Color(.78f,.78f,.78f), false, TextAlignmentOptions.TopLeft);
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            var fitter = bodyText.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bodyScroll.viewport = (RectTransform)body.transform; bodyScroll.content = bodyText.rectTransform;
            Text(preview, "Note", "", 530, 8, 203, 32, 16, White, false, TextAlignmentOptions.MidlineRight);
            var carousel = New("Carousel", preview, 0, 0, 746, 431);
            var carouselHit = carousel.AddComponent<Image>(); carouselHit.color = new Color(0, 0, 0, 0); carouselHit.raycastTarget = true;
            carousel.AddComponent<LuoPreviewCarousel>();
            Mark(carousel.transform, "Left", 14, 194, 40, 40, White, LuoMenuMark.Mark.Left);
            Mark(carousel.transform, "Right", 691, 194, 40, 40, White, LuoMenuMark.Mark.Right);
            Text(carousel.transform, "Counter", "", 302, 389, 141, 32, 20, White, false, TextAlignmentOptions.Center);
            carousel.SetActive(false);
            CreateComparison(preview);
            Graphic(secondary, "FooterRule", 64, 831, 1548, 1.5f, Line);
            New("Footer", secondary, 64, 847, 1548, 62);
            var overlay = New("Overlay", stage, 0, 0, 1672, 941);
            Graphic(overlay.transform, "Shade", 0, 0, 1672, 941, new Color(0, 0, 0, .96f), true);
            Graphic(overlay.transform, "TopRule", 480, 322, 712, 1.5f, Line);
            Text(overlay.transform, "Title", "", 520, 258, 640, 55, 36, White);
            Text(overlay.transform, "Message", "", 520, 345, 640, 100, 25, White, false, TextAlignmentOptions.TopLeft);
            var popup = New("List", overlay.transform, 520, 350, 600, 490);
            popup.AddComponent<RectMask2D>();
            var popupScroll = popup.AddComponent<ScrollRect>();
            popupScroll.horizontal = false; popupScroll.vertical = true;
            popupScroll.movementType = ScrollRect.MovementType.Clamped;
            popupScroll.scrollSensitivity = 108; popupScroll.inertia = false;
            var popupContent = New("Content", popup.transform, 0, 0, 600, 490);
            popupScroll.viewport = (RectTransform)popup.transform;
            popupScroll.content = (RectTransform)popupContent.transform;
            overlay.SetActive(false);
            var template = New("ItemTemplate", stage, 0, 0, 704, 73);
            var hit = template.AddComponent<Image>(); hit.color = new Color(0,0,0,0); hit.raycastTarget = true;
            template.AddComponent<LuoApprovedMenuItem>();
            Text(template.transform, "Label", "", 28, 0, 380, 72, 31, White);
            Text(template.transform, "Value", "", 430, 0, 260, 72, 31, White, false, TextAlignmentOptions.Center);
            Mark(template.transform, "Left", 429.5f, 24, 34, 26, White, LuoMenuMark.Mark.Left);
            Mark(template.transform, "Right", 660.25f, 24, 34, 26, White, LuoMenuMark.Mark.Right);
            Mark(template.transform, "Check", 606, 23, 30, 26, Orange, LuoMenuMark.Mark.Check).gameObject.SetActive(false);
            Graphic(template.transform, "Rule", 0, 71, 704, 1.5f, RowLine);
            Graphic(template.transform, "Dash", -20, 35, 28, 3, Orange);
            var track = Graphic(template.transform, "Track", 405, 35, 208, 2, White).transform;
            var knob = Graphic(track, "Knob", 0, 0, 6, 17, White).rectTransform;
            knob.anchorMin = knob.anchorMax = new Vector2(.5f,.5f); knob.pivot = new Vector2(.5f,.5f);
            knob.anchoredPosition = Vector2.zero; knob.sizeDelta = new Vector2(6,17);
            var keycap = New("Keycap", template.transform, 0, 16, 56, 30).transform;
            var frame = Mark(keycap, "Frame", 0, 0, 56, 30, White, LuoMenuMark.Mark.KeyFrame);
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
            var keyText = Text(keycap, "KeyText", "", 0, 0, 56, 30, 17, White, false, TextAlignmentOptions.Center);
            keyText.rectTransform.anchorMin = Vector2.zero; keyText.rectTransform.anchorMax = Vector2.one;
            keyText.rectTransform.offsetMin = keyText.rectTransform.offsetMax = Vector2.zero;
            Mark(keycap, "KeyReturn", 15, 4, 26, 22, White, LuoMenuMark.Mark.Return);
            var trail = New("Trail", template.transform, 0, 0, 64, 64).transform;
            for (int i = 0; i < LuoApprovedMenuItem.HomeTrailPixelCount; i++)
            {
                var pixel = LuoApprovedMenuItem.HomeTrailPixel(i);
                Graphic(trail, "Pixel" + i, pixel.x, pixel.y, pixel.z, pixel.w, Orange);
            }
            template.SetActive(false);
            secondary.gameObject.SetActive(false);
            var view = PrefabUtility.SaveAsPrefabAsset(root, ViewPath);
            Object.DestroyImmediate(root);
            var shell = PrefabUtility.LoadPrefabContents(ShellPath);
            try
            {
                var old = shell.transform.Find("ApprovedMenuView");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(view, shell.transform);
                instance.name = "ApprovedMenuView";
                var rect = (RectTransform)instance.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shell); }
            AssetDatabase.SaveAssets();
            return "Approved menu prefab installed";
        }

        public static GameObject CreateComparison(Transform preview)
        {
            if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var root = New("Comparison", preview, 0, 0, 746, 431);
            var hit = root.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            root.AddComponent<LuoPreviewComparison>();
            void Frame(Transform parent, string name, string file)
            {
                var image = New(name, parent, 0, 0, 746, 431).AddComponent<RawImage>();
                image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + file + ".png");
                if (image.texture == null) throw new System.InvalidOperationException("Missing comparison frame " + file);
                image.raycastTarget = false;
            }
            Frame(root.transform, "TAAFrame", "ApprovedPreviewCalibratedTAA");
            var clip = New("LeftClip", root.transform, 0, 0, 361, 431);
            clip.AddComponent<RectMask2D>();
            Frame(clip.transform, "OFFFrame", "ApprovedPreviewCalibratedOFF");
            Graphic(root.transform, "Divider", 360.25f, 0, 1.5f, 431, new Color(1, 1, 1, .85f));
            Mark(root.transform, "Handle", 354.5f, 237.5f, 13, 13, White, LuoMenuMark.Mark.Dot);
            var off = Text(root.transform, "OFFLabel", "OFF", 20, 4, 100, 30, 18, White);
            var taa = Text(root.transform, "TAALabel", "TAA", 625, 4, 100, 30, 18, White, false, TextAlignmentOptions.MidlineRight);
            off.characterSpacing = taa.characterSpacing = 3;
            root.transform.SetSiblingIndex(preview.Find("Corners").GetSiblingIndex());
            root.SetActive(false);
            return root;
        }

        private static TMP_FontAsset GetOrCreateFont(string path, string sourceName, string assetName, int atlasSize = 1024)
        {
            var result = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (result != null) return result;
            var source = AssetDatabase.LoadAssetAtPath<Font>(Art + "/" + sourceName);
            if (source == null) throw new System.InvalidOperationException("Approved Chinese font has not imported: " + sourceName);
            result = TMP_FontAsset.CreateFontAsset(source, 90, 8, GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, true);
            result.name = assetName;
            var serializedFont = new SerializedObject(result);
            serializedFont.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serializedFont.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(result, path);
            AssetDatabase.AddObjectToAsset(result.material, result);
            foreach (var texture in result.atlasTextures)
                if (texture != null) AssetDatabase.AddObjectToAsset(texture, result);
            EditorUtility.SetDirty(result);
            AssetDatabase.SaveAssets();
            return result;
        }

        [MenuItem("LUO/Game Framework/Update Catalog Browser Prefab")]
        public static void UpdateCatalogBrowserPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ViewPath);
            try
            {
                var secondary = root.transform.Find("Stage/Secondary");
                if (secondary == null) throw new System.InvalidOperationException("Menu secondary page not found.");
                if (secondary.Find("CategoryBrowser") == null)
                {
                    CreateCatalogBrowser(secondary);
                    PrefabUtility.SaveAsPrefabAsset(root, ViewPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void CreateCatalogBrowser(Transform secondary)
        {
            var browser = New("CategoryBrowser", secondary, 75, 244, 355, 514);
            var hit = browser.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            var scroll = browser.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 55;
            var viewport = New("Viewport", browser.transform, 0, 0, 355, 514);
            viewport.AddComponent<RectMask2D>();
            var content = New("Content", viewport.transform, 0, 0, 355, 514);
            scroll.viewport = (RectTransform)viewport.transform; scroll.content = (RectTransform)content.transform;
            var headers = New("CatalogHeaders", secondary, 0, 0, 1672, 941);
            var heading = secondary.Find("Heading").GetComponent<TMP_Text>();
            void Header(string name, float x, float width)
            {
                var label = Object.Instantiate(heading, headers.transform, false);
                label.name = name; label.text = name; label.fontSize = 24; label.color = White;
                label.fontStyle = FontStyles.Normal; label.characterSpacing = 0; label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.rectTransform.localScale = Vector3.one;
                LuoApprovedMenuView.Place(label.rectTransform, x, 124, width, 62);
            }
            Header("Categories", 75, 355); Header("Levels", 463, 550); Header("Details", 1050, 540);
            browser.SetActive(false); headers.SetActive(false);
        }

        private static GameObject New(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            LuoApprovedMenuView.Place((RectTransform)go.transform, x, y, w, h);
            return go;
        }
        private static Image Graphic(Transform parent, string name, float x, float y, float w, float h, Color color, bool raycast = false)
        {
            var image = New(name, parent, x, y, w, h).AddComponent<Image>();
            image.color = color; image.raycastTarget = raycast;
            return image;
        }
        private static LuoMenuMark Mark(Transform parent, string name, float x, float y, float w, float h, Color color, LuoMenuMark.Mark shape)
        {
            var go = New(name, parent, x, y, w, h);
            go.AddComponent<CanvasRenderer>();
            var mark = go.AddComponent<LuoMenuMark>();
            mark.Shape = shape; mark.color = color; mark.raycastTarget = false;
            return mark;
        }
        private static TMP_Text Text(Transform parent, string name, string text, float x, float y, float w, float h, float size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = New(name, parent, x, y, w, h).AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = alignment; label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }
        private static void Outline(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var r = New(name, parent, x, y, w, h).transform;
            Graphic(r, "Top", 0, 0, w, 1.5f, color); Graphic(r, "Bottom", 0, h-1.5f, w, 1.5f, color);
            Graphic(r, "Left", 0, 0, 1.5f, h, color); Graphic(r, "Right", w-1.5f, 0, 1.5f, h, color);
        }
    }
}
#endif
