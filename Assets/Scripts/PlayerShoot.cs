using UnityEngine;

public class PlayerShoot : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject muzzleFlashPrefab;

    [Header("Pengaturan Tembak")]
    [SerializeField] private float fireCooldown = 0.25f;
    private float nextFireTime = 0f;

    private void Update()
    {
        if ((Input.GetButtonDown("Fire1") || Input.GetKeyDown(KeyCode.J)) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void Shoot()
    {
        bool isFacingRight = transform.localScale.x > 0;
        Quaternion bulletRotation = isFacingRight ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);

        Instantiate(bulletPrefab, firePoint.position, bulletRotation);

        if (muzzleFlashPrefab != null)
        {
            Instantiate(muzzleFlashPrefab, firePoint.position, bulletRotation, firePoint);
        }
    }
}