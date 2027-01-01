using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class GhostAI : MonoBehaviour
    {
        public enum GhostState
        {
            Patrol,
            Investigate,
            Chase,
            Search,
            Jumpscare,
            Stopped
        }

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform faceAnchor;
        [SerializeField] private Animator animator;
        [SerializeField] private HorrorAudioManager audioManager;

        [Header("Balanced Speeds & Gentle Escalation")]
        [SerializeField] private float patrolSpeed = 2.45f;
        [SerializeField] private float investigateSpeed = 3.15f;
        [SerializeField] private float chaseSpeed = 4.45f;
        [SerializeField] private float speedEscalationPerKey = 0.08f;

        [Header("Balanced Senses, Hearing & Fair Stealth")]
        [SerializeField] private float sightRangeDark = 11.0f;
        [SerializeField] private float sightRangeFlashlight = 16.0f;
        [SerializeField] private float closeProximityRange = 2.8f;
        [SerializeField] private float fieldOfViewAngle = 115f;
        [SerializeField] private float loseSightGraceTime = 1.35f;
        [SerializeField] private float searchDuration = 4.0f;
        [SerializeField] private float doorBreakDelay = 1.65f;
        [SerializeField] private float catchDistance = 1.55f;
        [SerializeField] private float waypointWaitTime = 1.35f;
        [SerializeField] private LayerMask visionObstacleMask = ~0;

        [Header("Fallback Visual")]
        [SerializeField] private float floatAmplitude = 0.06f;
        [SerializeField] private float floatSpeed = 2.2f;

        private NavMeshAgent agent;
        private FirstPersonController playerFps;
        private FlashlightController playerFlashlight;
        private GhostState state = GhostState.Patrol;
        private int currentWaypointIndex;
        private float waitTimer;
        private float losGraceTimer;
        private float searchTimer;
        private bool didSecondarySearchSweep;
        private float doorBreakTimer;
        private DoorInteractable blockingDoor;
        private Vector3 lastKnownPlayerPos;
        private HidingSpot compromisedHidingSpot;
        private HidingSpot lastRememberedHidingSpot;
        private float hidingMemoryTimer;
        private Vector3 visualDefaultLocalPos;
        private bool wasChasing;
        private float doorCheckTimer;
        private readonly Collider[] doorOverlapBuf = new Collider[12];

        public GhostState CurrentState => state;

        private float GetEscalationBonus()
        {
            if (HorrorGameManager.Instance == null) return 0f;
            return HorrorGameManager.Instance.KeysCollected * speedEscalationPerKey;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (visualRoot != null)
            {
                visualDefaultLocalPos = visualRoot.localPosition;
            }
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (faceAnchor == null)
            {
                faceAnchor = transform;
            }
        }

        private void Start()
        {
            if (player == null)
            {
                playerFps = FindFirstObjectByType<FirstPersonController>();
                if (playerFps != null) player = playerFps.transform;
            }
            else
            {
                playerFps = player.GetComponent<FirstPersonController>();
            }

            if (player != null)
            {
                playerFlashlight = player.GetComponent<FlashlightController>();
            }

            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                currentWaypointIndex = 0;
                GoToPatrolPoint(currentWaypointIndex);
            }
        }

        private void Update()
        {
            AnimateVisuals();

            if (hidingMemoryTimer > 0f)
            {
                hidingMemoryTimer -= Time.deltaTime;
                if (hidingMemoryTimer <= 0f) lastRememberedHidingSpot = null;
            }

            if (state == GhostState.Stopped || state == GhostState.Jumpscare)
            {
                return;
            }

            if (HorrorGameManager.Instance != null)
            {
                var gs = HorrorGameManager.Instance.CurrentState;
                if (gs == GameState.MainMenu || gs == GameState.IntroControls)
                {
                    if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                    return;
                }
                if (gs != GameState.Playing)
                {
                    StopGhost();
                    return;
                }
                if (agent != null && agent.enabled && agent.isOnNavMesh && doorBreakTimer <= 0f)
                {
                    agent.isStopped = false;
                }
            }

            // Closed door stalls Sackhead for ~1.65s so player has a real window to break LOS or hide!
            if (doorBreakTimer > 0f)
            {
                doorBreakTimer -= Time.deltaTime;
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                if (doorBreakTimer <= 0f)
                {
                    if (blockingDoor != null && !blockingDoor.IsOpen && !blockingDoor.IsLocked)
                    {
                        blockingDoor.OpenForGhost();
                    }
                    blockingDoor = null;
                    if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
                }
                return;
            }

            CheckNearbyClosedDoors();
            CheckPlayerDetection();

            switch (state)
            {
                case GhostState.Patrol:
                    UpdatePatrol();
                    break;
                case GhostState.Investigate:
                    UpdateInvestigate();
                    break;
                case GhostState.Chase:
                    UpdateChase();
                    break;
                case GhostState.Search:
                    UpdateSearch();
                    break;
            }
        }

        private void AnimateVisuals()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                float moveSpeed = (agent != null && agent.enabled && agent.isOnNavMesh && !agent.isStopped) ? agent.velocity.magnitude : 0f;
                animator.SetFloat("Speed", moveSpeed, 0.12f, Time.deltaTime);
                return;
            }

            if (visualRoot == null) return;
            float bob = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            visualRoot.localPosition = visualDefaultLocalPos + new Vector3(0f, bob, 0f);
        }

        private void CheckNearbyClosedDoors()
        {
            doorCheckTimer -= Time.deltaTime;
            if (doorCheckTimer > 0f) return;
            doorCheckTimer = 0.20f;

            int hitCount = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 1.1f, 1.55f, doorOverlapBuf);
            for (int i = 0; i < hitCount; i++)
            {
                var door = doorOverlapBuf[i].GetComponentInParent<DoorInteractable>();
                if (door != null && !door.IsExitDoor && !door.IsLocked && !door.IsOpen)
                {
                    blockingDoor = door;
                    doorBreakTimer = doorBreakDelay;
                    if (audioManager != null) audioManager.PlayDoorLocked();
                    return;
                }
            }
        }

        public bool CanDirectlySeePlayer(float maxRangeOverride = -1f)
        {
            if (player == null) return false;
            bool flashlightOn = playerFlashlight != null && playerFlashlight.IsOn;
            bool crouching = playerFps != null && playerFps.IsCrouching;

            float baseSight = flashlightOn ? sightRangeFlashlight : (crouching ? sightRangeDark * 0.72f : sightRangeDark);
            float rangeLimit = maxRangeOverride > 0f ? maxRangeOverride : baseSight;

            Vector3 toPlayer = player.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist > rangeLimit) return false;

            float proximitySense = (playerFps != null && playerFps.IsSprinting) ? closeProximityRange + 1.2f : closeProximityRange;
            if (dist > proximitySense)
            {
                Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z).normalized;
                if (Vector3.Angle(transform.forward, flatDir) > fieldOfViewAngle * 0.5f)
                {
                    return false;
                }
            }

            return HasLineOfSight(player.position);
        }

        private void CheckPlayerDetection()
        {
            if (player == null) return;

            bool isPlayerHidden = playerFps != null && playerFps.IsHidden;
            bool flashlightOnWhileHidden = isPlayerHidden && playerFlashlight != null && playerFlashlight.IsOn;

            if (isPlayerHidden && !flashlightOnWhileHidden && compromisedHidingSpot == null)
            {
                return;
            }

            if (flashlightOnWhileHidden && Vector3.Distance(transform.position, player.position) < 10.0f && playerFps.CurrentHidingSpot != null)
            {
                compromisedHidingSpot = playerFps.CurrentHidingSpot;
            }

            if (isPlayerHidden && compromisedHidingSpot != null)
            {
                lastKnownPlayerPos = compromisedHidingSpot.transform.position;
                state = GhostState.Chase;
                losGraceTimer = 2.5f;
                if (Vector3.Distance(transform.position, player.position) <= catchDistance + 0.65f)
                {
                    compromisedHidingSpot.ForceExitHide();
                    compromisedHidingSpot = null;
                    BeginJumpscare();
                }
                return;
            }

            compromisedHidingSpot = null;

            // Once player sprints deep into the midnight forest outside, Sackhead won't chase past the front yard!
            if (player.position.z < -23.0f)
            {
                if (state == GhostState.Chase || state == GhostState.Investigate)
                {
                    state = GhostState.Patrol;
                    wasChasing = false;
                    GoToPatrolPoint(currentWaypointIndex);
                }
                return;
            }

            float distance = Vector3.Distance(transform.position, player.position);
            if (distance <= catchDistance && HasLineOfSight(player.position))
            {
                BeginJumpscare();
                return;
            }

            // While player is still locked behind prison bars, don't aggro from outside
            if (HorrorGameManager.Instance != null && !HorrorGameManager.Instance.HasEscapedCell)
            {
                return;
            }

            if (CanDirectlySeePlayer())
            {
                lastKnownPlayerPos = player.position;
                losGraceTimer = loseSightGraceTime;
                if (state != GhostState.Chase)
                {
                    state = GhostState.Chase;
                    if (!wasChasing && audioManager != null)
                    {
                        audioManager.PlayChaseSting();
                    }
                    wasChasing = true;
                }
            }
        }

        private bool HasLineOfSight(Vector3 targetPos)
        {
            Vector3 origin = transform.position + Vector3.up * 1.55f;
            float targetEyeY = (playerFps != null && playerFps.IsCrouching) ? 0.85f : 1.30f;
            Vector3 dest = targetPos + Vector3.up * targetEyeY;
            Vector3 dir = dest - origin;
            float dist = dir.magnitude;

            if (Physics.Raycast(origin, dir.normalized, out RaycastHit hit, dist, visionObstacleMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == player || hit.transform.IsChildOf(player))
                {
                    return true;
                }
                if (hit.collider.GetComponentInParent<GhostAI>() == this)
                {
                    return true;
                }
                return false;
            }
            return true;
        }

        private void UpdatePatrol()
        {
            agent.speed = patrolSpeed + GetEscalationBonus();
            wasChasing = false;

            if (patrolPoints == null || patrolPoints.Length == 0) return;

            if (!agent.pathPending && agent.remainingDistance <= 0.85f)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= waypointWaitTime)
                {
                    waitTimer = 0f;
                    if (Random.value < 0.25f && patrolPoints.Length > 2)
                    {
                        currentWaypointIndex = Random.Range(0, patrolPoints.Length);
                    }
                    else
                    {
                        currentWaypointIndex = (currentWaypointIndex + 1) % patrolPoints.Length;
                    }
                    GoToPatrolPoint(currentWaypointIndex);
                }
            }
        }

        private void UpdateInvestigate()
        {
            agent.speed = investigateSpeed + GetEscalationBonus();

            if (!agent.pathPending && agent.remainingDistance <= 1.05f)
            {
                EnterSearchState(searchDuration * 0.80f);
            }
        }

        private void UpdateChase()
        {
            if (player == null) return;

            agent.speed = chaseSpeed + GetEscalationBonus();

            if (losGraceTimer > 0f)
            {
                losGraceTimer -= Time.deltaTime;
                if (playerFps == null || !playerFps.IsHidden)
                {
                    if (HasLineOfSight(player.position))
                    {
                        lastKnownPlayerPos = player.position;
                    }
                }
            }

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(lastKnownPlayerPos);
            }

            if (losGraceTimer <= 0f && !agent.pathPending && agent.remainingDistance <= 1.15f)
            {
                EnterSearchState(searchDuration);
            }
        }

        private void EnterSearchState(float duration)
        {
            state = GhostState.Search;
            searchTimer = duration;
            didSecondarySearchSweep = false;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
        }

        private void UpdateSearch()
        {
            searchTimer -= Time.deltaTime;
            agent.speed = patrolSpeed * 0.90f + GetEscalationBonus();

            if (!didSecondarySearchSweep && searchTimer < searchDuration * 0.55f)
            {
                didSecondarySearchSweep = true;
                Vector3 probe = transform.position + transform.forward * 2.4f + Random.insideUnitSphere * 1.8f;
                probe.y = transform.position.y;
                if (NavMesh.SamplePosition(probe, out NavMeshHit navHit, 2.8f, NavMesh.AllAreas))
                {
                    if (agent.isOnNavMesh) agent.SetDestination(navHit.position);
                }
            }

            if (agent.pathPending || agent.remainingDistance <= 0.7f)
            {
                float yawSweep = Mathf.Sin(Time.time * 2.4f) * 70f * Time.deltaTime;
                transform.Rotate(Vector3.up, yawSweep);
            }

            if (searchTimer <= 0f)
            {
                state = GhostState.Patrol;
                wasChasing = false;
                if (HorrorGameManager.Instance != null)
                {
                    HorrorGameManager.Instance.NotifyLostTrail();
                }
                GoToPatrolPoint(currentWaypointIndex);
            }
        }

        public bool DidPlayerRepeatHidingSpot(HidingSpot spot)
        {
            if (spot == null) return false;
            bool recentlyAlert = state == GhostState.Chase || state == GhostState.Search || state == GhostState.Investigate;
            return recentlyAlert && lastRememberedHidingSpot == spot && hidingMemoryTimer > 0f;
        }

        public void RecordHidingSpotUsed(HidingSpot spot)
        {
            if (spot == null) return;
            lastRememberedHidingSpot = spot;
            hidingMemoryTimer = 18f;
        }

        public void AlertSpottedHidingSpot(HidingSpot spot)
        {
            compromisedHidingSpot = spot;
            if (spot != null)
            {
                lastKnownPlayerPos = spot.transform.position;
                state = GhostState.Chase;
                losGraceTimer = 3.0f;
            }
        }

        public void HearNoise(Vector3 noisePos, float hearRadius)
        {
            if (state == GhostState.Jumpscare || state == GhostState.Stopped) return;
            if (HorrorGameManager.Instance != null && !HorrorGameManager.Instance.HasEscapedCell && hearRadius < 13.5f)
            {
                return;
            }

            float dist = Vector3.Distance(transform.position, noisePos);
            if (dist > hearRadius) return;

            lastKnownPlayerPos = noisePos;
            waitTimer = 0f;

            if (state == GhostState.Chase)
            {
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.SetDestination(lastKnownPlayerPos);
                return;
            }

            state = GhostState.Investigate;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.SetDestination(lastKnownPlayerPos);
            }
        }

        public void AlertToPosition(Vector3 worldPos)
        {
            HearNoise(worldPos, 35f);
        }

        private void GoToPatrolPoint(int index)
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            if (agent != null && agent.enabled && agent.isOnNavMesh && patrolPoints[index] != null)
            {
                agent.SetDestination(patrolPoints[index].position);
            }
        }

        public void TriggerJumpscareForTest()
        {
            BeginJumpscare();
        }

        private void BeginJumpscare()
        {
            state = GhostState.Jumpscare;

            // CRITICAL: Disable NavMeshAgent completely so it NEVER fights or snaps our jumpscare position/rotation!
            if (agent != null)
            {
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }
                agent.updatePosition = false;
                agent.updateRotation = false;
                agent.enabled = false;
            }

            if (player != null)
            {
                // Place Sackhead along the GUARANTEED-OPEN vector between player and Sackhead
                // so he NEVER clips into a wall AND player & Sackhead face each other 100% head-on!
                Vector3 fromPlayerToGhost = transform.position - player.position;
                fromPlayerToGhost.y = 0f;
                if (fromPlayerToGhost.sqrMagnitude < 0.01f)
                {
                    fromPlayerToGhost = player.forward;
                    fromPlayerToGhost.y = 0f;
                }
                fromPlayerToGhost.Normalize();

                float desiredDist = 1.05f;
                if (Physics.Raycast(player.position + Vector3.up * 1.1f, fromPlayerToGhost, out RaycastHit wallHit, desiredDist, visionObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    if (wallHit.collider.GetComponentInParent<GhostAI>() != this)
                    {
                        desiredDist = Mathf.Max(0.75f, wallHit.distance - 0.25f);
                    }
                }

                transform.position = new Vector3(
                    player.position.x + fromPlayerToGhost.x * desiredDist,
                    player.position.y,
                    player.position.z + fromPlayerToGhost.z * desiredDist
                );

                // Sackhead faces DEAD STRAIGHT into the player's eyes!
                transform.rotation = Quaternion.LookRotation(-fromPlayerToGhost, Vector3.up);
            }

            // Boost Sackhead's red rim light so his burlap face is terrifyingly visible during jumpscare!
            Light rim = GetComponentInChildren<Light>();
            if (rim != null)
            {
                rim.intensity = 4.2f;
                rim.range = 5.5f;
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetTrigger("Jumpscare");
            }

            if (HorrorGameManager.Instance != null)
            {
                HorrorGameManager.Instance.TriggerJumpscare(faceAnchor);
            }
        }

        public void StopGhost()
        {
            state = GhostState.Stopped;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }
    }
}
