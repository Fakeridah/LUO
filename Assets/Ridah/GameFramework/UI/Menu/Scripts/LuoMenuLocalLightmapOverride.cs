using System;
using UnityEngine;

namespace LUO.GameFramework.UI
{
    /// <summary>
    /// Applies the locally copied legacy lightmap to the menu background while
    /// keeping the scene's renderer bake data and asset references under Ridah.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("LUO/Menu/Local Lightmap Override")]
    public sealed class LuoMenuLocalLightmapOverride : MonoBehaviour
    {
        [SerializeField, Min(0)] private int lightmapIndex;
        [SerializeField] private Texture2D colorMap;
        [SerializeField] private Texture2D directionalMap;

        [NonSerialized] private LightmapData[] previousMaps;
        [NonSerialized] private bool applied;

        private void OnEnable()
        {
            TryApply();
        }

        private void OnValidate()
        {
            TryApply();
        }

        private void Update()
        {
            // Scene lightmaps can arrive just after ExecuteAlways.OnEnable.
            if (!applied)
                TryApply();
        }

        private void OnDisable()
        {
            if (!Application.isPlaying && applied && previousMaps != null)
            {
                var current = LightmapSettings.lightmaps;
                if (current != null && lightmapIndex >= 0 && lightmapIndex < current.Length &&
                    current[lightmapIndex] != null &&
                    current[lightmapIndex].lightmapColor == colorMap &&
                    (directionalMap == null || current[lightmapIndex].lightmapDir == directionalMap))
                {
                    LightmapSettings.lightmaps = previousMaps;
                }
            }

            previousMaps = null;
            applied = false;
        }

        private void TryApply()
        {
            if (!isActiveAndEnabled || colorMap == null)
                return;

            var current = LightmapSettings.lightmaps;
            if (current == null || lightmapIndex < 0 || lightmapIndex >= current.Length)
                return;

            if (previousMaps == null)
                previousMaps = Clone(current);

            var replacement = Clone(current);
            if (replacement[lightmapIndex] == null)
                replacement[lightmapIndex] = new LightmapData();

            replacement[lightmapIndex].lightmapColor = colorMap;
            if (directionalMap != null)
                replacement[lightmapIndex].lightmapDir = directionalMap;

            LightmapSettings.lightmaps = replacement;
            applied = true;
        }

        private static LightmapData[] Clone(LightmapData[] source)
        {
            var clone = new LightmapData[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                var item = source[i];
                clone[i] = item == null
                    ? new LightmapData()
                    : new LightmapData
                    {
                        lightmapColor = item.lightmapColor,
                        lightmapDir = item.lightmapDir,
                        shadowMask = item.shadowMask
                    };
            }

            return clone;
        }
    }
}
