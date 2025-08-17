using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuildingSelectionUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Canvas buildingCanvas;
    [SerializeField] private Image buildingIconImage;
    [SerializeField] private Text buildingNameText;
    [SerializeField] private Text buildingInfoText;
    
    [Header("UI Settings")]
    [SerializeField] private Vector2 panelSize = new Vector2(400, 150);
    [SerializeField] private Color panelColor = new Color(0.1f, 0.1f, 0.1f, 0.9f);
    
    private TownCenter selectedTownCenter;
    private List<Button> actionButtons = new List<Button>();
    
    // Static reference for singleton behavior
    private static BuildingSelectionUI instance;
    
    void Awake()
    {
        // Singleton pattern - only one building UI at a time
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        
        // Create UI if not assigned
        if (buildingCanvas == null)
        {
            CreateBuildingUI();
        }
        
        // Hide initially
        SetUIVisible(false);
    }
    
    void Start()
    {
        // Listen for TownCenter selection events
        // This could be integrated with a building selection manager
    }
    
    void Update()
    {
        UpdateBuildingInfo();
    }
    
    private void CreateBuildingUI()
    {
        // Create canvas
        GameObject canvasGO = new GameObject("BuildingSelectionCanvas");
        canvasGO.transform.SetParent(transform);
        buildingCanvas = canvasGO.AddComponent<Canvas>();
        buildingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        buildingCanvas.sortingOrder = 999; // Just below unit selection UI
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        
        CreateBuildingPanel(canvasGO.transform);
        
        Debug.Log("BuildingSelectionUI: Created building UI");
    }
    
    private void CreateBuildingPanel(Transform parent)
    {
        // Create main panel at bottom-left of screen
        GameObject panelGO = new GameObject("BuildingPanel");
        panelGO.transform.SetParent(parent);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = panelColor;
        
        // Add Mask for content clipping
        Mask panelMask = panelGO.AddComponent<Mask>();
        panelMask.showMaskGraphic = true;
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        // Anchor to bottom-left of screen
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(0, 0);
        panelRect.pivot = new Vector2(0, 0); // Bottom-left pivot
        panelRect.sizeDelta = panelSize;
        panelRect.anchoredPosition = Vector2.zero;
        
        // Create building icon
        CreateBuildingIcon(panelGO.transform);
        
        // Create building info text
        CreateBuildingInfo(panelGO.transform);
        
        // Create action buttons area
        CreateActionButtons(panelGO.transform);
    }
    
    private void CreateBuildingIcon(Transform parent)
    {
        GameObject iconGO = new GameObject("BuildingIcon");
        iconGO.transform.SetParent(parent);
        
        buildingIconImage = iconGO.AddComponent<Image>();
        buildingIconImage.color = Color.white;
        buildingIconImage.preserveAspect = true;
        
        RectTransform iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0, 0.5f);
        iconRect.anchorMax = new Vector2(0, 0.5f);
        iconRect.pivot = new Vector2(0, 0.5f);
        iconRect.sizeDelta = new Vector2(80, 80);
        iconRect.anchoredPosition = new Vector2(10, 0);
        
        // Create border
        GameObject borderGO = new GameObject("IconBorder");
        borderGO.transform.SetParent(iconGO.transform);
        
        Image borderImage = borderGO.AddComponent<Image>();
        borderImage.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        
        RectTransform borderRect = borderGO.GetComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.sizeDelta = new Vector2(4, 4);
        borderRect.anchoredPosition = Vector2.zero;
        
        // Move icon above border
        buildingIconImage.transform.SetAsLastSibling();
    }
    
    private void CreateBuildingInfo(Transform parent)
    {
        // Building name
        GameObject nameGO = new GameObject("BuildingName");
        nameGO.transform.SetParent(parent);
        
        buildingNameText = nameGO.AddComponent<Text>();
        buildingNameText.text = "Building Name";
        buildingNameText.font = GetDefaultFont();
        buildingNameText.fontSize = 16;
        buildingNameText.color = Color.white;
        buildingNameText.alignment = TextAnchor.MiddleLeft;
        buildingNameText.fontStyle = FontStyle.Bold;
        
        RectTransform nameRect = nameGO.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0, 1);
        nameRect.anchorMax = new Vector2(0, 1);
        nameRect.pivot = new Vector2(0, 1);
        nameRect.sizeDelta = new Vector2(200, 25);
        nameRect.anchoredPosition = new Vector2(100, -10);
        
        // Building info
        GameObject infoGO = new GameObject("BuildingInfo");
        infoGO.transform.SetParent(parent);
        
        buildingInfoText = infoGO.AddComponent<Text>();
        buildingInfoText.text = "Building information";
        buildingInfoText.font = GetDefaultFont();
        buildingInfoText.fontSize = 12;
        buildingInfoText.color = Color.gray;
        buildingInfoText.alignment = TextAnchor.UpperLeft;
        
        RectTransform infoRect = infoGO.GetComponent<RectTransform>();
        infoRect.anchorMin = new Vector2(0, 0);
        infoRect.anchorMax = new Vector2(0, 1);
        infoRect.pivot = new Vector2(0, 1);
        infoRect.sizeDelta = new Vector2(200, 100);
        infoRect.anchoredPosition = new Vector2(100, -35);
    }
    
    private void CreateActionButtons(Transform parent)
    {
        // Create container for action buttons
        GameObject buttonContainerGO = new GameObject("ActionButtonsContainer");
        buttonContainerGO.transform.SetParent(parent);
        
        // Add horizontal layout group
        HorizontalLayoutGroup layoutGroup = buttonContainerGO.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.spacing = 5f;
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        
        RectTransform containerRect = buttonContainerGO.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(1, 0.5f);
        containerRect.anchorMax = new Vector2(1, 0.5f);
        containerRect.pivot = new Vector2(1, 0.5f);
        containerRect.sizeDelta = new Vector2(280, 120);
        containerRect.anchoredPosition = new Vector2(-10, 0);
        
        Debug.Log("BuildingSelectionUI: Created action buttons container");
    }
    
    public void ShowTownCenter(TownCenter townCenter)
    {
        selectedTownCenter = townCenter;
        
        if (selectedTownCenter != null)
        {
            // Update building info
            if (buildingNameText != null)
                buildingNameText.text = "Town Center";
            
            // Create town center specific buttons
            CreateTownCenterButtons();
            
            SetUIVisible(true);
        }
        else
        {
            SetUIVisible(false);
        }
    }
    
    private void CreateTownCenterButtons()
    {
        ClearActionButtons();
        
        Transform buttonContainer = buildingCanvas.transform.Find("BuildingPanel/ActionButtonsContainer");
        if (buttonContainer == null) return;
        
        // Produce Worker button
        CreateActionButton("Produce Worker", $"Cost: {selectedTownCenter.FoodCostPerUnit} Food", 
            () => selectedTownCenter.QueueWorkerProduction(), buttonContainer, 
            () => selectedTownCenter.CurrentFood >= selectedTownCenter.FoodCostPerUnit && 
                  selectedTownCenter.QueueSize < selectedTownCenter.MaxQueueSize);
        
        // Research buttons (placeholder)
        CreateActionButton("Research\nEconomics", "Improve workers\nCost: 100 Food", 
            () => Debug.Log("Research Economics - Not implemented"), buttonContainer, 
            () => false); // Disabled for now
        
        CreateActionButton("Research\nMilitary", "Unlock soldiers\nCost: 150 Food", 
            () => Debug.Log("Research Military - Not implemented"), buttonContainer, 
            () => false); // Disabled for now
        
        // Upgrade button (placeholder)
        CreateActionButton("Upgrade\nTown Center", "Next age\nCost: 500 Food", 
            () => Debug.Log("Upgrade Town Center - Not implemented"), buttonContainer, 
            () => false); // Disabled for now
    }
    
    private void CreateActionButton(string title, string description, System.Action onClick, 
                                  Transform parent, System.Func<bool> isInteractable = null)
    {
        GameObject buttonGO = new GameObject($"Button_{title.Replace("\n", "_").Replace(" ", "_")}");
        buttonGO.transform.SetParent(parent);
        
        Button button = buttonGO.AddComponent<Button>();
        Image buttonImage = buttonGO.AddComponent<Image>();
        buttonImage.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        
        RectTransform buttonRect = buttonGO.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(80, 60);
        
        // Button title
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(buttonGO.transform);
        
        Text titleText = titleGO.AddComponent<Text>();
        titleText.text = title;
        titleText.font = GetDefaultFont();
        titleText.fontSize = 10;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.UpperCenter;
        titleText.fontStyle = FontStyle.Bold;
        
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.sizeDelta = Vector2.zero;
        titleRect.anchoredPosition = new Vector2(0, 5);
        
        // Button description
        GameObject descGO = new GameObject("Description");
        descGO.transform.SetParent(buttonGO.transform);
        
        Text descText = descGO.AddComponent<Text>();
        descText.text = description;
        descText.font = GetDefaultFont();
        descText.fontSize = 8;
        descText.color = Color.gray;
        descText.alignment = TextAnchor.LowerCenter;
        
        RectTransform descRect = descGO.GetComponent<RectTransform>();
        descRect.anchorMin = Vector2.zero;
        descRect.anchorMax = Vector2.one;
        descRect.sizeDelta = Vector2.zero;
        descRect.anchoredPosition = new Vector2(0, -5);
        
        // Setup button
        button.onClick.AddListener(() => onClick?.Invoke());
        actionButtons.Add(button);
        
        // Store interactable check for updates
        if (isInteractable != null)
        {
            ButtonInteractableChecker checker = buttonGO.AddComponent<ButtonInteractableChecker>();
            checker.Setup(button, isInteractable);
        }
    }
    
    private void ClearActionButtons()
    {
        foreach (Button button in actionButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }
        actionButtons.Clear();
    }
    
    private void UpdateBuildingInfo()
    {
        if (selectedTownCenter != null && buildingInfoText != null)
        {
            string info = $"Food: {selectedTownCenter.CurrentFood}\n";
            info += $"Queue: {selectedTownCenter.QueueSize}\n";
            info += selectedTownCenter.IsProducing ? "Status: Producing..." : "Status: Idle";
            
            buildingInfoText.text = info;
        }
    }
    
    private void SetUIVisible(bool visible)
    {
        if (buildingCanvas != null)
        {
            buildingCanvas.gameObject.SetActive(visible);
        }
    }
    
    private Font GetDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            if (fonts.Length > 0)
                font = fonts[0];
        }
        return font;
    }
    
    // Static method to show building UI
    public static void ShowBuilding(TownCenter townCenter)
    {
        if (instance != null)
        {
            instance.ShowTownCenter(townCenter);
        }
        else
        {
            Debug.LogWarning("BuildingSelectionUI: No instance found!");
        }
    }
    
    public static void HideBuilding()
    {
        if (instance != null)
        {
            instance.selectedTownCenter = null;
            instance.SetUIVisible(false);
        }
    }
}

// Helper component for button interactability checking
public class ButtonInteractableChecker : MonoBehaviour
{
    private Button button;
    private System.Func<bool> interactableCheck;
    
    public void Setup(Button button, System.Func<bool> check)
    {
        this.button = button;
        this.interactableCheck = check;
    }
    
    void Update()
    {
        if (button != null && interactableCheck != null)
        {
            button.interactable = interactableCheck();
        }
    }
}
