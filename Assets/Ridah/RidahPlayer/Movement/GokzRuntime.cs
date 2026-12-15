using System;
using System.Collections.Generic;
using UnityEngine;

namespace RidahFPS.Controllers
{
    public enum GokzMode
    {
        // Keep the same numeric order as gokz-core's Mode enum. This matters
        // when a map/profile stores a mode as an integer.
        Vanilla = 0,
        SimpleKz = 1,
        KzTimer = 2
    }

    public enum GokzRunState
    {
        Stopped,
        Running,
        Paused,
        Finished
    }

    [Serializable]
    public struct GokzSaveLocation
    {
        public bool valid;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public Vector3 viewAngles;
        public bool hasViewAngles;
        public int course;
        public int checkpoint;
    }

    [Serializable]
    public struct GokzCheckpoint
    {
        public int index;
        public int course;
        public Vector3 position;
        public Vector3 viewAngles;
        public Vector3 ladderNormal;
        public Transform groundTransform;
        public bool grounded;
        public bool onLadder;
    }

    /// <summary>
    /// Unity runtime equivalent of the portable parts of gokz-core:
    /// mode selection, map run state, timer, course/checkpoint events and
    /// saveloc. SourceMod-only networking, Steam and database calls are not
    /// silently faked here; their local Unity equivalents use these events.
    /// </summary>
    [AddComponentMenu("Ridah/GOKZ Runtime")]
    public sealed class GokzRuntime : MonoBehaviour
    {
        private const float BhopNoCheckpointTime = 0.15f;

        public static GokzRuntime Instance { get; private set; }

        [Header("GOKZ mode")]
        [SerializeField] private GokzMode mode = GokzMode.KzTimer;
        [SerializeField] private LZM player;
        [SerializeField] private bool autoStartOnStartZone = true;
        [SerializeField] private bool startTimerOnSpawn = false;

        [Header("Run state")]
        [SerializeField] private GokzRunState runState = GokzRunState.Stopped;
        [SerializeField] private float runTime;
        [SerializeField] private int currentCourse;
        [SerializeField] private int currentCheckpoint;
        [SerializeField] private int teleportCount;
        [SerializeField] private bool runValid = true;
        [SerializeField] private GokzSaveLocation saveLocation;
        [SerializeField] private List<GokzCheckpoint> checkpoints = new List<GokzCheckpoint>();

        public GokzMode Mode => mode;
        public LZM Player => player;
        public GokzRunState RunState => runState;
        public float RunTime => runTime;
        public int CurrentCourse => currentCourse;
        public int CurrentCheckpoint => currentCheckpoint;
        public int TeleportCount => teleportCount;
        public bool RunValid => runValid;
        public GokzSaveLocation SaveLocation => saveLocation;
        public IReadOnlyList<GokzCheckpoint> Checkpoints => checkpoints;
        public bool TimerRunning => runState == GokzRunState.Running;
        public bool CanMakeCheckpoint
        {
            get
            {
                if (player == null ||
                    (runState == GokzRunState.Running && player.MoveData.antiCheckpoint) ||
                    player.MoveData.bhopTeleportTriggerCount > 0 ||
                    Time.unscaledTime - player.MoveData.lastTeleportTriggerTouchTime < BhopNoCheckpointTime)
                    return false;

                return player.GokzGrounded || player.MoveData.grounded || player.MoveData.climbingLadder;
            }
        }
        public bool CanTeleportToCheckpoint => player != null && checkpoints.Count > 0;
        public bool CanPreviousCheckpoint => CanTeleportToCheckpoint && currentCheckpoint > 1;
        public bool CanNextCheckpoint => CanTeleportToCheckpoint && currentCheckpoint < checkpoints.Count;
        public bool CanPause => runState == GokzRunState.Running && player != null && !player.MoveData.antiPause;
        public bool CanResume => runState == GokzRunState.Paused;

        public event Action<GokzMode> ModeChanged;
        public event Action RunStarted;
        public event Action RunPaused;
        public event Action RunResumed;
        public event Action RunStopped;
        public event Action<GokzRunResult> RunFinished;
        public event Action<int, int> CheckpointReached;
        public event Action<GokzCheckpoint> CheckpointMade;
        public event Action<GokzSaveLocation> Teleported;
        public event Action<GokzSaveLocation> SaveLocationChanged;

        private bool _moveEnabledBeforePause;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolvePlayer();
            if (startTimerOnSpawn)
                StartRun();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void FixedUpdate()
        {
            ResolvePlayer();
            if (runState == GokzRunState.Running)
                runTime += SourceMovementCore.EffectiveTickInterval;
        }

