using RidahFPS.Controllers;
using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoCheckpointAnchor : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "checkpoint-1";
        public string CheckpointId => checkpointId;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<LZM>() == null) return;
            var services = LuoGameServices.Instance;
            if (services == null || services.CurrentLevel == null || !services.CurrentLevel.saveCheckpoints ||
                !services.SessionOptions.autoSave) return;
            if (services.Progress.CurrentCheckpointId == checkpointId) return;
            services.Progress.SetCheckpoint(services.CurrentLevel.stableId, checkpointId);
            GokzRuntime.Instance?.SaveCurrentLocation();
            services.UI.Notify("检查点已保存。", false);
        }
    }
}
