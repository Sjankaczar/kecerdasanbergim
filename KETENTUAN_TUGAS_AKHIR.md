# Ketentuan Tugas Akhir — Aplikasi 3D Interaktif Berbasis Unity

**Sumber:** tiga slide ketentuan tugas yang dilampirkan  
**Tanggal penyusunan:** 28 Desember 2026  
**Proyek terkait:** Monster Conqueror (Unity 3D)

---

## 1. Gambaran Tugas

Membuat aplikasi berbasis **Unity 3D** yang menampilkan objek dan lingkungan 3D yang dapat diinteraksikan oleh pengguna.

## 2. Tema

Tema berikut merupakan **contoh**, sehingga proyek dapat menggunakan tema lain selama memenuhi fitur minimal dan luaran yang diminta.

| No | Contoh tema |
|---:|---|
| 1 | Virtual museum |
| 2 | Simulasi pembelajaran |
| 3 | Virtual tour kampus |
| 4 | Game edukasi sederhana |
| 5 | Simulasi mesin atau peralatan |
| 6 | Visualisasi bangunan atau interior |

## 3. Fitur Minimal

Aplikasi wajib memiliki seluruh fitur berikut.

| No | Fitur minimal | Kriteria yang perlu dibuktikan | Cek |
|---:|---|---|:---:|
| 1 | Memiliki minimal **3 objek 3D hasil pemodelan sendiri** | Minimal tiga objek 3D dibuat sendiri, dapat dikenali di aplikasi, dan memiliki file sumber pemodelan (misalnya `.blend`). | [ ] |
| 2 | Menggunakan **material dan tekstur** | Objek/lingkungan menggunakan material dan tekstur yang tampil saat aplikasi dijalankan. | [x] |
| 3 | Memiliki **animasi objek atau karakter** | Terdapat animasi objek atau karakter yang berjalan di aplikasi. | [x] |
| 4 | Memiliki **kontrol navigasi pengguna** | Pengguna dapat menggerakkan karakter/kamera untuk menjelajahi atau berinteraksi dengan lingkungan 3D. | [x] |
| 5 | Memiliki **antarmuka sederhana** | Terdapat menu, tombol, dan informasi yang dapat digunakan pengguna. | [x] |

## 4. Luaran yang Dikumpulkan

> Pada slide asli terdapat dua item bernomor "3" (PPT Akhir dan Produk Akhir). Penomoran di bawah ini dirapikan menjadi 1–4.

| No | Luaran | Isi | Cek |
|---:|---|---|:---:|
| 1 | **File proyek** | • File Blender (`.blend`)<br>• GitHub dari proyek Unity | [ ] |
| 2 | **Video demonstrasi** | Video yang menunjukkan aplikasi/proyek berjalan | [ ] |
| 3 | **PPT Akhir** | Presentasi berisi ketujuh bagian pada rincian di bawah | [ ] |
| 4 | **Produk akhir** | Pilih salah satu:<br>• Video animasi (`.mp4`), atau<br>• File executable aplikasi (`.exe`, `.apk`, atau WebGL build) | [ ] |

### 4.1 Isi wajib PPT Akhir

1. Deskripsi proyek
2. Proses pembuatan model 3D
3. Proses pembuatan animasi
4. Hasil dan pembahasan
5. Kendala yang dihadapi
6. Kesimpulan
7. Daftar pustaka

### 4.2 Catatan pembedaan luaran

- **Video demonstrasi** (luaran 2) dan **video animasi** (salah satu opsi produk akhir) adalah dua hal yang berbeda.
- Produk akhir cukup memilih **salah satu**: video animasi `.mp4` **atau** file executable aplikasi.
- File executable dapat berupa `.exe`, `.apk`, atau **WebGL build**.

## 5. Presentasi Akhir

- **Durasi presentasi: 10–15 menit.**
- Materi presentasi selaras dengan isi PPT Akhir dan dapat dilengkapi demonstrasi aplikasi.

### Usulan alokasi waktu (10–15 menit)

Alokasi berikut hanya saran agar presentasi selesai tepat waktu.

| Bagian | Perkiraan waktu |
|---|---:|
| Pembukaan dan deskripsi proyek | 1–2 menit |
| Proses pembuatan model 3D | 2–3 menit |
| Proses pembuatan animasi | 2–3 menit |
| Demonstrasi aplikasi | 3–4 menit |
| Hasil dan pembahasan, kendala, kesimpulan, daftar pustaka | 2–3 menit |
| **Total** | **10–15 menit** |

