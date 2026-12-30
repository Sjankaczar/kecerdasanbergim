# Monster Conqueror — Rencana Implementasi Terperinci

Dokumen ini menerjemahkan [GDD Monster Conqueror](../../Monster_Conqueror_GDD.md) menjadi pekerjaan implementasi yang dapat dikerjakan dan diverifikasi. GDD berstatus draft, jadi nilai balancing dan beberapa keputusan desain ditandai sebagai **belum diputuskan**.

## 1. Sasaran MVP

Satu rangkaian permainan harus dapat dimainkan dari awal hingga akhir:

1. Pemain menjelajahi satu wilayah, menemukan monster, dan bertarung.
2. Pemain memperoleh EXP, naik level, dan merasakan peningkatan atribut.
3. Pemain menemukan dan mengalahkan boss wilayah.
4. Boss yang kalah direkrut, bukan dibunuh.
5. Companion mengikuti perintah dan membantu dalam pertarungan.
6. Companion memilih taktik tempur melalui kebijakan Q-Learning yang diekspor dari simulasi Python, lalu kebijakannya dievaluasi terhadap baseline.
7. Dunia dapat dibuat ulang dari seed, memiliki tiga zona berurutan Goblin → Love Bomb → Fungi, spawn yang layak, dan jalur yang dapat dilalui. Barrier hologram transparan menutup zona yang belum terbuka; zona baru dibuka otomatis setelah boss sebelumnya direkrut, dan zona lama tetap dapat dikunjungi.
8. Threat per wilayah memengaruhi level musuh baru dengan batas maksimum.

Target kualitas MVP adalah sistem inti berfungsi dan saling terhubung. Variasi dekorasi, gathering companion, companion leveling, serta polish audio/VFX dikerjakan setelah alur inti stabil.

## 2. Kondisi Proyek yang Terlihat Saat Penyusunan

Folder proyek sudah memiliki beberapa fondasi yang perlu diperiksa dan diintegrasikan sebelum menambah sistem baru:

- `Assets/Scripts/AI/`: `SimplePlayerController`, `PlayerCameraFollow`, `PlayerExperience`, `EnemyPerception`, `ForestEnemyFSM`, `ForestEnemySpawner`, dan `LoveBombMonsterGait`.
- `Assets/Scripts/PCG/`: `WorldGenerator`, `WorldBuilder`, `WorldConfig`, `HeightmapGenerator`, `TerrainMeshGenerator`, `TerrainTextureGenerator`, `MorphologicalOperations`, `AreaPartitioner`, `PathBuilder`, `ZonePlacer`, `WorldTileType`, `FungiBiomeConfig`, `FungiBiomeBuilder`, `LoveBombBiomeConfig`, dan `LoveBombFlowers`.
- `Assets/Scripts/UI/`: `ExperienceBarUI`, `SeedDisplayUI`, dan `WorldMapUI`.
- `Assets/Editor/`: `FungiAssetFactory` dan `LoveBombAssetFactory` (factory prefab/material biome, bukan runtime).
- `Assets/Resources/`: `FungiBiomeConfig.asset` dan `LoveBombBiomeConfig.asset`.
- `Assets/Prefabs/Biomes/Fungi/` dan `Assets/Prefabs/Love Bomb Area/` (vegetasi, batu, bangunan, struktur, props, dan monster Love Bomb).
- Scene yang terlihat: `Assets/Scenes/SampleScene.unity`.
- Dokumentasi teknis yang sudah ada: `Docs/FungalWildlands.md` (integrasi, prefab/material, konfigurasi, dan hasil validasi seed).

Daftar tersebut hanya inventaris nama berkas; belum membuktikan bahwa perilaku, konfigurasi Inspector, prefab, dan scene sudah memenuhi kriteria di bawah. Tahap pertama adalah audit dan membuat baseline yang dapat dimainkan. Perlu dicatat bahwa belum ada script combat, boss, companion, recruitment, threat/DDA, maupun simulasi Python/RL di proyek; plan ini mencakup pembuatannya, bukan hanya integrasi.

## 3. Urutan Implementasi dan Kriteria Selesai

### Tahap 0 — Audit proyek dan prototipe vertikal

**Pekerjaan**

- Konfirmasi versi editor, render pipeline, paket, dan scene awal dari `ProjectSettings/` serta `Docs/FungalWildlands.md` (tercatat Unity 6000.6.0f1, URP 17.6.0, AI Navigation 2.0.14), lalu perbarui bila berubah.
- Pastikan proyek dapat dikompilasi tanpa error dan `SampleScene` dapat dijalankan.
- Periksa komponen, prefab, referensi aset, input, collider, NavMesh, dan skrip yang sudah ada.
- Buat satu prototipe kecil berisi player, satu musuh, arena datar, kamera, dan UI debug.
- Tetapkan definisi satuan, skala karakter, layer collision, dan sistem input yang digunakan.

