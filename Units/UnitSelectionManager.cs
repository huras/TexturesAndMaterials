using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UnitSelectionManager : MonoBehaviour
{
    [Header("Selection Settings")]
    [SerializeField] private LayerMask unitLayerMask = -1;
    [SerializeField] private LayerMask terrainLayerMask = -1;
    [SerializeField] private Material selectionMaterial;
    [SerializeField] private Color selectionColor = Color.yellow;
    [SerializeField] private float selectionOutlineWidth = 0.1f;
    
    [Header("Selection Circle Settings")]
    [SerializeField] private GameObject selectionCirclePrefab;
    [SerializeField] private Color selectionCircleColor = Color.green;
    [SerializeField] private float selectionCircleRadius = 1.5f;
    [SerializeField] private float selectionCircleHeight = 0.1f; // Height above ground
    
    [Header("Selection UI")]
    [SerializeField] private Canvas selectionCanvas;
    [SerializeField] private Image selectionBoxImage;
    [SerializeField] private Color selectionBoxColor = new Color(0, 1, 0, 0.15f); // Low opacity green
    [SerializeField] private Color selectionBoxBorderColor = new Color(0, 1, 0, 0.8f); // Semi-transparent border
    [SerializeField] private float selectionBoxBorderWidth = 2f;
    
    [Header("Movement Settings")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float stoppingDistance = 0.5f;
    [SerializeField] private float formationSpacing = 2f;
    
    // Selection state
    private List<WorkerUnit> selectedUnits = new List<WorkerUnit>();
    private List<Renderer> selectionRenderers = new List<Renderer>();
    private Dictionary<WorkerUnit, GameObject> selectionCircles = new Dictionary<WorkerUnit, GameObject>();
    private Camera mainCamera;
    
    // Movement state
    private Vector3 targetPosition;
    private bool hasMovementTarget = false;
    
    // Input state
    private bool isDragging = false;
    private Vector3 dragStartPosition;
    private Rect selectionRect;
    
    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("UnitSelectionManager: No main camera found!");
        }
        
        // Create selection material if none assigned
        if (selectionMaterial == null)
        {
            CreateSelectionMaterial();
        }
        
        // Create selection circle prefab if none assigned
        if (selectionCirclePrefab == null)
        {
            CreateSelectionCirclePrefab();
        }
        
        // Create selection UI if not assigned
        if (selectionCanvas == null)
        {
            CreateSelectionUI();
        }
    }
    
    void Update()
    {
        HandleInput();
        UpdateMovement();
    }
    
    private void HandleInput()
    {
        // Left click to select/deselect units
        if (Input.GetMouseButtonDown(0))
        {
            HandleLeftClick();
        }
        
        // Right click to move selected units
        if (Input.GetMouseButtonDown(1) && selectedUnits.Count > 0)
        {
            HandleRightClick();
        }
        
        // Handle drag selection
        if (Input.GetMouseButtonDown(0))
        {
            StartDragSelection();
        }
        else if (Input.GetMouseButton(0))
        {
            UpdateDragSelection();
        }
        else if (Input.GetMouseButtonUp(0))
        {
            EndDragSelection();
        }
        
        // Escape to deselect all
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            DeselectAllUnits();
        }
    }
    
    private void HandleLeftClick()
    {
        // Check if clicking on UI first
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            // Clicking on UI - don't handle unit selection
            return;
        }
        
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, unitLayerMask))
        {
            WorkerUnit unit = hit.collider.GetComponent<WorkerUnit>();
            if (unit != null)
            {
                // Shift+click for multi-select
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                {
                    if (selectedUnits.Contains(unit))
                    {
                        DeselectUnit(unit);
                    }
                    else
                    {
                        SelectUnit(unit);
                    }
                }
                else
                {
                    // Single select - deselect all and select this one
                    DeselectAllUnits();
                    SelectUnit(unit);
                }
            }
        }
        else
        {
            // Clicked on empty space - deselect all
            DeselectAllUnits();
        }
    }
    
    private void HandleRightClick()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, terrainLayerMask))
        {
            targetPosition = hit.point;
            hasMovementTarget = true;
            
            // Command all selected units to move
            foreach (WorkerUnit unit in selectedUnits)
            {
                if (unit != null)
                {
                    unit.SetMovementTarget(targetPosition);
                }
            }
            
            Debug.Log($"Moving {selectedUnits.Count} units to {targetPosition}");
        }
    }
    
    private void StartDragSelection()
    {
        // Don't start drag selection if clicking on UI
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }
        
        isDragging = true;
        dragStartPosition = Input.mousePosition;
        selectionRect = new Rect();
    }
    
    private void UpdateDragSelection()
    {
        if (!isDragging) return;
        
        Vector3 currentMousePos = Input.mousePosition;
        
        // Calculate selection rectangle with proper Y-axis handling
        // Unity screen coordinates: (0,0) at bottom-left, (Screen.width, Screen.height) at top-right
        selectionRect.xMin = Mathf.Min(dragStartPosition.x, currentMousePos.x);
        selectionRect.xMax = Mathf.Max(dragStartPosition.x, currentMousePos.x);
        
        // Y-axis is already correct in Input.mousePosition (increases upward)
        selectionRect.yMin = Mathf.Min(dragStartPosition.y, currentMousePos.y);
        selectionRect.yMax = Mathf.Max(dragStartPosition.y, currentMousePos.y);
        
        // Update selection box visual
        UpdateSelectionBoxVisual();
    }
    
    private void EndDragSelection()
    {
        if (!isDragging) return;
        
        isDragging = false;
        
        // Hide selection box
        HideSelectionBox();
        
        // If we have a valid selection rectangle, select units within it
        if (selectionRect.width > 10f && selectionRect.height > 10f)
        {
            SelectUnitsInRectangle(selectionRect);
        }
    }
    
    private void SelectUnitsInRectangle(Rect rect)
    {
        // Find all units in the scene
        WorkerUnit[] allUnits = FindObjectsOfType<WorkerUnit>();
        
        foreach (WorkerUnit unit in allUnits)
        {
            if (unit == null) continue;
            
            // Convert unit world position to screen position
            Vector3 screenPos = mainCamera.WorldToScreenPoint(unit.transform.position);
            
            // Check if unit is within selection rectangle
            if (rect.Contains(screenPos))
            {
                if (!selectedUnits.Contains(unit))
                {
                    SelectUnit(unit);
                }
            }
        }
    }
    
    private void SelectUnit(WorkerUnit unit)
    {
        if (unit == null || selectedUnits.Contains(unit)) return;
        
        selectedUnits.Add(unit);
        
        // Create selection circle
        CreateSelectionCircle(unit);
        
        Debug.Log($"Selected unit: {unit.name}");
    }
    
    private void DeselectUnit(WorkerUnit unit)
    {
        if (unit == null) return;
        
        selectedUnits.Remove(unit);
        
        // Remove selection circle
        RemoveSelectionCircle(unit);
        
        Debug.Log($"Deselected unit: {unit.name}");
    }
    
    private void DeselectAllUnits()
    {
        foreach (WorkerUnit unit in selectedUnits)
        {
            if (unit != null)
            {
                RemoveSelectionCircle(unit);
            }
        }
        
        selectedUnits.Clear();
        selectionRenderers.Clear();
        
        Debug.Log("Deselected all units");
    }
    
    private void CreateSelectionCircle(WorkerUnit unit)
    {
        if (unit == null || selectionCircles.ContainsKey(unit)) return;
        
        // Create selection circle GameObject
        GameObject circle = Instantiate(selectionCirclePrefab);
        circle.name = $"SelectionCircle_{unit.name}";
        
        // IMPORTANT: Activate the circle (prefab is inactive)
        circle.SetActive(true);
        
        // Position the circle at the unit's ground position
        Vector3 unitPosition = unit.transform.position;
        Vector3 groundPosition = new Vector3(unitPosition.x, unitPosition.y + selectionCircleHeight, unitPosition.z);
        circle.transform.position = groundPosition;
        
        // Scale the circle
        circle.transform.localScale = Vector3.one * selectionCircleRadius;
        
        // Set parent to follow the unit
        circle.transform.SetParent(unit.transform);
        
        // Store reference
        selectionCircles[unit] = circle;
        
        Debug.Log($"Created selection circle for {unit.name}");
    }
    
    private void RemoveSelectionCircle(WorkerUnit unit)
    {
        if (unit == null || !selectionCircles.ContainsKey(unit)) return;
        
        GameObject circle = selectionCircles[unit];
        if (circle != null)
        {
            Destroy(circle);
        }
        
        selectionCircles.Remove(unit);
        
        Debug.Log($"Removed selection circle for {unit.name}");
    }
    
    private void CreateSelectionMaterial()
    {
        // Create a simple selection material
        Shader selectionShader = Shader.Find("Standard");
        if (selectionShader != null)
        {
            selectionMaterial = new Material(selectionShader);
            selectionMaterial.SetColor("_Color", selectionColor);
        }
        else
        {
            Debug.LogWarning("UnitSelectionManager: Could not find Standard shader for selection material");
        }
    }
    
    private void CreateSelectionCirclePrefab()
    {
        // Create a simple circular selection indicator
        selectionCirclePrefab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        selectionCirclePrefab.name = "SelectionCirclePrefab";
        
        // Remove collider (we don't need it for visual effect)
        Collider collider = selectionCirclePrefab.GetComponent<Collider>();
        if (collider != null)
        {
            DestroyImmediate(collider);
        }
        
        // Create material for the circle
        Material circleMaterial = new Material(Shader.Find("Standard"));
        circleMaterial.SetColor("_Color", selectionCircleColor);
        circleMaterial.SetFloat("_Metallic", 0f);
        circleMaterial.SetFloat("_Glossiness", 0.3f);
        
        // Make it slightly transparent
        circleMaterial.SetFloat("_Mode", 3); // Transparent mode
        circleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        circleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        circleMaterial.SetInt("_ZWrite", 0);
        circleMaterial.DisableKeyword("_ALPHATEST_ON");
        circleMaterial.EnableKeyword("_ALPHABLEND_ON");
        circleMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        circleMaterial.renderQueue = 3000;
        
        // Apply material
        Renderer renderer = selectionCirclePrefab.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = circleMaterial;
        }
        
        // Scale it to be flat like a ground circle
        selectionCirclePrefab.transform.localScale = new Vector3(1f, 0.1f, 1f);
        
        // Make it inactive so it doesn't appear in scene
        selectionCirclePrefab.SetActive(false);
        
        Debug.Log("UnitSelectionManager: Created selection circle prefab");
    }
    
    private void CreateSelectionUI()
    {
        // Create canvas for selection UI
        GameObject canvasGO = new GameObject("SelectionCanvas");
        canvasGO.transform.SetParent(transform);
        selectionCanvas = canvasGO.AddComponent<Canvas>();
        selectionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        selectionCanvas.sortingOrder = 1000; // Ensure it's on top
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        
        // Create selection box image
        GameObject selectionBoxGO = new GameObject("SelectionBox");
        selectionBoxGO.transform.SetParent(selectionCanvas.transform);
        
        selectionBoxImage = selectionBoxGO.AddComponent<Image>();
        selectionBoxImage.color = selectionBoxColor;
        
        RectTransform selectionBoxRect = selectionBoxGO.GetComponent<RectTransform>();
        // Set anchor to bottom-left corner (0,0) so positioning works correctly
        selectionBoxRect.anchorMin = Vector2.zero;
        selectionBoxRect.anchorMax = Vector2.zero;
        selectionBoxRect.pivot = Vector2.zero; // Set pivot to bottom-left too
        selectionBoxRect.sizeDelta = Vector2.zero;
        selectionBoxRect.anchoredPosition = Vector2.zero;
        
        // Create border image
        GameObject borderGO = new GameObject("SelectionBorder");
        borderGO.transform.SetParent(selectionBoxGO.transform);
        
        Image borderImage = borderGO.AddComponent<Image>();
        borderImage.color = selectionBoxBorderColor;
        
        RectTransform borderRect = borderGO.GetComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.sizeDelta = new Vector2(selectionBoxBorderWidth, selectionBoxBorderWidth);
        borderRect.anchoredPosition = Vector2.zero;
        
        // Hide initially
        selectionBoxImage.enabled = false;
        borderImage.enabled = false;
        
        Debug.Log("UnitSelectionManager: Created selection UI");
    }
    
    private void UpdateSelectionBoxVisual()
    {
        if (selectionBoxImage == null) return;
        
        // Show the selection box and border
        selectionBoxImage.enabled = true;
        
        // Update position and size
        RectTransform rectTransform = selectionBoxImage.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            // Convert screen coordinates to UI coordinates
            // Screen coordinates: (0,0) at bottom-left
            // UI coordinates: (0,0) at bottom-left for anchored position
            
            // Position at bottom-left corner of selection rectangle
            Vector2 position = new Vector2(selectionRect.xMin, selectionRect.yMin);
            Vector2 size = new Vector2(selectionRect.width, selectionRect.height);
            
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
        }
        
        // Show border (child of selection box)
        if (selectionBoxImage.transform.childCount > 0)
        {
            Image borderImage = selectionBoxImage.transform.GetChild(0).GetComponent<Image>();
            if (borderImage != null)
            {
                borderImage.enabled = true;
            }
        }
    }
    
    private void HideSelectionBox()
    {
        if (selectionBoxImage != null)
        {
            selectionBoxImage.enabled = false;
            
            // Hide border
            if (selectionBoxImage.transform.childCount > 0)
            {
                Image borderImage = selectionBoxImage.transform.GetChild(0).GetComponent<Image>();
                if (borderImage != null)
                {
                    borderImage.enabled = false;
                }
            }
        }
    }
    
    private void UpdateMovement()
    {
        if (!hasMovementTarget) return;
        
        // Check if all units have reached the target
        bool allUnitsArrived = true;
        foreach (WorkerUnit unit in selectedUnits)
        {
            if (unit != null && !unit.HasReachedTarget())
            {
                allUnitsArrived = false;
                break;
            }
        }
        
        if (allUnitsArrived)
        {
            hasMovementTarget = false;
            Debug.Log("All units have reached their destination");
        }
    }
    
    // Public methods
    public List<WorkerUnit> GetSelectedUnits()
    {
        return new List<WorkerUnit>(selectedUnits);
    }
    
    public int GetSelectedUnitCount()
    {
        return selectedUnits.Count;
    }
    
    public bool IsUnitSelected(WorkerUnit unit)
    {
        return selectedUnits.Contains(unit);
    }
    
    public void MoveSelectedUnitsTo(Vector3 position)
    {
        targetPosition = position;
        hasMovementTarget = true;
        
        foreach (WorkerUnit unit in selectedUnits)
        {
            if (unit != null)
            {
                unit.SetMovementTarget(position);
            }
        }
    }
    
    // Gizmos for debugging
    private void OnDrawGizmos()
    {
        if (hasMovementTarget)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(targetPosition, 1f);
        }
        
        if (isDragging)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(targetPosition, Vector3.one);
        }
    }
}
