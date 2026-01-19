using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;


public class ObjectReelHandler : MonoBehaviour
{
    public Transform firePoint;
    public float reelSpeed = 15f;
    public float shotForce = 40f;

    private RepulseBullet _repulseBullet;
    public bool IsHolding => _repulseBullet != null;

    public void StartReeling(RepulseBullet bullet)
    {
        _repulseBullet = bullet;
        _repulseBullet.OnGrabbed();
    }

    void Update()
    {
        if (!_repulseBullet) return;

        // ˆø‚«Šñ‚¹’†‚©•ÛŽ’†‚©
        if (Vector3.Distance(_repulseBullet.transform.position, firePoint.position) > 0.1f)
        {
            _repulseBullet.transform.position = Vector3.MoveTowards(
                _repulseBullet.transform.position, firePoint.position, reelSpeed * Time.deltaTime);
        }
        else
        {
            _repulseBullet.transform.SetPositionAndRotation(firePoint.position, firePoint.rotation);
            _repulseBullet.transform.parent = firePoint;
        }
    }

    public void Shoot()
    {
        if (!_repulseBullet) return;
        _repulseBullet.transform.parent = null;
        _repulseBullet.OnShot(firePoint.forward * shotForce);
        _repulseBullet = null;
    }
}