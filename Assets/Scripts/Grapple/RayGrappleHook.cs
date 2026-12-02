using UnityEngine;

/// <summary>Per-hand ray attachment. A nearer solid wall blocks hookable targets behind it.</summary>
public sealed class RayGrappleHook
{
    private RaycastHit[] hits = new RaycastHit[32];
    private Collider anchor;
    private Vector3 localPoint;
    public bool IsAttached => anchor != null && anchor.enabled && anchor.gameObject.activeInHierarchy;
    public Vector3 Point => IsAttached ? anchor.transform.TransformPoint(localPoint) : Vector3.zero;

    public bool Fire(Ray ray, float range, LayerMask hookableLayers, Transform playerRoot)
        => Fire(GetPhysicsScene(playerRoot), ray, range, hookableLayers, playerRoot);

    public bool Fire(PhysicsScene physicsScene, Ray ray, float range, LayerMask hookableLayers, Transform playerRoot)
    {
        Release();
        if (!TryFindTarget(physicsScene, ray, range, hookableLayers, playerRoot, out var hit)) return false;
        anchor = hit.collider;
        localPoint = anchor.transform.InverseTransformPoint(hit.point);
        return true;
    }

    public bool TryFindTarget(Ray ray, float range, LayerMask hookableLayers, Transform playerRoot, out RaycastHit hit)
        => TryFindTarget(GetPhysicsScene(playerRoot), ray, range, hookableLayers, playerRoot, out hit);

    private bool TryFindTarget(PhysicsScene physicsScene, Ray ray, float range, LayerMask hookableLayers,
        Transform playerRoot, out RaycastHit selected)
    {
        selected = default;
        if (range <= 0f || ray.direction.sqrMagnitude < 0.000001f) return false;
        int mask = Physics.DefaultRaycastLayers | hookableLayers.value;
        int count;
        // Grow only on dense shots and reuse thereafter. Never ignore a nearer blocker on overflow.
        while (true)
        {
            count = physicsScene.Raycast(ray.origin, ray.direction, hits, range, mask, QueryTriggerInteraction.Collide);
            if (count < hits.Length) break;
            System.Array.Resize(ref hits, hits.Length * 2);
        }
        float nearest = float.PositiveInfinity;
        bool canAttachToNearest = false;
        for (int i = 0; i < count; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null || (playerRoot != null && collider.transform.IsChildOf(playerRoot))) continue;
            bool hookable = CanAttach(collider, hookableLayers);
            // Ignore menu/goal triggers, but support trigger-based hook targets.
            if (collider.isTrigger && !hookable) continue;
            if (hits[i].distance >= nearest) continue;
            nearest = hits[i].distance;
            selected = hits[i];
            canAttachToNearest = hookable;
        }
        return canAttachToNearest;
    }

    private static PhysicsScene GetPhysicsScene(Transform playerRoot) =>
        playerRoot != null ? playerRoot.gameObject.scene.GetPhysicsScene() : Physics.defaultPhysicsScene;

    private static bool CanAttach(Collider collider, LayerMask layers) =>
        (layers.value & (1 << collider.gameObject.layer)) != 0 && collider.CompareTag("attObj");

    public void Release() { anchor = null; localPoint = Vector3.zero; }
}