**Selesai jika**

- Proyek masuk Play Mode tanpa compile error.
- Player dapat bergerak, kamera mengikuti, dan satu musuh dapat dideteksi.
- Tersedia catatan sistem yang dipakai ulang, perlu diperbaiki, atau belum ada.

### Tahap 1 — Player, combat, health, dan progression

#### Player controller dan kamera

- Gerak third-person berbasis arah kamera; input WASD tidak bergantung pada sumbu dunia.
- Rotasi karakter mengikuti arah gerak/serangan sesuai keputusan kontrol.
- Kamera mengikuti target dengan jarak, sudut, collision, dan sensitivitas yang dapat diatur.
- Sprint memakai Movement Speed atau stamina sesuai aturan final; dodge tidak menembus geometri.
- Input serangan, dodge, interaksi, companion command, dan pause dipisahkan ke action/controller yang jelas.

#### Atribut dan health

- Buat data atribut player: HP maksimum, Attack, Defense, Movement Speed, Attack Speed, Stamina.
- Sediakan API health yang menangani damage, heal, kematian, dan event perubahan HP.
- Terapkan validasi nilai minimum/maksimum dan cegah damage/heal setelah karakter mati.
- Sediakan tepat satu spawn zone di setiap area; spawn zone berfungsi sebagai safe zone dan lokasi respawn player.
- Tampilkan HP player dan HP target/boss yang sedang dilawan.
- Sediakan Developer Mode berupa panel dalam game untuk mengatur progress secara manual selama pengembangan; progress lintas sesi belum disimpan.
- Panel Developer Mode dapat mengubah level/EXP, atribut, material, status boss/roster, threat, dan zona terbuka.

#### Combat

- Basic attack dengan jangkauan/hitbox, startup, active window, recovery, dan cooldown yang dapat diatur.
- Heavy attack menggunakan biaya stamina/cooldown yang diputuskan; tidak dapat dipicu jika syarat tidak terpenuhi.
- Dodge menghindari serangan melalui perpindahan dan timing; tidak memberi invulnerability untuk MVP. Durasi, arah, dan pemulihan stamina dapat diatur.
- Damage dihitung di satu jalur bersama dengan baseline `max(1, Attack - Defense)` agar player, musuh, boss, dan companion konsisten.
- Hit reaction dan death menghentikan input/perilaku yang tidak relevan.
- Serangan area/proyektil hanya dibuat untuk tipe musuh/boss yang memerlukannya.

#### EXP dan level

- Reward EXP diberikan melalui event kematian musuh dan boss; reward tidak boleh terpicu dua kali.
- Level naik ketika EXP melewati ambang; sisa EXP dibawa ke level berikutnya.
- Pertumbuhan atribut dan rumus `EXP_next(level)` menjadi parameter yang dapat diubah.
- UI menampilkan level, EXP saat ini, dan progres menuju level berikutnya.

**Selesai jika**

- Player dapat menyerang, menerima damage, mati, dan mendapatkan feedback yang benar.
- Setelah mati, player dapat respawn di spawn zone safe zone pada area terkait.
- Setiap jenis serangan hanya memberikan damage sekali per hit window.
- Mengalahkan musuh memberi EXP tepat satu kali dan level/atribut/UI terbarui.

### Tahap 2 — Data monster dan FSM musuh biasa

#### Data dan prefab

- Definisikan data tiap varian melalui konfigurasi terpisah (disarankan `ScriptableObject`): HP, Attack, Defense, kecepatan, jarak deteksi/serang, reward EXP, tipe serangan, prefab/animasi.
- Buat prefab dasar musuh dengan health, collider, NavMeshAgent, animator, perception, dan FSM.
- Turunkan prefab/konfigurasi untuk Goblin Scout/Warrior/Archer, Love Bombling/Bomber/Guardian, dan Sporeling/Brute/Caster.
- Gunakan ulang mesh/animasi bila aset terbatas; perbedaan statistik dan perilaku harus tetap jelas.

#### FSM

