using System;
using UnityEngine;

[Serializable]
public class WeaponConfig
{
    public WeaponMode mode;
    public WeaponProjectile projectile;
    public float cooldown = 0.25f;
    [Tooltip("Sudut tembak ke atas (derajat) dari arah hadap karakter")]
    public float launchAngle = 0f;
    public Sfx shotSfx;
}

// Pengganti PlayerShoot untuk Zona 5: tiga mode senjata + Phase Shift.
// Kontrol: tembak = J / klik kiri (tahan untuk auto-fire)
//          ganti mode = 1 / 2 / 3, Q / E, atau roda mouse
public class PlayerWeapon : MonoBehaviour
{
    [Header("Senjata")]
    public WeaponConfig[] weapons;

    [Header("Referensi")]
    public Transform firePoint;
    public GameObject muzzleFlashPrefab;

    [Header("Phase Shift")]
    [Tooltip("Jeda minimum antar-pergantian mode (detik)")]
    public float switchLock = 0.15f;

    public WeaponMode Current { get; private set; }
    public event Action<WeaponMode> ModeChanged;

    private float nextFireTime;
    private float nextSwitchTime;

    private void Update()
    {
        HandleSwitchInput();

        bool fire = Input.GetButton("Fire1") || Input.GetKey(KeyCode.J);
        if (fire && Time.time >= nextFireTime)
        {
            Fire();
        }
    }

    private void HandleSwitchInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Select(WeaponMode.Pulse);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Select(WeaponMode.Pierce);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Select(WeaponMode.Arc);

        if (Input.GetKeyDown(KeyCode.Q)) Cycle(-1);
        if (Input.GetKeyDown(KeyCode.E)) Cycle(1);

        float wheel = Input.mouseScrollDelta.y;
        if (wheel > 0.5f) Cycle(1);
        else if (wheel < -0.5f) Cycle(-1);
    }

    private void Cycle(int step)
    {
        int next = ((int)Current + step + 3) % 3;
        Select((WeaponMode)next);
    }

    // Phase Shift: ganti mode senjata
    public void Select(WeaponMode mode)
    {
        if (mode == Current || Time.time < nextSwitchTime) return;

        Current = mode;
        nextSwitchTime = Time.time + switchLock;

        Zone5Audio.Play(Sfx.PhaseShift);

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        FxBurst.Spawn(origin, WeaponModeInfo.ColorOf(mode), 10, 12f, 0.3f, 0.35f);

        if (ModeChanged != null) ModeChanged(mode);
    }

    private WeaponConfig FindConfig(WeaponMode mode)
    {
        if (weapons == null) return null;

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].mode == mode) return weapons[i];
        }
        return null;
    }

    private void Fire()
    {
        WeaponConfig config = FindConfig(Current);
        if (config == null || config.projectile == null || firePoint == null) return;

        nextFireTime = Time.time + config.cooldown;

        bool facingRight = transform.localScale.x > 0f;
        float radians = config.launchAngle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians) * (facingRight ? 1f : -1f), Mathf.Sin(radians));

        WeaponProjectile shot = Instantiate(config.projectile, firePoint.position, Quaternion.identity);
        shot.Launch(direction);

        if (muzzleFlashPrefab != null)
        {
            Quaternion rotation = facingRight ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            GameObject flash = Instantiate(muzzleFlashPrefab, firePoint.position, rotation, firePoint);

            // Warna muzzle flash mengikuti mode senjata
            SpriteRenderer[] renderers = flash.GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = WeaponModeInfo.ColorOf(Current);
            }
        }

        Zone5Audio.Play(config.shotSfx);
    }
}
