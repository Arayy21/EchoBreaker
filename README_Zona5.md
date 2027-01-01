# Echo Breaker – Perbaikan Zona 5 (disesuaikan dengan Zone 3)

Paket ini **tinggal di-copy-paste ke folder `EchoBreaker_new_zone_5`** (struktur folder sama, timpa file yang ada).

## Hasil pemeriksaan proyek Anda (3 masalah nyata)
1. **Proyek tidak bisa dikompilasi / Play.** Ada dua class bernama `ParallaxBackground`: milik tim (`Assets/Scripts/ParallaxBackground.cs`) dan milik paket Zona 5 saya (`Assets/Scripts/Zone5/`). Perbaikan: class saya diganti nama menjadi `Zone5Parallax`; file lama dikosongkan (boleh dihapus).
2. **Paket Zona 5 saya sebelumnya menimpa `Bullet.cs`, `PlayerMovement.cs`, dan `PlayerHealth.cs` dengan versi lama.** Akibatnya Zone 3 dan Zone 1 bisa rusak: peluru tidak lagi mengenai `GuardianAI`/`WraithAI`, multi-jump hilang, panel Game Over serta efek hurt flash hilang. Itu kesalahan saya. File-file itu kini dikembalikan ke **versi terbaru tim (commit terakhir di git)** dan Zona 5 hanya **menambah** beberapa baris (0 baris dihapus).
3. **Builder Zona 5 belum cocok dengan Zone1 yang baru.** Zone1 sekarang punya FinishGate, koin, musik BGM_Player, RightWall, dan Ground bergaya *tiled*; builder lama akan membawa semuanya ke Zona 5 (pemain tertahan RightWall, FinishGate membekukan game, musik dobel, tanah tidak pas).

## Cara pasang
1. Tutup Unity. Salin folder `Assets/` dan `README_Zona5.md` dari zip ini ke folder proyek (timpa).
2. Buka Unity, tunggu kompilasi selesai (seharusnya tanpa error merah).
3. Menu **Echo Breaker → Build Zone 5 Scene**, pilih *Timpa* bila ditanya.
4. Buka `Assets/MainScenes/Zone5.unity` dan Play.
- Opsional: hapus `Assets/Scripts/Zone5/ParallaxBackground.cs` (kini hanya berisi komentar).

## File yang berubah
| File | Perubahan |
|------|-----------|
| `Scripts/Bullet.cs` | versi tim + 8 baris: mengenali `IDamageable` (bagian bos). Jalur Guardian/Wraith/EnemyHealth tidak disentuh |
| `Scripts/PlayerMovement.cs` | versi tim + `MovementLocked` (dipakai Dodge) |
| `Scripts/PlayerHealth.cs` | versi tim (hurt flash, gameOverPanel, RetryLevel, GoToMainMenu utuh) + event `OnHealthChanged/OnDied/OnDamageAvoided`, `SetMaxHealth`, `Heal`, i-frame |
| `Scripts/FinishGate.cs` | versi tim + `GoToNextZone()` dan opsi lanjut otomatis ke zona berikutnya. Perilaku Zone 1 sama |
| `Scripts/Zone5/*` | disesuaikan (lihat bawah); baru: `ZoneRoute`, `TeamEnemyHook`, `IEncounterEnemy`, `Zone5Parallax`, `Zone5CameraZoom` |
| `Editor/Zone5SceneBuilder.cs` | ditulis ulang |

## Cara kerja Zone 3 yang kini diikuti Zona 5
| Hal | Zone 3 | Zona 5 sekarang |
|-----|--------|-----------------|
| Musuh | `GuardianAI`, `WraithAI`, Kendaraan (`EnemyVehicleAI`) | **musuh yang sama** (builder menyalinnya dari Zone3.unity menjadi prefab `Zone5_Guardian/Wraith/Vehicle`; skrip AI tidak diubah) |
| Kelemahan | Guardian lemah Pierce, Wraith lemah Arc (string mode di `Bullet`) | sama; peluru Zona 5 mengirim `"Pulse"/"Pierce"/"Arc"` ke `TakeDamage(float, string)` dan skala damage sama dengan `Bullet.cs` (Guardian ×15, Wraith ×1) |
| Pemain | speed, lompat, multi-jump, HP dari scene Zone 3 | builder **menyalin nilainya dari Kaeleen Zone 3** |
| Kamera | ortho size 6,58 | sama; hanya arena bos menjauh (kamera zoom) |
| Tag | musuh bertag `Enemy` | prefab musuh Zona 5 juga `Enemy` |
| Tanah | sprite ground tim | sprite ground Zone 1 (tiled) diperpanjang |
| HP | persen dari HP maks pemain | tidak ditimpa (`playerMaxHealth = 0` = pakai HP scene) |