        public void SetMode(GokzMode newMode)
        {
            if (mode == newMode)
                return;

            mode = newMode;
            ModeChanged?.Invoke(mode);
        }

        public void StartRun()
        {
            StartRun(currentCourse);
        }

        public void StartRun(int course)
        {
            ResolvePlayer();
            if (runState == GokzRunState.Paused && player != null)
                player.MoveEnabled = _moveEnabledBeforePause;
            currentCourse = Mathf.Max(0, course);
            runTime = 0f;
            currentCheckpoint = 0;
            teleportCount = 0;
            runValid = true;
            checkpoints.Clear();
            runState = GokzRunState.Running;
            RunStarted?.Invoke();
        }

        public void PauseRun()
        {
            if (runState != GokzRunState.Running || player != null && player.MoveData.antiPause)
                return;

            _moveEnabledBeforePause = player == null || player.MoveEnabled;
            if (player != null)
                player.MoveEnabled = false;
            runState = GokzRunState.Paused;
            RunPaused?.Invoke();
        }

        public void ResumeRun()
        {
            if (runState != GokzRunState.Paused)
                return;

            if (player != null)
                player.MoveEnabled = _moveEnabledBeforePause;
            runState = GokzRunState.Running;
            RunResumed?.Invoke();
        }

        public void StopRun()
        {
            if (runState == GokzRunState.Stopped)
                return;

            if (player != null)
                player.MoveEnabled = true;
            runState = GokzRunState.Stopped;
            RunStopped?.Invoke();
        }

        public void ResetRun()
        {
            runTime = 0f;
            currentCheckpoint = 0;
            teleportCount = 0;
            runValid = true;
            runState = GokzRunState.Stopped;
            saveLocation = default;
            checkpoints.Clear();
            if (player != null)
                player.MoveEnabled = true;
        }

        public void SaveCurrentLocation()
        {
            ResolvePlayer();
            if (player == null)
                return;

            saveLocation = new GokzSaveLocation
            {
                valid = true,
                position = player.transform.position,
                rotation = player.transform.rotation,
                velocity = player.MoveData.Velocity,
                course = currentCourse,
                checkpoint = currentCheckpoint
            };
            SaveLocationChanged?.Invoke(saveLocation);
        }

        public bool TeleportToSavedLocation()
        {
            ResolvePlayer();
            if (player == null || !saveLocation.valid)
                return false;

            TeleportPlayer(saveLocation);
            currentCourse = saveLocation.course;
            currentCheckpoint = saveLocation.checkpoint;
            teleportCount++;
            runValid = false;
            Teleported?.Invoke(saveLocation);
            return true;
        }

        public bool ReturnToStart()
        {
            ResolvePlayer();
            if (player == null)
                return false;

            return TeleportToLocation(CaptureStartLocation(), 0);
        }

        public bool RestartRun()
        {
            ResolvePlayer();
            if (player == null)
                return false;

            int course = currentCourse;
            GokzSaveLocation start = CaptureStartLocation();
            TeleportPlayer(start);
            StartRun(course);
            Teleported?.Invoke(start);
            return true;
        }

        public bool MakeCheckpoint()
        {
            ResolvePlayer();
            if (!CanMakeCheckpoint)
                return false;

            bool grounded = player.GokzGrounded || player.MoveData.grounded;
            GokzCheckpoint checkpoint = new GokzCheckpoint
            {
                index = checkpoints.Count + 1,
                course = currentCourse,
                position = player.transform.position,
                viewAngles = CaptureViewAngles(),
                ladderNormal = player.MoveData.ladderNormal,
                groundTransform = grounded ? player.MoveData.groundTransform : null,
                grounded = grounded,
                onLadder = player.MoveData.climbingLadder
            };
            checkpoints.Add(checkpoint);
            currentCheckpoint = checkpoint.index;
            CheckpointMade?.Invoke(checkpoint);
            CheckpointReached?.Invoke(currentCourse, currentCheckpoint);
            return true;
        }

        public bool TeleportToCheckpoint(int checkpoint = -1)
        {
            ResolvePlayer();
            if (!CanTeleportToCheckpoint)
                return false;

            int target = checkpoint < 0
                ? (currentCheckpoint > 0 ? currentCheckpoint : checkpoints.Count)
                : checkpoint;
            target = Mathf.Clamp(target, 1, checkpoints.Count);
            GokzCheckpoint saved = checkpoints[target - 1];
            TeleportCheckpoint(saved, target);
            return true;
        }