- `Idle`: diam atau menunggu.
- `Patrol`: memilih titik valid di wilayah patroli.
- `Chase`: mengejar target yang terdeteksi.
- `Attack`: menyerang jika jarak, arah, dan cooldown valid.
- `Return`: kembali ke area asal setelah target hilang/terlalu jauh.
- `Dead`: menghentikan NavMesh, collider/serangan, dan memberi reward satu kali.
- Perception memeriksa jarak dan line of sight; target keluar jangkauan tidak boleh membuat musuh mengejar tanpa batas.
- Semua state memiliki aturan masuk/keluar dan transisi yang eksplisit; animasi mengikuti state.

**Selesai jika**

- Musuh berpatroli, melihat player, mengejar, menyerang, kembali, lalu mati sesuai aturan.
- Musuh tidak menyerang melalui dinding, tidak terus bergerak setelah mati, dan tidak memberi reward berulang.

### Tahap 3 — Boss encounter, AI, dan recruitment

- Satu boss untuk tiap faksi: Goblin Chieftain, Love Bomb Queen, Mycelium Overlord.
- Boss mempunyai health/UI, arena/encounter trigger, telegraph serangan, cooldown, hit reaction, dan state defeated.
- Gunakan Behavior Tree atau Utility AI sederhana dengan aksi valid: mendekat, serangan cepat, serangan berat/area, dan reposition.
- Bobot/aturan pemilihan aksi dapat dikonfigurasi dan tidak boleh memilih serangan saat cooldown/animasi tidak memungkinkan.
- Saat HP boss habis: hentikan AI ofensif dan ubah ke state `Defeated`; boss tetap berada di dunia dan dapat direkrut setelah player mendekat lalu menekan tombol interaksi.
- Setelah interaksi recruitment: mainkan feedback singkat, ubah relasi/faksi, daftarkan boss sebagai companion, dan buka barrier menuju zona berikutnya jika ada.
- Setelah boss Fungi direkrut: catat achievement tersembunyi “semua boss direkrut”; player tetap dapat bergerak, tetapi encounter baru dan progression dihentikan tanpa notifikasi atau layar tamat.
- Simpan status boss yang sudah ditaklukkan agar encounter tidak merekrut duplikat selama sesi permainan.

**Selesai jika**

- Ketiga boss dapat dikalahkan, didekati, dan direkrut lewat interaksi tepat sekali; setelah recruitment, barrier zona berikutnya terbuka otomatis.
- Boss tidak menghilang sebagai loot biasa dan setelah direkrut tidak menyerang player.

### Tahap 4 — Companion dan perintah

#### Roster dan kontrol

- Buat roster yang menyimpan hingga tiga boss hasil recruitment.
- Target desain: tepat satu companion aktif yang mengikuti pemain; companion lain di roster nonaktif (dapat diganti lewat menu). Tidak ada formasi multi-companion.
- Buat follow dengan jarak dan posisi yang wajar, penghindaran tabrakan dengan player, dan pemulihan jika companion tersangkut.
- Input `Q` membuka/menutup menu roster/perintah tanpa mengganggu input combat; pemain memilih satu companion aktif dari menu tersebut sebagai target perintah.
- Perintah MVP: `Follow`, `Attack`, `Defend`. `Gather` ditunda kecuali diputuskan masuk scope.
- Hanya companion aktif yang menerima perintah Attack/Defend; companion nonaktif tidak berada di dunia mengikuti pemain.
- Perintah pemain menjadi batas perilaku: kebijakan RL hanya memilih taktik tempur untuk companion terpilih ketika perintahnya mengizinkan combat.

#### Gerak dan combat companion

- Follow menjaga jarak dan posisi yang wajar, tidak bertabrakan terus dengan player, serta kembali jika tertinggal.
- Attack memilih musuh terdekat yang terdeteksi companion, bergerak ke jarak serang, lalu menggunakan combat yang sama/kompatibel dengan musuh.
- Defend menjaga area/posisi dan hanya menyerang ancaman dalam radius yang ditentukan.
- NavMeshAgent berhenti/beralih ketika menyerang, mati, atau target tidak valid.
- Companion tidak dapat melukai player/companion lain dan player tidak dapat menyerang companion; aturan damage antar-faksi konsisten (serangan hanya berlaku ke faksi musuh/boss yang belum direkrut).
- MVP: companion tidak mati permanen dan tidak naik level, kecuali keputusan desain mengubahnya.

#### Respawn kawanan musuh biasa

- Kelompokkan NPC biasa ke dalam kawanan/spawn area yang ditetapkan.
- Ketika seluruh anggota sebuah kawanan dikalahkan, mulai timer respawn 10 detik untuk kawanan tersebut.
- Timer tidak dimulai saat anggota pertama mati; respawn hanya terjadi setelah seluruh kawanan habis.
- Setelah timer selesai, validasi posisi spawn dan NavMesh. Jika titiknya terhalang, cari posisi aman lain dalam area spawn yang sama.
- Boss tidak menggunakan sistem respawn kawanan ini.
- Setelah achievement akhir tercatat, jangan mulai encounter atau respawn kawanan baru.

