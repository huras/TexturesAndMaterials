using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TownCenter : MonoBehaviour
{
    [Header("Production Settings")]
    [SerializeField] private GameObject workerUnitPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float productionTime = 3f;
    [SerializeField] private int foodCostPerUnit = 50;
    [SerializeField] private int maxQueueSize = 5;
    
    [Header("Resources")]
    [SerializeField] private int currentFood = 1000; // Starting food
    
    [Header("Building Settings")]
    [SerializeField] private Sprite buildingSprite;
    [SerializeField] private string buildingName = "Town Center";
    
    [Header("UI Settings")]
    [SerializeField] private bool showUIOnlyWhenSelected = true;
    
    // Production state
    private Queue<WorkerProductionOrder> productionQueue = new Queue<WorkerProductionOrder>();
    private WorkerProductionOrder currentProduction = null;
    private bool isProducing = false;
    private float productionTimer = 0f;
    
    // Selection state
    private bool isSelected = false;
    
    // Events
    public System.Action<int> OnFoodChanged;
    public System.Action<WorkerUnit> OnWorkerProduced;
    public System.Action<int> OnQueueChanged;
    
    [System.Serializable]
    private class WorkerProductionOrder
    {
        public float startTime;
        public float duration;
        public int foodCost;
        
        public WorkerProductionOrder(float duration, int cost)
        {
            this.startTime = Time.time;
            this.duration = duration;
            this.foodCost = cost;
        }
        
        public float Progress => Mathf.Clamp01((Time.time - startTime) / duration);
        public bool IsComplete => Progress >= 1f;
    }
    
    void Awake()
    {
        // Find worker unit prefab if not assigned
        if (workerUnitPrefab == null)
        {
            // Try to find the Worker Unit prefab
            workerUnitPrefab = Resources.Load<GameObject>("Worker Unit");
            if (workerUnitPrefab == null)
            {
                Debug.LogWarning("TownCenter: Worker Unit prefab not found! Please assign it in the inspector.");
            }
        }
        
        // Set spawn point if not assigned
        if (spawnPoint == null)
        {
            // Create a spawn point slightly in front of the town center
            GameObject spawnGO = new GameObject("SpawnPoint");
            spawnGO.transform.SetParent(transform);
            spawnGO.transform.localPosition = new Vector3(0, 0, 3);
            spawnPoint = spawnGO.transform;
        }
        
        // UI is now handled by BuildingSelectionUI - no need to create world-space UI
    }
    
    void Start()
    {
        // No local UI setup needed - handled by BuildingSelectionUI
    }
    
    void Update()
    {
        ProcessProduction();
        HandleInput();
    }
    
    private void HandleInput()
    {
        // Simple selection for testing - click on town center to select/deselect
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.gameObject == gameObject)
                {
                    ToggleSelection();
                }
                else if (showUIOnlyWhenSelected)
                {
                    SetSelected(false);
                }
            }
        }
    }
    
    private void ProcessProduction()
    {
        // Start new production if queue has items and not currently producing
        if (!isProducing && productionQueue.Count > 0)
        {
            StartNextProduction();
        }
        
        // Update current production
        if (isProducing && currentProduction != null)
        {
            if (currentProduction.IsComplete)
            {
                CompleteCurrentProduction();
            }
        }
    }
    
    private void StartNextProduction()
    {
        if (productionQueue.Count == 0) return;
        
        currentProduction = productionQueue.Dequeue();
        isProducing = true;
        productionTimer = 0f;
        
        Debug.Log($"TownCenter: Started producing worker unit. Queue size: {productionQueue.Count}");
        OnQueueChanged?.Invoke(productionQueue.Count);
    }
    
    private void CompleteCurrentProduction()
    {
        if (currentProduction == null) return;
        
        // Spawn the worker unit
        SpawnWorkerUnit();
        
        // Reset production state
        currentProduction = null;
        isProducing = false;
        productionTimer = 0f;
        
        Debug.Log($"TownCenter: Worker unit production completed. Queue size: {productionQueue.Count}");
    }
    
    private void SpawnWorkerUnit()
    {
        if (workerUnitPrefab == null || spawnPoint == null)
        {
            Debug.LogError("TownCenter: Cannot spawn worker - missing prefab or spawn point!");
            return;
        }
        
        // Instantiate the worker unit
        GameObject workerGO = Instantiate(workerUnitPrefab, spawnPoint.position, spawnPoint.rotation);
        WorkerUnit workerUnit = workerGO.GetComponent<WorkerUnit>();
        
        if (workerUnit != null)
        {
            // Set unit name
            workerUnit.UnitName = $"Worker {Random.Range(1000, 9999)}";
            
            OnWorkerProduced?.Invoke(workerUnit);
            Debug.Log($"TownCenter: Spawned {workerUnit.UnitName} at {spawnPoint.position}");
        }
        else
        {
            Debug.LogError("TownCenter: Spawned object does not have WorkerUnit component!");
        }
    }
    
    public void QueueWorkerProduction()
    {
        // Check if we have enough food
        if (currentFood < foodCostPerUnit)
        {
            Debug.LogWarning($"TownCenter: Not enough food! Need {foodCostPerUnit}, have {currentFood}");
            return;
        }
        
        // Check queue size
        if (productionQueue.Count >= maxQueueSize)
        {
            Debug.LogWarning($"TownCenter: Production queue is full! ({maxQueueSize})");
            return;
        }
        
        // Consume food
        currentFood -= foodCostPerUnit;
        OnFoodChanged?.Invoke(currentFood);
        
        // Add to queue
        WorkerProductionOrder order = new WorkerProductionOrder(productionTime, foodCostPerUnit);
        productionQueue.Enqueue(order);
        
        OnQueueChanged?.Invoke(productionQueue.Count);
        
        Debug.Log($"TownCenter: Queued worker production. Food: {currentFood}, Queue: {productionQueue.Count}");
    }
    
    public void AddFood(int amount)
    {
        currentFood += amount;
        OnFoodChanged?.Invoke(currentFood);
        Debug.Log($"TownCenter: Added {amount} food. Total: {currentFood}");
    }
    
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        
        if (selected)
        {
            BuildingSelectionUI.ShowBuilding(this);
        }
        else
        {
            BuildingSelectionUI.HideBuilding();
        }
        
        Debug.Log($"TownCenter: {(selected ? "Selected" : "Deselected")}");
    }
    
    public void ToggleSelection()
    {
        SetSelected(!isSelected);
    }
    
    // Public properties for UI access  
    public int FoodCostPerUnit => foodCostPerUnit;
    public int MaxQueueSize => maxQueueSize;
    public Sprite BuildingSprite => buildingSprite;
    public string BuildingName => buildingName;
    
    // Old UI methods removed - now using BuildingSelectionUI
    
    // Public properties
    public bool IsProducing => isProducing;
    public int QueueSize => productionQueue.Count;
    public int CurrentFood => currentFood;
    public bool IsSelected => isSelected;
    
    // Context menu methods for testing
    [ContextMenu("Add 100 Food")]
    private void TestAddFood()
    {
        AddFood(100);
    }
    
    [ContextMenu("Produce Worker")]
    private void TestProduceWorker()
    {
        QueueWorkerProduction();
    }
    
    [ContextMenu("Toggle Selection")]
    private void TestToggleSelection()
    {
        ToggleSelection();
    }
}
