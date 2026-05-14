using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpeedClone.AI;
using SpeedClone.Cameras;
using SpeedClone.UI;
using SpeedClone.Vehicle;
using UnityEngine;

namespace SpeedClone.Race
{
    public class RaceManager : MonoBehaviour
    {
        [SerializeField] private CarController playerCar;
        [SerializeField] private int totalLaps = 3;
        [SerializeField] private float countdownDuration = 3f;
        [SerializeField] private bool playRaceIntro = true;
        [SerializeField] private bool arrangeGridOnStart = true;
        [SerializeField] private float gridRowSpacing = 5.5f;
        [SerializeField] private float gridColumnSpacing = 2.4f;
        [SerializeField] private StartGridDefinition startGridDefinition;
        [SerializeField] private float wrongWayDotThreshold = -0.35f;
        [SerializeField] private float wrongWayDelay = 0.9f;
        [SerializeField] private float bannerDuration = 1.35f;

        private Checkpoint[] checkpoints = new Checkpoint[0];
        private float raceTime;
        private float countdownValue;
        private float wrongWayTimer;
        private float bannerTimer;
        private string activeBannerText = string.Empty;
        private RaceIntroCameraController introCameraController;
        private PauseMenuController pauseMenuController;
        private RaceResultOverlayController resultOverlayController;
        private bool finishSequenceStarted;
        private int finalPlayerPosition = 1;
        private readonly Dictionary<IRaceParticipant, ParticipantProgress> participantProgress = new();
        private readonly List<IRaceParticipant> participants = new();

        public int CurrentLap { get; private set; } = 1;
        public bool IntroPlaying { get; private set; }
        public bool RaceStarted { get; private set; }
        public bool RaceFinished { get; private set; }
        public float RaceTime => raceTime;
        public float CountdownValue => countdownValue;
        public int TotalLaps => totalLaps;
        public int CheckpointCount => checkpoints.Length;
        public int ParticipantCount => participants.Count;
        public int PlayerPosition => GetPositionFor(playerCar);
        public bool PlayerWrongWay { get; private set; }
        public string ActiveBannerText => bannerTimer > 0f ? activeBannerText : string.Empty;
        public float BannerVisibility => bannerDuration <= 0f ? 0f : Mathf.Clamp01(bannerTimer / bannerDuration);

        private void Awake()
        {
            pauseMenuController = GetComponent<PauseMenuController>();
            if (pauseMenuController == null)
            {
                pauseMenuController = gameObject.AddComponent<PauseMenuController>();
            }

            resultOverlayController = GetComponent<RaceResultOverlayController>();
            if (resultOverlayController == null)
            {
                resultOverlayController = gameObject.AddComponent<RaceResultOverlayController>();
            }

            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<CarController>();
            }

            checkpoints = FindObjectsByType<Checkpoint>()
                .OrderBy(cp => cp.CheckpointIndex)
                .ToArray();

            if (startGridDefinition == null)
            {
                startGridDefinition = FindAnyObjectByType<StartGridDefinition>();
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                introCameraController = mainCamera.GetComponent<RaceIntroCameraController>();
                if (introCameraController == null)
                {
                    introCameraController = mainCamera.gameObject.AddComponent<RaceIntroCameraController>();
                }
            }

            RegisterParticipants();
        }

        private void Start()
        {
            if (arrangeGridOnStart)
            {
                ArrangeStartingGrid();
            }

            if (playerCar != null)
            {
                playerCar.SetControlsLocked(true);
                playerCar.SetRespawnPoint(playerCar.transform.position, playerCar.transform.rotation);
            }

            StartCoroutine(BeginRaceFlow());
        }

        private void Update()
        {
            UpdatePlayerDirectionState();
            UpdateBannerState();

            if (!RaceStarted || RaceFinished)
            {
                return;
            }

            raceTime += Time.deltaTime;
        }

        public void RegisterCheckpoint(Checkpoint checkpoint, CarController car)
        {
            RegisterCheckpointInternal(checkpoint, car);
        }

        public void RegisterCheckpoint(Checkpoint checkpoint, AIDriverController aiDriver)
        {
            RegisterCheckpointInternal(checkpoint, aiDriver);
        }

        public Transform GetCheckpointTransform(int checkpointIndex)
        {
            if (checkpointIndex < 0 || checkpointIndex >= checkpoints.Length)
            {
                return null;
            }

            return checkpoints[checkpointIndex].transform;
        }

        public Transform GetPlayerNextCheckpointTransform()
        {
            if (playerCar == null || !participantProgress.TryGetValue(playerCar, out ParticipantProgress progress))
            {
                return null;
            }

            return GetCheckpointTransform(progress.NextCheckpointIndex);
        }

