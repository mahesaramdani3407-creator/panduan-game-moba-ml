# Panduan Langkah demi Langkah Membuat Game MOBA Seperti Mobile Legends

Panduan teknis lengkap berbahasa Indonesia untuk merancang, membangun, mengoptimalkan, dan merilis game **MOBA 5v5** (*Multiplayer Online Battle Arena*) mobile seperti **Mobile Legends: Bang Bang** — mulai dari ide hingga rilis di Google Play Store & App Store.

> **Versi web interaktif** (lengkap dengan checklist progres & kalkulator damage/armor): lihat file `index.html` atau buka GitHub Pages setelah diaktifkan.

---

## Ringkasan Peta Jalan (Roadmap)

| Tahap | Fokus Utama | Estimasi (Tim 5–8 org) | Output Utama |
| :--- | :--- | :--- | :--- |
| 1 | Konsep & Game Design Document (GDD) | 2–4 minggu | Dokumen aturan map, hero, ekonomi, & core loop |
| 2 | Pemilihan Engine & Arsitektur Teknis | 1–2 minggu | Project setup Unity/Godot + arsitektur server |
| 3 | Prototipe Core Gameplay (Offline 1v1) | 4–8 minggu | Joystick, 1 map, 2 hero, minion, tower, HP/damage |
| 4 | Multiplayer Authoritative Server | 6–10 minggu | Sinkronisasi 5v5 real-time, prediction, anti-cheat |
| 5 | Aset 3D, Animasi, VFX & Audio | 8–16 minggu | Model hero low-poly, rig, skill VFX, SFX/BGM |
| 6 | UI/UX Mobile & Sistem Metagame | 6–10 minggu | HUD, minimap, shop, lobby, matchmaking, ranked |
| 7 | Optimasi Performa & Jaringan Mobile | 3–6 minggu | Stabil 60 FPS di HP menengah, hemat kuota/baterai |
| 8 | QA, Playtest, Soft Launch & Rilis | 4–8 minggu | Balancing patch, load test server, rilis publik |

---

## Tahap 1 — Konsep & Game Design Document (GDD)

Sebelum menulis kode, kunci fondasi desain agar scope tidak melebar (*feature creep*):

1. **Core Loop (15–20 menit per pertandingan)**
   - Pilih hero → Farming minion/jungle (gold & EXP) → Beli item → Teamfight & rebut objektif (Turret, Lord/Boss) → Hancurkan Base/Nexus musuh.
2. **Desain Peta 3 Lane**
   - Top/EXP Lane, Mid Lane, Bottom/Gold Lane, dan area Jungle dengan buff (merah/biru) serta monster objektif besar.
   - Bentuk **simetris diagonal** agar kedua tim punya keunggulan & jarak yang adil.
3. **Role Hero (Mulai dari 5–6 Hero dulu untuk MVP!)**
   - Tank, Fighter, Assassin, Mage, Marksman, Support.
   - Setiap hero minimal memiliki: **1 Passive + 2 Skill Aktif + 1 Ultimate + Basic Attack**.
4. **Ekonomi & Progres In-Game**
   - Gold dari *last-hit* minion, turret, monster jungle, kill, dan assist.
   - Level 1–15 dari EXP di sekitar minion/monster yang mati.
   - Sistem **Item** (Attack, Defense, Magic, Movement, Jungle, Roam) dengan resep komponen (*build path*).
5. **Target Audiens & Spesifikasi Minimum**
   - Misal: Android RAM 3–4 GB, ukuran instalasi awal < 150 MB (aset tambahan diunduh via CDN/Addressables).

---

## Tahap 2 — Pemilihan Engine & Tech Stack