Tambahan Zona 5 pada musuh tim lewat komponen `TeamEnemyHook`: penanda wajik kelemahan, hadiah Echo Fragments, suara/efek mati, dan sasaran peluru Arc.

## Ciri khas Zona 5 (zona terakhir)
- **Bos akhir ORACLE ENFORCER**: truk Kendaraan Zone 3 versi raksasa; 3 fase, inti terbuka berkala (damage ×2), kelemahan berganti tiap fase (Pulse → Pierce → Arc), memanggil Kendaraan kecil di fase 3.
- Kamera **menjauh** saat arena bos dimulai.
- 3 pertempuran (Guardian/Wraith/Kendaraan), 3 laser lantai, 3 checkpoint, HUD, Phase Shift, Dodge, musik zona + musik bos.
- **Alur zona**: `ZoneRoute` mengurutkan Zone1 → Zone3 → Zone5 (zona yang tidak ada di Build Settings dilewati). Builder otomatis mendaftarkan Zone1, Zone3, Zone5 ke Build Settings.
- Selesai bos: bila ada zona berikutnya muncul tombol **MISI BERIKUTNYA**; bila tidak (Zone5 sekarang), layar penutup **ECHO BREAKER TAMAT**.

## Kontrol Zona 5
Gerak A/D, lompat Space (multi-jump seperti Zone 3), tembak J/klik kiri, ganti senjata 1/2/3 atau Q/E atau roda mouse, **Dodge: Left Shift / L / klik kanan** (K dipindah karena `GuardianAI` memakai K untuk mematikan Guardian), R ulang saat Game Over.

## Menyambungkan Zone 3 → Zone 5 (belum saya ubah karena Zone 3 sudah teruji)
Zone 3 belum punya pintu keluar/HUD. Cara termudah: tambahkan objek dengan `SpriteRenderer` + `BoxCollider2D` (Is Trigger) + `FinishGate` di ujung peta, matikan *Require All Enemies Defeated*. Tanpa panel Stage Clear, `FinishGate` kini langsung memuat zona berikutnya sesuai `ZoneRoute` (Zone5).

## Temuan lain untuk tim (tidak saya ubah)
- `GuardianAI` punya tombol debug **K** (membunuh Guardian) dan **H**; sebaiknya dibungkus `#if UNITY_EDITOR` sebelum rilis.
- Di Zone 3, `WraithAI.projectilePrefab` menunjuk objek di scene (bukan aset prefab) dan Kendaraan memakai prefab `MuzzleFlash` sebagai peluru, sehingga tidak melukai pemain. Pada salinan prefab Zona 5, Wraith diarahkan ke `WraithProjectile.prefab` dan Kendaraan ke `EnemyBullet.prefab`.
- `PierceBullet.cs` masih kosong; tag `PierceBullet`/`ArcBullet` belum dipakai peluru mana pun. Peluru Zona 5 sengaja **tidak** diberi tag itu karena `GuardianAI/WraithAI` akan menghitungnya lagi (damage ganda).
- Zone 3 sebelumnya tidak ada di Build Settings.

## Catatan jujur
- Belum dijalankan di Unity Editor. Yang sudah diperiksa: seluruh skrip proyek Anda + patch ini dikompilasi bersama (skrip tim yang berat API diganti stub bertanda tangan sama) tanpa bentrok nama; logika `ZoneRoute`, animator, dan rumus damage diuji di luar Unity. Bila builder menampilkan error/peringatan, kirim teksnya.
- Builder membuka Zone3.unity sementara (tanpa menyimpannya) untuk mengambil musuh dan pengaturan; Zone3.unity tidak diubah.
- Kendaraan tetap memakai kombinasi `EnemyAI` + `EnemyVehicleAI` persis seperti di Zone 3.
