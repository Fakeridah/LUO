using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string pointId = "start";
        public string PointId => pointId;
    }
}
