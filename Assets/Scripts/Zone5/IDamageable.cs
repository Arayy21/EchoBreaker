// Antarmuka umum untuk semua objek yang bisa ditembak pemain.
// Bullet.cs memanggil TakeDamage() lewat antarmuka ini.
public interface IDamageable
{
    void TakeDamage(int damage);
}
