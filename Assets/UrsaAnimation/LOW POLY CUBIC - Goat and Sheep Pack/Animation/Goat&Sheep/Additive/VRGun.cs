using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class VRGun : MonoBehaviour
{
    public InputActionReference shootAction;

    public Transform muzzle;

    public float range = 50f;

    void OnEnable()
    {
        shootAction.action.Enable();
    }

    void OnDisable()
    {
        shootAction.action.Disable();
    }

    void Update()
    {
        if (shootAction.action.WasPressedThisFrame())
        {
            Shoot();
        }
    }

    void Shoot()
    {
        Ray ray = new Ray(muzzle.position, muzzle.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            Debug.Log("Hit : " + hit.collider.name);

            SheepHealth sheep = hit.collider.GetComponent<SheepHealth>();

            if (sheep != null)
            {
                sheep.TakeDamage(25);
            }
        }
    }
}