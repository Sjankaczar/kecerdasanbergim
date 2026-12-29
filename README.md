# Monster Conqueror

**Monster Conqueror** adalah proyek game 3D third-person action RPG yang dikembangkan dengan Unity. Pemain menjelajahi wilayah monster, bertarung untuk memperoleh EXP, meningkatkan karakter, lalu menaklukkan pemimpin wilayah dan merekrutnya sebagai companion.

Dunia permainan mencakup tiga kelompok monster: Goblin, Love Bomb, dan Fungi. Proyek ini mengeksplorasi generasi lingkungan prosedural, AI musuh, pertarungan, serta companion yang dapat membantu pemain.

## Fitur utama

- Eksplorasi dunia 3D dengan beberapa biome dan area musuh.
- Pertarungan real-time, progres EXP, dan leveling karakter.
- Musuh dengan perilaku AI berbasis state machine.
- Boss wilayah yang dapat direkrut sebagai companion.
- Perintah companion dan eksperimen kebijakan Q-Learning.
- Elemen procedural generation untuk medan dan objek lingkungan.
- Antarmuka permainan seperti menu, HUD, peta, dan panel companion.

> Fitur yang tersedia dapat berbeda antar scene dan tahap pengembangan. Buka proyek di Unity untuk melihat implementasi terkini.

## Persyaratan

- **Unity Editor 6000.6.0f1** (Unity 6), sesuai `ProjectSettings/ProjectVersion.txt`.
- Windows atau platform lain yang didukung Unity.
- Git untuk mengambil dan memperbarui repository.

Package yang digunakan dideklarasikan di `GameCerdas_TugasUAS_MonsterConqueror/Packages/manifest.json`. Unity Package Manager akan memulihkan package saat proyek dibuka.

## Menjalankan proyek

1. Clone repository:

   ```bash
   git clone <URL_REPOSITORY>
   cd <NAMA_FOLDER_REPOSITORY>
   ```

2. Buka **Unity Hub** dan pilih **Add / Open project**.
3. Pilih folder `GameCerdas_TugasUAS_MonsterConqueror` (folder yang berisi `Assets`, `Packages`, dan `ProjectSettings`).
4. Gunakan versi Unity **6000.6.0f1**. Tunggu proses import aset dan resolusi package selesai.
5. Buka scene yang ingin dijalankan dari panel **Project** di bawah `Assets`, lalu tekan **Play**.

Scene awal dapat berbeda sesuai konfigurasi proyek. Jika Unity menampilkan dialog upgrade versi atau package, tinjau perubahan sebelum menyimpan proyek.

## Kontrol

Kontrol dapat berbeda tergantung scene dan konfigurasi Input System. Rancangan kontrol yang tercantum di dokumen desain:

| Input | Aksi |
|---|---|
| WASD | Bergerak |
| Mouse | Mengatur kamera |
| Klik kiri | Serangan dasar |
| Klik kanan | Serangan berat |
| Space | Dodge |
| Shift | Sprint |
| E | Interaksi |
| Q | Membuka perintah companion |
| Esc | Pause |

## Struktur repository

```text
.
├── GameCerdas_TugasUAS_MonsterConqueror/   # Proyek Unity
│   ├── Assets/                              # Script, scene, prefab, material, dan aset
│   ├── Docs/                                # Dokumentasi teknis dan catatan pengembangan
│   ├── Packages/                            # Manifest package Unity
│   ├── ProjectSettings/                     # Konfigurasi proyek Unity
│   └── Tools/                               # Tool pendukung proyek
├── KETENTUAN_TUGAS_AKHIR.md                 # Ketentuan dan checklist tugas akhir
├── Monster_Conqueror_GDD.md                 # Game Design Document
└── README.md
```

## Dokumentasi

- [Game Design Document](Monster_Conqueror_GDD.md) — konsep, gameplay, sistem, dan rancangan kontrol.
- `GameCerdas_TugasUAS_MonsterConqueror/Docs/` — dokumentasi implementasi, biome, UI, rigging, serta eksperimen AI.

## Teknologi

- Unity 6 (6000.6.0f1)
- Universal Render Pipeline (URP)
- Input System
- AI Navigation
- C#
