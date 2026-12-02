using UnityEngine;

internal sealed class VRHookRopes
{
    private readonly VRHandBindings right;
    private readonly VRHandBindings left;
    private readonly LineRenderer rightRope;
    private readonly LineRenderer leftRope;
    private readonly bool ownsLeftRope;

    public VRHookRopes(Transform parent, VRHandBindings right, VRHandBindings left)
    {
        this.right = right;
        this.left = left;
        rightRope = right.rope;
        leftRope = left.rope;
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
        Configure(rightRope);
        Configure(leftRope);
    }

    private static void Configure(LineRenderer rope)
    {
        if (rope == null) return;
        rope.useWorldSpace = true;
        rope.positionCount = 2;
        rope.enabled = false;
    }

    public void Refresh(Vector3? rightAnchor, Vector3? leftAnchor)
    {
        Draw(rightRope, right.firePoint, rightAnchor);
        Draw(leftRope, left.firePoint, leftAnchor);
    }

    private static void Draw(LineRenderer rope, Transform firePoint, Vector3? anchor)
    {
        if (rope == null) return;
        rope.enabled = firePoint != null && anchor.HasValue;
        if (rope.enabled)
        {
            rope.SetPosition(0, firePoint.position);
            rope.SetPosition(1, anchor.Value);
        }
    }

    public void Hide() => Refresh(null, null);

    public void Dispose()
    {
        Hide();
        if (ownsLeftRope && leftRope != null) Object.Destroy(leftRope.gameObject);
    }
}
