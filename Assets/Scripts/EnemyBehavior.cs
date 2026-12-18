using UnityEngine;

public class EnemyBehavior : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Return
    }

    [Header("Referencias")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private Animator animator;

    [Header("Movimiento")]
    [SerializeField] private float speed = 2.8f;
    [SerializeField] private float returnSpeed = 3.2f;
    [SerializeField] private float rotationSpeed = 8f;
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float patrolWaitTime = 3f;
    [SerializeField] private float arrivalThresholdSqr = 0.001f;

    [Header("Detección visual (Producto punto)")]
    [SerializeField] private float detectionRange = 8f;
    [SerializeField, Range(0f, 180f)] private float visionAngle = 90f;

    [Header("Abandono de persecución (Área de patrulla AB)")]
    [SerializeField] private float maxPatrolDistance = 6f;

    [Header("Animación")]
    [SerializeField] private float referenceWalkSpeed = 1.6f;

    [Header("Visualización en Scene")]
    [SerializeField] private bool showGizmos = true;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private Vector3 target;
    private Vector3 returnTarget;
    private EnemyState currentState = EnemyState.Patrol;
    private bool isMoving;
    private float patrolWaitTimer;

    public EnemyState CurrentState => currentState;
    public Vector3 CurrentTarget => target;
    public bool IsMoving => isMoving;
    public bool IsWaitingAtWaypoint => currentState == EnemyState.Patrol && patrolWaitTimer > 0f;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Start()
    {
        if (posB != null)
        {
            target = posB.position;
        }
        else if (posA != null)
        {
            target = posA.position;
        }
        else
        {
            target = transform.position;
        }

        currentState = EnemyState.Patrol;
    }

    private void Update()
    {
        isMoving = false;
        float activeSpeed = speed;

        switch (currentState)
        {
            case EnemyState.Patrol:
                if (Looking())
                {
                    currentState = EnemyState.Chase;
                    Follower();
                }
                else
                {
                    PingPong();
                }
                break;

            case EnemyState.Chase:
                if (ShouldAbandonChase())
                {
                    EnterReturnState();
                    activeSpeed = returnSpeed;
                    ReturnToPatrol();
                }
                else
                {
                    Follower();
                }
                break;

            case EnemyState.Return:
                // No se llama Looking() durante el retorno para evitar oscilaciones de estado.
                activeSpeed = returnSpeed;
                ReturnToPatrol();
                break;
        }

        UpdateAnimator(activeSpeed);
    }

    private void PingPong()
    {
        if (posA == null || posB == null) return;

        if (patrolWaitTimer > 0f)
        {
            patrolWaitTimer -= Time.deltaTime;
            isMoving = false;
            return;
        }

        Vector3 flatTarget = FlattenY(target);
        Vector3 toTarget = flatTarget - transform.position;

        RotateTowards(toTarget);
        transform.position = Vector3.MoveTowards(transform.position, flatTarget, speed * Time.deltaTime);
        isMoving = true;

        Vector3 goals = flatTarget - transform.position;
        if (goals.sqrMagnitude < arrivalThresholdSqr)
        {
            Vector3 flatB = FlattenY(posB.position);
            bool atB = (flatTarget - flatB).sqrMagnitude < arrivalThresholdSqr;
            target = atB ? posA.position : posB.position;
            patrolWaitTimer = patrolWaitTime;
            isMoving = false;
        }
    }

    private void Follower()
    {
        if (targetCharacter == null) return;

        Vector3 flatPlayer = FlattenY(targetCharacter.position);
        Vector3 direction = flatPlayer - transform.position;

        RotateTowards(direction);

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            transform.position = Vector3.MoveTowards(transform.position, flatPlayer, speed * Time.deltaTime);
            isMoving = true;
        }
        else
        {
            isMoving = false;
        }
    }

    private void ReturnToPatrol()
    {
        Vector3 flatReturn = FlattenY(returnTarget);
        Vector3 toReturn = flatReturn - transform.position;

        RotateTowards(toReturn);
        transform.position = Vector3.MoveTowards(transform.position, flatReturn, returnSpeed * Time.deltaTime);
        isMoving = true;

        Vector3 remaining = flatReturn - transform.position;
        if (remaining.sqrMagnitude < arrivalThresholdSqr)
        {
            currentState = EnemyState.Patrol;
            patrolWaitTimer = 0f;

            // Al reanudar, dirige el patrullaje hacia el extremo más lejano del segmento.
            if (posA != null && posB != null)
            {
                float distToASqr = (FlattenY(posA.position) - transform.position).sqrMagnitude;
                float distToBSqr = (FlattenY(posB.position) - transform.position).sqrMagnitude;
                target = distToBSqr >= distToASqr ? posB.position : posA.position;
            }
        }
    }

    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = targetCharacter.position - transform.position;
        toTarget.y = 0f;

        float sqrDistance = toTarget.sqrMagnitude;
        if (sqrDistance < 0.0001f) return true;
        if (sqrDistance > detectionRange * detectionRange) return false;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return false;
        forward.Normalize();

        Vector3 directionNormalized = toTarget / Mathf.Sqrt(sqrDistance);
        float dot = Vector3.Dot(forward, directionNormalized);
        float cosThreshold = Mathf.Cos(visionAngle * 0.5f * Mathf.Deg2Rad);

        return dot >= cosThreshold;
    }

    private bool ShouldAbandonChase()
    {
        if (targetCharacter == null) return true;
        if (posA == null || posB == null) return false;

        Vector3 closestPoint = GetClosestPointOnPatrolSegment(transform.position);
        Vector3 offset = transform.position - closestPoint;
        offset.y = 0f;

        return offset.sqrMagnitude > maxPatrolDistance * maxPatrolDistance;
    }

    private void EnterReturnState()
    {
        currentState = EnemyState.Return;
        returnTarget = (posA != null && posB != null)
            ? GetClosestPointOnPatrolSegment(transform.position)
            : transform.position;
    }

    private Vector3 GetClosestPointOnPatrolSegment(Vector3 point)
    {
        Vector3 a = new Vector3(posA.position.x, point.y, posA.position.z);
        Vector3 b = new Vector3(posB.position.x, point.y, posB.position.z);
        Vector3 ab = b - a;
        float abSqrMag = ab.sqrMagnitude;

        if (abSqrMag < 0.0001f) return a;

        float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / abSqrMag);
        return a + ab * t;
    }

    private void RotateTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private Vector3 FlattenY(Vector3 position)
    {
        return new Vector3(position.x, transform.position.y, position.z);
    }

    private void UpdateAnimator(float activeSpeed)
    {
        if (animator == null) return;

        float animSpeed = 0f;
        if (isMoving && referenceWalkSpeed > 0.01f)
        {
            animSpeed = activeSpeed / referenceWalkSpeed;
        }

        animator.SetFloat(SpeedHash, animSpeed);
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        // Ruta de patrulla (A <-> B) y límite de territorio (Opción B)
        if (posA != null && posB != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(posA.position, posB.position);
            Gizmos.DrawSphere(posA.position, 0.2f);
            Gizmos.DrawSphere(posB.position, 0.2f);

            Gizmos.color = new Color(1f, 0.65f, 0f, 0.45f);
            Gizmos.DrawWireSphere(posA.position, maxPatrolDistance);
            Gizmos.DrawWireSphere(posB.position, maxPatrolDistance);
        }

        // Cono de visión
        Vector3 origin = transform.position + Vector3.up * 1.1f;
        Color stateColor = currentState switch
        {
            EnemyState.Chase => Color.red,
            EnemyState.Return => Color.blue,
            _ => Color.yellow
        };
        Gizmos.color = stateColor;

        float halfAngle = visionAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;

        Gizmos.DrawLine(origin, origin + leftDir * detectionRange);
        Gizmos.DrawLine(origin, origin + rightDir * detectionRange);

        const int segments = 16;
        Vector3 prevPoint = origin + leftDir * detectionRange;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -halfAngle + (visionAngle * i / segments);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 nextPoint = origin + dir * detectionRange;
            Gizmos.DrawLine(prevPoint, nextPoint);
            prevPoint = nextPoint;
        }

        // Distancia mínima de persecución
        Gizmos.color = new Color(1f, 0f, 1f, 0.55f);
        Gizmos.DrawWireSphere(transform.position, minDistance);

        // Punto de retorno cuando está regresando
        if (Application.isPlaying && currentState == EnemyState.Return)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(transform.position, returnTarget);
            Gizmos.DrawSphere(returnTarget, 0.18f);
        }
    }
}
