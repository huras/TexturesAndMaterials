using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

public class WorkerUnit : MonoBehaviour
{
    [Header("Health")]
    public int maxHP = 100;
    public int currentHP;

    [Header("UI Components")]
    public Canvas unitCanvas;
    [SerializeField] private GenericUnitBar healthBar;
    
    [Header("Health Bar Settings")]
    [SerializeField] private bool showHealthBar = true;
    [SerializeField] private bool autoUpdateHealthBar = true;
    
    [Header("Movement")]
    [SerializeField] private bool enableMovement = true;
    [SerializeField] private float movementSpeed = 5f;
    
    // Events
    public System.Action<int, int> OnHealthChanged;
    public System.Action OnUnitDied;
    public System.Action OnUnitHealed;
    
    // Components
    private UnitMovement unitMovement;
    private NavMeshAgent navAgent;
    
    // Properties
    public int CurrentHP 
    { 
        get => currentHP; 
        private set 
        { 
            int oldHP = currentHP;
            currentHP = Mathf.Clamp(value, 0, maxHP);
            
            if (oldHP != currentHP)
            {
                OnHealthChanged?.Invoke(currentHP, maxHP);
                
                if (currentHP <= 0)
                    OnUnitDied?.Invoke();
                else if (currentHP > oldHP)
                    OnUnitHealed?.Invoke();
                    
                if (autoUpdateHealthBar)
                    UpdateHealthBar();
            }
        }
    }
    
    public int MaxHP 
    { 
        get => maxHP; 
        set 
        { 
            maxHP = Mathf.Max(1, value);
            if (currentHP > maxHP)
                currentHP = maxHP;
                
            if (autoUpdateHealthBar)
                UpdateHealthBar();
        }
    }
    
    public bool IsDead => currentHP <= 0;
    public float HealthPercentage => (float)currentHP / maxHP * 100f;
    
    // Movement properties
    public bool HasMovementTarget => unitMovement != null && unitMovement.HasTarget;
    public bool IsMoving => unitMovement != null && unitMovement.IsMoving;
    public Vector3 MovementTarget => unitMovement != null ? unitMovement.TargetPosition : Vector3.zero;

    private void Awake()
    {
        // Initialize current HP to max HP
        currentHP = maxHP;
        
        // Get the Canvas component from children
        unitCanvas = GetComponentInChildren<Canvas>();
        
        if (unitCanvas == null)
        {
            Debug.LogWarning("WorkerUnit: No Canvas component found in children!");
        }
        
        // Auto-find health bar if not assigned
        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<GenericUnitBar>();
            if (healthBar != null)
            {
                Debug.Log($"WorkerUnit: Auto-found health bar: {healthBar.name}");
            }
        }
        
        // Create health bar if none exists
        if (healthBar == null && unitCanvas != null)
        {
            CreateHealthBar();
        }
        
