using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UnitSelectionUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Canvas selectionCanvas;
    [SerializeField] private Text selectedUnitsText;
    [SerializeField] private Text formationInfoText;
    [SerializeField] private Button circleFormationButton;
    [SerializeField] private Button squareFormationButton;
    [SerializeField] private Button lineFormationButton;
    [SerializeField] private Button wedgeFormationButton;
    [SerializeField] private Slider formationSpacingSlider;
    [SerializeField] private Text spacingValueText;
    
    [Header("Unit Faces UI")]
    [SerializeField] private Transform unitFacesContainer;
    [SerializeField] private GameObject unitFacePrefab;
    [SerializeField] private Vector2 faceSize = new Vector2(50, 50);
    [SerializeField] private float faceSpacing = 5f;
    
    [Header("Formation Settings")]
    [SerializeField] private float defaultFormationSpacing = 2f;
    
    private UnitSelectionManager selectionManager;
    private List<WorkerUnit> currentSelectedUnits = new List<WorkerUnit>();
    private UnitMovement.FormationType currentFormation = UnitMovement.FormationType.Circle;
    private List<GameObject> currentFaceImages = new List<GameObject>();
    
    void Start()
    {
        // Find the selection manager
        selectionManager = FindObjectOfType<UnitSelectionManager>();
        if (selectionManager == null)
        {
            Debug.LogError("UnitSelectionUI: No UnitSelectionManager found in scene!");
            return;
        }
        
        // Create UI if not assigned
        if (selectionCanvas == null)
        {
            CreateSelectionUI();
        }
        
        // Create unit face prefab if not assigned
        if (unitFacePrefab == null)
        {
            Debug.Log("UnitSelectionUI: Creating unit face prefab...");
            CreateUnitFacePrefab();
            Debug.Log($"UnitSelectionUI: Face prefab created: {unitFacePrefab != null}");
        }
        else
        {
            Debug.Log("UnitSelectionUI: Face prefab already exists");
        }
        
        // Setup button listeners
        SetupButtonListeners();
        
        // Setup slider
        if (formationSpacingSlider != null)
        {
            formationSpacingSlider.value = defaultFormationSpacing;
            formationSpacingSlider.onValueChanged.AddListener(OnFormationSpacingChanged);
        }
        
        // Hide UI initially
        SetUIVisible(false);
    }
    
    void Update()
    {
        UpdateSelectionInfo();
    }
    
    private void CreateSelectionUI()
    {
        // Create canvas if none exists
        if (selectionCanvas == null)
        {
            GameObject canvasGO = new GameObject("SelectionCanvas");
            canvasGO.transform.SetParent(transform);
            selectionCanvas = canvasGO.AddComponent<Canvas>();
            selectionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        
        // Create UI elements
        CreateUIElements();
    }
    
    private void CreateUIElements()
    {
        // Create main panel at bottom of screen (Age of Empires style)
        GameObject panelGO = new GameObject("SelectionPanel");
        panelGO.transform.SetParent(selectionCanvas.transform);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f); // Darker, more opaque
        
        // Add Mask component to clip content within panel bounds
        Mask panelMask = panelGO.AddComponent<Mask>();
        panelMask.showMaskGraphic = true;
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        // Anchor to bottom of screen, full width
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(1, 0);
        panelRect.pivot = new Vector2(0.5f, 0); // Bottom-center pivot for bottom-anchored panel
        panelRect.sizeDelta = new Vector2(0, 120); // Full width, fixed height
        panelRect.anchoredPosition = Vector2.zero;
        
        // Create selected units text (top-left of panel)
        CreateTextElement("SelectedUnitsText", "No units selected", panelGO.transform, new Vector2(10, -10));
        
        // Create formation info text (below units text)
        CreateTextElement("FormationInfoText", "Formation: Circle", panelGO.transform, new Vector2(10, -35));
        
        // Create unit faces container (center area)
        CreateUnitFacesContainer(panelGO.transform);
        
        // Create formation buttons (right side)
        CreateFormationButtons(panelGO.transform);
        
        // Create spacing slider (bottom right)
        CreateSpacingSlider(panelGO.transform);
    }
    
    private void CreateTextElement(string name, string text, Transform parent, Vector2 position)
    {
        GameObject textGO = new GameObject(name);
        textGO.transform.SetParent(parent);
        
        Text textComponent = textGO.AddComponent<Text>();
        textComponent.text = text;
        // Try multiple built-in fonts
        Font defaultFont = null;
        string[] fontNames = { "Arial.ttf", "LegacyRuntime.ttf", "ARIAL.TTF" };
        
        foreach (string fontName in fontNames)
        {
            defaultFont = Resources.GetBuiltinResource<Font>(fontName);
            if (defaultFont != null) break;
        }
        
        // Ultimate fallback - find any font in the project
        if (defaultFont == null)
        {
            Font[] allFonts = Resources.FindObjectsOfTypeAll<Font>();
            if (allFonts.Length > 0)
                defaultFont = allFonts[0];
        }
        
        // Final fallback - create without font and Unity will use default
        if (defaultFont != null)
            textComponent.font = defaultFont;
        else
            Debug.LogWarning("UnitSelectionUI: Could not find any font, using Unity default");
        textComponent.fontSize = 14;
        textComponent.color = Color.white;
        textComponent.alignment = TextAnchor.MiddleLeft;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        // Anchor to top-left of panel and set pivot to top-left
        textRect.anchorMin = new Vector2(0, 1);
        textRect.anchorMax = new Vector2(0, 1);
        textRect.pivot = new Vector2(0, 1); // Top-left pivot
        textRect.sizeDelta = new Vector2(300, 20);
        textRect.anchoredPosition = position;
        
        // Store reference based on name
        if (name == "SelectedUnitsText")
            selectedUnitsText = textComponent;
        else if (name == "FormationInfoText")
            formationInfoText = textComponent;
    }
    
    private void CreateUnitFacesContainer(Transform parent)
    {
        GameObject containerGO = new GameObject("UnitFacesContainer");
        containerGO.transform.SetParent(parent);
        
        // Add horizontal layout group for automatic spacing
        HorizontalLayoutGroup layoutGroup = containerGO.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.spacing = faceSpacing;
        layoutGroup.childAlignment = TextAnchor.MiddleLeft;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;
        
        // Add content size fitter to adjust container size
        ContentSizeFitter sizeFitter = containerGO.AddComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        
        RectTransform containerRect = containerGO.GetComponent<RectTransform>();
        // Position in center area of panel - remember panel is at bottom!
        containerRect.anchorMin = new Vector2(0.25f, 0.2f); // 20% up from bottom of panel
        containerRect.anchorMax = new Vector2(0.65f, 0.8f); // 80% up from bottom of panel
        containerRect.pivot = new Vector2(0, 0.5f); // Left-center pivot
        containerRect.sizeDelta = new Vector2(0, 0); // Use anchor stretching
        containerRect.anchoredPosition = new Vector2(0, 0); // No offset needed with stretching
        
        unitFacesContainer = containerGO.transform;
        
        Debug.Log("UnitSelectionUI: Created unit faces container");
    }
    
    private void CreateUnitFacePrefab()
    {
        try
        {
            Debug.Log("UnitSelectionUI: Starting face prefab creation...");
            
            GameObject facePrefabGO = new GameObject("UnitFacePrefab");
            Debug.Log("UnitSelectionUI: Created face prefab GameObject");
            
            // Add Image component for the face
            Image faceImage = facePrefabGO.AddComponent<Image>();
            faceImage.color = Color.white;
            faceImage.preserveAspect = true;
            Debug.Log("UnitSelectionUI: Added Image component");
            
            // Set up RectTransform
            RectTransform faceRect = facePrefabGO.GetComponent<RectTransform>();
            faceRect.anchorMin = new Vector2(0.5f, 0.5f);
            faceRect.anchorMax = new Vector2(0.5f, 0.5f);
            faceRect.pivot = new Vector2(0.5f, 0.5f); // Center pivot
            faceRect.sizeDelta = faceSize;
            faceRect.anchoredPosition = Vector2.zero;
            Debug.Log("UnitSelectionUI: Configured RectTransform");
            
            // Add border/background
            GameObject borderGO = new GameObject("FaceBorder");
            borderGO.transform.SetParent(facePrefabGO.transform);
            
            Image borderImage = borderGO.AddComponent<Image>();
            borderImage.color = new Color(0.2f, 0.2f, 0.2f, 0.8f); // Dark border
            
            RectTransform borderRect = borderGO.GetComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.sizeDelta = new Vector2(4, 4); // 2px border on each side
            borderRect.anchoredPosition = Vector2.zero;
            Debug.Log("UnitSelectionUI: Created border");
            
            // Move face image above border
            faceImage.transform.SetAsLastSibling();
            
            // Make it inactive (prefab)
            facePrefabGO.SetActive(false);
            
            unitFacePrefab = facePrefabGO;
            
            Debug.Log("UnitSelectionUI: Successfully created unit face prefab");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"UnitSelectionUI: Failed to create face prefab: {e.Message}");
            Debug.LogError($"Stack trace: {e.StackTrace}");
        }
    }
    
    private void CreateFormationButtons(Transform parent)
    {
        string[] formationNames = { "Circle", "Square", "Line", "Wedge" };
        
        for (int i = 0; i < formationNames.Length; i++)
        {
            GameObject buttonGO = new GameObject($"{formationNames[i]}Button");
            buttonGO.transform.SetParent(parent);
            
            Button button = buttonGO.AddComponent<Button>();
            Image buttonImage = buttonGO.AddComponent<Image>();
            buttonImage.color = new Color(0.3f, 0.3f, 0.3f, 0.8f); // Darker buttons
            
            // Create a child GameObject for the text (Image and Text can't be on same object)
            GameObject textGO = new GameObject("ButtonText");
            textGO.transform.SetParent(buttonGO.transform);
            
            Text buttonText = textGO.AddComponent<Text>();
            if (buttonText != null && i < formationNames.Length)
            {
                buttonText.text = formationNames[i];
                
                // Set text RectTransform to fill the button
                RectTransform textRect = textGO.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;
                textRect.anchoredPosition = Vector2.zero;
            }
            else
            {
                Debug.LogError($"UnitSelectionUI: Failed to create button text for index {i}");
                continue;
            }
            // Try multiple built-in fonts
            Font defaultFont = null;
            string[] fontNames = { "Arial.ttf", "LegacyRuntime.ttf", "ARIAL.TTF" };
            
            foreach (string fontName in fontNames)
            {
                defaultFont = Resources.GetBuiltinResource<Font>(fontName);
                if (defaultFont != null) break;
            }
            
            // Ultimate fallback - find any font in the project
            if (defaultFont == null)
            {
                Font[] allFonts = Resources.FindObjectsOfTypeAll<Font>();
                if (allFonts.Length > 0)
                    defaultFont = allFonts[0];
            }
            
            // Final fallback - create without font and Unity will use default
            if (defaultFont != null)
                buttonText.font = defaultFont;
            buttonText.fontSize = 12;
            buttonText.color = Color.white;
            buttonText.alignment = TextAnchor.MiddleCenter;
            
            RectTransform buttonRect = buttonGO.GetComponent<RectTransform>();
            // Position buttons horizontally on the right side, UP from bottom of panel
            buttonRect.anchorMin = new Vector2(1, 0.6f); // 60% up from bottom of panel
            buttonRect.anchorMax = new Vector2(1, 0.6f);
            buttonRect.pivot = new Vector2(1, 0.5f); // Right-center pivot
            buttonRect.sizeDelta = new Vector2(70, 20);
            // Position from right edge, spaced horizontally but within bounds
            buttonRect.anchoredPosition = new Vector2(-15 - (i * 75), 0);
            
            // Store button references
            switch (i)
            {
                case 0: circleFormationButton = button; break;
                case 1: squareFormationButton = button; break;
                case 2: lineFormationButton = button; break;
                case 3: wedgeFormationButton = button; break;
            }
        }
    }
    
    private void CreateSpacingSlider(Transform parent)
    {
        GameObject sliderGO = new GameObject("FormationSpacingSlider");
        sliderGO.transform.SetParent(parent);
        
        Slider slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 1f;
        slider.maxValue = 10f;
        slider.value = defaultFormationSpacing;
        
        // Create background
        GameObject backgroundGO = new GameObject("Background");
        backgroundGO.transform.SetParent(sliderGO.transform);
        backgroundGO.AddComponent<RectTransform>(); // Add RectTransform first
        Image bgImage = backgroundGO.AddComponent<Image>();
        bgImage.color = Color.white;
        
        RectTransform bgRect = backgroundGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        // Create fill area
        GameObject fillAreaGO = new GameObject("Fill Area");
        fillAreaGO.transform.SetParent(sliderGO.transform);
        fillAreaGO.AddComponent<RectTransform>(); // Add RectTransform first
        
        RectTransform fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = Vector2.zero;
        fillAreaRect.anchoredPosition = Vector2.zero;
        
        // Create fill
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(fillAreaGO.transform);
        fillGO.AddComponent<RectTransform>(); // Add RectTransform first
        Image fillImage = fillGO.AddComponent<Image>();
        fillImage.color = Color.blue;
        
        RectTransform fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;
        fillRect.anchoredPosition = Vector2.zero;
        
        // Create handle
        GameObject handleGO = new GameObject("Handle");
        handleGO.transform.SetParent(sliderGO.transform);
        handleGO.AddComponent<RectTransform>(); // Add RectTransform first
        Image handleImage = handleGO.AddComponent<Image>();
        handleImage.color = Color.white;
        
        RectTransform handleRect = handleGO.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0.5f, 0.5f);
        handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(20, 20);
        handleRect.anchoredPosition = Vector2.zero;
        
        // Setup slider references
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        
        // Position the slider at bottom right, UP from bottom of panel
        RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(1, 0.15f); // 15% up from bottom of panel
        sliderRect.anchorMax = new Vector2(1, 0.15f);
        sliderRect.pivot = new Vector2(1, 0.5f); // Right-center pivot
        sliderRect.sizeDelta = new Vector2(120, 15);
        sliderRect.anchoredPosition = new Vector2(-125, 0);
        
        // Create spacing value text
        GameObject spacingTextGO = new GameObject("SpacingValueText");
        spacingTextGO.transform.SetParent(parent);
        
        Text spacingText = spacingTextGO.AddComponent<Text>();
        spacingText.text = $"Spacing: {defaultFormationSpacing:F1}";
        // Try multiple built-in fonts
        Font defaultFont = null;
        string[] fontNames = { "Arial.ttf", "LegacyRuntime.ttf", "ARIAL.TTF" };
        
        foreach (string fontName in fontNames)
        {
            defaultFont = Resources.GetBuiltinResource<Font>(fontName);
            if (defaultFont != null) break;
        }
        
        // Ultimate fallback - find any font in the project
        if (defaultFont == null)
        {
            Font[] allFonts = Resources.FindObjectsOfTypeAll<Font>();
            if (allFonts.Length > 0)
                defaultFont = allFonts[0];
        }
        
        // Final fallback - create without font and Unity will use default
        if (defaultFont != null)
            spacingText.font = defaultFont;
        spacingText.fontSize = 14;
        spacingText.color = Color.white;
        spacingText.alignment = TextAnchor.MiddleLeft;
        
        RectTransform spacingTextRect = spacingTextGO.GetComponent<RectTransform>();
        spacingTextRect.anchorMin = new Vector2(1, 0.35f); // 35% up from bottom of panel (above slider)
        spacingTextRect.anchorMax = new Vector2(1, 0.35f);
        spacingTextRect.pivot = new Vector2(1, 0.5f); // Right-center pivot
        spacingTextRect.sizeDelta = new Vector2(120, 12);
        spacingTextRect.anchoredPosition = new Vector2(-125, 0);
        
        spacingValueText = spacingText;
        formationSpacingSlider = slider;
    }
    
    private void SetupButtonListeners()
    {
        if (circleFormationButton != null)
            circleFormationButton.onClick.AddListener(() => SetFormation(UnitMovement.FormationType.Circle));
        
        if (squareFormationButton != null)
            squareFormationButton.onClick.AddListener(() => SetFormation(UnitMovement.FormationType.Square));
        
        if (lineFormationButton != null)
            lineFormationButton.onClick.AddListener(() => SetFormation(UnitMovement.FormationType.Line));
        
        if (wedgeFormationButton != null)
            wedgeFormationButton.onClick.AddListener(() => SetFormation(UnitMovement.FormationType.Wedge));
    }
    
    private void UpdateSelectionInfo()
    {
        if (selectionManager == null) return;
        
        List<WorkerUnit> selectedUnits = selectionManager.GetSelectedUnits();
        
        // Check if selection changed
        bool selectionChanged = !ListsEqual(currentSelectedUnits, selectedUnits);
        if (selectionChanged)
        {
            currentSelectedUnits = new List<WorkerUnit>(selectedUnits);
            UpdateUI();
        }
    }
    
    private void UpdateUI()
    {
        if (selectedUnitsText != null)
        {
            int count = currentSelectedUnits.Count;
            if (count == 0)
            {
                selectedUnitsText.text = "No units selected";
            }
            else if (count == 1)
            {
                selectedUnitsText.text = $"1 unit selected: {currentSelectedUnits[0].UnitName}";
            }
            else
            {
                selectedUnitsText.text = $"{count} units selected";
            }
        }
        
        if (formationInfoText != null)
        {
            formationInfoText.text = $"Formation: {currentFormation}";
        }
        
        // Update unit faces
        UpdateUnitFaces();
        
        // Show/hide UI based on selection
        SetUIVisible(currentSelectedUnits.Count > 0);
    }
    
    private void UpdateUnitFaces()
    {
        if (unitFacesContainer == null || unitFacePrefab == null) 
        {
            Debug.LogWarning($"UnitSelectionUI: Cannot update faces - Container: {unitFacesContainer != null}, Prefab: {unitFacePrefab != null}");
            return;
        }
        
        Debug.Log($"UnitSelectionUI: Updating faces for {currentSelectedUnits.Count} units");
        
        // Clear existing face images
        ClearUnitFaces();
        
        // Create face images for each selected unit
        for (int i = 0; i < currentSelectedUnits.Count; i++)
        {
            WorkerUnit unit = currentSelectedUnits[i];
            if (unit != null)
            {
                Debug.Log($"UnitSelectionUI: Creating face for unit {unit.UnitName}");
                CreateUnitFaceImage(unit, i);
            }
        }
    }
    
    private void ClearUnitFaces()
    {
        // Destroy all existing face images
        foreach (GameObject faceImage in currentFaceImages)
        {
            if (faceImage != null)
            {
                Destroy(faceImage);
            }
        }
        currentFaceImages.Clear();
    }
    
    private void CreateUnitFaceImage(WorkerUnit unit, int index)
    {
        if (unitFacePrefab == null || unitFacesContainer == null) 
        {
            Debug.LogError("UnitSelectionUI: Cannot create face image - missing prefab or container");
            return;
        }
        
        Debug.Log($"UnitSelectionUI: Creating face image for {unit.UnitName} (index {index})");
        
        // Instantiate face prefab
        GameObject faceImageGO = Instantiate(unitFacePrefab, unitFacesContainer);
        faceImageGO.name = $"UnitFace_{unit.UnitName}_{index}";
        faceImageGO.SetActive(true);
        
        Debug.Log($"UnitSelectionUI: Face image GameObject created: {faceImageGO.name}");
        
        // Get the main Image component
        Image faceImage = faceImageGO.GetComponent<Image>();
        if (faceImage != null)
        {
            // Set the unit's face sprite
            if (unit.FaceSprite != null)
            {
                faceImage.sprite = unit.FaceSprite;
                faceImage.color = Color.white;
                Debug.Log($"UnitSelectionUI: Set face sprite for {unit.UnitName}");
            }
            else
            {
                // Use a default color/sprite if no face sprite is set
                faceImage.sprite = null;
                faceImage.color = new Color(0.5f, 0.5f, 0.5f, 1f); // Gray placeholder
                Debug.Log($"UnitSelectionUI: Using gray placeholder for {unit.UnitName} (no face sprite)");
            }
        }
        else
        {
            Debug.LogError($"UnitSelectionUI: No Image component found on face prefab for {unit.UnitName}");
        }
        
        // Add to tracking list
        currentFaceImages.Add(faceImageGO);
        
        // Add click handler to select just this unit
        Button faceButton = faceImageGO.GetComponent<Button>();
        if (faceButton == null)
        {
            faceButton = faceImageGO.AddComponent<Button>();
        }
        
        // Capture the unit reference for the click handler
        WorkerUnit unitRef = unit;
        faceButton.onClick.AddListener(() => OnUnitFaceClicked(unitRef));
        
        Debug.Log($"UnitSelectionUI: Successfully created face image for {unit.UnitName}");
    }
    
    private void OnUnitFaceClicked(WorkerUnit unit)
    {
        if (unit != null && selectionManager != null)
        {
            // Focus on just this unit
            selectionManager.GetSelectedUnits().Clear();
            // This would require adding a method to the selection manager to select specific units
            Debug.Log($"UnitSelectionUI: Clicked on face of {unit.UnitName}");
        }
    }
    
    private void SetUIVisible(bool visible)
    {
        if (selectionCanvas != null)
        {
            selectionCanvas.enabled = visible;
        }
    }
    
    private void SetFormation(UnitMovement.FormationType formation)
    {
        currentFormation = formation;
        
        // Apply formation to all selected units
        foreach (WorkerUnit unit in currentSelectedUnits)
        {
            if (unit != null)
            {
                UnitMovement movement = unit.GetComponent<UnitMovement>();
                if (movement != null)
                {
                    movement.SetFormationType(formation);
                }
            }
        }
        
        UpdateUI();
        Debug.Log($"Formation changed to: {formation}");
    }
    
    private void OnFormationSpacingChanged(float value)
    {
        // Apply spacing to all selected units
        foreach (WorkerUnit unit in currentSelectedUnits)
        {
            if (unit != null)
            {
                UnitMovement movement = unit.GetComponent<UnitMovement>();
                if (movement != null)
                {
                    movement.SetFormationSpacing(value);
                }
            }
        }
        
        if (spacingValueText != null)
        {
            spacingValueText.text = $"Spacing: {value:F1}";
        }
        
        Debug.Log($"Formation spacing changed to: {value}");
    }
    
    private bool ListsEqual<T>(List<T> list1, List<T> list2)
    {
        if (list1.Count != list2.Count) return false;
        
        for (int i = 0; i < list1.Count; i++)
        {
            if (!list1[i].Equals(list2[i])) return false;
        }
        
        return true;
    }
}