**Selesai jika**

- Boss yang direkrut masuk roster; satu companion aktif dapat mengikuti pemain dan pemain dapat memberi perintah Attack/Defend kepadanya.
- Pergantian companion aktif dan pergantian perintah tidak meninggalkan companion dalam state gerak/serang yang macet.

### Tahap 5 — Reinforcement Learning (Q-Learning)

#### Simulasi Python

- Buat lingkungan tempur minimal yang meniru keputusan companion, bukan mensimulasikan Unity secara penuh.
- Tetapkan state diskret: jarak target, HP companion, HP musuh, status serangan musuh, dan arah hadap.
- Tetapkan action: `Approach`, `Attack`, `HeavyAttack`, `Dodge`, `Reposition/Retreat`.
- Tetapkan reward untuk damage diberikan, kemenangan, damage diterima, aksi tidak efektif, dan kalah.
- Catat seed, hyperparameter, jumlah episode, serta versi definisi state/action.
- Latih agen Q-Learning tabular; simpan Q-table/policy dan metadata dalam format stabil (misalnya JSON).

#### Integrasi Unity

- Unity mengubah pengamatan runtime menjadi indeks state yang sama persis dengan simulator.
- Baca policy saat inisialisasi; jika file tidak ada atau tidak valid, gunakan baseline rule-based dengan pesan diagnostik.
- Policy hanya memilih aksi taktis. Unity tetap menangani NavMesh, hitbox, animasi, cooldown, dan collision.
- Hormati perintah Follow/Attack/Defend sebagai batas aksi yang diizinkan.
- Sediakan mode evaluasi deterministic agar hasil dapat dibandingkan.

#### Evaluasi

- Bandingkan agen random, baseline rule-based, dan Q-Learning terlatih pada encounter dan kondisi awal yang sama.
- Saat companion terpilih diberi perintah Attack, Q-Learning boleh memilih HeavyAttack dan Dodge; Follow/Defend tetap menjadi batas perintah dan tidak diubah policy.
- Catat win rate, damage diberikan/diterima, durasi, dan total reward.
- Jalankan beberapa seed/percobaan; laporkan rata-rata dan variasi, bukan satu hasil terbaik.
- Simpan laporan eksperimen sebagai artefak terpisah yang mencakup CSV data, ringkasan Markdown, dan grafik perbandingan; laporan tidak ditampilkan saat game berjalan.
- Jangan menyebut agen “belajar lebih baik” kecuali metrik menunjukkan peningkatan konsisten terhadap baseline.

**Selesai jika**

- Policy berhasil dimuat Unity dan menghasilkan aksi valid.
- Pengujian dapat diulang dengan konfigurasi tercatat serta menyimpan hasil ketiga agen.

### Tahap 6 — PCG: dunia tiga zona

#### Konfigurasi dan reproducibility

- Sediakan konfigurasi seed, ukuran dunia, skala elevasi, parameter noise, batas zona, kepadatan objek, jarak spawn, dan aturan validasi.
- Seed yang sama menghasilkan layout yang sama (dalam batas determinisme Unity yang dipakai).
- Pisahkan tahapan generator agar dapat di-debug: terrain, zona/biome, path, objek besar, objek kecil, struktur, spawn, validasi navigasi.
- Gunakan prefab/aturan yang disiapkan; tidak membuat generator open world tak terbatas.

#### Terrain, zona, dan jalur

- Bentuk medan dengan elevasi bervariasi dan permukaan yang dapat diberi material sesuai biome.
- Hasilkan tiga zona terhubung: Greenwood, Bloomfield, dan Mycelium Hollow.
- Sediakan transisi/jalur antar-zona yang jelas dan dapat dilewati.
- Outpost ditempatkan di area perifer; desa/permukiman dan boss berada di area pusat.
- Area boss, spawn player, jalur utama, dan struktur menggunakan exclusion zone.

#### Spawning aset

