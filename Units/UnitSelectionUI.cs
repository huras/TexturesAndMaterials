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
    
    [Header("Formation Settings")]
    [SerializeField] private float defaultFormationSpacing = 2f;
    
    private UnitSelectionManager selectionManager;
    private List<WorkerUnit> currentSelectedUnits = new List<WorkerUnit>();
    private UnitMovement.FormationType currentFormation = UnitMovement.FormationType.Circle;
    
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
        // Create main panel
        GameObject panelGO = new GameObject("SelectionPanel");
        panelGO.transform.SetParent(selectionCanvas.transform);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0, 0, 0, 0.8f);
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(0, 1);
        panelRect.sizeDelta = new Vector2(300, 0);
        panelRect.anchoredPosition = Vector2.zero;
        
        // Create selected units text
        CreateTextElement("SelectedUnitsText", "No units selected", panelGO.transform, new Vector2(0, 0.9f));
        
        // Create formation info text
        CreateTextElement("FormationInfoText", "Formation: Circle", panelGO.transform, new Vector2(0, 0.8f));
        
        // Create formation buttons
        CreateFormationButtons(panelGO.transform);
        
        // Create spacing slider
        CreateSpacingSlider(panelGO.transform);
    }
    
    private void CreateTextElement(string name, string text, Transform parent, Vector2 anchorPosition)
    {
        GameObject textGO = new GameObject(name);
        textGO.transform.SetParent(parent);
        
        Text textComponent = textGO.AddComponent<Text>();
        textComponent.text = text;
        textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        textComponent.fontSize = 16;
        textComponent.color = Color.white;
        textComponent.alignment = TextAnchor.MiddleLeft;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = anchorPosition;
        textRect.anchorMax = anchorPosition;
        textRect.sizeDelta = new Vector2(280, 30);
        textRect.anchoredPosition = Vector2.zero;
        
        // Store reference based on name
        if (name == "SelectedUnitsText")
            selectedUnitsText = textComponent;
        else if (name == "FormationInfoText")
            formationInfoText = textComponent;
    }
    
    private void CreateFormationButtons(Transform parent)
    {
        string[] formationNames = { "Circle", "Square", "Line", "Wedge" };
        Vector2[] positions = { new Vector2(0, 0.6f), new Vector2(0, 0.5f), new Vector2(0, 0.4f), new Vector2(0, 0.3f) };
        
        for (int i = 0; i < formationNames.Length; i++)
        {
            GameObject buttonGO = new GameObject($"{formationNames[i]}Button");
            buttonGO.transform.SetParent(parent);
            
            Button button = buttonGO.AddComponent<Button>();
            Image buttonImage = buttonGO.AddComponent<Image>();
            buttonImage.color = Color.gray;
            
            Text buttonText = buttonGO.AddComponent<Text>();
            buttonText.text = formationNames[i];
            buttonText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            buttonText.fontSize = 14;
            buttonText.color = Color.white;
            buttonText.alignment = TextAnchor.MiddleCenter;
            
            RectTransform buttonRect = buttonGO.GetComponent<RectTransform>();
            buttonRect.anchorMin = positions[i];
            buttonRect.anchorMax = positions[i];
            buttonRect.sizeDelta = new Vector2(120, 30);
            buttonRect.anchoredPosition = Vector2.zero;
            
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
        
        RectTransform fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = Vector2.zero;
        fillAreaRect.anchoredPosition = Vector2.zero;
        
        // Create fill
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(fillAreaGO.transform);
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
        
        // Position the slider
        RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0, 0.1f);
        sliderRect.anchorMax = new Vector2(0, 0.1f);
        sliderRect.sizeDelta = new Vector2(200, 20);
        sliderRect.anchoredPosition = Vector2.zero;
        
        // Create spacing value text
        GameObject spacingTextGO = new GameObject("SpacingValueText");
        spacingTextGO.transform.SetParent(parent);
        
        Text spacingText = spacingTextGO.AddComponent<Text>();
        spacingText.text = $"Spacing: {defaultFormationSpacing:F1}";
        spacingText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        spacingText.fontSize = 14;
        spacingText.color = Color.white;
        spacingText.alignment = TextAnchor.MiddleLeft;
        
        RectTransform spacingTextRect = spacingTextGO.GetComponent<RectTransform>();
        spacingTextRect.anchorMin = new Vector2(0, 0.15f);
        spacingTextRect.anchorMax = new Vector2(0, 0.15f);
        spacingTextRect.sizeDelta = new Vector2(200, 20);
        spacingTextRect.anchoredPosition = Vector2.zero;
        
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
                selectedUnitsText.text = $"1 unit selected: {currentSelectedUnits[0].name}";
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
        
        // Show/hide UI based on selection
        SetUIVisible(currentSelectedUnits.Count > 0);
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
