using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

public class WorkerUnit : GameUnit
{
    [Header("Worker-Specific Settings")]
    [SerializeField] private bool enableMovement = true;
    [SerializeField] private float movementSpeed = 5f;
    
    // Components
    private UnitMovement unitMovement;
    private NavMeshAgent navAgent;
    
    // Movement properties
    public bool HasMovementTarget => unitMovement != null && unitMovement.HasTarget;
    public bool IsMoving => unitMovement != null && unitMovement.IsMoving;
    public Vector3 MovementTarget => unitMovement != null ? unitMovement.TargetPosition : Vector3.zero;

    protected override void Awake()
    {
        // Call base class Awake first
        base.Awake();
        
        // Initialize movement components
        InitializeMovementComponents();
    }
    
    protected override void Start()
    {
        // Call base class Start first
        base.Start();
        
        // Setup worker-specific event listeners
        SetupMovementEventListeners();
    }

    void Update()
    {
        // Handle input for testing (remove in production)
        HandleTestInput();
    }
    
    // Override the abstract method from GameUnit
    protected override void OnUnitSpecificDeath()
    {
        // Worker-specific death handling
        Debug.Log($"WorkerUnit {UnitName}: Handling worker-specific death...");
        
        // Stop movement when dead
        if (enableMovement && unitMovement != null)
        {
            StopMovement();
        }
        
        // You can add worker-specific death logic here:
        // - Drop resources
        // - Disable work abilities
        // - Play worker death animation
        // - etc.
    }
    
    // Test input handling (remove in production)
    private void HandleTestInput()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            Heal(20);
        }
        
        if (Input.GetKeyDown(KeyCode.D))
        {
            TakeDamage(20);
        }
        
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestoreFullHealth();
        }
        
        // Movement test keys
        if (Input.GetKeyDown(KeyCode.T) && enableMovement)
        {
            Vector3 testTarget = transform.position + Random.insideUnitSphere * 10f;
            testTarget.y = transform.position.y; // Keep on same Y level
            SetMovementTarget(testTarget);
        }
    }
    
    // Worker-specific context menu methods
    [ContextMenu("Test Random Movement")]
    private void TestRandomMovement()
    {
        if (enableMovement)
        {
            Vector3 testTarget = transform.position + Random.insideUnitSphere * 10f;
            testTarget.y = transform.position.y; // Keep on same Y level
            SetMovementTarget(testTarget);
        }
    }
    
    [ContextMenu("Debug Worker State")]
    private void DebugWorkerState()
    {
        // Call base debug method first
        DebugUnitState();
        
        // Add worker-specific debug info
        Debug.Log($"WorkerUnit {UnitName} Worker-Specific State:");
        Debug.Log($"  Movement Enabled: {enableMovement}");
        Debug.Log($"  Movement Speed: {movementSpeed}");
        Debug.Log($"  Has Movement Target: {HasMovementTarget}");
        Debug.Log($"  Is Moving: {IsMoving}");
        if (HasMovementTarget)
        {
            Debug.Log($"  Movement Target: {MovementTarget}");
        }
    }
    
    // Movement methods
    private void InitializeMovementComponents()
    {
        if (!enableMovement) return;
        
        // Get or add UnitMovement component
        unitMovement = GetComponent<UnitMovement>();
        if (unitMovement == null)
        {
            unitMovement = gameObject.AddComponent<UnitMovement>();
            Debug.Log($"WorkerUnit: Added UnitMovement component to {gameObject.name}");
        }
        
        // Get or add NavMeshAgent component
        navAgent = GetComponent<NavMeshAgent>();
        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            Debug.Log($"WorkerUnit: Added NavMeshAgent component to {gameObject.name}");
        }
        
        // Configure NavMeshAgent
        if (navAgent != null)
        {
            navAgent.speed = movementSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.acceleration = 8f;
            navAgent.updateRotation = true;
            navAgent.updateUpAxis = false;
        }
    }
    
    private void SetupMovementEventListeners()
    {
        if (unitMovement != null)
        {
            unitMovement.OnMovementStarted += (target) => {
                Debug.Log($"WorkerUnit {gameObject.name}: Started moving to {target}");
            };
            
            unitMovement.OnMovementCompleted += () => {
                Debug.Log($"WorkerUnit {gameObject.name}: Reached destination");
            };
            
            unitMovement.OnMovementFailed += () => {
                Debug.Log($"WorkerUnit {gameObject.name}: Movement failed");
            };
        }
    }
    
    // Public movement methods
    public void SetMovementTarget(Vector3 target)
    {
        if (!enableMovement || unitMovement == null) return;
        
        unitMovement.SetMovementTarget(target);
    }
    
    public void SetFormationTarget(Vector3 target, int index, int totalUnits)
    {
        if (!enableMovement || unitMovement == null) return;
        
        unitMovement.SetFormationTarget(target, index, totalUnits);
    }
    
    public void StopMovement()
    {
        if (!enableMovement || unitMovement == null) return;
        
        unitMovement.StopMovement();
    }
    
    public bool HasReachedTarget()
    {
        if (!enableMovement || unitMovement == null) return true;
        
        return !unitMovement.HasTarget || unitMovement.DistanceToTarget <= 0.5f;
    }
    
}
