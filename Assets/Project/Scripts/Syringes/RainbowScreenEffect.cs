using UnityEngine;
using UnityEngine.UI;

public class RainbowScreenEffect : MonoBehaviour
{
    [Header("Полноэкранный UI Image (Raycast Target = false)")]
    [SerializeField] private Image rainbowOverlayImage;
    [SerializeField] private float cycleSpeed = 0.55f;
    [SerializeField] private float overlayAlpha = 0.22f;

    private bool isRainbowActive;
    private float hue;

    private void Awake()
    {
        if (rainbowOverlayImage != null)
        {
            rainbowOverlayImage.raycastTarget = false;
            Color c = rainbowOverlayImage.color;
            c.a = 0f;
            rainbowOverlayImage.color = c;
        }
    }

    private void Update()
    {
        if (!isRainbowActive || rainbowOverlayImage == null) return;

        hue = (hue + cycleSpeed * Time.deltaTime) % 1f;
        Color rainbowCol = Color.HSVToRGB(hue, 0.9f, 1f);
        rainbowCol.a = overlayAlpha;
        rainbowOverlayImage.color = rainbowCol;
    }

    public void ActivateRainbow()
    {
        isRainbowActive = true;
    }
}