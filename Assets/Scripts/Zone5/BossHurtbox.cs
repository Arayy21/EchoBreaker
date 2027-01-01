using UnityEngine;

// Dipasang pada collider bagian tubuh bos. Meneruskan damage ke Zone5Boss.
// isCore = true untuk titik kelemahan (inti Oracle di bagian depan truk).
public class BossHurtbox : MonoBehaviour, IDamageable, IWeaponDamageable
{
    public Zone5Boss boss;
    public bool isCore;

    private Vector3 Center()
    {
        Collider2D c = GetComponent<Collider2D>();
        return c != null ? c.bounds.center : transform.position;
    }

    // Tembakan lama (Bullet.cs): damage netral
    public void TakeDamage(int damage)
    {
        if (boss == null) return;

        WeaponHit hit = new WeaponHit();
        hit.damage = damage;
        hit.mode = WeaponMode.Pulse;
        hit.neutral = true;
        hit.point = Center();
        boss.ReceiveHit(hit, isCore, hit.point);
    }

    // Tembakan mode senjata. Bos menyerap peluru (Pierce tidak menembus badan truk).
    public bool TakeWeaponDamage(WeaponHit hit)
    {
        if (boss != null) boss.ReceiveHit(hit, isCore, Center());
        return true;
    }
}
