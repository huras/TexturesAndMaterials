using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Edge Scrolling Settings")]
    [SerializeField] private float scrollSpeed = 10f;
    [SerializeField] private float edgeScrollZone = 20f; // Pixels from edge
    [SerializeField] private bool enableEdgeScrolling = true;
    
    [Header("WASD Movement")]
    [SerializeField] private bool enableWASDMovement = true;
    [SerializeField] private float keyboardScrollSpeed = 15f;
    
    [Header("Zoom Settings")]
    [SerializeField] private bool enableZoom = true;
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 20f;
    
    [Header("Movement Bounds")]
    [SerializeField] private bool enableBounds = true;
    [SerializeField] private bool autoDetectTerrainBounds = true;
    [SerializeField] private Vector2 minBounds = new Vector2(-50, -50);
    [SerializeField] private Vector2 maxBounds = new Vector2(50, 50);
    [SerializeField] private float boundsPadding = 5f; // Extra space beyond terrain edges
    
    [Header("Smoothing")]
    [SerializeField] private bool enableSmoothing = true;
    [SerializeField] private float smoothTime = 0.3f;
    
    private Camera cam;
    private Vector3 targetPosition;
    private Vector3 velocity = Vector3.zero;
    private float targetZoom;
    
    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("CameraController: No Camera component found!");
            enabled = false;
            return;
        }
        
        targetPosition = transform.position;
        targetZoom = cam.orthographicSize;
        
        // Auto-detect terrain bounds if enabled
        if (autoDetectTerrainBounds)
        {
            DetectTerrainBounds();
        }
    }
    
    void Update()
    {
        HandleEdgeScrolling();
        HandleKeyboardMovement();
        HandleZoom();
        ApplyMovement();
    }
    
    private void HandleEdgeScrolling()
    {
        if (!enableEdgeScrolling) return;
        
        Vector2 mousePosition = Input.mousePosition;
        Vector2 movement = Vector2.zero;
        
        // Check screen edges
        if (mousePosition.x <= edgeScrollZone)
        {
            movement.x = -1f; // Scroll left
        }
        else if (mousePosition.x >= Screen.width - edgeScrollZone)
        {
            movement.x = 1f; // Scroll right
        }
        
        if (mousePosition.y <= edgeScrollZone)
        {
            movement.y = -1f; // Scroll down
        }
        else if (mousePosition.y >= Screen.height - edgeScrollZone)
        {
            movement.y = 1f; // Scroll up
        }
        
        // Apply edge scrolling movement
        if (movement != Vector2.zero)
        {
            Vector3 worldMovement = new Vector3(movement.x, 0, movement.y) * scrollSpeed * Time.deltaTime;
            targetPosition += worldMovement;
        }
    }
    
    private void HandleKeyboardMovement()
    {
        if (!enableWASDMovement) return;
        
        Vector2 input = Vector2.zero;
        
        // Get input
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            input.y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            input.y -= 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            input.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            input.x += 1f;
        
        // Apply keyboard movement
        if (input != Vector2.zero)
        {
            Vector3 worldMovement = new Vector3(input.x, 0, input.y) * keyboardScrollSpeed * Time.deltaTime;
            targetPosition += worldMovement;
        }
    }
    
    private void HandleZoom()
    {
        if (!enableZoom) return;
        
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");
        
        if (scrollInput != 0f)
        {
            float oldZoom = targetZoom;
            targetZoom -= scrollInput * zoomSpeed;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
            
            // Update bounds when zoom changes (if auto-detect is enabled)
            if (autoDetectTerrainBounds && Mathf.Abs(targetZoom - oldZoom) > 0.1f)
            {
                DetectTerrainBounds();
            }
        }
    }
    
    private void ApplyMovement()
    {
        // Apply bounds
        if (enableBounds)
        {
            targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x, maxBounds.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z, minBounds.y, maxBounds.y);
        }
        
        // Apply smoothing
        if (enableSmoothing)
        {
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, Time.deltaTime / smoothTime);
        }
        else
        {
            transform.position = targetPosition;
            cam.orthographicSize = targetZoom;
        }
    }
    
    // Public methods for external control
    public void SetPosition(Vector3 position)
    {
        targetPosition = position;
        targetPosition.y = transform.position.y; // Keep Y unchanged
        
        if (!enableSmoothing)
        {
            transform.position = targetPosition;
        }
    }
    
    public void FocusOnTarget(Transform target)
    {
        if (target != null)
        {
            SetPosition(target.position);
        }
    }
    
    public void SetZoom(float zoom)
    {
        targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        
        if (!enableSmoothing)
        {
            cam.orthographicSize = targetZoom;
        }
    }
    
    // Context menu methods for testing
    [ContextMenu("Focus on Origin")]
    private void FocusOnOrigin()
    {
        SetPosition(Vector3.zero);
    }
    
    [ContextMenu("Reset Zoom")]
    private void ResetZoom()
    {
        SetZoom((minZoom + maxZoom) / 2f);
    }
    
    [ContextMenu("Detect Terrain Bounds")]
    private void DetectTerrainBounds()
    {
        // Find all terrain objects in the scene
        Terrain[] terrains = FindObjectsOfType<Terrain>();
        
        if (terrains.Length == 0)
        {
            Debug.LogWarning("CameraController: No terrain found in scene. Using manual bounds.");
            return;
        }
        
        // Calculate combined bounds of all terrains
        Bounds combinedBounds = new Bounds();
        bool firstTerrain = true;
        
        foreach (Terrain terrain in terrains)
        {
            if (firstTerrain)
            {
                combinedBounds = terrain.terrainData.bounds;
                combinedBounds.center += terrain.transform.position;
                firstTerrain = false;
            }
            else
            {
                Bounds terrainBounds = terrain.terrainData.bounds;
                terrainBounds.center += terrain.transform.position;
                combinedBounds.Encapsulate(terrainBounds);
            }
        }
        
        // Calculate camera frustum bounds based on current zoom
        float cameraHeight = cam.orthographicSize * 2f;
        float cameraWidth = cameraHeight * cam.aspect;
        
        // Calculate bounds that keep terrain visible in camera frustum
        // Account for camera frustum size so terrain edges are always visible
        float halfCameraWidth = cameraWidth / 2f;
        float halfCameraHeight = cameraHeight / 2f;
        
        // Set bounds so camera can move until terrain edges reach camera frustum edges
        minBounds.x = combinedBounds.min.x + halfCameraWidth - boundsPadding;
        maxBounds.x = combinedBounds.max.x - halfCameraWidth + boundsPadding;
        minBounds.y = combinedBounds.min.z + halfCameraHeight - boundsPadding; // Z maps to Y in 2D bounds
        maxBounds.y = combinedBounds.max.z - halfCameraHeight + boundsPadding;
        
        // Ensure min bounds are less than max bounds
        if (minBounds.x > maxBounds.x)
        {
            float avg = (minBounds.x + maxBounds.x) / 2f;
            minBounds.x = avg - 1f;
            maxBounds.x = avg + 1f;
        }
        
        if (minBounds.y > maxBounds.y)
        {
            float avg = (minBounds.y + maxBounds.y) / 2f;
            minBounds.y = avg - 1f;
            maxBounds.y = avg + 1f;
        }
        
        Debug.Log($"CameraController: Auto-detected terrain bounds - Min: {minBounds}, Max: {maxBounds}");
        Debug.Log($"CameraController: Combined terrain bounds - {combinedBounds}");
        Debug.Log($"CameraController: Camera frustum size - {cameraWidth} x {cameraHeight}");
    }
    
    private void OnDrawGizmosSelected()
    {
        if (enableBounds)
        {
            // Draw movement bounds (where camera center can go)
            Gizmos.color = Color.yellow;
            Vector3 center = new Vector3((minBounds.x + maxBounds.x) / 2f, 0, (minBounds.y + maxBounds.y) / 2f);
            Vector3 size = new Vector3(maxBounds.x - minBounds.x, 1, maxBounds.y - minBounds.y);
            Gizmos.DrawWireCube(center, size);
            
            // Draw current camera frustum
            if (cam != null)
            {
                Gizmos.color = Color.green;
                float cameraHeight = cam.orthographicSize * 2f;
                float cameraWidth = cameraHeight * cam.aspect;
                Vector3 cameraCenter = new Vector3(transform.position.x, 0, transform.position.z);
                Vector3 cameraSize = new Vector3(cameraWidth, 1, cameraHeight);
                Gizmos.DrawWireCube(cameraCenter, cameraSize);
            }
        }
        
        // Show terrain bounds if auto-detect is enabled
        if (autoDetectTerrainBounds)
        {
            Terrain[] terrains = FindObjectsOfType<Terrain>();
            Gizmos.color = Color.red;
            
            foreach (Terrain terrain in terrains)
            {
                Bounds terrainBounds = terrain.terrainData.bounds;
                terrainBounds.center += terrain.transform.position;
                Gizmos.DrawWireCube(terrainBounds.center, terrainBounds.size);
            }
        }
    }
}