### Game Engine (Client Mobile)
- **Unity (C#)** — *Paling direkomendasikan* untuk MOBA mobile (Mobile Legends sendiri dibangun dengan Unity!). Ekosistem aset, optimasi mobile, URP (*Universal Render Pipeline*), dan library jaringan sangat matang.
- **Unreal Engine 5 (C++)** — Grafis kelas atas, tetapi ukuran build dan beban HP kelas menengah lebih berat.
- **Godot 4 (GDScript / C#)** — Ringan, gratis/open-source, cocok untuk belajar & membuat prototipe 2D/3D skala kecil.

### Jaringan Multiplayer (Real-Time)
- **Mirror / FishNet / Photon Fusion** (di atas UDP/ENet/KCP) untuk game aksi real-time *tick-based*.
- **Nakama / Agones (Kubernetes)** untuk orkestrasi matchmaking & dedicated game server otomatis.
- **Backend Metagame** (Login, Inventory, Ranked, Leaderboard, Top-up): Go / Node.js / C# + **PostgreSQL** + **Redis**.

---

## Tahap 3 — Arsitektur Multiplayer & Anti-Cheat

Game kompetitif seperti ML **tidak boleh** mempercayai client (*Never Trust the Client*):

1. **Authoritative Dedicated Server**
   - Client hanya mengirim **input** (arah joystick, tombol skill ditekan + arah aim).
   - Server menghitung pergerakan, cooldown, tabrakan, damage, gold, dan HP, lalu mengirim *snapshot* posisi/status ke semua pemain pada **20–30 tick per detik** (33–50 ms per tick).
2. **Client-Side Prediction & Reconciliation**
   - Hero milik pemain langsung bergerak secara lokal saat joystick digeser agar tidak terasa *delay*.
   - Jika posisi dari server berbeda, client mengoreksi secara halus (*reconciliation*).
3. **Entity Interpolation**
   - Posisi musuh/sekutu dirender sedikit di belakang waktu (sekitar 80–100 ms) sambil diinterpolasi agar gerakan tetap mulus walau paket jaringan sempat terlambat.
4. **Anti-Cheat Dasar**
   - Semua validasi **cooldown, mana, jangkauan skill, gold, dan damage** wajib dilakukan di server.
   - Jangan kirim posisi musuh yang sedang berada di **Fog of War / semak (bush)** ke client musuh untuk mencegah *map hack*!

---

## Tahap 4 — Prototipe Gameplay Inti (MVP)

Bangun **1v1 lokal dulu** di 1 lane lurus sebelum mencoba 5v5 online!

1. **Kontrol Mobile**: Virtual joystick kiri (gerak 360°) + tombol basic attack & skill kanan (tap cepat / tahan-geser untuk *aim skillshot*).
2. **Kamera Isometrik/Top-Down**: Mengikuti hero dengan *smooth damping*, sudut sekitar 50°–60°, plus fitur *pan kamera* via minimap.
3. **Minion Wave Spawner**: Tiap 30 detik keluarkan 3 minion (Melee, Ranged, Siege) per lane, berjalan mengikuti waypoint menggunakan **NavMesh** atau *flow field*.
4. **Prioritas Target Turret (Sangat Penting!)**:
   1. Hero musuh yang **sedang menyerang hero sekutu** di dalam jangkauan turret.
   2. Minion / summon musuh terdekat.
   3. Hero musuh terdekat (jika tidak ada minion).
5. **Rumus Damage & Pertahanan Akurat (Mirip MLBB)**
   $$\text{Damage Akhir} = \text{Raw Damage} \times \frac{120}{120 + \text{Defense Efektif}}$$
   Di mana $\text{Defense Efektif} = \max\left(-60,\; (\text{Defense} - \text{Flat Pen}) \times (1 - \%\text{Pen})\right)$.
   *(Lihat implementasi lengkap C# di [`examples/CombatSystem.cs`](examples/CombatSystem.cs).)*

---

## Tahap 5 — Seni 3D, Animasi, VFX & Audio

- **3D Modeling (Blender)**: Buat hero *low-poly* (**3.000–8.000 triangles** untuk mobile), gunakan *unlit/toon/stylized shader* agar ringan dan warna tetap menonjol di layar kecil.
- **Animasi Dasar per Hero**: `Idle`, `Run`, `Attack_01/02`, `Skill_01`, `Skill_02`, `Ultimate`, `Stun/CC`, `Death`.
- **Texture Atlas**: Gabungkan tekstur environment/minion ke 1–2 atlas besar untuk menekan *draw calls*.
- **VFX & Audio**: Indikator area skill (lingkaran/panah/kerucut) wajib jelas & terbaca dalam 0,2 detik! Gunakan SFX tajam untuk *hit*, *gold coin*, *turret warning*, dan *announcer* ("First Blood", "Victory").

---

## Tahap 6 — UI/UX Mobile & Sistem Metagame

- **HUD Pertandingan**: Joystick, skill wheel + cooldown angka, HP/Mana bar di atas kepala, Minimap interaktif dengan *ping* ("Serang", "Mundur", "Hati-hati"), Scoreboard K/D/A + Gold.
- **Shop Cepat**: Tombol *Quick Buy* di pojok layar agar pemain bisa membeli item tanpa berhenti berjalan.
- **Sistem Luar Pertandingan**: Akun (Google/Apple/Guest), Matchmaking berdasarkan **MMR/ELO**, Draft Pick (ban/pick), Profil & History Pertandingan, Sistem Guild/Squad, & Chat/Quick Chat.

---

## Tahap 7 — Optimasi Performa Mobile

Target ideal: **stabil 60 FPS di HP kelas menengah, ping < 50 ms**.

- **Object Pooling**: Gunakan ulang objek minion, peluru, angka damage (*floating text*), dan partikel VFX — hindari `Instantiate()`/`Destroy()` saat *teamfight*!
- **Kompresi Paket Jaringan**: Kirim posisi sebagai *quantized integer / short* (bukan float penuh 32-bit) dan hanya kirim data yang berubah (*delta compression*).
- **Budget Draw Call**: Target **< 100–150 draw calls** per frame melalui *static batching*, *GPU instancing*, dan *LOD*.
- **Addressables / Asset Bundle**: Unduh skin, suara hero, dan event secara terpisah agar ukuran awal aplikasi tetap kecil.

---

## Tahap 8 — Pengujian, Balance & Rilis

1. **Balance Testing**: Catat *win rate*, *pick rate*, dan *ban rate* setiap hero. Target win rate sehat: **48%–52%**.
2. **Load Testing Server**: Simulasikan ratusan room 5v5 bersamaan menggunakan *bot client* untuk memastikan CPU, RAM, dan bandwidth server aman.
3. **Closed Beta / Soft Launch**: Uji di 1 region dulu (misalnya Indonesia/SEA) untuk memantau crash rate (Crashlytics/Sentry), retensi Hari ke-1/7/30, dan latensi ISP lokal.
4. **Rilis & Live Ops**: Siapkan kebijakan privasi, rating usia, anti-toxic/report system, patch balance rutin 2–4 mingguan, dan musim ranked (Season).

---

## Estimasi Waktu & Tim Realistis

- **Solo Developer (Belajar/Hobi)**: Prototipe 1v1 offline (**2–4 bulan**), 3v3/5v5 sederhana memakai aset store (**12–18 bulan**).
- **Tim Indie (5–8 orang)**: Versi alpha/beta siap uji publik (**9–15 bulan**).
- **Studio Profesional (30–100+ orang)**: MOBA skala produksi penuh setara Mobile Legends (**2–3+ tahun** + biaya server, QA, marketing, & live ops berkelanjutan).

## Kesalahan Umum Pemula yang Wajib Dihindari
1. Langsung membuat 50 hero dan fitur skin/ranked sebelum **1v1 di 1 lane terasa seru**.
2. Menghitung damage & posisi di *client* (rawan cheat/desync).
3. Memakai model *high-poly* (50.000+ triangle) dan shader berat sehingga HP panas & FPS turun.
4. Tidak memakai *object pooling* sehingga *lag* setiap kali ada *teamfight* besar.
5. Menaruh logika VFX/animasi campur aduk dengan logika *simulation tick* server.

---

## Contoh Kode Starter (Unity C#)
Lihat [`examples/CombatSystem.cs`](examples/CombatSystem.cs) untuk contoh bersih:
- Perhitungan **damage mitigation** akurat (Physical/Magic Armor + Flat & Percent Penetration).
- Logika **prioritas target Turret**.
- **Minion Wave Spawner** dasar.

## Struktur Folder Proyek Unity yang Disarankan
```text
Assets/
├── _Project/
│   ├── Art/ (Heroes, Map, Minions, Materials, Textures)
│   ├── Audio/ (SFX, BGM, Announcer)
│   ├── Data/ (ScriptableObjects: Heroes, Skills, Items)
│   ├── Prefabs/ (Heroes, Minions, Projectiles, Turrets, VFX)
│   ├── Scenes/ (Boot, Lobby, Arena_3v3, Arena_5v5)
│   ├── Scripts/
│   │   ├── Core/ (GameManager, TickLoop, ObjectPool)
│   │   ├── Combat/ (CombatSystem, SkillBase, BuffSystem)
│   │   ├── AI/ (MinionAI, TurretAI, JungleMonsterAI)
│   │   ├── Network/ (ServerAuth, Prediction, Interpolation)
│   │   └── UI/ (Joystick, SkillWheel, Minimap, ShopUI)
│   └── UI/ (Sprites, Fonts, HUD Prefabs)
```
