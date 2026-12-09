# Brine Brute

## Setup

- Prefab `Enemy_Brute` dipanggil oleh alur memancing MC di `NextArea > Cave Pond > canFishLeft > EnemySpawnPointLeft`.
- Landing berjarak `(+1.50, -0.45)` unit dunia dari marker. X mengikuti perpindahan sekitar 150 piksel pada 100 PPU. Y mengikuti permukaan lantai yang terukur di lokasi landing. Spawn berjalan selama 0,8 detik dengan root diam.
- Hit yang masuk memicu flash tanpa animasi Hurt atau stagger. Pada 0 HP, Brute menghapus GameObject seperti musuh sebelumnya. `SpawnHitbox` memiliki damage awal 0.
- Ukuran, offset, dan damage masing-masing hitbox bisa diatur pada komponennya. Pilih child hitbox dan aktifkan Gizmos di Scene view untuk melihat jangkauannya.

## Frame animasi

| Sheet | Frame |
| --- | ---: |
| `Enemy3-Brute-Spawn` | 14 |
| `Enemy3-Brute-Idle` | 6 |
| `Enemy3-Brute-Walk` | 8 |
| `Enemy3-Brute-Punch` | 8 |
| `Enemy3-Brute-Guard-raise` | 3 |
| `Enemy3-Brute-Guard-Hold` | 2 |
| `Enemy3-Brute-Guard-block` | 1 |
| `Enemy3-Brute-Guard-Lower` | 3 |
| `Enemy3-Brute-Counter` | 9 |

| Klip | Indeks frame, mulai dari 0 | Event |
| --- | ---: | --- |
| Punch | 3 | Aktifkan `PunchHitbox` saat capit mencapai ekstensi penuh. |
| Punch | 5 | Matikan hitbox saat capit mulai ditarik. |
| Counter | 3 | Aktifkan `CounterHitbox` saat capit mencapai ekstensi penuh. |
| Counter | 6 | Matikan hitbox saat capit mulai ditarik. |

## Checklist Play mode

1. Masuk ke `NextArea` dari `SampleScene`. Di trigger `canFishLeft`, hadapkan MC ke kanan dan tekan **F**. Periksa bahwa Brute hanya dipanggil dari marker tersebut, root diam sampai Spawn berakhir, dan hook tidak mengurangi HP selama Spawn.
2. Saat Spawn berakhir, cek kaki Brute berada di lantai dan tidak meloncat saat berganti klip. Periksa juga transisi Idle, Walk, Punch, Guard, dan Counter.
3. Ajak Brute mengejar MC ke kiri dan kanan. Periksa sprite dan collider terbalik bersama, serta Brute berhenti pada jarak pukul, di tepi platform, dan di depan tembok.
4. Berdiri dalam jangkauan capit. Periksa Punch dan Counter masing-masing mengurangi tepat **1 HP sekali per aktivasi**. Ulangi dengan MC di luar jangkauan. Periksa tidak ada damage pada windup, recovery, atau Guard saat hitbox nonaktif.
5. Pukul Brute dengan hook dua kali dalam 2 detik dengan jeda melewati invulnerability 0,3 detik. Periksa setiap hit mengurangi 1 HP dan memicu flash. Jika Punch sedang berjalan, Guard-raise menunggu sampai Punch selesai.
6. Pukul saat Raise. Periksa damage masuk dengan flash tanpa stagger. Pukul pertama kali saat Hold. Periksa HP tetap, Guard-block hanya terpicu sekali, Counter langsung menyusul, dan Brute bisa dilukai pada recovery.
7. Ulangi Guard tanpa memukul saat Hold. Periksa Hold berlangsung 2,0 detik lalu masuk Guard-lower. Pukul saat Lower dan pastikan damage masuk tanpa interupsi.
8. Habiskan 15 HP melalui hit yang diterima. Periksa Brute hancur saat HP mencapai 0 dan semua trigger serangan mati. Coba memancing di `SampleScene` untuk memastikan Enemy1 dan Spitter tetap muncul dari marker mereka.

## Checklist hit flash dan knockback

- Pukul Enemy1, Spitter, dan Brute saat bergerak atau menyerang. Periksa semua bagian sprite berkedip putih selama 0,1 detik, lalu kembali normal. Animasi, AI, dan event serangan terus berjalan.
- Coba hook yang sama di lantai rata. Force awal hook 3, durasi 0,16 detik, dan upward force 0,6 bila vertical knockback diaktifkan. Enemy1 memakai multiplier 1 dan resistance 0. Spitter memakai multiplier 1 dan resistance 0,5. Brute memakai multiplier 0,3 dan resistance 0. Ketiganya memakai max speed 6 dan vertical knockback mati secara default.
- Ubah multiplier ke 0 dan ubah aturan state di Inspector. Brute menerima push saat Idle, Chase, atau Recovery secara default. Hit yang masuk saat Punch tetap memicu flash, tetapi tidak mendorong. Saat Guard-hold, hit tertahan tanpa flash damage atau push.
- Pukul menuju tembok atau tepi. Periksa musuh tetap di sisi aman dan melanjutkan gerakan normal saat push berakhir. Periksa hit mematikan tidak memicu push dan tidak ada pesan Animator terkait Hurt pada musuh.
