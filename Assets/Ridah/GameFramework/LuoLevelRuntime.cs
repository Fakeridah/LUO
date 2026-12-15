using System;
using System.Linq;
using RidahFPS.Controllers;
using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoLevelRuntime : MonoBehaviour
    {
        [SerializeField] private string levelId;
        public string LevelId => levelId;
        private Transform startPoint;
        private bool finishDisabled;

        private void Start() => LuoGameServices.Ensure().RegisterLevel(this);

        public bool RestoreCheckpoint(string checkpointId)
        {
            if (string.IsNullOrWhiteSpace(checkpointId)) return false;
            var checkpoint = FindObjectsByType<LuoCheckpointAnchor>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.CheckpointId == checkpointId);
            return checkpoint != null && MovePlayer(checkpoint.transform);
        }

        public bool RestoreStart(string preferredPointId = "start")
        {
            var checkpoint = FindObjectsByType<LuoCheckpointAnchor>(FindObjectsSortMode.None)
                .FirstOrDefault(x => string.Equals(x.CheckpointId, preferredPointId, StringComparison.OrdinalIgnoreCase));
            if (checkpoint != null) return MovePlayer(checkpoint.transform);
            startPoint = FindObjectsByType<LuoSpawnPoint>(FindObjectsSortMode.None)
                .FirstOrDefault(x => string.Equals(x.PointId, preferredPointId, StringComparison.OrdinalIgnoreCase))?.transform;
            startPoint ??= FindObjectsByType<LuoSpawnPoint>(FindObjectsSortMode.None)
                .FirstOrDefault(x => string.Equals(x.PointId, "start", StringComparison.OrdinalIgnoreCase))?.transform;
            return startPoint != null && MovePlayer(startPoint);
        }

        public void DisableFinishTriggers()
        {
            if (finishDisabled) return;
            finishDisabled = true;
            foreach (var finish in FindObjectsByType<LuoFinishTrigger>(FindObjectsSortMode.None)) finish.enabled = false;
        }

        private bool MovePlayer(Transform target)
        {
            var runtime = GokzRuntime.Instance;
            var movement = runtime != null ? runtime.Player : FindFirstObjectByType<LZM>();
            if (movement == null || target == null) return false;
            var controller = movement.GetComponent<CharacterController>();
            bool wasEnabled = controller != null && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            movement.transform.SetPositionAndRotation(target.position, target.rotation);
            movement.MoveData.Velocity = Vector3.zero;
            movement.MoveData.Origin = target.position;
            if (wasEnabled) controller.enabled = true;
            runtime?.SaveCurrentLocation();
            return true;
        }
    }
}