- Siapkan set inti yang dapat dipakai berulang: pohon, semak/rumput, batu berbagai ukuran, tebing modular, ground cover, penghalang, serta bagian struktur dasar.
- Pilih set per biome: vegetasi hutan untuk Greenwood, tanaman/bunga untuk Bloomfield, jamur/akar/permukaan lembap untuk Mycelium Hollow.
- Temukan permukaan dengan raycast; terapkan batas slope per kategori, rotasi/ukuran terbatas, dan pemeriksaan tumpang tindih.
- Jaga objek vertikal seperti pohon/bangunan tetap tegak; hanya objek yang sesuai yang mengikuti normal tanah.
- Cluster/noise/density digunakan agar sebaran tidak tampak grid dan kepadatan dapat dikontrol.

#### Spawn dan navigasi

- Spawn player pada lokasi valid yang aman.
- Spawn musuh sesuai zona/faksi dan tingkat kepadatan yang dikonfigurasi.
- Pastikan spawn tidak menempel/tertanam di collider, tidak berada di jalur sempit, dan berada di NavMesh jika menggunakan NavMesh.
- Validasi lebar jalur, keterhubungan zona, serta akses menuju outpost dan arena boss.
- Jika validasi gagal, ulangi titik/objek terbatas atau keluarkan diagnostik yang menyebut lokasi dan seed.

**Selesai jika**

- Seed sama dapat dipakai untuk mengulang bug.
- Semua zona dan encounter dapat dicapai tanpa jalan tertutup atau spawn invalid.
- Validasi melaporkan kegagalan, bukan membiarkan objek penting diam-diam tidak terjangkau.

### Tahap 7 — DDA per wilayah

- Simpan kill count, threat level, dan boss milestone secara terpisah untuk setiap wilayah/faksi.
- Threat meningkat dari kill dan milestone boss berdasarkan aturan/threshold yang dapat dikonfigurasi, bukan dari satu kill tanpa batas.
- Level musuh baru dihitung dari level dasar wilayah + threat, lalu dibatasi `EnemyLevelCap`.
- Threat satu wilayah tidak mengubah wilayah lain tanpa aturan eksplisit.
- Terapkan level/stat saat spawn; musuh yang sedang bertarung tidak berubah mendadak.
- UI Threat Level bersifat opsional; bila tidak ditampilkan, progression tetap harus dapat dipahami melalui feedback gameplay.

**Selesai jika**

- Kalahkan ambang musuh di Greenwood lalu verifikasi hanya musuh baru Greenwood yang terpengaruh.
- Level musuh tidak pernah melampaui cap dan progres tersimpan selama sesi.

### Tahap 8 — Resource, UI, audio, VFX, dan hasil permainan

- Resource MVP: Meat untuk pemulihan HP dan Monster Material untuk upgrade atribut sederhana. Jangan membuat crafting kompleks.
- Sediakan pilihan atribut, biaya material, validasi saldo, dan feedback UI; nilai peningkatan dan biayanya menjadi parameter balancing.
- Upgrade dilakukan dengan memilih atribut; biaya Monster Material meningkat bertahap pada pembelian berikutnya.
- Interaksi pengumpulan resource memiliki jarak, prompt, reward, dan pencegahan pengambilan berulang. Monster Material dapat dibelanjakan untuk upgrade atribut sederhana.
- UI: Main Menu, Pause, HP, EXP/level, boss/enemy HP, interaction prompt, companion command/status, dan resource counter. Tidak ada layar Victory maupun Game Over. Penyelesaian dengan merekrut boss Fungi dicatat sebagai achievement tersembunyi tanpa layar/notifikasi.
- Pastikan pause menghentikan simulasi gameplay namun tetap mengizinkan UI pause berfungsi.
- Audio minimum: musik eksplorasi/boss, langkah, serangan, damage, monster/boss, pickup, level-up, recruitment, UI.
- VFX minimum: serangan, hit/damage, proyektil bila ada, level-up, recruitment, serta efek area yang terbaca.
- Prioritaskan telegraph dan feedback gameplay sebelum dekorasi visual.

**Selesai jika**

- Informasi penting terlihat pada resolusi target dan tidak menutupi aksi.
- Setiap aksi penting memiliki feedback yang sesuai dan layar pause dapat ditutup/dilanjutkan dengan benar.

### Tahap 9 — Integrasi, playtest, dan build

- Jalankan seluruh suite Test Plan (Bagian 8): unit, PlayMode, dan matriks traceability GDD.
- Jalankan checklist dari scene awal sampai boss direkrut dan companion digunakan.
- Uji semua faksi, variasi seed, kematian player, respawn musuh, pause, dan kondisi target hilang.
- Periksa error Console, referensi prefab/material, NavMesh, animator, dan performa spawn.
- Uji build PC di luar Editor; input dan resolusi harus berfungsi.
- Dokumentasikan kontrol, parameter balancing, cara mengganti seed, cara melatih/memuat policy, serta hasil evaluasi.
- Sisakan waktu untuk memperbaiki blocker sebelum menambah fitur baru.

