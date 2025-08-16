using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



public class GenericUnitBar : MonoBehaviour
{
    [Header("Bar Components")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image borderImage;
    
    [Header("Bar Configuration")]
    [SerializeField] private float currentValue = 100f;
    [SerializeField] private float maxValue = 100f;
    [SerializeField] private float minValue = 0f;
    
    [Header("Animation Settings")]
    [SerializeField] private bool animateChanges = true;
    [SerializeField] private float animationSpeed = 5f;
    [SerializeField] private AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Header("Gradient Settings")]
    [SerializeField] private Gradient barGradient;
    
    // Cached gradient texture to avoid recreating it every frame
    private Texture2D cachedGradientTexture;
    private Sprite cachedGradientSprite;
    
    [Header("Visual Effects")]
    [SerializeField] private bool pulseOnLow = false;
    [SerializeField] private float pulseThreshold = 0.25f;
    [SerializeField] private float pulseSpeed = 2f;
    
    // Events
    public System.Action OnValueEmpty;
    public System.Action OnValueFull;
    public System.Action<float> OnValueChanged;
    
    // Private variables
    private float targetValue;
    private float displayValue;
    private bool isAnimating = false;
    private Coroutine animationCoroutine;
    private Coroutine pulseCoroutine;
    
    // Properties
    public float CurrentValue
    {
        get => currentValue;
        set
        {
            float oldValue = currentValue;
            currentValue = Mathf.Clamp(value, minValue, maxValue);
            
            if (oldValue != currentValue)
            {
                OnValueChanged?.Invoke(currentValue);
                
                if (currentValue <= minValue)
                    OnValueEmpty?.Invoke();
                else if (currentValue >= maxValue)
                    OnValueFull?.Invoke();
                
                if (animateChanges)
                    AnimateToValue(currentValue);
                else
                    UpdateBarDisplay(currentValue);
            }
        }
    }
    
    public float MaxValue
    {
        get => maxValue;
        set
        {
            maxValue = Mathf.Max(minValue + 0.1f, value);
            if (currentValue > maxValue)
                currentValue = maxValue;
            UpdateBarDisplay(currentValue);
        }
    }
    
    public float MinValue
    {
        get => minValue;
        set
        {
            minValue = Mathf.Min(maxValue - 0.1f, value);
            if (currentValue < minValue)
                currentValue = minValue;
            UpdateBarDisplay(currentValue);
        }
    }
    

    
    public float FillPercentage => (currentValue - minValue) / (maxValue - minValue) * 100f;
    
    private void Awake()
    {
        InitializeComponents();

        targetValue = currentValue;
        displayValue = currentValue;
    }
    
    private void Start()
    {
        UpdateBarDisplay(currentValue);
        SetupPulseEffect();
    }
    
    private void OnTransformParentChanged()
    {
        // When the parent changes (e.g., becoming a child of a Canvas), ensure proper setup
        if (transform.parent != null && transform.parent.GetComponent<Canvas>() != null)
        {
            // We're now a child of a Canvas, ensure proper UI setup
            Canvas canvas = transform.parent.GetComponent<Canvas>();
            if (canvas.renderMode == RenderMode.WorldSpace)
            {
                // For world space, ensure the bar faces the camera
                StartCoroutine(EnsureCameraFacing());
            }
        }
    }
    
