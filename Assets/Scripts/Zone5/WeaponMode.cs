using UnityEngine;

// Tiga mode senjata (Phase Shift) sesuai GDD.
//  Pulse  : tembak cepat, melawan Scout
//  Pierce : lambat tapi menembus musuh & lapisan armor, melawan Guardian
//  Arc    : tembakan melengkung yang mengejar musuh, melawan Wraith (jarak jauh)
public enum WeaponMode
{
    Pulse = 0,
    Pierce = 1,
    Arc = 2
}

public static class WeaponModeInfo
{
    // GDD: damage dengan weakness multiplier 1.5x
    public const float WeaknessMultiplier = 1.5f;

    public static readonly Color WeakColor = new Color(1f, 0.57f, 0.30f, 1f);

    public static Color ColorOf(WeaponMode mode)
    {
        switch (mode)
        {
            case WeaponMode.Pierce: return new Color(1f, 0.57f, 0.30f, 1f);     // oranye
            case WeaponMode.Arc: return new Color(0.69f, 0.49f, 1f, 1f);         // ungu
            default: return new Color(0.17f, 0.85f, 0.76f, 1f);                  // teal
        }
    }

    public static string NameOf(WeaponMode mode)
    {
        switch (mode)
        {
            case WeaponMode.Pierce: return "PIERCE";
            case WeaponMode.Arc: return "ARC";
            default: return "PULSE";
        }
    }

    // Damage ke musuh biasa:
    //  - armor dikurangi oleh armor penetration (Pierce menembus sebagian armor)
    //  - kelemahan menambah damage x1.5
    public static float ComputeEnemyDamage(float damage, float armor, float armorPenetration, bool weak)
    {
        float effectiveArmor = Mathf.Clamp01(armor) * (1f - Mathf.Clamp01(armorPenetration));
        float dealt = damage * (1f - effectiveArmor);
        if (weak) dealt *= WeaknessMultiplier;
        return dealt;
    }

    // Faktor damage bagian bos yang berlapis armor: penetrasi menaikkan faktor mendekati 1
    public static float PenetrateFactor(float baseFactor, float armorPenetration)
    {
        return baseFactor + (1f - baseFactor) * Mathf.Clamp01(armorPenetration);
    }
}

// Data satu tembakan yang mengenai target
public struct WeaponHit
{
    public float damage;
    public WeaponMode mode;
    [Range(0f, 1f)] public float armorPenetration;
    public Vector3 point;
    // true = tembakan lama (tanpa mode): tidak memicu kelemahan
    public bool neutral;
}

// Target yang memahami jenis senjata (musuh Zona 5, bagian bos).
// Mengembalikan true jika tembakan harus berhenti di target ini (diserap) walau mode Pierce.
public interface IWeaponDamageable
{
    bool TakeWeaponDamage(WeaponHit hit);
}

// Target yang bisa dikejar peluru Arc
public interface IAimTarget
{
    Vector3 AimPoint { get; }
    bool IsAlive { get; }
}