**Selesai jika**

- Seluruh test yang tercatat di Test Plan lulus atau memiliki pengecualian tertulis.
- Build PC menyelesaikan alur menu → boss ketiga direkrut tanpa error, softlock, atau regresi.

## 4. Arsitektur Data yang Disarankan

Pisahkan konfigurasi konten dari logika:

- `PlayerStatsData`: atribut awal dan pertumbuhan per level.
- `EnemyStatsData`: faksi, tipe, atribut, perception, attack, EXP reward, dan prefab.
- `BossStatsData`: data musuh plus pola/aksi boss dan reward recruitment.
- `WorldConfig`/konfigurasi biome: seed, ukuran, terrain, density, prefab, zona, dan exclusion rule.
- `ThreatConfig`: threshold, kenaikan threat, base level, cap, dan aturan spawn.
- `RLPolicy`: tabel aksi dan metadata kompatibilitas state/action.

Sistem runtime berkomunikasi melalui API/event yang terdefinisi: damage/health, kematian/reward, level-up, boss defeated/recruited, perintah companion, perubahan threat, dan generasi dunia selesai. Hindari mencari object berdasarkan nama GameObject untuk aturan gameplay inti.

## 5. Urutan Dependensi

```text
Audit proyek
    └── Player + Health + Combat
          ├── EXP + Leveling
          └── Enemy data + FSM + NavMesh
                 └── Boss AI + Defeated/Recruitment
                        └── Companion commands + combat
                               └── Simulator Q-Learning
                                      └── Policy integration + evaluation

PCG config + terrain + zones ──> placement + spawn ──> navigation validation
Enemy progression ──> Threat per region ──> DDA applied on spawn
All core systems ──> UI/audio/VFX ──> integration test/build
```

PCG dan prototipe Q-Learning sebaiknya dimulai lebih awal karena keduanya berisiko tinggi, tetapi integrasi final bergantung pada data combat, definisi state/action, spawn, dan aturan companion yang stabil.

## 6. Keputusan Belum Final — Asumsi Sementara untuk MVP

Asumsi berikut digunakan agar pekerjaan dapat dipecah; ubah sebelum balancing final:

| Topik | Asumsi awal | Perlu keputusan |
|---|---|---|
| Urutan zona | Goblin/Greenwood → Love Bomb/Bloomfield → Fungi/Mycelium Hollow; zona baru terbuka otomatis setelah recruitment, zona lama tetap dapat diakses | Diputuskan |
| Barrier zona | Hologram transparan menghalangi akses ke zona terkunci dan nonaktif setelah terbuka | Diputuskan; visual/collider perlu ditentukan saat implementasi |
| Barrier collision | Barrier menghalangi player dan NPC sampai zona terbuka | Diputuskan; aturan proyektil belum ditentukan |
| Companion aktif | Tepat satu companion aktif mengikuti pemain; companion lain di roster nonaktif dan dapat diganti lewat menu `Q` | Diputuskan |
| Recruitment | Boss yang kalah harus didekati dan direkrut dengan tombol interaksi | Diputuskan |
| Perintah MVP | Follow, Attack, Defend | Ya; Gather ditunda |
| Kematian companion | Tidak mati permanen | Ya |
| Companion leveling | Tidak ada untuk MVP | Ya |
| Respawn musuh biasa | Satu kawanan respawn 10 detik setelah seluruh anggota kawanan di area tersebut dikalahkan; boss tidak respawn | Diputuskan |
| Outpost | Opsional; boss dapat dicapai tanpa membersihkan semuanya | Ya |
| Data sesi dan Developer Mode | Tidak ada save/load lintas sesi; panel Developer Mode dalam game mengatur level/EXP, atribut, material, boss/roster, threat, dan zona terbuka | Diputuskan |
| Damage formula | `max(1, Attack - Defense)` | Diputuskan |
| Dodge | Menghindari serangan lewat gerakan dan timing; tanpa invulnerability untuk MVP | Diputuskan |
| Player respawn | Setiap area memiliki satu spawn zone safe zone sebagai lokasi respawn | Diputuskan; pemulihan HP dan penalti kematian belum diputuskan |
| RL runtime | Satu policy bersama, inference di Unity, training offline Python; saat perintah Attack policy boleh memilih HeavyAttack/Dodge, sedangkan Follow/Defend membatasi aksi | Ya |
| Gathering | Resource pickup sederhana; Monster Material digunakan untuk upgrade atribut; companion Gather di luar MVP | Diputuskan |
| Upgrade atribut | Player memilih atribut; biaya material meningkat bertahap | Diputuskan; nilai kenaikan/biaya ditetapkan saat balancing |
| Artefak evaluasi RL | CSV data, ringkasan Markdown, dan grafik perbandingan, terpisah dari runtime game | Diputuskan |
| Kondisi selesai | Setelah boss Fungi direkrut, set achievement tersembunyi; player tetap bergerak, tetapi encounter/progression baru berhenti tanpa notifikasi/layar tamat | Diputuskan |
| DDA | Kill dan milestone boss sama-sama menaikkan threat; level musuh baru tetap dibatasi cap | Diputuskan; angka threshold dan kenaikan ditetapkan saat balancing |

