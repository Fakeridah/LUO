#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LUO.GameFramework
{
    public static class LuoPreviewArtworkBuilder
    {
        private const string Art = "Assets/Ridah/GameFramework/UI/Menu/Art/Approved/";

        // Keep the approved half of each image intact. The other half uses the
        // measured difference between the two independently rendered URP samples.
        [MenuItem("LUO/Menu/Calibrate approved preview artwork")]
        public static void Build()
        {
            Texture2D Load(string name)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(Art + name + ".png")))
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                    throw new InvalidOperationException("Cannot read " + name);
                }
                return texture;
            }

            void Save(string name, Color32[] pixels, int width, int height)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try
                {
                    texture.SetPixels32(pixels);
                    texture.Apply(false, false);
                    File.WriteAllBytes(Art + name + ".png", texture.EncodeToPNG());
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
                AssetDatabase.ImportAsset(Art + name + ".png", ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            Texture2D source = null, off = null, taa = null;
            try
            {
                source = Load("ApprovedPreviewArtwork");
                off = Load("ApprovedPreviewOFF");
                taa = Load("ApprovedPreviewTAA");
                int width = source.width, height = source.height;
                if (width != 746 || height != 431 || off.width != width || taa.width != width ||
                    off.height != height || taa.height != height)
                    throw new InvalidOperationException("Preview sample sizes do not match");
                var original = source.GetPixels32();
                var offPixels = off.GetPixels32();
                var taaPixels = taa.GetPixels32();
                var resultOff = new Color32[original.Length];
                var resultTaa = new Color32[original.Length];
                byte Clamp(int value) => (byte)Mathf.Clamp(value, 0, 255);
                for (int i = 0; i < original.Length; i++)
                {
                    var p = original[i]; var o = offPixels[i]; var t = taaPixels[i];
                    var delta = i % width < 361
                        ? new Color32(Clamp(p.r + t.r - o.r), Clamp(p.g + t.g - o.g), Clamp(p.b + t.b - o.b), 255)
                        : new Color32(Clamp(p.r + o.r - t.r), Clamp(p.g + o.g - t.g), Clamp(p.b + o.b - t.b), 255);
                    resultOff[i] = i % width < 361 ? p : delta;
                    resultTaa[i] = i % width < 361 ? delta : p;
                }
                Save("ApprovedPreviewCalibratedOFF", resultOff, width, height);
                Save("ApprovedPreviewCalibratedTAA", resultTaa, width, height);
            }
            finally
            {
                if (source != null) UnityEngine.Object.DestroyImmediate(source);
                if (off != null) UnityEngine.Object.DestroyImmediate(off);
                if (taa != null) UnityEngine.Object.DestroyImmediate(taa);
            }
        }
    }
}
#endif
