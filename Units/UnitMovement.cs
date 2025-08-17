using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class UnitMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float stoppingDistance = 0.5f;
    [SerializeField] private float pathfindingTimeout = 10f;
    
    [Header("Formation Settings")]
    [SerializeField] private float formationSpacing = 2f;
    [SerializeField] private FormationType formationType = FormationType.Circle;
    
    // Components
    private NavMeshAgent navAgent;
    private Rigidbody rb;
    private WorkerUnit workerUnit;
    
    // Movement state
    private Vector3 targetPosition;
    private bool hasTarget = false;
    private bool isMoving = false;
    private float pathfindingTimer = 0f;
    
    // Formation state
    private int formationIndex = 0;
    private Vector3 formationOffset = Vector3.zero;
    
    // Events
    public System.Action<Vector3> OnMovementStarted;
    public System.Action OnMovementCompleted;
    public System.Action OnMovementFailed;
    
    public enum FormationType
    {
        Circle,
        Square,
        Line,
        Wedge
    }
    
    void Awake()
    {
        navAgent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
        workerUnit = GetComponent<WorkerUnit>();
        
        if (navAgent == null)
        {
            Debug.LogError($"UnitMovement: No NavMeshAgent found on {gameObject.name}!");
        }
        
        if (workerUnit == null)
        {
            Debug.LogError($"UnitMovement: No WorkerUnit component found on {gameObject.name}!");
        }
    }
    
    void Start()
    {
        InitializeNavAgent();
    }
    
    void Update()
    {
        UpdateMovement();
        UpdatePathfinding();
    }
    
    private void InitializeNavAgent()
    {
        if (navAgent == null) return;
        
        navAgent.speed = movementSpeed;
        navAgent.angularSpeed = rotationSpeed;
        navAgent.stoppingDistance = stoppingDistance;
        navAgent.acceleration = 8f;
        navAgent.updateRotation = true;
        navAgent.updateUpAxis = false;
    }
    
    private void UpdateMovement()
    {
        if (!hasTarget || navAgent == null) return;
        
        // Check if we've reached the target
        if (Vector3.Distance(transform.position, targetPosition) <= stoppingDistance)
        {
            OnReachedTarget();
        }
        
        // Update movement state
        isMoving = navAgent.velocity.magnitude > 0.1f;
    }
    
    private void UpdatePathfinding()
    {
        if (!hasTarget || navAgent == null) return;
        
        // Check if pathfinding is taking too long
        if (isMoving)
        {
            pathfindingTimer += Time.deltaTime;
            
            if (pathfindingTimer > pathfindingTimeout)
            {
                Debug.LogWarning($"UnitMovement: Pathfinding timeout for {gameObject.name}");
                OnMovementFailed?.Invoke();
                StopMovement();
            }
        }
    }
    
    public void SetMovementTarget(Vector3 target)
    {
        if (navAgent == null) return;
        
        targetPosition = target;
        hasTarget = true;
        isMoving = false;
        pathfindingTimer = 0f;
        
        // Set the NavMeshAgent destination
        navAgent.SetDestination(target);
        
        // Check if path is valid
        if (navAgent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            Debug.LogWarning($"UnitMovement: Invalid path to {target} for {gameObject.name}");
            OnMovementFailed?.Invoke();
            return;
        }
        
        OnMovementStarted?.Invoke(target);
        Debug.Log($"UnitMovement: {gameObject.name} moving to {target}");
    }
    
    public void SetFormationTarget(Vector3 target, int index, int totalUnits)
    {
        if (navAgent == null) return;
        
        formationIndex = index;
        formationOffset = CalculateFormationOffset(index, totalUnits);
        
        Vector3 formationTarget = target + formationOffset;
        SetMovementTarget(formationTarget);
    }
    
    private Vector3 CalculateFormationOffset(int index, int totalUnits)
    {
        switch (formationType)
        {
            case FormationType.Circle:
                return CalculateCircleFormation(index, totalUnits);
            case FormationType.Square:
                return CalculateSquareFormation(index, totalUnits);
            case FormationType.Line:
                return CalculateLineFormation(index, totalUnits);
            case FormationType.Wedge:
                return CalculateWedgeFormation(index, totalUnits);
            default:
                return Vector3.zero;
        }
    }
    
    private Vector3 CalculateCircleFormation(int index, int totalUnits)
    {
        if (totalUnits <= 1) return Vector3.zero;
        
        float angle = (360f / totalUnits) * index * Mathf.Deg2Rad;
        float radius = formationSpacing * Mathf.Sqrt(totalUnits) / (2f * Mathf.PI);
        
        return new Vector3(
            Mathf.Cos(angle) * radius,
            0,
            Mathf.Sin(angle) * radius
        );
    }
    
    private Vector3 CalculateSquareFormation(int index, int totalUnits)
    {
        if (totalUnits <= 1) return Vector3.zero;
        
        int sideLength = Mathf.CeilToInt(Mathf.Sqrt(totalUnits));
        int row = index / sideLength;
        int col = index % sideLength;
        
        return new Vector3(
            (col - sideLength / 2f) * formationSpacing,
            0,
            (row - sideLength / 2f) * formationSpacing
        );
    }
    
    private Vector3 CalculateLineFormation(int index, int totalUnits)
    {
        if (totalUnits <= 1) return Vector3.zero;
        
        return new Vector3(
            (index - totalUnits / 2f) * formationSpacing,
            0,
            0
        );
    }
    
    private Vector3 CalculateWedgeFormation(int index, int totalUnits)
    {
        if (totalUnits <= 1) return Vector3.zero;
        
        if (index == 0) return Vector3.zero; // Leader
        
        int row = Mathf.FloorToInt((Mathf.Sqrt(1 + 8 * index) - 1) / 2);
        int positionInRow = index - (row * (row + 1)) / 2;
        
        return new Vector3(
            (positionInRow - row / 2f) * formationSpacing,
            0,
            -row * formationSpacing
        );
    }
    
    private void OnReachedTarget()
    {
        hasTarget = false;
        isMoving = false;
        pathfindingTimer = 0f;
        
        // Stop the NavMeshAgent
        if (navAgent != null)
        {
            navAgent.ResetPath();
        }
        
        OnMovementCompleted?.Invoke();
        Debug.Log($"UnitMovement: {gameObject.name} reached target at {targetPosition}");
    }
    
    public void StopMovement()
    {
        hasTarget = false;
        isMoving = false;
        pathfindingTimer = 0f;
        
        if (navAgent != null)
        {
            navAgent.ResetPath();
        }
        
        Debug.Log($"UnitMovement: {gameObject.name} movement stopped");
    }
    
    public void SetFormationType(FormationType newFormationType)
    {
        formationType = newFormationType;
    }
    
    public void SetFormationSpacing(float newSpacing)
    {
        formationSpacing = Mathf.Max(0.1f, newSpacing);
    }
    
    // Public properties
    public bool HasTarget => hasTarget;
    public bool IsMoving => isMoving;
    public Vector3 TargetPosition => targetPosition;
    public float DistanceToTarget => hasTarget ? Vector3.Distance(transform.position, targetPosition) : 0f;
    public FormationType CurrentFormation => formationType;
    public float FormationSpacing => formationSpacing;
    
    // Public methods for external control
    public void SetMovementSpeed(float speed)
    {
        movementSpeed = Mathf.Max(0.1f, speed);
        if (navAgent != null)
        {
            navAgent.speed = movementSpeed;
        }
    }
    
    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = Mathf.Max(0.1f, speed);
        if (navAgent != null)
        {
            navAgent.angularSpeed = rotationSpeed;
        }
    }
    
    public void SetStoppingDistance(float distance)
    {
        stoppingDistance = Mathf.Max(0.1f, distance);
        if (navAgent != null)
        {
            navAgent.stoppingDistance = stoppingDistance;
        }
    }
    
    // Validation
    private void OnValidate()
    {
        if (movementSpeed < 0.1f)
            movementSpeed = 0.1f;
            
        if (rotationSpeed < 0.1f)
            rotationSpeed = 0.1f;
            
        if (stoppingDistance < 0.1f)
            stoppingDistance = 0.1f;
            
        if (formationSpacing < 0.1f)
            formationSpacing = 0.1f;
            
        if (pathfindingTimeout < 1f)
            pathfindingTimeout = 1f;
    }
    
    // Gizmos for debugging
    private void OnDrawGizmos()
    {
        if (hasTarget)
        {
            // Draw target position
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(targetPosition, 0.5f);
            
            // Draw line to target
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, targetPosition);
            
            // Draw formation offset if applicable
            if (formationOffset != Vector3.zero)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(targetPosition + formationOffset, 0.3f);
                Gizmos.DrawLine(targetPosition, targetPosition + formationOffset);
            }
        }
        
        // Draw stopping distance
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);
    }
}