## 7. Pertanyaan *Grill-Me* untuk Mengunci Desain

Status keputusan desain yang sebelumnya masih terbuka. Semua item di bawah sudah diputuskan kecuali yang ditandai.

1. **Target perintah Attack:** companion menyerang musuh terdekat yang terdeteksi — Diputuskan.
2. **Cakupan Developer Mode:** panel dalam game mengatur level/EXP, atribut, material, boss/roster, threat, dan zona terbuka — Diputuskan.
3. **Akses Developer Mode:** panel debug dalam game — Diputuskan; aturan akses/visibility ditentukan saat implementasi.
4. **Hasil evaluasi RL:** laporan eksperimen berupa CSV, ringkasan Markdown, parameter training, grafik, dan policy JSON; terpisah dari runtime game — Diputuskan.
5. **Formula damage:** `max(1, Attack - Defense)` — Diputuskan.
6. **Dodge:** menghindari serangan lewat perpindahan dan timing tanpa invulnerability — Diputuskan.
7. **Companion aktif:** tepat satu companion aktif mengikuti pemain; sisanya nonaktif dan diganti lewat menu — Diputuskan.
8. **Layar akhir permainan:** tidak ada layar Victory atau Game Over. Setelah boss Fungi direkrut, achievement tersembunyi dicatat dan progression/encounter baru berhenti — Diputuskan.

## 8. Test Plan

Bagian ini memetakan kriteria keberhasilan GDD (§18.1–18.4) ke strategi verifikasi dan artefak yang dapat diperiksa. Tiga tingkat pengujian yang dipakai:

- **Unit test (EditMode, NUnit):** logika murni tanpa scene — rumus damage/EXP, transisi FSM, perhitungan threat/level, pembacaan policy JSON, validasi konfigurasi.
- **PlayMode test (Unity Test Framework):** perilaku yang butuh NavMesh/collider/scene — spawn, deteksi, chase/attack/return, respawn kawanan, recruitment, barrier zona.
- **Verifikasi manual/integrasi:** pengalaman end-to-end, visual, audio, performa, dan build.

Konvensi umum:

- Setiap sistem baru wajib punya minimal satu unit test untuk aturan intinya sebelum dinyatakan selesai.
- Test yang bergantung pada dunia (PCG, spawn, path) dijalankan dengan daftar seed tetap dan dicatat di laporan; seed harus dapat dipakai ulang.
- Hasil pengujian dicatat singkat (nama test, seed, hasil) pada `Docs/` agar dapat diaudit.

### Matriks traceability — Kebutuhan GDD → Verifikasi

| Kebutuhan GDD | Jenis uji | Lokasi / artefak verifikasi |
|---|---|---|
| §6.2 Damage = `max(1, Attack - Defense)` | Unit | Test rumus damage untuk player, musuh, boss, companion |
| §5.3 EXP & leveling (threshold, carry-over) | Unit | Test `AddExperience`, kenaikan level, sisa EXP |
| §8.1 Transisi FSM (Idle/Patrol/Chase/Attack/Return/Dead) | Unit + PlayMode | Test transisi per kondisi; PlayMode untuk deteksi/chase nyata |
| §8.2 Boss memilih aksi valid (tanpa serangan saat cooldown) | Unit | Test utilitas/BT memilih aksi yang tersedia |
| §9.1 Boss defeated → direkrut sekali, tidak menyerang lagi | PlayMode | Skenario kalahkan → interaksi → verifikasi state |
| §9.3 Perintah Follow/Attack/Defend kepada satu companion aktif | PlayMode | Skenario perintah dan pergantian companion |
| §10.6 Integration policy hanya memilih aksi taktis, hormati perintah | Unit | Test pembacaan policy + masking aksi sesuai perintah |
| §10.7 Evaluasi RL vs baseline | Script Python | Laporan CSV + ringkasan + grafik, seed tercatat |
| §11.3 PCG seed deterministik | Unit/PlayMode | Dua run seed sama → layout identik |
| §11.5 Penempatan valid (raycast, slope, overlap, tegak) | PlayMode | Audit placement per biome |
| §11.6 Validasi navigasi & spawn | PlayMode | Semua zona/outpost/arena boss terjangkau |
| §12 DDA per wilayah, cap level | Unit | Test kenaikan threat terisolasi per wilayah + clamp |
| §13 Resource & upgrade | Unit + PlayMode | Pickup sekali, validasi saldo, biaya meningkat |
| §14.1 UI & pause | PlayMode + manual | HUD terisi, pause menghentikan simulasi |
| §15 Audio & VFX minimum | Manual | Checklist umpan balik aksi |
| §18.1–18.4 Kriteria gameplay/AI/PCG/DDA | Gabungan | Lihat baris di atas |

