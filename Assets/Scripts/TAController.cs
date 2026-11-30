using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class TAController : MonoBehaviour
{
    [Header("Patrol")]
    public Transform[] patrolPoints;
    public float patrolSpeed = 2f;
    public float waypointWaitTime = 1.5f;
    public float waypointArrivalDistance = 0.35f;

    [Header("Detection")]
    public Transform player;
    public float detectionRadius = 8f;
    public float fieldOfView = 110f;
    public float eyeHeight = 1.5f;
    public float detectionTime = 1.25f;
    public float detectionLossTime = 1.5f;
    public float catchDistance = 1.35f;
    public float chaseSpeed = 3.5f;
    [Tooltip("Once fully spotted, how long the TA keeps hunting after losing sight of you.")]
    public float spottedSearchTime = 5f;

    [Header("Visual")]
    public Transform visionIndicator;

    private int currentWaypoint;
    private float waitTimer;
    private float detectionProgress;
    private float lostTimer;
    private Vector3 lastKnownPlayerPosition;
    private bool isCaught;
    private bool spotted;
    private NavMeshAgent navAgent;
    private Vector3 lastRequestedDestination;
    private float nextDestinationUpdateTime;
    private bool hasRequestedDestination;
    private bool destinationWarningLogged;
    private bool pathWarningLogged;

    private void Awake()
    {
        navAgent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        FindPlayer();

        if (navAgent == null || !navAgent.isOnNavMesh)
        {
            Debug.LogError("TAController requires an enabled NavMeshAgent on a baked NavMesh.", this);
            enabled = false;
            return;
        }

        navAgent.stoppingDistance = waypointArrivalDistance;
        navAgent.autoBraking = true;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning("TAController needs at least one patrol point.", this);
        }
    }

    private void Update()
    {
        if (isCaught)
            return;

        if (player == null)
        {
            FindPlayer();
            return;
        }

        bool playerVisible = CanDetectPlayer();

        if (playerVisible)
        {
            lastKnownPlayerPosition = player.position;
            lostTimer = 0f;
            detectionProgress += Time.deltaTime / detectionTime;

            // being seen no longer ends the game: once the meter fills the TA
            // has fully noticed you and hunts you. You're only caught up close.
            if (detectionProgress >= 1f)
            {
                detectionProgress = 1f;
                spotted = true;
            }

            ChasePlayer();
        }
        else
        {
            if (detectionProgress > 0f)
            {
                detectionProgress -= Time.deltaTime / detectionLossTime;
                detectionProgress = Mathf.Max(0f, detectionProgress);
            }

            if (lostTimer > 0f)
            {
                lostTimer -= Time.deltaTime;
                if (lostTimer <= 0f)
                {
                    lostTimer = 0f;
                    spotted = false;
                }

                ChasePosition(lastKnownPlayerPosition);
            }
            else
            {
                Patrol();
            }
        }

        Vector3 horizontalPosition = new Vector3(player.position.x, transform.position.y, player.position.z);
        if (Vector3.Distance(transform.position, horizontalPosition) <= catchDistance)
        {
            CatchPlayer();
        }

        UpdateVisionIndicator();
    }

    /// <summary>
    /// A loud noise (like the breaker box) makes the TA rush to that spot and
    /// search there for a while before going back to patrolling.
    /// </summary>
    public void HearNoise(Vector3 position, float searchTime = 10f)
    {
        if (isCaught) return;
        lastKnownPlayerPosition = position;
        float travelTime = EstimateTravelTime(position, chaseSpeed);
        lostTimer = Mathf.Max(lostTimer, travelTime + searchTime);
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
            playerObject = GameObject.Find("Player Capsule(Temp)");

        if (playerObject != null)
            player = playerObject.transform;
    }

    private bool CanDetectPlayer()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;

        // look for the player's head (camera) and body; seeing either one counts,
        // so a desk or monitor in front of your waist doesn't hide you
        Camera playerCamera = player.GetComponentInChildren<Camera>();
        Vector3 head = playerCamera != null ? playerCamera.transform.position : player.position + Vector3.up;
        return CanSee(eye, head) || CanSee(eye, player.position);
    }

    private bool CanSee(Vector3 eye, Vector3 target)
    {
        Vector3 toTarget = target - eye;
        float distance = toTarget.magnitude;
        if (distance > detectionRadius)
            return false;

        // field of view is judged on the flat ground plane, so height differences don't matter
        Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
        if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > fieldOfView * 0.5f)
            return false;

        // anything solid in the way? (ignore trigger zones and the TA itself)
        RaycastHit[] hits = Physics.RaycastAll(eye, toTarget.normalized, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.transform == player || hit.transform.IsChildOf(player)) continue;
            return false;
        }
        return true;
    }

    private void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        Transform target = patrolPoints[currentWaypoint];
        if (target == null)
        {
            currentWaypoint = (currentWaypoint + 1) % patrolPoints.Length;
            return;
        }

        if (MoveTowards(target.position, patrolSpeed, true))
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waypointWaitTime)
            {
                waitTimer = 0f;
                currentWaypoint = (currentWaypoint + 1) % patrolPoints.Length;
            }
        }
        else
        {
            waitTimer = 0f;
        }
    }

    private void ChasePlayer()
    {
        lostTimer = spotted ? spottedSearchTime : detectionLossTime;
        ChasePosition(player.position);
    }

    private void ChasePosition(Vector3 position)
    {
        MoveTowards(position, chaseSpeed);
    }

    private bool MoveTowards(Vector3 targetPosition, float speed, bool forceDestinationUpdate = false)
    {
        if (navAgent == null || !navAgent.isOnNavMesh)
            return false;

        navAgent.speed = speed;

        if (!TrySetDestination(targetPosition, forceDestinationUpdate) || navAgent.pathPending)
            return false;

        if (navAgent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            if (!pathWarningLogged)
            {
                Debug.LogWarning($"TA could not find a complete NavMesh path to {targetPosition}.", this);
                pathWarningLogged = true;
            }

            return false;
        }

        pathWarningLogged = false;
        return navAgent.remainingDistance <= Mathf.Max(waypointArrivalDistance, navAgent.stoppingDistance);
    }

    private bool TrySetDestination(Vector3 targetPosition, bool forceUpdate)
    {
        if (!FindNavPoint(targetPosition, out NavMeshHit hit))
        {
            if (!destinationWarningLogged)
            {
                Debug.LogWarning($"TA could not find a nearby NavMesh position for {targetPosition}.", this);
                destinationWarningLogged = true;
            }

            return false;
        }

        bool destinationMoved = !hasRequestedDestination ||
            (hit.position - lastRequestedDestination).sqrMagnitude >= 0.25f;

        if (!destinationMoved)
            return true;

        if (!forceUpdate && Time.time < nextDestinationUpdateTime)
            return true;

        if (!navAgent.SetDestination(hit.position))
        {
            Debug.LogWarning($"TA could not set a NavMesh destination at {hit.position}.", this);
            hasRequestedDestination = false;
            return false;
        }

        lastRequestedDestination = hit.position;
        hasRequestedDestination = true;
        nextDestinationUpdateTime = Time.time + 0.2f;
        destinationWarningLogged = false;
        pathWarningLogged = false;
        return true;
    }

    // The player's centre floats ~2 m above the floor (scaled capsule) and may stand
    // next to a desk, so search from the floor under them and widen the search if needed.
    private bool FindNavPoint(Vector3 target, out NavMeshHit hit)
    {
        Vector3 floor = target;
        if (Physics.Raycast(target + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 20f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            floor = ground.point;

        float[] radii = { 2f, 5f, 10f };
        foreach (float r in radii)
        {
            if (NavMesh.SamplePosition(floor, out hit, r, navAgent.areaMask)) return true;
            if (NavMesh.SamplePosition(target, out hit, r, navAgent.areaMask)) return true;
        }
        hit = default;
        return false;
    }

    private float EstimateTravelTime(Vector3 targetPosition, float speed)
    {
        if (navAgent != null &&
            navAgent.isOnNavMesh &&
            FindNavPoint(targetPosition, out NavMeshHit hit))
        {
            NavMeshPath path = new NavMeshPath();
            if (navAgent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                float distance = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                    distance += Vector3.Distance(path.corners[i - 1], path.corners[i]);

                return distance / Mathf.Max(0.1f, speed);
            }
        }

        Debug.LogWarning("TA could not estimate a complete NavMesh route to the noise position.", this);
        return Vector3.Distance(transform.position, targetPosition) / Mathf.Max(0.1f, speed);
    }

    private void CatchPlayer()
    {
        if (isCaught)
            return;

        isCaught = true;
        detectionProgress = 1f;
        if (navAgent != null)
            navAgent.isStopped = true;

        GameManager gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null)
            gameManager.GameOver();
    }

    private void UpdateVisionIndicator()
    {
        if (visionIndicator == null)
            return;

        float normalizedProgress = Mathf.Clamp01(detectionProgress);
        visionIndicator.localScale = new Vector3(
            1f,
            Mathf.Lerp(0.05f, 1f, normalizedProgress),
            1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, catchDistance);

        if (patrolPoints == null)
            return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            if (patrolPoints[i] == null)
                continue;

            Gizmos.DrawSphere(patrolPoints[i].position, 0.18f);

            if (patrolPoints.Length > 1)
            {
                Transform next = patrolPoints[(i + 1) % patrolPoints.Length];
                if (next != null)
                    Gizmos.DrawLine(patrolPoints[i].position, next.position);
            }
        }
    }
}