        private void RegisterCheckpointInternal(Checkpoint checkpoint, IRaceParticipant participant)
        {
            if (checkpoints.Length == 0 || participant == null || !participantProgress.TryGetValue(participant, out ParticipantProgress progress))
            {
                return;
            }

            if (checkpoint.CheckpointIndex != progress.NextCheckpointIndex)
            {
                return;
            }

            participant.SetRespawnPoint(checkpoint.transform.position + checkpoint.transform.forward * 2f + Vector3.up, checkpoint.transform.rotation);

            if (checkpoint.CheckpointIndex == 0)
            {
                progress.CurrentLap++;
                if (progress.CurrentLap > totalLaps)
                {
                    progress.CurrentLap = totalLaps;
                    progress.NextCheckpointIndex = 0;
                    if (participant.IsPlayer)
                    {
                        CurrentLap = totalLaps;
                        RaceFinished = true;
                        ShowBanner("FINISH");
                        finalPlayerPosition = GetPositionFor(participant);
                        participant.SetRaceControlsLocked(true);
                        if (!finishSequenceStarted)
                        {
                            finishSequenceStarted = true;
                            StartCoroutine(BeginFinishSequence(checkpoint));
                        }
                    }
                    return;
                }
            }

            progress.NextCheckpointIndex = (progress.NextCheckpointIndex + 1) % checkpoints.Length;
            progress.LastCheckpointIndex = checkpoint.CheckpointIndex;

            if (participant.IsPlayer)
            {
                CurrentLap = progress.CurrentLap;
                PlayerWrongWay = false;
                wrongWayTimer = 0f;
                ShowBanner(checkpoint.CheckpointIndex == 0 ? $"LAP {CurrentLap}/{totalLaps}" : "CHECKPOINT");
            }
        }

        private IEnumerator BeginRaceFlow()
        {
            if (playRaceIntro && introCameraController != null && playerCar != null)
            {
                IntroPlaying = true;
                yield return introCameraController.PlayIntro(playerCar);
                IntroPlaying = false;
            }

            yield return BeginRaceCountdown();
        }

        private IEnumerator BeginRaceCountdown()
        {
            countdownValue = countdownDuration;

            while (countdownValue > 0f)
            {
                countdownValue -= Time.deltaTime;
                yield return null;
            }

            countdownValue = 0f;
            RaceStarted = true;

            if (playerCar != null)
            {
                playerCar.SetControlsLocked(false);
            }

            foreach (IRaceParticipant participant in participants)
            {
                participant.SetRaceControlsLocked(false);
            }
        }

        private void RegisterParticipants()
        {
            participants.Clear();
            participantProgress.Clear();

            if (playerCar != null)
            {
                participants.Add(playerCar);
                participantProgress[playerCar] = new ParticipantProgress();
            }

            foreach (AIDriverController ai in FindObjectsByType<AIDriverController>())
            {
                participants.Add(ai);
                participantProgress[ai] = new ParticipantProgress();
                ai.SetTargetCheckpointIndex(1);
            }
        }

        private void ArrangeStartingGrid()
        {
            if (participants.Count == 0)
            {
                return;
            }

            if (TryArrangeUsingStartGrid())
            {
                return;
            }

            Transform anchor = checkpoints.Length > 0 ? checkpoints[0].transform : playerCar != null ? playerCar.transform : null;
            if (anchor == null)
            {
                return;
            }

            Vector3 basePosition = anchor.position - anchor.forward * 3f + Vector3.up * 0.5f;
            Quaternion baseRotation = anchor.rotation;

            for (int i = 0; i < participants.Count; i++)
            {
                int row = i / 2;
                int lane = i % 2;
                float lateralOffset = lane == 0 ? -gridColumnSpacing * 0.5f : gridColumnSpacing * 0.5f;
                Vector3 slotPosition = basePosition - anchor.forward * (row * gridRowSpacing) + anchor.right * lateralOffset;
                SnapParticipantToPose(participants[i], slotPosition, baseRotation);
                participants[i].SetRespawnPoint(slotPosition, baseRotation);
            }
        }

        private bool TryArrangeUsingStartGrid()
        {
            if (startGridDefinition == null || startGridDefinition.SpawnPointCount == 0)
            {
                return false;
            }

            int usableCount = Mathf.Min(participants.Count, startGridDefinition.SpawnPointCount);
            if (usableCount <= 0)
            {
                return false;
            }

            for (int i = 0; i < usableCount; i++)
            {
                Transform spawnPoint = startGridDefinition.GetSpawnPoint(i);
                if (spawnPoint == null)
                {
                    continue;
                }

                SnapParticipantToPose(participants[i], spawnPoint.position, spawnPoint.rotation);
                participants[i].SetRespawnPoint(spawnPoint.position, spawnPoint.rotation);
            }

            if (usableCount < participants.Count)
            {
                Transform fallbackAnchor = startGridDefinition.GetSpawnPoint(usableCount - 1);
                if (fallbackAnchor == null)
                {
                    return true;
                }

                for (int i = usableCount; i < participants.Count; i++)
                {
                    int extraRow = (i - usableCount) / 2 + 1;
                    int lane = (i - usableCount) % 2;
                    float lateralOffset = lane == 0 ? -gridColumnSpacing * 0.5f : gridColumnSpacing * 0.5f;
                    Vector3 slotPosition = fallbackAnchor.position - fallbackAnchor.forward * (extraRow * gridRowSpacing) + fallbackAnchor.right * lateralOffset;
                    SnapParticipantToPose(participants[i], slotPosition, fallbackAnchor.rotation);
                    participants[i].SetRespawnPoint(slotPosition, fallbackAnchor.rotation);
                }
            }

            return true;
        }

