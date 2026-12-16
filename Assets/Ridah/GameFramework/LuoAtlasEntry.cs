using System;
using UnityEngine;

namespace LUO.GameFramework
{
    [CreateAssetMenu(fileName = "LuoAtlasEntry", menuName = "LUO/Game Framework/Atlas Entry")]
    public sealed class LuoAtlasEntry : ScriptableObject
    {
        [Header("Identity")]
        public string entryId;
        public string indexNumber;
        public string categoryId;
        public int sortOrder;
        public string nameZh;
        public string nameEn;
        public string abbreviation;
        public string[] searchAliases = Array.Empty<string>();

        [Header("Article")]
        [TextArea(2, 4)] public string summaryZh;
        [TextArea(2, 4)] public string summaryEn;
        [TextArea(5, 12)] public string principleZh;
        [TextArea(5, 12)] public string principleEn;
        [TextArea(2, 6)] public string keyParametersZh;
        [TextArea(2, 6)] public string keyParametersEn;
        [TextArea(1, 4)] public string referencesZh;
        [TextArea(1, 4)] public string referencesEn;
        public Sprite illustration;
        public string[] relatedTerms = Array.Empty<string>();

        [Header("Relationships")]
        public string[] relatedLevelIds = Array.Empty<string>();
        public string[] relatedEntryIds = Array.Empty<string>();
        public string[] prerequisiteLevelIds = Array.Empty<string>();
        public bool visible = true;

        public string GetName(bool english) => english && !string.IsNullOrWhiteSpace(nameEn) ? nameEn : nameZh;
        public string GetSummary(bool english) => english && !string.IsNullOrWhiteSpace(summaryEn) ? summaryEn : summaryZh;
        public string GetPrinciple(bool english) => english && !string.IsNullOrWhiteSpace(principleEn) ? principleEn : principleZh;
        public string GetKeyParameters(bool english) => english && !string.IsNullOrWhiteSpace(keyParametersEn) ? keyParametersEn : keyParametersZh;
        public string GetReferences(bool english) => english && !string.IsNullOrWhiteSpace(referencesEn) ? referencesEn : referencesZh;
    }
}
