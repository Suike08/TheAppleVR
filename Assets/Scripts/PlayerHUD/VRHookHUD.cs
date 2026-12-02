using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class VRHookVisualSettings
{
    public Sprite markerSprite;
    public Shader markerShader;
    [Min(0.3f)] public float markerDistance = 1.5f;
    [Min(0.005f)] public float markerSize = 0.035f;
    public Color rightColor = new Color(0.2f, 0.8f, 1f, 1f);
    public Color leftColor = new Color(1f, 0.6f, 0.15f, 1f);
}

/// <summary>Player HUD for aim previews and active hook attachments.</summary>
public sealed class VRHookHUD : IDisposable
{
    private readonly VRHookVisualSettings settings;
    private readonly Camera camera;
    private readonly Canvas canvas;
    private readonly Material material;
    private readonly Image rightMarker, leftMarker;
    public bool HasMarkers => canvas != null;

    public VRHookHUD(Camera camera, VRHookVisualSettings settings)
    {
        this.camera = camera;
        this.settings = settings;
        if (camera == null || settings.markerSprite == null || settings.markerShader == null) return;
        var root = new GameObject("Player Hook HUD", typeof(RectTransform), typeof(Canvas));
        root.layer = 5;
        root.transform.SetParent(camera.transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 100;
        material = new Material(settings.markerShader);
        rightMarker = CreateMarker("Right Hook", settings.rightColor);
        leftMarker = CreateMarker("Left Hook", settings.leftColor);
    }

    private Image CreateMarker(string name, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.layer = 5;
        obj.transform.SetParent(canvas.transform, false);
        Image image = obj.GetComponent<Image>();
        image.sprite = settings.markerSprite;
        image.material = material;
        image.color = color;
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.enabled = false;
        return image;
    }

    public void Refresh(Vector3? rightTarget, bool rightAttached, Vector3? leftTarget, bool leftAttached)
    {
        Draw(rightMarker, settings.rightColor, rightTarget, rightAttached);
        Draw(leftMarker, settings.leftColor, leftTarget, leftAttached);
    }

    private void Draw(Image marker, Color color, Vector3? target, bool attached)
    {
        if (marker == null) return;
        marker.enabled = false;
        if (!target.HasValue || camera == null) return;
        Vector3 local = camera.transform.InverseTransformPoint(target.Value);
        if (!ProjectMarker(local, Mathf.Max(camera.nearClipPlane + 0.1f, settings.markerDistance), out Vector3 projected)) return;
        marker.rectTransform.localPosition = projected;
        marker.rectTransform.sizeDelta = Vector2.one * (settings.markerSize * (attached ? 1f : 0.75f));
        color.a *= attached ? 1f : 0.55f;
        marker.color = color;
        marker.enabled = true;
    }

    public static bool ProjectMarker(Vector3 cameraLocalPoint, float depth, out Vector3 position)
    {
        position = Vector3.zero;
        if (cameraLocalPoint.z <= 0.01f) return false;
        position = cameraLocalPoint * (depth / cameraLocalPoint.z);
        return true;
    }

    public void Hide()
    {
        if (rightMarker != null) rightMarker.enabled = false;
        if (leftMarker != null) leftMarker.enabled = false;
    }

    public void Dispose()
    {
        Hide();
        if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        if (material != null) UnityEngine.Object.Destroy(material);
    }
}