        public bool PreviousCheckpoint()
        {
            return CanPreviousCheckpoint && TeleportToCheckpoint(currentCheckpoint - 1);
        }

        public bool NextCheckpoint()
        {
            return CanNextCheckpoint && TeleportToCheckpoint(currentCheckpoint + 1);
        }

        public void InvalidateRun()
        {
            runValid = false;
        }

        internal void HandleZone(GokzZone zone, LZM enteringPlayer)
        {
            if (player == null)
                player = enteringPlayer;
            if (enteringPlayer != player)
                return;

            currentCourse = zone.Course;
            switch (zone.ZoneType)
            {
                case GokzZoneType.Start:
                case GokzZoneType.StartButton:
                    if (autoStartOnStartZone)
                        StartRun(zone.Course);
                    break;
                case GokzZoneType.End:
                case GokzZoneType.EndButton:
                    if (runState == GokzRunState.Running || runState == GokzRunState.Paused)
                        FinishRun();
                    break;
                case GokzZoneType.Stop:
                    StopRun();
                    break;
                case GokzZoneType.Checkpoint:
                    if (zone.Checkpoint > currentCheckpoint)
                        currentCheckpoint = zone.Checkpoint;
                    CheckpointReached?.Invoke(currentCourse, currentCheckpoint);
                    break;
                case GokzZoneType.Reset:
                    ResetRun();
                    break;
                case GokzZoneType.Teleport:
                    enteringPlayer.MoveData.lastTeleportTriggerTouchTime = Time.unscaledTime;
                    if (zone.TeleportType != GokzTeleportType.Normal)
                        enteringPlayer.MoveData.bhopTeleportTriggerCount++;
                    BeginZoneTeleport(zone, enteringPlayer);
                    break;
                case GokzZoneType.AntiBhop:
                    enteringPlayer.MoveData.antiBhop = true;
                    break;
                case GokzZoneType.AntiCheckpoint:
                    enteringPlayer.MoveData.antiCheckpoint = true;
                    break;
                case GokzZoneType.AntiPause:
                    enteringPlayer.MoveData.antiPause = true;
                    break;
                case GokzZoneType.AntiJumpstats:
                    enteringPlayer.MoveData.antiJumpstats = true;
                    break;
                case GokzZoneType.BhopReset:
                    enteringPlayer.MoveData.Velocity = Vector3.ProjectOnPlane(
                        enteringPlayer.MoveData.Velocity,
                        enteringPlayer.MoveData.reverseGravity < 0f ? Vector3.down : Vector3.up);
                    break;
            }
        }

        internal void HandleZoneExit(GokzZone zone, LZM exitingPlayer)
        {
            if (exitingPlayer == null || player != exitingPlayer)
                return;

            switch (zone.ZoneType)
            {
                case GokzZoneType.AntiBhop:
                    exitingPlayer.MoveData.antiBhop = false;
                    break;
                case GokzZoneType.AntiCheckpoint:
                    exitingPlayer.MoveData.antiCheckpoint = false;
                    break;
                case GokzZoneType.AntiPause:
                    exitingPlayer.MoveData.antiPause = false;
                    break;
                case GokzZoneType.AntiJumpstats:
                    exitingPlayer.MoveData.antiJumpstats = false;
                    break;
                case GokzZoneType.Teleport:
                    if (zone.TeleportType != GokzTeleportType.Normal)
                    {
                        exitingPlayer.MoveData.bhopTeleportTriggerCount = Mathf.Max(
                            0,
                            exitingPlayer.MoveData.bhopTeleportTriggerCount - 1);
                    }
                    break;
            }
        }

        private void ResolvePlayer()
        {
            if (player != null)
                return;

            player = LZM.Player;
            if (player == null)
                player = FindFirstObjectByType<LZM>();
        }

        private GokzSaveLocation CaptureLocation(int checkpoint)
        {
            return new GokzSaveLocation
            {
                valid = true,
                position = player.transform.position,
                rotation = player.transform.rotation,
                velocity = player.MoveData.Velocity,
                course = currentCourse,
                checkpoint = checkpoint
            };
        }

        private GokzSaveLocation CaptureStartLocation()
        {
            return new GokzSaveLocation
            {
                valid = true,
                position = player._startPosition,
                rotation = player._startRotation,
                velocity = Vector3.zero,
                course = currentCourse,
                checkpoint = 0
            };
        }

