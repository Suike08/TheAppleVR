                using UnityEngine;

public class HookObj : MonoBehaviour
{
    public GameObject HitTransform = null!;
    bool isAlreadyHitted;
    private Material originalMaterial;
    public Material DefaultMaterial = null!;
    public Material HitMaterial = null!;

    void Start()
    {
        var renderer = GetComponent<MeshRenderer>();
        if (DefaultMaterial == null)
        {
            Debug.Log($"{gameObject.name}‚ÌdefaultMaterial‚ªnull‚¾‚Á‚½");
            DefaultMaterial = renderer.materials[0];
        }

        if (HitMaterial == null)
        {
            Debug.Log($"{gameObject.name}‚ÌdamagedMaterial‚ªnull‚¾‚Á‚½");
            HitMaterial = DefaultMaterial;
        }

        originalMaterial = DefaultMaterial;
    }

    void Update()
    {
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log($"Self: {gameObject.name}, hit: {collision.gameObject.name}");
        // Tag‚ªBullet‚¾‚Á‚½ê‡
        if (collision.gameObject.CompareTag("Bullet") && isAlreadyHitted == false)
        {

            HitTransform.transform.position = collision.transform.position;
            HitTransform.SetActive(true);


            isAlreadyHitted = true;
            Destroy(collision.gameObject);

            GetComponent<MeshRenderer>().material = HitMaterial;
        }
    }


    public void ResetEnemyBoard()
    {
        HitTransform.SetActive(false);
        isAlreadyHitted = false;

        GetComponent<MeshRenderer>().material = originalMaterial;
    }

}