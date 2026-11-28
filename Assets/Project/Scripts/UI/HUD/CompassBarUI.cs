using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CompassBarUI : MonoBehaviour
{
    [Header("Контейнер полоски компаса (RectTransform с маской или RectMask2D)")]
    [SerializeField] private RectTransform barContainer;
    [SerializeField] private Transform targetTransform; // обычно Main Camera или Player

    [Header("Настройки шкалы и внешнего вида")]
    [SerializeField] private float pixelsPerDegree = 3.2f; // сколько пикселей на 1 градус поворота
    [SerializeField] private float stepDegrees = 15f;     // шаг рисок/меток по кругу (15° или 45°)
    [SerializeField] private float majorFontSize = 22f;
    [SerializeField] private float minorFontSize = 14f;
    [SerializeField] private Color cardinalColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private Color normalTickColor = new Color(0.85f, 0.88f, 0.92f, 0.75f);
    [SerializeField] private TMP_FontAsset fontAsset;

    private readonly List<CompassTick> ticks = new List<CompassTick>();

    private struct CompassTick
    {
        public float Angle; // 0 = North (+Z), 90 = East (+X), 180 = South (-Z), 270 = West (-X)
        public RectTransform Rect;
        public TMP_Text Label;
    }

    private void Awake()
    {
        if (targetTransform == null)
        {
            if (Camera.main != null)
                targetTransform = Camera.main.transform;
            else
            {
                var fps = FindAnyObjectByType<FpsController>();
                if (fps != null) targetTransform = fps.transform;
            }
        }

        BuildTicks();
    }

    private void BuildTicks()
    {
        if (barContainer == null) return;

        for (int i = ticks.Count - 1; i >= 0; i--)
        {
            if (ticks[i].Rect != null)
                Destroy(ticks[i].Rect.gameObject);
        }
        ticks.Clear();

        int count = Mathf.Max(1, Mathf.RoundToInt(360f / stepDegrees));
        float actualStep = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angle = i * actualStep;
            bool isCardinal = IsCardinalAngle(angle, out string cardinalText);

            GameObject go = new GameObject($"Tick_{angle:0}");
            go.transform.SetParent(barContainer, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(isCardinal ? 54f : 36f, barContainer.rect.height > 0 ? barContainer.rect.height : 36f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;

            if (isCardinal)
            {
                tmp.text = cardinalText;
                tmp.fontSize = majorFontSize;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = cardinalColor;
            }
            else
            {
                tmp.text = "|";
                tmp.fontSize = minorFontSize;
                tmp.fontStyle = FontStyles.Normal;
                tmp.color = normalTickColor;
            }

            ticks.Add(new CompassTick
            {
                Angle = angle,
                Rect = rt,
                Label = tmp
            });
        }
    }

    private static bool IsCardinalAngle(float angle, out string label)
    {
        float norm = ((angle % 360f) + 360f) % 360f;
        const float eps = 1.5f;

        if (Mathf.Abs(Mathf.DeltaAngle(norm, 0f)) <= eps) { label = "N"; return true; }
        if (Mathf.Abs(Mathf.DeltaAngle(norm, 90f)) <= eps) { label = "E"; return true; }
        if (Mathf.Abs(Mathf.DeltaAngle(norm, 180f)) <= eps) { label = "S"; return true; }
        if (Mathf.Abs(Mathf.DeltaAngle(norm, 270f)) <= eps) { label = "W"; return true; }

        label = string.Empty;
        return false;
    }

    private void Update()
    {
        if (barContainer == null || targetTransform == null) return;

        // Текущий азимут взгляда по горизонтали (0 = Север/+Z, 90 = Восток/+X, 180 = Юг/-Z, 270 = Запад/-X)
        Vector3 forward = targetTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return;

        float currentYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        float halfWidth = barContainer.rect.width * 0.5f + 40f;

        for (int i = 0; i < ticks.Count; i++)
        {
            CompassTick tick = ticks[i];
            if (tick.Rect == null) continue;

            // Если смотрим на восток (90°), метка E (90°) должна быть в центре (x = 0),
            // а метка N (0°) уходит влево (x < 0)
            float delta = Mathf.DeltaAngle(currentYaw, tick.Angle);
            float posX = delta * pixelsPerDegree;

            bool visible = Mathf.Abs(posX) <= halfWidth;
            if (tick.Rect.gameObject.activeSelf != visible)
                tick.Rect.gameObject.SetActive(visible);

            if (visible)
                tick.Rect.anchoredPosition = new Vector2(posX, 0f);
        }
    }
}