        private bool TeleportToLocation(GokzSaveLocation location, int checkpoint)
        {
            if (!location.valid)
                return false;

            TeleportPlayer(location);
            currentCourse = location.course;
            currentCheckpoint = checkpoint;
            teleportCount++;
            runValid = false;
            Teleported?.Invoke(location);
            return true;
        }

        private void TeleportCheckpoint(GokzCheckpoint checkpoint, int targetIndex)
        {
            Quaternion bodyRotation = Quaternion.Euler(0f, checkpoint.viewAngles.y, 0f);
            player.transform.SetPositionAndRotation(checkpoint.position, bodyRotation);
            player.MoveData.Origin = checkpoint.position;
            player.ResetGoKzMovementState();
            player.MoveData.Velocity = Vector3.zero;

            // GOKZ checkpoints keep position, view, ground and ladder context.
            // They do not store velocity; clear the live velocity on TP too.
            player.MoveData.groundTransform = checkpoint.groundTransform;
            player.MoveData.grounded = checkpoint.grounded;
            player.MoveData.climbingLadder = checkpoint.onLadder;
            player.MoveData.ladderNormal = checkpoint.ladderNormal;
            player.MoveData.gameCodeMovedPlayer = true;

            currentCourse = checkpoint.course;
            currentCheckpoint = targetIndex;
            teleportCount++;
            runValid = false;
            Physics.SyncTransforms();

            Teleported?.Invoke(new GokzSaveLocation
            {
                valid = true,
                position = checkpoint.position,
                rotation = bodyRotation,
                velocity = player.MoveData.Velocity,
                viewAngles = checkpoint.viewAngles,
                hasViewAngles = true,
                course = checkpoint.course,
                checkpoint = targetIndex
            });
        }

        private Vector3 CaptureViewAngles()
        {
            if (player == null)
                return Vector3.zero;

            PlayerAiming aiming = player != null
                ? player.GetComponentInChildren<PlayerAiming>()
                : null;
            Vector3 euler = aiming != null ? aiming.realRotation : player.transform.eulerAngles;
            return PlayerAiming.WrapViewAngles(euler);
        }

        private void TeleportPlayer(GokzSaveLocation location)
        {
            player.transform.SetPositionAndRotation(location.position, location.rotation);
            player.MoveData.Velocity = location.velocity;
            player.MoveData.Origin = location.position;
            player.ResetGoKzMovementState();
            Physics.SyncTransforms();
        }

        private void BeginZoneTeleport(GokzZone zone, LZM enteringPlayer)
        {
            if (zone.TeleportDestination == null || enteringPlayer != player)
                return;

            if (zone.TeleportDelay <= 0f)
            {
                TeleportFromZone(zone);
                return;
            }

            StartCoroutine(DelayedZoneTeleport(zone, enteringPlayer, zone.TeleportDelay));
        }

        private System.Collections.IEnumerator DelayedZoneTeleport(
            GokzZone zone,
            LZM enteringPlayer,
            float delay)
        {
            yield return new WaitForSeconds(delay);
            if (player == enteringPlayer)
                TeleportFromZone(zone);
        }

        private void TeleportFromZone(GokzZone zone)
        {
            Transform destination = zone.TeleportDestination;
            if (destination == null || player == null)
                return;

            Vector3 position = zone.RelativeDestination
                ? player.transform.TransformPoint(destination.localPosition)
                : destination.position;
            Quaternion rotation = zone.UseDestinationAngles
                ? destination.rotation
                : player.transform.rotation;
            Vector3 velocity = zone.ResetVelocity
                ? Vector3.zero
                : player.MoveData.Velocity;
            GokzSaveLocation location = new GokzSaveLocation
            {
                valid = true,
                position = position,
                rotation = rotation,
                velocity = velocity,
                course = currentCourse,
                checkpoint = currentCheckpoint
            };
            TeleportToLocation(location, currentCheckpoint);
        }

        private void FinishRun()
        {
            runState = GokzRunState.Finished;
            if (player != null)
                player.MoveEnabled = true;
            RunFinished?.Invoke(new GokzRunResult
            {
                course = currentCourse,
                time = runTime,
                checkpoint = currentCheckpoint,
                teleportsUsed = teleportCount,
                valid = runValid,
                mode = mode
            });
        }
    }

    [Serializable]
    public struct GokzRunResult
    {
        public int course;
        public int checkpoint;
        public float time;
        public int teleportsUsed;
        public bool valid;
        public GokzMode mode;
    }
}
