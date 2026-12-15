using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LUO.EditorTools
{
    /// <summary>Creates the dynamic CJK fallback used by the runtime framework UI.</summary>
    public static class BuildLuoCjkFontAsset
    {
        private const string SourcePath = "Assets/Ridah/RidahUI/TextMesh Pro/Fonts/SIMKAI.TTF";
        private const string AssetPath = "Assets/Ridah/GameFramework/Resources/LuoCjkFont.asset";
        private const string FrameworkFontPath = "Assets/Ridah/GameFramework/Resources/LuoFrameworkFont.asset";

        public static string Build()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (existing != null)
                return "LUO CJK fallback already exists: " + AssetPath;

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (source == null)
                throw new System.InvalidOperationException("CJK source font not found: " + SourcePath);

            var font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (font == null)
                throw new System.InvalidOperationException("TextMesh Pro could not create a dynamic font asset from " + SourcePath);

            font.name = "LuoCjkFont";
            AssetDatabase.CreateAsset(font, AssetPath);
            if (font.atlasTextures != null)
                foreach (var texture in font.atlasTextures)
                    if (texture != null) AssetDatabase.AddObjectToAsset(texture, font);
            if (font.material != null) AssetDatabase.AddObjectToAsset(font.material, font);

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Created dynamic CJK fallback from " + SourcePath + " at " + AssetPath;
        }

        public static string Audit()
        {
            var font = Resources.Load<TMP_FontAsset>("LuoCjkFont");
            if (font == null) throw new System.InvalidOperationException("Resources.Load could not find LuoCjkFont.");
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                throw new System.InvalidOperationException("LuoCjkFont must use a dynamic atlas.");
            if (font.sourceFontFile == null || font.sourceFontFile.name != "SIMKAI")
                throw new System.InvalidOperationException("LuoCjkFont must reference the project's SIMKAI font.");
            if (font.material == null || font.atlasTextures == null || font.atlasTextures.Length == 0)
                throw new System.InvalidOperationException("LuoCjkFont is missing its material or atlas texture.");
            var combined = Resources.Load<TMP_FontAsset>("LuoFrameworkFont");
            if (combined == null || combined.fallbackFontAssetTable == null || !combined.fallbackFontAssetTable.Contains(font))
                throw new System.InvalidOperationException("LuoFrameworkFont is missing its CJK fallback.");
            return "LUO font audit passed: dynamic SIMKAI fallback and reusable composite framework font.";
        }

        public static string BuildFrameworkFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFontPath);
            if (existing != null) return "LUO framework font already exists: " + FrameworkFontPath;

            var baseFont = TMP_Settings.defaultFontAsset;
            var cjkFallback = Resources.Load<TMP_FontAsset>("LuoCjkFont");
            if (baseFont == null || cjkFallback == null)
                throw new System.InvalidOperationException("The default TMP font or LuoCjkFont fallback is unavailable.");

            var font = UnityEngine.Object.Instantiate(baseFont);
            font.name = "LuoFrameworkFont";
            font.fallbackFontAssetTable = font.fallbackFontAssetTable == null
                ? new System.Collections.Generic.List<TMP_FontAsset>()
                : new System.Collections.Generic.List<TMP_FontAsset>(font.fallbackFontAssetTable);
            if (!font.fallbackFontAssetTable.Contains(cjkFallback)) font.fallbackFontAssetTable.Add(cjkFallback);
            AssetDatabase.CreateAsset(font, FrameworkFontPath);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Created reusable composite framework font at " + FrameworkFontPath;
        }
    }
}
