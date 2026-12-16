using System;
using UnityEngine;

namespace LUO.GameFramework
{
    [Serializable]
    public sealed class LuoAtlasCategoryDefinition
    {
        public string stableId;
        public string nameZh;
        public string nameEn;
        public int sortOrder;

        public string GetName(bool english) => english && !string.IsNullOrWhiteSpace(nameEn) ? nameEn : nameZh;
    }
}