        private static void SnapParticipantToPose(IRaceParticipant participant, Vector3 position, Quaternion rotation)
        {
            switch (participant)
            {
                case CarController car:
                    car.SetRespawnPoint(position, rotation);
                    car.RespawnAtLastCheckpoint();
                    break;
                case AIDriverController ai:
                    ai.SnapToPose(position, rotation);
                    break;
                default:
                    participant.ParticipantTransform.SetPositionAndRotation(position, rotation);
                    break;
            }
        }

        private int GetPositionFor(IRaceParticipant participant)
        {
            if (participant == null || !participantProgress.ContainsKey(participant))
            {
                return 1;
            }

            var ordered = participants
                .OrderByDescending(GetScoreFor)
                .ToList();

            return ordered.IndexOf(participant) + 1;
        }

        private float GetScoreFor(IRaceParticipant participant)
        {
            if (!participantProgress.TryGetValue(participant, out ParticipantProgress progress))
            {
                return 0f;
            }

            float score = (progress.CurrentLap - 1) * checkpoints.Length * 1000f;
            score += progress.LastCheckpointIndex * 1000f;

            Transform nextCheckpoint = GetCheckpointTransform(progress.NextCheckpointIndex);
            if (nextCheckpoint != null)
            {
                Vector3 nextPosition = nextCheckpoint.position;
                Vector3 toNext = nextPosition - participant.ParticipantTransform.position;
                float distance = toNext.magnitude;
                float projectedForward = Vector3.Dot(participant.ParticipantTransform.forward, toNext.normalized);
                float forwardBias = Mathf.InverseLerp(-1f, 1f, projectedForward) * 50f;

                score -= Mathf.Clamp(distance, 0f, 999f);
                score += forwardBias;
            }

            return score;
        }

        private void UpdatePlayerDirectionState()
        {
            if (playerCar == null || !RaceStarted || RaceFinished || IntroPlaying)
            {
                PlayerWrongWay = false;
                wrongWayTimer = 0f;
                return;
            }

            Transform nextCheckpoint = GetPlayerNextCheckpointTransform();
            if (nextCheckpoint == null)
            {
                PlayerWrongWay = false;
                wrongWayTimer = 0f;
                return;
            }

            Vector3 toNext = nextCheckpoint.position - playerCar.transform.position;
            toNext.y = 0f;
            if (toNext.sqrMagnitude < 1f)
            {
                PlayerWrongWay = false;
                wrongWayTimer = 0f;
                return;
            }

            float dot = Vector3.Dot(playerCar.transform.forward, toNext.normalized);
            if (dot <= wrongWayDotThreshold)
            {
                wrongWayTimer += Time.deltaTime;
                PlayerWrongWay = wrongWayTimer >= wrongWayDelay;
                return;
            }

            wrongWayTimer = 0f;
            PlayerWrongWay = false;
        }

        private void UpdateBannerState()
        {
            if (bannerTimer <= 0f)
            {
                return;
            }

            bannerTimer = Mathf.Max(0f, bannerTimer - Time.deltaTime);
            if (bannerTimer <= 0f)
            {
                activeBannerText = string.Empty;
            }
        }

        private void ShowBanner(string bannerText)
        {
            activeBannerText = bannerText;
            bannerTimer = bannerDuration;
        }

        private class ParticipantProgress
        {
            public int CurrentLap = 1;
            public int NextCheckpointIndex = 1;
            public int LastCheckpointIndex = 0;
        }

        private IEnumerator BeginFinishSequence(Checkpoint finishCheckpoint)
        {
            foreach (IRaceParticipant participant in participants)
            {
                participant.SetRaceControlsLocked(true);
            }

            if (pauseMenuController != null)
            {
                pauseMenuController.SetPauseBlocked(true);
            }

            yield return new WaitForSeconds(0.15f);

            if (introCameraController != null && playerCar != null)
            {
                yield return introCameraController.PlayFinishFlyby(playerCar, finishCheckpoint != null ? finishCheckpoint.transform : null);
            }

            if (resultOverlayController != null)
            {
                resultOverlayController.Show(raceTime, finalPlayerPosition, ParticipantCount, totalLaps);
            }
        }
    }
}
