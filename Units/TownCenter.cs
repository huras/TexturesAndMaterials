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
    
    [Header("UI References")]
    [SerializeField] private Canvas townCenterUI;
    [SerializeField] private Button produceWorkerButton;
    [SerializeField] private Text foodDisplayText;
    [SerializeField] private Text queueDisplayText;
    [SerializeField] private Slider productionProgressSlider;
    [SerializeField] private Text progressText;
    
    [Header("UI Settings")]
    [SerializeField] private Vector3 uiOffset = new Vector3(0, 3, 0);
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
        
        // Create UI if not assigned
        if (townCenterUI == null)
        {
            CreateTownCenterUI();
        }
    }
    
    void Start()
    {
        UpdateUI();
        SetupEventListeners();
        
        // Hide UI initially if set to show only when selected
        if (showUIOnlyWhenSelected)
        {
            SetUIVisible(false);
        }
    }
    
    void Update()
    {
        ProcessProduction();
        UpdateProductionUI();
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
        
        UpdateUI();
    }
    
    public void AddFood(int amount)
    {
        currentFood += amount;
        OnFoodChanged?.Invoke(currentFood);
        UpdateUI();
        Debug.Log($"TownCenter: Added {amount} food. Total: {currentFood}");
    }
    
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (showUIOnlyWhenSelected)
        {
            SetUIVisible(selected);
        }
        
        Debug.Log($"TownCenter: {(selected ? "Selected" : "Deselected")}");
    }
    
    public void ToggleSelection()
    {
        SetSelected(!isSelected);
    }
    
    private void SetUIVisible(bool visible)
    {
        if (townCenterUI != null)
        {
            townCenterUI.gameObject.SetActive(visible);
        }
    }
    
    private void UpdateUI()
    {
        if (foodDisplayText != null)
        {
            foodDisplayText.text = $"Food: {currentFood}";
        }
        
        if (queueDisplayText != null)
        {
            string queueText = $"Queue: {productionQueue.Count}";
            if (isProducing)
            {
                queueText += " (Producing...)";
            }
            queueDisplayText.text = queueText;
        }
        
        // Update button interactability
        if (produceWorkerButton != null)
        {
            bool canProduce = currentFood >= foodCostPerUnit && productionQueue.Count < maxQueueSize;
            produceWorkerButton.interactable = canProduce;
        }
    }
    
    private void UpdateProductionUI()
    {
        if (productionProgressSlider != null)
        {
            if (isProducing && currentProduction != null)
            {
                productionProgressSlider.value = currentProduction.Progress;
                productionProgressSlider.gameObject.SetActive(true);
                
                if (progressText != null)
                {
                    float remainingTime = productionTime - (Time.time - currentProduction.startTime);
                    progressText.text = $"Producing... {remainingTime:F1}s";
                }
            }
            else
            {
                productionProgressSlider.gameObject.SetActive(false);
                
                if (progressText != null)
                {
                    progressText.text = productionQueue.Count > 0 ? "Queued" : "Idle";
                }
            }
        }
    }
    
    private void SetupEventListeners()
    {
        if (produceWorkerButton != null)
        {
            produceWorkerButton.onClick.AddListener(QueueWorkerProduction);
        }
    }
    
    private void CreateTownCenterUI()
    {
        // Create canvas
        GameObject canvasGO = new GameObject("TownCenterUI");
        canvasGO.transform.SetParent(transform);
        townCenterUI = canvasGO.AddComponent<Canvas>();
        townCenterUI.renderMode = RenderMode.WorldSpace;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        
        // Position the canvas above the town center
        canvasGO.transform.localPosition = uiOffset;
        canvasGO.transform.localScale = Vector3.one * 0.01f; // Scale down for world space
        
        // Create main panel
        GameObject panelGO = new GameObject("TownCenterPanel");
        panelGO.transform.SetParent(canvasGO.transform);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(300, 200);
        panelRect.anchoredPosition = Vector2.zero;
        
        // Create food display
        CreateUIText("FoodDisplay", "Food: 1000", panelGO.transform, new Vector2(0, 70), ref foodDisplayText);
        
        // Create queue display
        CreateUIText("QueueDisplay", "Queue: 0", panelGO.transform, new Vector2(0, 40), ref queueDisplayText);
        
        // Create progress text
        CreateUIText("ProgressDisplay", "Idle", panelGO.transform, new Vector2(0, 10), ref progressText);
        
        // Create produce button
        CreateProduceButton(panelGO.transform);
        
        // Create progress slider
        CreateProgressSlider(panelGO.transform);
        
        Debug.Log("TownCenter: Created UI");
    }
    
    private void CreateUIText(string name, string text, Transform parent, Vector2 position, ref Text textRef)
    {
        GameObject textGO = new GameObject(name);
        textGO.transform.SetParent(parent);
        
        Text textComponent = textGO.AddComponent<Text>();
        textComponent.text = text;
        textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        textComponent.fontSize = 14;
        textComponent.color = Color.white;
        textComponent.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(280, 20);
        textRect.anchoredPosition = position;
        
        textRef = textComponent;
    }
    
    private void CreateProduceButton(Transform parent)
    {
        GameObject buttonGO = new GameObject("ProduceWorkerButton");
        buttonGO.transform.SetParent(parent);
        
        produceWorkerButton = buttonGO.AddComponent<Button>();
        Image buttonImage = buttonGO.AddComponent<Image>();
        buttonImage.color = new Color(0.4f, 0.6f, 0.4f, 0.8f);
        
        RectTransform buttonRect = buttonGO.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(200, 30);
        buttonRect.anchoredPosition = new Vector2(0, -20);
        
        // Button text
        GameObject buttonTextGO = new GameObject("ButtonText");
        buttonTextGO.transform.SetParent(buttonGO.transform);
        
        Text buttonText = buttonTextGO.AddComponent<Text>();
        buttonText.text = $"Produce Worker ({foodCostPerUnit} Food)";
        buttonText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        buttonText.fontSize = 12;
        buttonText.color = Color.white;
        buttonText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform buttonTextRect = buttonTextGO.GetComponent<RectTransform>();
        buttonTextRect.sizeDelta = new Vector2(200, 30);
        buttonTextRect.anchoredPosition = Vector2.zero;
    }
    
    private void CreateProgressSlider(Transform parent)
    {
        GameObject sliderGO = new GameObject("ProductionProgressSlider");
        sliderGO.transform.SetParent(parent);
        
        productionProgressSlider = sliderGO.AddComponent<Slider>();
        productionProgressSlider.minValue = 0f;
        productionProgressSlider.maxValue = 1f;
        productionProgressSlider.value = 0f;
        
        // Create background
        GameObject backgroundGO = new GameObject("Background");
        backgroundGO.transform.SetParent(sliderGO.transform);
        backgroundGO.AddComponent<RectTransform>();
        Image bgImage = backgroundGO.AddComponent<Image>();
        bgImage.color = Color.gray;
        
        RectTransform bgRect = backgroundGO.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(250, 10);
        bgRect.anchoredPosition = Vector2.zero;
        
        // Create fill
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(backgroundGO.transform);
        fillGO.AddComponent<RectTransform>();
        Image fillImage = fillGO.AddComponent<Image>();
        fillImage.color = Color.green;
        
        RectTransform fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.sizeDelta = new Vector2(250, 10);
        fillRect.anchoredPosition = Vector2.zero;
        
        productionProgressSlider.fillRect = fillRect;
        
        RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
        sliderRect.sizeDelta = new Vector2(250, 10);
        sliderRect.anchoredPosition = new Vector2(0, -60);
        
        // Hide initially
        sliderGO.SetActive(false);
    }
    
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