        // Initialize movement components
        InitializeMovementComponents();
    }
    
    private void CreateHealthBar()
    {
        // Ensure we have a Canvas
        if (unitCanvas == null)
        {
            // Create a Canvas if none exists
            GameObject canvasGO = new GameObject("UnitCanvas");
            canvasGO.transform.SetParent(transform);
            unitCanvas = canvasGO.AddComponent<Canvas>();
            unitCanvas.renderMode = RenderMode.WorldSpace;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
            
            Debug.Log($"WorkerUnit: Created new Canvas: {unitCanvas.name}");
        }
        
        // Create a new GameObject for the health bar
        GameObject healthBarGO = new GameObject("HealthBar");
        healthBarGO.transform.SetParent(unitCanvas.transform);
        
        // Add the GenericUnitBar component
        healthBar = healthBarGO.AddComponent<GenericUnitBar>();
        
        Debug.Log($"WorkerUnit: Created new health bar: {healthBar.name}");
        
        // Wait a frame for the component to initialize, then configure it
        StartCoroutine(ConfigureHealthBarAfterInit());
    }
    
    private System.Collections.IEnumerator ConfigureHealthBarAfterInit()
    {
        // Wait for the GenericUnitBar to fully initialize
        yield return null;
        
        if (healthBar != null)
        {
            // Now configure the health bar
            InitializeHealthBar();
        }
    }

    void Start()
    {
        InitializeHealthBar();
        SetupEventListeners();
        SetupMovementEventListeners();
    }

    void Update()
    {
        // Handle input for testing (remove in production)
        HandleTestInput();
    }
    
    private void InitializeHealthBar()
    {
        if (healthBar != null && showHealthBar)
        {
            // Configure the health bar
            healthBar.MaxValue = maxHP;
            healthBar.CurrentValue = currentHP;
            
            // Set the health gradient (red -> yellow -> green)
            Gradient healthGradient = new Gradient();
            healthGradient.SetKeys(
                new GradientColorKey[] 
                { 
                    new GradientColorKey(Color.red, 0.0f),      // Low health = red
                    new GradientColorKey(new Color(1, 0.5f, 0), 0.1f),     // Full health = green
                    // new GradientColorKey(Color.yellow, 0.5f),   // Medium health = yellow
                    new GradientColorKey(Color.green, 1.0f)     // Full health = green
                },
                new GradientAlphaKey[] 
                { 
                    new GradientAlphaKey(1.0f, 0.0f),
                    new GradientAlphaKey(1.0f, 1.0f)
                }
            );
            healthBar.SetGradient(healthGradient);
            
            // Setup the health bar - just set the size, position is handled by parenting
            Vector2 barSize = new Vector2(2f, 0.3f); // Width and height
            healthBar.SetBarSize(barSize);
            healthBar.transform.localPosition = new Vector3(0, 2.5f, 0);
            

            
            Debug.Log($"WorkerUnit: Health bar initialized - Max HP: {maxHP}, Current HP: {currentHP}");
        }
        else if (healthBar == null)
        {
            Debug.LogWarning("WorkerUnit: No health bar assigned! HP will not be displayed.");
        }
    }
    
    private void SetupEventListeners()
    {
        if (healthBar != null)
        {
            healthBar.OnValueEmpty += () => {
                Debug.Log($"WorkerUnit {gameObject.name}: Health bar is empty!");
            };
            
            healthBar.OnValueFull += () => {
                Debug.Log($"WorkerUnit {gameObject.name}: Health bar is full!");
            };
        }
    }
    
    private void UpdateHealthBar()
    {
        if (healthBar != null && showHealthBar)
        {
            healthBar.CurrentValue = currentHP;
        }
    }
    
    // Public methods for health management
    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP -= damage;
        
        Debug.Log($"WorkerUnit {gameObject.name}: Took {damage} damage! HP: {oldHP} -> {currentHP}");
        
        if (IsDead)
        {
            Debug.Log($"WorkerUnit {gameObject.name}: Unit died!");
            HandleDeath();
        }
    }
    
    public void Heal(int healAmount)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP += healAmount;
        
        Debug.Log($"WorkerUnit {gameObject.name}: Healed {healAmount} HP! HP: {oldHP} -> {currentHP}");
    }
    
    public void SetHealth(int newHP)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP = newHP;
        
        Debug.Log($"WorkerUnit {gameObject.name}: Health set to {newHP}! HP: {oldHP} -> {currentHP}");
    }
    
    public void RestoreFullHealth()
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP = maxHP;
        
        Debug.Log($"WorkerUnit {gameObject.name}: Health fully restored! HP: {oldHP} -> {currentHP}");
    }
    
    public void SetMaxHealth(int newMaxHP)
    {
        int oldMaxHP = maxHP;
        MaxHP = newMaxHP;
        
        Debug.Log($"WorkerUnit {gameObject.name}: Max HP changed! Max HP: {oldMaxHP} -> {maxHP}");
    }
    
    private void HandleDeath()
    {
        // Disable the unit or trigger death animation
        Debug.Log($"WorkerUnit {gameObject.name}: Handling death...");
        
        // You can add death logic here:
        // - Play death animation
        // - Disable movement/actions
        // - Drop resources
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
    
    // Editor helper methods
    [ContextMenu("Take 20 Damage")]
    private void TestTakeDamage()
    {
        TakeDamage(20);
    }
    
    [ContextMenu("Heal 20 HP")]
    private void TestHeal()
    {
        Heal(20);
    }
    
    [ContextMenu("Restore Full Health")]
    private void TestRestoreHealth()
    {
        RestoreFullHealth();
    }
    
    [ContextMenu("Debug Health State")]
    private void DebugHealthState()
    {
        Debug.Log($"WorkerUnit {gameObject.name} Health State:");
        Debug.Log($"  Current HP: {currentHP}");
        Debug.Log($"  Max HP: {maxHP}");
        Debug.Log($"  Health Percentage: {HealthPercentage:F1}%");
        Debug.Log($"  Is Dead: {IsDead}");
        Debug.Log($"  Health Bar: {(healthBar != null ? healthBar.name : "NULL")}");
    }
    
    // Validation
    private void OnValidate()
    {
        if (maxHP < 1)
            maxHP = 1;
            
        if (currentHP < 0)
            currentHP = 0;
        else if (currentHP > maxHP)
            currentHP = maxHP;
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
