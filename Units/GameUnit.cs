using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public abstract class GameUnit : MonoBehaviour
{
    [Header("Basic Unit Info")]
    [SerializeField] protected string unitName = "Unknown Unit";
    [SerializeField] protected Sprite faceSprite;
    [SerializeField] protected int maxHP = 100;
    [SerializeField] protected int currentHP;
    
    [Header("UI Components")]
    [SerializeField] protected Canvas unitCanvas;
    [SerializeField] protected GenericUnitBar healthBar;
    
    [Header("Health Bar Settings")]
    [SerializeField] protected bool showHealthBar = true;
    [SerializeField] protected bool autoUpdateHealthBar = true;
    
    // Events
    public System.Action<int, int> OnHealthChanged;
    public System.Action OnUnitDied;
    public System.Action OnUnitHealed;
    public System.Action<string> OnUnitNameChanged;
    
    // Properties
    public virtual string UnitName 
    { 
        get => unitName; 
        set 
        { 
            string oldName = unitName;
            unitName = value;
            if (oldName != unitName)
            {
                OnUnitNameChanged?.Invoke(unitName);
                gameObject.name = unitName; // Update GameObject name too
            }
        }
    }
    
    public virtual Sprite FaceSprite 
    { 
        get => faceSprite; 
        set => faceSprite = value; 
    }
    
    public virtual int CurrentHP 
    { 
        get => currentHP; 
        protected set 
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
    
    public virtual int MaxHP 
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
    
    public virtual bool IsDead => currentHP <= 0;
    public virtual float HealthPercentage => (float)currentHP / maxHP * 100f;
    
    protected virtual void Awake()
    {
        // Initialize current HP to max HP
        currentHP = maxHP;
        
        // Set GameObject name to unit name
        if (!string.IsNullOrEmpty(unitName))
        {
            gameObject.name = unitName;
        }
        
        // Get the Canvas component from children
        if (unitCanvas == null)
        {
            unitCanvas = GetComponentInChildren<Canvas>();
        }
        
        if (unitCanvas == null)
        {
            Debug.LogWarning($"GameUnit {unitName}: No Canvas component found in children!");
        }
        
        // Auto-find health bar if not assigned
        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<GenericUnitBar>();
            if (healthBar != null)
            {
                Debug.Log($"GameUnit {unitName}: Auto-found health bar: {healthBar.name}");
            }
        }
        
        // Create health bar if none exists
        if (healthBar == null && unitCanvas != null)
        {
            CreateHealthBar();
        }
    }
    
    protected virtual void Start()
    {
        InitializeHealthBar();
        SetupEventListeners();
    }
    
    protected virtual void CreateHealthBar()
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
            
            Debug.Log($"GameUnit {unitName}: Created new Canvas: {unitCanvas.name}");
        }
        
        // Create a new GameObject for the health bar
        GameObject healthBarGO = new GameObject("HealthBar");
        healthBarGO.transform.SetParent(unitCanvas.transform);
        
        // Add the GenericUnitBar component
        healthBar = healthBarGO.AddComponent<GenericUnitBar>();
        
        Debug.Log($"GameUnit {unitName}: Created new health bar: {healthBar.name}");
        
        // Wait a frame for the component to initialize, then configure it
        StartCoroutine(ConfigureHealthBarAfterInit());
    }
    
    protected virtual System.Collections.IEnumerator ConfigureHealthBarAfterInit()
    {
        // Wait for the GenericUnitBar to fully initialize
        yield return null;
        
        if (healthBar != null)
        {
            // Now configure the health bar
            InitializeHealthBar();
        }
    }
    
    protected virtual void InitializeHealthBar()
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
                    new GradientColorKey(new Color(1, 0.5f, 0), 0.1f),     // Very low health = orange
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
            
            Debug.Log($"GameUnit {unitName}: Health bar initialized - Max HP: {maxHP}, Current HP: {currentHP}");
        }
        else if (healthBar == null)
        {
            Debug.LogWarning($"GameUnit {unitName}: No health bar assigned! HP will not be displayed.");
        }
    }
    
    protected virtual void SetupEventListeners()
    {
        if (healthBar != null)
        {
            healthBar.OnValueEmpty += () => {
                Debug.Log($"GameUnit {unitName}: Health bar is empty!");
            };
            
            healthBar.OnValueFull += () => {
                Debug.Log($"GameUnit {unitName}: Health bar is full!");
            };
        }
    }
    
    protected virtual void UpdateHealthBar()
    {
        if (healthBar != null && showHealthBar)
        {
            healthBar.CurrentValue = currentHP;
        }
    }
    
    // Public methods for health management
    public virtual void TakeDamage(int damage)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP -= damage;
        
        Debug.Log($"GameUnit {unitName}: Took {damage} damage! HP: {oldHP} -> {currentHP}");
        
        if (IsDead)
        {
            Debug.Log($"GameUnit {unitName}: Unit died!");
            HandleDeath();
        }
    }
    
    public virtual void Heal(int healAmount)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP += healAmount;
        
        Debug.Log($"GameUnit {unitName}: Healed {healAmount} HP! HP: {oldHP} -> {currentHP}");
    }
    
    public virtual void SetHealth(int newHP)
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP = newHP;
        
        Debug.Log($"GameUnit {unitName}: Health set to {newHP}! HP: {oldHP} -> {currentHP}");
    }
    
    public virtual void RestoreFullHealth()
    {
        if (IsDead) return;
        
        int oldHP = currentHP;
        CurrentHP = maxHP;
        
        Debug.Log($"GameUnit {unitName}: Health fully restored! HP: {oldHP} -> {currentHP}");
    }
    
    public virtual void SetMaxHealth(int newMaxHP)
    {
        int oldMaxHP = maxHP;
        MaxHP = newMaxHP;
        
        Debug.Log($"GameUnit {unitName}: Max HP changed! Max HP: {oldMaxHP} -> {maxHP}");
    }
    
    protected virtual void HandleDeath()
    {
        // Base death handling - can be overridden by subclasses
        Debug.Log($"GameUnit {unitName}: Handling death...");
        
        // You can add base death logic here:
        // - Play death animation
        // - Disable movement/actions
        // - Drop resources
        // - etc.
        
        // Call abstract method for unit-specific death behavior
        OnUnitSpecificDeath();
    }
    
    // Abstract method that subclasses must implement
    protected abstract void OnUnitSpecificDeath();
    
    // Validation
    protected virtual void OnValidate()
    {
        if (maxHP < 1)
            maxHP = 1;
            
        if (currentHP < 0)
            currentHP = 0;
        else if (currentHP > maxHP)
            currentHP = maxHP;
            
        if (string.IsNullOrEmpty(unitName))
            unitName = "Unknown Unit";
    }
    
    // Editor helper methods
    [ContextMenu("Take 20 Damage")]
    protected virtual void TestTakeDamage()
    {
        TakeDamage(20);
    }
    
    [ContextMenu("Heal 20 HP")]
    protected virtual void TestHeal()
    {
        Heal(20);
    }
    
    [ContextMenu("Restore Full Health")]
    protected virtual void TestRestoreHealth()
    {
        RestoreFullHealth();
    }
    
    [ContextMenu("Debug Unit State")]
    protected virtual void DebugUnitState()
    {
        Debug.Log($"GameUnit {unitName} State:");
        Debug.Log($"  Current HP: {currentHP}");
        Debug.Log($"  Max HP: {maxHP}");
        Debug.Log($"  Health Percentage: {HealthPercentage:F1}%");
        Debug.Log($"  Is Dead: {IsDead}");
        Debug.Log($"  Face Sprite: {(faceSprite != null ? faceSprite.name : "NULL")}");
        Debug.Log($"  Health Bar: {(healthBar != null ? healthBar.name : "NULL")}");
    }
}
