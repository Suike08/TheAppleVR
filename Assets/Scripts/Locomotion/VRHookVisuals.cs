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

/// <summary>Ropes and lightweight player HUD. Consumes the exact ray attachment used by movement.</summary>
public sealed class VRHookVisuals : IDisposable
{
    private readonly VRHandController right, left;
    private readonly VRHookVisualSettings settings;
    private readonly Camera camera;
    private readonly LineRenderer rightRope, leftRope;
    private readonly bool ownsLeftRope;
    private readonly Canvas canvas;
    private readonly Material material;
    private readonly Image rightMarker, leftMarker;

    public VRHookVisuals(Transform parent, Camera camera, VRHandController right,
        VRHandController left, VRHookVisualSettings settings)
    {
        this.camera = camera; this.right = right; this.left = left; this.settings = settings;
        rightRope = right.Bindings.rope;
        leftRope = left.Bindings.rope;
        if ((leftRope == null || leftRope == rightRope) && rightRope != null)
        {
            leftRope = new GameObject("Left Hook Rope").AddComponent<LineRenderer>();
            leftRope.transform.SetParent(parent, false);
            leftRope.sharedMaterials = rightRope.sharedMaterials;
            leftRope.widthCurve = rightRope.widthCurve;
            leftRope.widthMultiplier = rightRope.widthMultiplier;
            leftRope.colorGradient = rightRope.colorGradient;
            leftRope.textureMode = rightRope.textureMode;
            leftRope.numCapVertices = rightRope.numCapVertices;
            ownsLeftRope = true;
        }
        ConfigureRope(rightRope); ConfigureRope(leftRope);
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

    private static void ConfigureRope(LineRenderer rope)
    {
        if (rope == null) return;
        rope.useWorldSpace = true;
        rope.positionCount = 2;
        rope.enabled = false;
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

    public void Refresh()
    {
        Draw(right, rightRope, rightMarker);
        Draw(left, leftRope, leftMarker);
    }

    private void Draw(VRHandController hand, LineRenderer rope, Image marker)
    {
        bool visible = hand.Hook.IsAttached && hand.Bindings.firePoint != null;
        if (rope != null)
        {
            rope.enabled = visible;
            if (visible) { rope.SetPosition(0, hand.Bindings.firePoint.position); rope.SetPosition(1, hand.Hook.Point); }
        }
        if (marker == null) return;
        marker.enabled = false;
        if (!visible || camera == null) return;
        Vector3 local = camera.transform.InverseTransformPoint(hand.Hook.Point);
        if (!ProjectMarker(local, Mathf.Max(camera.nearClipPlane + 0.1f, settings.markerDistance), out Vector3 projected)) return;
        marker.rectTransform.localPosition = projected;
        marker.rectTransform.sizeDelta = Vector2.one * settings.markerSize;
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
        if (rightRope != null) rightRope.enabled = false;
        if (leftRope != null) leftRope.enabled = false;
        if (rightMarker != null) rightMarker.enabled = false;
        if (leftMarker != null) leftMarker.enabled = false;
    }

    public void Dispose()
    {
        Hide();
        if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        if (material != null) UnityEngine.Object.Destroy(material);
        if (ownsLeftRope && leftRope != null) UnityEngine.Object.Destroy(leftRope.gameObject);
    }
}