    private System.Collections.IEnumerator EnsureCameraFacing()
    {
        // Wait a frame to ensure everything is set up
        yield return null;
        
        // Make sure the bar faces the camera
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            transform.LookAt(mainCamera.transform);
            transform.Rotate(0, 180, 0);
        }
    }
    
    private void Update()
    {
        // Make sure the bar always faces the camera
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            transform.LookAt(mainCamera.transform);
            transform.Rotate(0, 180, 0); // Flip to face camera properly
        }
    }
    
    private void InitializeComponents()
    {
        // Ensure we have a RectTransform for UI positioning
        RectTransform rectTransform = GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            rectTransform = gameObject.AddComponent<RectTransform>();
        }
        
        // Create UI components if they don't exist
        CreateUIComponents();
        
        // Configure the fill image for right-to-left masking
        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Right;
            fillImage.fillAmount = 1f;
        }
    }
    
    private void CreateUIComponents()
    {
        // Create background image
        if (backgroundImage == null)
        {
            GameObject bgGO = new GameObject("BarBG");
            bgGO.transform.SetParent(transform);
            backgroundImage = bgGO.AddComponent<Image>();
            
            // Set up RectTransform - center at 0,0,0
            RectTransform bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.5f, 0.5f);
            bgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(2f, 0.3f); // Default size
			bgRect.localPosition = new Vector3(0, 0, 0);
            // Set background image properties
            backgroundImage.color = new Color(0.1f, 0.1f, 0.1f, 0.5f);
        }

		        // Create border image
        if (borderImage == null)
        {
            GameObject borderGO = new GameObject("BarBorder");
            borderGO.transform.SetParent(transform);
            borderImage = borderGO.AddComponent<Image>();
            
            // Set up RectTransform - center at 0,0,0 with border offset
            RectTransform borderRect = borderGO.GetComponent<RectTransform>();
            borderRect.anchorMin = new Vector2(0.5f, 0.5f);
            borderRect.anchorMax = new Vector2(0.5f, 0.5f);
            borderRect.anchoredPosition = Vector2.zero;
            float borderWidth = 0.1f;
            borderRect.sizeDelta = new Vector2(2f + borderWidth * 2, 0.3f + borderWidth * 2); // Default size + border
			borderRect.localPosition = new Vector3(0, 0, 0);
            
            // Set border image properties
            borderImage.color = Color.white;
        }
        
        // Create fill image
        if (fillImage == null)
        {
            GameObject fillGO = new GameObject("Bar");
            fillGO.transform.SetParent(transform);
            fillImage = fillGO.AddComponent<Image>();
            
            // Set up RectTransform - center at 0,0,0
            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(2f, 0.3f); // Default size
			fillRect.localPosition = new Vector3(0, 0, 0);
            
            // Set fill image properties
            fillImage.color = Color.white;
        }
    }
    

    

    
    private void UpdateBarDisplay(float value)
    {
        if (fillImage == null) return;
        
        // Calculate fill amount (right to left mask)
        float fillAmount = Mathf.InverseLerp(minValue, maxValue, value);
        fillImage.fillAmount = fillAmount;
        
        // Apply gradient using material or sprite
        ApplyGradientToImage(fillAmount);
        
        // Update pulse effect
        UpdatePulseEffect(fillAmount);
    }
    
    private void ApplyGradientToImage(float fillAmount)
    {
        if (barGradient == null) return;
        
        // Method 1: Try to use a gradient material
        if (fillImage.material != null && fillImage.material.HasProperty("_Gradient"))
        {
            // Use shader-based gradient
            fillImage.material.SetFloat("_FillAmount", fillAmount);
            fillImage.material.SetColor("_GradientColor", barGradient.Evaluate(fillAmount));
        }
        else
        {
            // Method 2: Use cached gradient sprite
            if (cachedGradientSprite != null)
            {
                fillImage.sprite = cachedGradientSprite;
                fillImage.color = Color.white;
            }
            else
            {
                // Fallback: Use color-based gradient
                fillImage.color = barGradient.Evaluate(fillAmount);
            }
        }
    }
    
    private Texture2D CreateGradientTexture()
    {
        if (barGradient == null) return null;
        
        // Create a 256x1 gradient texture
        int textureWidth = 256;
        int textureHeight = 1;
        
        Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        
        // Fill the texture with gradient colors
        Color[] pixels = new Color[textureWidth];
        for (int i = 0; i < textureWidth; i++)
        {
            float t = (float)i / (textureWidth - 1);
            pixels[i] = barGradient.Evaluate(t);
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return texture;
    }
    
    public void CreateAndApplyGradientSprite()
    {
        if (fillImage == null || barGradient == null) return;
        
        // Clean up old cached resources
        CleanupCachedResources();
        
        // Create a high-quality gradient texture
        cachedGradientTexture = CreateGradientTexture();
        if (cachedGradientTexture != null)
        {
            // Create a sprite from the gradient texture
            cachedGradientSprite = Sprite.Create(cachedGradientTexture, new Rect(0, 0, cachedGradientTexture.width, cachedGradientTexture.height), new Vector2(0.5f, 0.5f));
            
            // Apply the sprite to the fill image
            fillImage.sprite = cachedGradientSprite;
            fillImage.color = Color.white; // White color to show sprite properly
            
            Debug.Log($"GenericUnitBar: Applied gradient sprite with {cachedGradientTexture.width}x{cachedGradientTexture.height} texture");
        }
    }
    
    private void CleanupCachedResources()
    {
        // Clean up old sprite
        if (cachedGradientSprite != null)
        {
            if (Application.isPlaying)
                Destroy(cachedGradientSprite);
            else
                DestroyImmediate(cachedGradientSprite);
            cachedGradientSprite = null;
        }
        
        // Clean up old texture
        if (cachedGradientTexture != null)
        {
            if (Application.isPlaying)
                Destroy(cachedGradientTexture);
            else
                DestroyImmediate(cachedGradientTexture);
            cachedGradientTexture = null;
        }
    }
    
    public void CreateAdvancedGradient(Color[] colors, float[] positions)
    {
        if (colors == null || positions == null || colors.Length != positions.Length) return;
        
        // Create a new gradient with custom colors and positions
        Gradient customGradient = new Gradient();
        
        // Convert to GradientColorKey array
        GradientColorKey[] colorKeys = new GradientColorKey[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            colorKeys[i] = new GradientColorKey(colors[i], positions[i]);
        }
        
        // Create alpha keys (all fully opaque)
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            alphaKeys[i] = new GradientAlphaKey(1.0f, positions[i]);
        }
        
        // Set the gradient
        customGradient.SetKeys(colorKeys, alphaKeys);
        
        // Apply the new gradient
        SetGradient(customGradient);
    }
    

    
    private void UpdatePulseEffect(float fillAmount)
    {
        if (pulseOnLow && fillAmount <= pulseThreshold)
        {
            if (pulseCoroutine == null)
                pulseCoroutine = StartCoroutine(PulseEffect());
        }
        else
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
                if (fillImage != null)
                    fillImage.transform.localScale = Vector3.one;
            }
        }
    }
    
    private void AnimateToValue(float targetValue)
    {
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);
            
        this.targetValue = targetValue;
        animationCoroutine = StartCoroutine(AnimateBar());
    }
    
    private IEnumerator AnimateBar()
    {
        isAnimating = true;
        float startValue = displayValue;
        float endValue = targetValue;
        float elapsedTime = 0f;
        float duration = 1f / animationSpeed;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            float curveProgress = animationCurve.Evaluate(progress);
            
            displayValue = Mathf.Lerp(startValue, endValue, curveProgress);
            UpdateBarDisplay(displayValue);
            
            yield return null;
        }
        
        displayValue = endValue;
        UpdateBarDisplay(displayValue);
        isAnimating = false;
        animationCoroutine = null;
    }
    
    private IEnumerator PulseEffect()
    {
        while (true)
        {
            float pulseTime = 0f;
            float pulseDuration = 1f / pulseSpeed;
            
            while (pulseTime < pulseDuration)
            {
                pulseTime += Time.deltaTime;
                float progress = pulseTime / pulseDuration;
                float scale = 1f + Mathf.Sin(progress * Mathf.PI * 2f) * 0.1f;
                
                if (fillImage != null)
                    fillImage.transform.localScale = Vector3.one * scale;
                    
                yield return null;
            }
        }
    }
    
    private void SetupPulseEffect()
    {
        if (pulseOnLow)
        {
            float fillAmount = Mathf.InverseLerp(minValue, maxValue, currentValue);
            UpdatePulseEffect(fillAmount);
        }
    }
    
    // Public methods for external control
    public void SetValue(float newValue)
    {
        CurrentValue = newValue;
    }
    
    public void SetMaxValue(float newMaxValue)
    {
        MaxValue = newMaxValue;
    }
    
    public void SetMinValue(float newMinValue)
    {
        MinValue = newMinValue;
    }
    
    public void SetGradient(Gradient newGradient)
    {
        // Check if the gradient has actually changed
        if (barGradient != newGradient)
        {
            barGradient = newGradient;
            
            // Create and apply the gradient sprite immediately
            CreateAndApplyGradientSprite();
            
            Debug.Log($"GenericUnitBar: Gradient changed, recreating texture and sprite");
        }
        
        // Update the display
        UpdateBarDisplay(currentValue);
    }
    
    public void SetBarSize(Vector2 size)
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = size;
            
            // Update all child UI component sizes
            if (backgroundImage != null)
            {
                RectTransform bgRect = backgroundImage.GetComponent<RectTransform>();
                if (bgRect != null) bgRect.sizeDelta = size;
            }
            
            if (fillImage != null)
            {
                RectTransform fillRect = fillImage.GetComponent<RectTransform>();
                if (fillRect != null) fillRect.sizeDelta = size;
            }
            
            // Also update the border size if it exists
            if (borderImage != null)
            {
                RectTransform borderRect = borderImage.GetComponent<RectTransform>();
                if (borderRect != null)
                {
                    float borderWidth = 0.1f;
                    borderRect.sizeDelta = new Vector2(size.x + borderWidth * 2, size.y + borderWidth * 2);
                }
            }
            
            Debug.Log($"GenericUnitBar: Set size to {size}");
        }
    }
    
    public void SetBarPosition(Vector3 position)
    {
        transform.position = position;
    }
    
    public void SetBarRotation(Quaternion rotation)
    {
        transform.rotation = rotation;
    }
    
    public void SetupWorldSpaceBar(Vector3 worldPosition, Vector2 barSize)
    {
        // Set the bar size
        SetBarSize(barSize);
        
        // Position the bar in world space
        SetBarPosition(worldPosition);
    }
    
    public void SetupWorldSpaceBarAboveUnit(Transform unitTransform, Vector3 offset, Vector2 barSize)
    {
        // Set the bar size - that's it, no coordinate manipulation
        SetBarSize(barSize);
    }
    

    
    // Editor helper methods
    [ContextMenu("Test Bar Animation")]
    private void TestBarAnimation()
    {
        CurrentValue = Random.Range(minValue, maxValue);
    }
    
    [ContextMenu("Set to Full")]
    private void SetToFull()
    {
        CurrentValue = maxValue;
    }
    
    [ContextMenu("Set to Empty")]
    private void SetToEmpty()
    {
        CurrentValue = minValue;
    }
    
    [ContextMenu("Debug Bar State")]
    private void DebugBarState()
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        Debug.Log($"GenericUnitBar {gameObject.name} State:");
        Debug.Log($"  Current Value: {currentValue}");
        Debug.Log($"  Max Value: {maxValue}");
        Debug.Log($"  Min Value: {minValue}");
        Debug.Log($"  Fill Percentage: {FillPercentage:F1}%");
        Debug.Log($"  Is Animating: {isAnimating}");
        Debug.Log($"  Use Gradient: Always enabled");
        Debug.Log($"  Pulse on Low: {pulseOnLow}");
        Debug.Log($"  Bar Size: {(rectTransform != null ? rectTransform.sizeDelta.ToString() : "No RectTransform")}");
        Debug.Log($"  Background Image: {(backgroundImage != null ? backgroundImage.name : "NULL")}");
        Debug.Log($"  Fill Image: {(fillImage != null ? fillImage.name : "NULL")}");
        Debug.Log($"  Border Image: {(borderImage != null ? borderImage.name : "NULL")}");
    }
    
    // Validation
    private void OnValidate()
    {
        if (maxValue <= minValue)
            maxValue = minValue + 0.1f;
            
        if (currentValue < minValue)
            currentValue = minValue;
        else if (currentValue > maxValue)
            currentValue = maxValue;
            
        if (animationSpeed <= 0)
            animationSpeed = 0.1f;
            
        if (pulseSpeed <= 0)
            pulseSpeed = 0.1f;
    }
    
    private void OnDestroy()
    {
        // Clean up cached resources to prevent memory leaks
        CleanupCachedResources();
    }
}