## 6. Bonus Penilaian (+10%)

Nilai tambahan **+10%** dapat diberikan apabila proyek menerapkan **salah satu atau lebih** fitur berikut.

| No | Fitur bonus | Cek |
|---:|---|:---:|
| 1 | Rigging karakter lengkap | [x] |
| 2 | Physics simulation | [ ] |
| 3 | Particle system | [x] |
| 4 | Virtual Reality (VR) | [ ] |
| 5 | Augmented Reality (AR) | [ ] |
| 6 | Artificial Intelligence sederhana pada aplikasi Unity | [x] |
| 7 | Procedural modeling atau procedural animation | [x] |

---

## 7. Pemetaan Fitur Minimal ke Proyek Monster Conqueror

Pemetaan ini disusun dari dokumentasi, kode, dan aset di repositori lokal (`FITUR_GAME.md`, `GameCerdas_TugasUAS_MonsterConqueror/Docs/`, struktur aset Unity), serta pemeriksaan file sumber Blender di folder `Downloads`. Status "terpenuhi" berarti fitur terindikasi tersedia di proyek dan tetap perlu diverifikasi saat presentasi.

| Fitur minimal | Status | Bukti/indikasi di proyek | Tindak lanjut |
|---|---|---|---|
| Minimal 3 objek 3D hasil pemodelan sendiri | **Perlu dilengkapi/diverifikasi** | Repositori berisi aset `.glb`, `.fbx`, `.obj`, serta objek prosedural (misalnya menara Love Bomb, arena Goblin, canyon, barang pickup). File `.blend` belum ada di dalam repositori, tetapi file sumber Blender ditemukan di folder `Downloads` (antara lain `goblinbossarmature.blend`, `Goblin Territory.blend`, serta `goblintent1.blend`–`goblintent3.blend`). | Salin file `.blend` yang relevan ke repositori, pastikan minimal 3 objek hasil pemodelan sendiri tampil di aplikasi Unity, dan tunjukkan objek tersebut saat presentasi. |
| Material dan tekstur | **Terpenuhi** | Material per biome, shader khusus (barrier hologram, angin padang rumput, blur UI), dan tekstur terrain prosedural 1024×1024. | Tunjukkan contoh material/tekstur saat presentasi. |
| Animasi objek atau karakter | **Terpenuhi** | Animasi musuh melalui `Animator`/`EnemyAnimatorDriver`, gerakan prosedural `LoveBombMonsterGait`, animasi pintu istana otomatis, dan animasi efek visual. | Siapkan contoh animasi yang paling jelas untuk demo. |
| Kontrol navigasi pengguna | **Terpenuhi** | Gerak `W/A/S/D` atau panah, sprint, lompat, kamera orbit/free-look, zoom, dodge, interaksi, dan peta. | Pastikan seluruh kontrol berfungsi pada build akhir. |
| Antarmuka sederhana | **Terpenuhi** | Main menu, pause menu, HUD (HP, stamina, EXP, material), minimap, panel upgrade, roster companion, notifikasi, dan prompt interaksi. | Tunjukkan menu, tombol, dan informasi pada video demonstrasi. |

## 8. Pemetaan Fitur Bonus ke Proyek Monster Conqueror