### Kriteria per kategori (dari GDD §18)

**Gameplay (§18.1)**

- Player bergerak dan menyerang; HP/damage benar; EXP/level bertambah sesuai reward.
- Musuh mendeteksi dan menyerang; boss memilih aksi sesuai kondisi; boss menjadi companion setelah dikalahkan; companion menerima dan menjalankan perintah.
- Satu companion aktif mengikuti; companion lain nonaktif dan dapat diganti dari menu `Q`.

**AI & RL (§18.2)**

- FSM berpindah state sesuai kondisi; boss AI hanya memilih aksi valid.
- Companion memakai policy hasil training; ada fallback rule-based bila policy tidak ada/invalid.
- Agen terlatih dibandingkan dengan random dan baseline pada skenario identik; metrik konsisten (win rate, damage, durasi, reward).

**PCG (§18.3)**

- Terrain bervariasi; objek ditempatkan sesuai aturan; tidak menumpuk tidak wajar.
- Jalur penting dan arena boss dapat dilalui; spawn point valid.
- Seed sama → layout dapat direproduksi.

**DDA (§18.4)**

- Threat tercatat per wilayah; kenaikan memengaruhi level musuh berikutnya.
- Threat satu wilayah tidak mengubah wilayah lain tanpa aturan eksplisit; level musuh dibatasi cap.

### Uji regresi & build

- Setiap tahap 1–8 menambahkan test sebelum lanjut; suite dijalankan ulang di Tahap 9.
- PlayMode smoke test: load `SampleScene`, regenerate 3–6 seed, pastikan tanpa error Console dan NavMesh terbentuk.
- Build PC diuji di luar Editor: input, resolusi, dan alur menu→boss ketiga direkrut berfungsi.
- Tidak boleh ada test yang dinonaktifkan tanpa alasan tertulis; kegagalan test adalah blocker Tahap 9.

## 9. Definisi MVP Selesai

MVP dinyatakan selesai hanya jika:

- Build PC dapat dimainkan dari menu awal sampai boss ketiga direkrut; sistem mencatat kondisi selesai tanpa layar/notifikasi tamat dan player tetap bergerak tanpa encounter/progression baru.
- Ketiga zona dapat dijelajahi sesuai urutan buka, barrier hologram membuka otomatis setelah recruitment, zona lama tetap dapat dikunjungi, dan tiap zona terhubung dengan navigasi yang valid.
- Player combat, health, EXP/level, boss encounter, interaksi recruitment, dan companion commands berjalan; satu companion aktif dapat mengikuti pemain dan perintah dapat ditujukan kepadanya.
- Setiap area memiliki satu spawn zone safe zone yang dapat digunakan player saat respawn.
- Companion menggunakan policy Q-Learning hasil training offline, dengan fallback yang jelas.
- Policy dibandingkan secara terukur dengan random dan baseline rule-based.
- Hasil evaluasi tersedia sebagai CSV, ringkasan Markdown, dan grafik, tidak ditampilkan di runtime game.
- PCG dapat direproduksi dengan seed dan lolos validasi jalur/spawn/arena.
- DDA terpisah per wilayah, memengaruhi spawn baru, dan memiliki batas level.
- DDA menerima kontribusi dari kill dan milestone boss; Developer Mode dapat mengatur progress secara manual, tanpa save lokal pada tahap pengembangan ini.
- Kawanan musuh biasa respawn 10 detik setelah seluruh anggota kawanan di area tersebut dikalahkan; boss tidak respawn.
- Tidak ada blocker seperti compile error, softlock, boss yang tidak dapat direkrut, atau zona yang tidak dapat dicapai.