| Fitur bonus | Status | Bukti/indikasi di proyek | Catatan |
|---|---|---|---|
| Rigging karakter lengkap | **Terpenuhi** | **Blender:** `Downloads/goblinbossarmature.blend` berisi `Armature` dengan 22 bone Mixamo (`mixamorig:Hips` hingga `mixamorig:RightToeBase`) dan mesh `material` (10.185 vertex) dengan `Armature` modifier. Seluruh 10.185 vertex memiliki bobot pada 22 vertex group dan total bobotnya ternormalisasi; setiap bone memiliki vertex berbobot. Terdapat 4 action animasi di file tersebut.<br>**Unity:** `GoblinBoss.fbx` diimpor sebagai **Humanoid** dengan 22 human bone dan avatar; `GoblinBoss.prefab` memakai avatar tersebut serta controller `GoblinBoss_Walk` (state Idle, Moving, Attack). `GoblinSmall_Rigged.fbx` dan `GoblinMedium_Rigged.fbx` juga berformat Humanoid dan dipakai oleh prefab musuh. | **Kandidat klaim bonus.** Salin `goblinbossarmature.blend` ke repositori karena saat ini masih berada di folder `Downloads` (di luar repo). |
| Physics simulation | **Sebagian/perlu diverifikasi** | `CharacterController`, collider, raycast, dan NavMesh digunakan untuk gerak serta interaksi. | Belum ada bukti simulasi fisika lanjutan (misalnya ragdoll atau cloth) di dokumentasi fitur. |
| Particle system | **Ada di proyek** | Efek Love Bomb (petals, burst, charm wave, ground slam) dan spore VFX di area Fungi. | Kandidat klaim bonus. |
| Virtual Reality (VR) | **Tidak ditemukan** | Tidak ada bukti dukungan VR di dokumentasi proyek. | — |
| Augmented Reality (AR) | **Tidak ditemukan** | Tidak ada bukti dukungan AR di dokumentasi proyek. | — |
| AI sederhana pada Unity | **Ada di proyek** | FSM musuh (`ForestEnemyFSM`), persepsi musuh, state machine bos (`BossEncounter`), dan companion dengan kebijakan Q-Learning. | Kandidat klaim bonus. |
| Procedural modeling/animation | **Ada di proyek** | Dunia prosedural (heightmap, partisi wilayah, jalan A* + Chaikin, canyon, barrier), menara Love Bomb prosedural, dan animasi prosedural `LoveBombMonsterGait`. | Kandidat klaim bonus. |

## 9. Checklist Kesiapan Pengumpulan

### 9.1 File proyek

- [ ] Salin file `.blend` dari folder `Downloads` ke repositori, termasuk `goblinbossarmature.blend` (sumber rigging Goblin Boss) dan file objek/model lain yang relevan.
- [ ] File `.blend` di repositori memuat minimal 3 objek 3D hasil pemodelan sendiri yang tampil di aplikasi.
- [x] Proyek Unity lengkap tersedia di GitHub.
- [ ] Perubahan terbaru sudah di-commit dan di-push ke remote GitHub.
- [ ] Repositori tidak bergantung pada file di luar folder proyek (cek ulang saat clone ke folder baru).

### 9.2 Video demonstrasi

- [ ] Video demonstrasi direkam dan menunjukkan aplikasi berjalan.
- [ ] Video memperlihatkan fitur minimal: objek 3D, material/tekstur, animasi, kontrol navigasi, dan antarmuka.
- [ ] Video memperlihatkan fitur bonus yang ingin diklaim (jika ada).

### 9.3 PPT Akhir

- [ ] Deskripsi proyek
- [ ] Proses pembuatan model 3D
- [ ] Proses pembuatan animasi
- [ ] Hasil dan pembahasan
- [ ] Kendala yang dihadapi
- [ ] Kesimpulan
- [ ] Daftar pustaka

### 9.4 Produk akhir

- [ ] Pilih dan siapkan salah satu: video animasi `.mp4` **atau** build aplikasi (`.exe`, `.apk`, atau WebGL build).
- [ ] Build akhir diuji di luar Unity Editor dan dapat dijalankan.
- [ ] Berkas produk akhir mudah diakses oleh penilai.

### 9.5 Presentasi

- [ ] Latihan presentasi dengan durasi 10–15 menit.
- [ ] Siapkan demonstrasi aplikasi dan contoh tiap fitur minimal.
- [ ] Siapkan penjelasan fitur bonus yang diklaim, termasuk rigging karakter Goblin Boss (22 bone humanoid, 22 vertex group, animasi Idle/Moving/Attack), particle system, AI, dan procedural modeling/animation.

> **Catatan pemeriksaan (28 Desember 2026):** file `goblinbossarmature.blend` untuk rigging karakter Goblin Boss ditemukan di folder `Downloads` (`C:\Users\Rafli\Downloads\goblinbossarmature.blend`), tetapi belum berada di dalam repositori. Di repositori lokal belum ditemukan file `.pptx`, `.mp4`, `.exe`, `.apk`, atau `.pdf`. Remote GitHub sudah terpasang di `https://github.com/Sjankaczar/kecerdasanbergim.git`. Lengkapi, salin file `.blend` ke repo, dan unggah seluruh luaran sebelum batas pengumpulan.
