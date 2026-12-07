# MONSTER CONQUEROR

## Game Design Document (GDD)

**Versi:** 1.2\
**Tanggal:** 6 Desember 2026\
**Status:** Draft desain untuk proyek dengan durasi pengembangan ±1
bulan\
**Genre:** Third-Person Action RPG\
**Platform target:** PC\
**Engine:** Unity\
**Bahasa dokumen:** Indonesia

------------------------------------------------------------------------

# 1. Ringkasan Game

## 1.1 High Concept

*Monster Conqueror* adalah game third-person action RPG tentang seekor
karakter dari spesies tersendiri yang berusaha menaklukkan tiga kelompok
monster. Pemain memperkuat karakternya dengan mengalahkan musuh,
memperoleh EXP, serta meningkatkan level.

Pemain akan menghadapi tiga kelompok monster: Goblin, Monster Love Bomb, dan Monster Fungi.
Setiap kelompok memiliki wilayah, jenis musuh, serta pemimpin yang harus
dikalahkan. Pemimpin yang berhasil dikalahkan tidak dibunuh, melainkan
direkrut menjadi bawahan pemain. Bawahan tersebut dapat mengikuti pemain
dalam pertempuran atau menerima perintah untuk melakukan tugas tertentu.

Dunia game dibangun menggunakan *Procedural Content Generation* (PCG)
untuk menghasilkan variasi medan dan penempatan objek lingkungan. Musuh
memiliki sistem kecerdasan buatan berbasis FSM, sedangkan pemimpin dan
bawahan menggunakan sistem pengambilan keputusan yang lebih kompleks.
Bawahan juga memiliki komponen pembelajaran berbasis Reinforcement
Learning.

## 1.2 Pilar Desain

1.  **Progression:** Pemain berkembang melalui EXP, level, dan
    peningkatan atribut.
2.  **Conquest:** Pemain menaklukkan kelompok monster dengan mengalahkan
    pemimpinnya.
3.  **Commandable Companions:** Pemimpin yang direkrut dapat diperintah
    untuk membantu pemain.
4.  **Procedural World:** Lingkungan dan penempatan objek dihasilkan
    secara prosedural dengan aturan yang terkontrol.
5.  **Adaptive Challenge:** Tingkat ancaman musuh meningkat mengikuti
    progres pemain.

## 1.3 Unique Selling Points

-   Pemain merekrut pemimpin monster yang telah dikalahkan, bukan
    sekadar mengalahkan boss untuk memperoleh hadiah.
-   Bawahan dapat menjalankan perintah dan menggunakan kebijakan yang
    dilatih melalui Reinforcement Learning.
-   Medan dan susunan objek lingkungan memiliki variasi melalui PCG.
-   Tingkat ancaman musuh menyesuaikan progres penaklukan.

------------------------------------------------------------------------

# 2. Target dan Batasan Proyek

## 2.1 Target Pengalaman Pemain

Pemain diharapkan merasakan perkembangan dari karakter awal yang relatif
lemah menjadi pemimpin yang mampu mengalahkan kelompok monster lain. Pertarungan
menjadi sarana utama untuk memperoleh EXP, membuka wilayah, dan merekrut
bawahan.

## 2.2 Batasan Produksi

Proyek ditargetkan selesai dalam waktu sekitar satu bulan. Karena itu,
desain sengaja membatasi ukuran dunia, jumlah sistem, dan kompleksitas
simulasi.

**Batasan utama:**

-   Tiga kelompok monster dengan satu boss per kelompok.
-   Dunia dibagi menjadi tiga zona yang terhubung, bukan open world
    berukuran besar.
-   Tidak ada sistem pengelolaan kerajaan atau administrasi wilayah.
-   Tidak ada simulasi kehidupan, ekonomi, atau hubungan sosial NPC.
-   Tidak ada multiplayer.
-   Tidak ada sistem crafting kompleks.
-   PCG menggunakan aturan dan prefab yang telah disiapkan, bukan
    generator dunia tanpa batas.
-   Reinforcement Learning difokuskan pada perilaku tempur bawahan untuk
    versi MVP.

## 2.3 Prioritas Fitur

  -----------------------------------------------------------------------
  Prioritas                           Fitur
  ----------------------------------- -----------------------------------
  Must-have                           Player controller, combat, EXP dan
                                      leveling, tiga kelompok monster,
                                      FSM musuh, boss, recruitment,
                                      companion command, PCG dasar, DDA

  Must-have teknis                    Integrasi kebijakan Q-Learning
                                      untuk companion dan evaluasi
                                      terhadap baseline

  Should-have                         Variasi serangan, gathering,
                                      variasi outpost, animasi
                                      recruitment, UI Threat Level

  Could-have                          Companion leveling, lebih banyak
                                      tugas companion, variasi dekorasi
                                      dan event lingkungan

  Out of scope                        Kingdom management, diplomasi,
                                      ekonomi NPC, multiplayer,
                                      open-world streaming, crafting
                                      kompleks
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 3. Dunia dan Struktur Wilayah

## 3.1 Struktur Dunia

Dunia terdiri atas tiga wilayah utama yang masing-masing dihuni satu
kelompok monster. Ketiga wilayah dirancang sebagai zona yang dapat
dihubungkan melalui jalur atau transisi sederhana.

Setiap wilayah memiliki dua bagian:

-   **Peripheral area:** Area luar yang berisi outpost dan kelompok
    musuh dalam jumlah relatif sedikit.
-   **Central area:** Area inti yang berisi desa atau permukiman utama,
    konsentrasi musuh lebih tinggi, serta lokasi boss.

Pemain tidak diwajibkan membersihkan seluruh outpost sebelum menuju area
pusat. Outpost berfungsi sebagai tantangan tambahan, sumber EXP, dan
variasi rute.

## 3.2 Wilayah Goblin — Greenwood

**Tema:** Hutan lebat, perbukitan, akar pohon besar, dan permukiman sederhana.

Karakteristik gameplay: Goblin mengandalkan kecepatan, jumlah, serta serangan langsung maupun jarak jauh. Area memiliki vegetasi rapat dan jalur berliku.

## 3.3 Wilayah Monster Love Bomb — Bloomfield

**Tema:** Padang bunga berwarna cerah, kebun liar, dan area terbuka yang diselingi semak serta pepohonan.

Karakteristik gameplay: Monster Love Bomb memiliki tema serangan eksplosif. Area terbuka memberi ruang untuk menghindari ledakan, sementara vegetasi dan objek lingkungan dapat menjadi penghalang.

## 3.4 Wilayah Monster Fungi — Mycelium Hollow

**Tema:** Hutan lembap, gua, tanah berlumut, jamur berukuran besar, dan jaringan akar atau miselium.

Karakteristik gameplay: Monster Fungi dapat menggunakan spora, efek area, atau kemampuan bertahan. Area memiliki elevasi dan ruang sempit yang bervariasi.

------------------------------------------------------------------------

# 4. Gameplay Core Loop

## 4.1 Core Loop

1.  Pemain menjelajahi wilayah.
2.  Pemain menemukan dan melawan monster.
3.  Pemain memperoleh EXP dan resource.
4.  Level dan atribut pemain meningkat.
5.  Pemain menghadapi outpost atau langsung menuju area pusat.
6.  Pemain mengalahkan boss wilayah.
7.  Boss menjadi bawahan pemain.
8.  Bawahan membantu pertarungan atau menjalankan perintah.
9.  Pemain melanjutkan ke wilayah berikutnya.

## 4.2 Aktivitas Utama

-   Eksplorasi lingkungan.
-   Pertarungan melawan monster.
-   Mengumpulkan resource.
-   Meningkatkan level.
-   Menghadapi boss.
-   Merekrut boss.
-   Memberi perintah kepada companion.

------------------------------------------------------------------------

# 5. Player Character

## 5.1 Karakter Pemain

Pemain menggunakan karakter dari spesies yang berbeda dari Goblin, Monster Love Bomb, maupun Monster Fungi. Identitas, bentuk, dan latar belakang spesies karakter pemain tidak menjadi fokus utama dokumen ini dan dapat ditentukan kemudian. Untuk MVP, gunakan satu model karakter pemain.

## 5.2 Atribut Pemain

  -----------------------------------------------------------------------
  Atribut                             Fungsi
  ----------------------------------- -----------------------------------
  HP                                  Menentukan jumlah damage yang dapat
                                      diterima

  Attack                              Menentukan damage serangan

  Defense                             Mengurangi damage yang diterima

  Movement Speed                      Menentukan kecepatan bergerak

  Attack Speed                        Menentukan kecepatan serangan

  Stamina                             Digunakan untuk aksi tertentu
                                      seperti dodge atau heavy attack
  -----------------------------------------------------------------------

Nilai awal, pertumbuhan per level, dan batas atribut perlu ditentukan
melalui playtesting.

## 5.3 Leveling dan EXP

Pemain memperoleh EXP dari: - Mengalahkan monster biasa. - Mengalahkan
boss. - Aktivitas tambahan yang memberikan reward, jika diterapkan.

Ketika EXP mencapai ambang level berikutnya: 1. Level pemain bertambah.
2. Atribut pemain meningkat. 3. EXP yang diperlukan untuk level
berikutnya diperbarui.

Rumus kebutuhan EXP dapat menggunakan pertumbuhan sederhana:

\[ EXP\_{next}(L) = EXP\_{base} `\times `{=tex}L\^`\alpha`{=tex} \]

`EXP_base` dan `α` merupakan parameter balancing, bukan angka final.

## 5.4 Kontrol

  Input        Aksi
  ------------ ----------------------------
  WASD         Bergerak
  Mouse        Mengatur kamera
  Klik kiri    Basic attack
  Klik kanan   Heavy attack
  Space        Dodge
  Shift        Sprint
  E            Interaksi
  Q            Membuka perintah companion
  Esc          Pause

Pemetaan kontrol dapat diubah sesuai implementasi dan perangkat target.

------------------------------------------------------------------------

# 6. Sistem Combat

## 6.1 Combat Pemain

Pertarungan menggunakan sistem real-time third-person. Pemain dapat
bergerak, menyerang, menghindar, dan mengatur jarak dari musuh.

Komponen dasar: - Health dan damage. - Basic attack. - Heavy attack. -
Dodge. - Hit reaction. - Death state. - Cooldown atau stamina untuk
membatasi aksi tertentu.

## 6.2 Damage

Model damage awal dapat menggunakan rumus sederhana:

\[ Damage = `\max`{=tex}(Damage\_{min}, Attack - Defense) \]

Rumus ini hanya baseline. Modifier seperti critical hit, resistansi,
atau tipe serangan tidak perlu ditambahkan sebelum sistem dasar stabil.

## 6.3 Combat Musuh

Musuh biasa menggunakan serangan dasar sesuai tipe. Variasi serangan
sebaiknya dibatasi agar animasi, hitbox, dan balancing tetap dapat
diselesaikan dalam waktu proyek.

------------------------------------------------------------------------

# 7. Monster dan Enemy Roster

Terdapat tiga kelompok monster utama. Setiap kelompok memiliki beberapa variasi musuh biasa dan satu boss yang dapat direkrut setelah dikalahkan. Nama dan jumlah variasi berikut merupakan rancangan awal yang dapat disesuaikan dengan ketersediaan aset.

## 7.1 Goblin Tribe

| Tipe | Peran | Karakteristik |
|---|---|---|
| Goblin Scout | Pengintai | Cepat, HP rendah |
| Goblin Warrior | Melee | Serangan jarak dekat |
| Goblin Archer | Ranged | Menyerang dari jarak jauh |
| Goblin Chieftain | Boss | Cepat, agresif, mampu melakukan reposition |

## 7.2 Monster Love Bomb

| Tipe | Peran | Karakteristik |
|---|---|---|
| Love Bombling | Melee | Bergerak mendekati target dan meledak dalam jarak dekat |
| Love Bomber | Ranged | Melontarkan proyektil eksplosif |
| Love Bomb Guardian | Heavy | Memiliki daya tahan lebih tinggi dan ledakan area |
| Love Bomb Queen | Boss | Menggunakan rangkaian ledakan dan serangan area |

## 7.3 Monster Fungi

| Tipe | Peran | Karakteristik |
|---|---|---|
| Sporeling | Pengganggu | Bergerak cepat dan menyebarkan spora |
| Fungi Brute | Heavy melee | Lambat, memiliki HP tinggi |
| Spore Caster | Ranged/support | Menyerang menggunakan spora atau area beracun |
| Mycelium Overlord | Boss | Menggunakan serangan area, spora, dan kemampuan bertahan |

Jumlah dan kemampuan setiap tipe dapat disederhanakan jika produksi aset atau implementasi terlalu berat. Beberapa tipe boleh menggunakan basis model dan animasi yang sama dengan variasi material, statistik, serta perilaku.

------------------------------------------------------------------------

# 8. Enemy AI

## 8.1 FSM Musuh Biasa

Musuh biasa menggunakan Finite State Machine (FSM) dengan state berikut:

-   **Idle:** Tidak melakukan aktivitas khusus.
-   **Patrol:** Bergerak pada area atau rute patroli.
-   **Chase:** Mengejar pemain ketika terdeteksi.
-   **Attack:** Melakukan serangan ketika pemain berada dalam jangkauan.
-   **Return:** Kembali ke area awal jika pemain terlalu jauh.
-   **Dead:** Menghentikan perilaku setelah HP habis.

Transisi state ditentukan oleh kondisi seperti jarak pemain, line of
sight, cooldown serangan, dan status HP.

## 8.2 Boss AI

Boss menggunakan Behavior Tree atau Utility AI agar pemilihan aksinya
lebih bervariasi daripada FSM sederhana.

Contoh aksi: - Mendekati pemain. - Melakukan serangan cepat. - Melakukan
serangan berat. - Menggunakan serangan area. - Menghindar atau
reposition. - Memulihkan HP, jika sesuai desain boss.

Boss tidak harus menggunakan Reinforcement Learning. Sistem berbasis
aturan lebih mudah dikontrol dan diuji dalam durasi proyek yang singkat.

------------------------------------------------------------------------

# 9. Conquest dan Recruitment

## 9.1 Sistem Penaklukan

Setiap kelompok monster memiliki satu boss yang menjadi target utama
penaklukan.

Ketika HP boss mencapai nol: 1. Boss memasuki state Defeated. 2. Animasi
atau efek singkat dimainkan. 3. Boss direkrut menjadi bawahan pemain. 4.
Boss tidak lagi menyerang pemain. 5. Boss dapat menerima perintah
sebagai companion.

Boss tidak dibunuh setelah kalah. Mekanisme ini menjadi bagian utama
identitas game.

## 9.2 Companion Roster

Pemain berpotensi merekrut hingga tiga boss, satu dari setiap kelompok
monster.

**Rekomendasi implementasi MVP:** - Maksimal tiga companion yang
tersimpan. - Satu companion aktif mengikuti pemain. - Companion lain
dapat ditempatkan pada tugas sederhana atau dibuat tidak aktif. - Sistem
pergantian companion dapat disediakan melalui menu sederhana.

Aturan jumlah companion dan pergantian aktif masih perlu dikonfirmasi.

## 9.3 Perintah Companion

  Perintah   Perilaku
  ---------- -------------------------------------------
  Follow     Mengikuti pemain
  Attack     Menyerang target yang ditentukan
  Defend     Menjaga posisi atau area
  Gather     Mengumpulkan resource dari titik tertentu

Untuk MVP, implementasikan Follow, Attack, dan Defend terlebih dahulu.
Gather dapat ditambahkan jika waktu mencukupi.

------------------------------------------------------------------------

# 10. Companion Decision-Making dan Reinforcement Learning

## 10.1 Tujuan

Companion memiliki sistem pengambilan keputusan untuk menentukan
tindakan yang sesuai dengan kondisi pertarungan. Komponen Reinforcement
Learning digunakan agar companion dapat mempelajari kebijakan tempur
dari simulasi.

## 10.2 Pendekatan yang Direkomendasikan

Gunakan **Q-Learning tabular** sebagai pendekatan awal karena
implementasinya lebih ringan daripada PPO atau algoritma deep
reinforcement learning lain.

Alur kerja: 1. Buat simulasi pertarungan sederhana menggunakan Python.
2. Definisikan state, action, reward, dan aturan transisi. 3. Latih agen
menggunakan Q-Learning. 4. Simpan Q-table atau kebijakan hasil training.
5. Ekspor kebijakan ke format yang dapat dibaca Unity. 6. Integrasikan
kebijakan ke sistem companion di C#. 7. Evaluasi performa terhadap
baseline.

## 10.3 State

State harus dibuat diskret agar Q-table tetap kecil. Contoh fitur: -
Jarak ke musuh: dekat, sedang, jauh. - HP companion: rendah, sedang,
tinggi. - HP musuh: rendah, sedang, tinggi. - Status serangan musuh:
menyerang atau tidak. - Posisi relatif: menghadap atau tidak menghadap
musuh.

Jumlah kombinasi state perlu dibatasi. Jangan memasukkan terlalu banyak
variabel pada versi pertama.

## 10.4 Action

Contoh action: - Approach. - Attack. - Heavy Attack. - Dodge. - Retreat
atau reposition.

Perintah pemain tetap memiliki prioritas. Agen RL menentukan tindakan
tempur di dalam batas perintah yang diberikan.

## 10.5 Reward

Contoh rancangan reward: - Reward positif untuk memberikan damage. -
Reward positif untuk mengalahkan musuh. - Reward negatif untuk menerima
damage. - Reward negatif untuk melakukan aksi yang tidak efektif. -
Reward negatif lebih besar ketika companion kalah atau gagal
menyelesaikan encounter.

Nilai reward harus diuji melalui eksperimen, bukan dipilih secara
sembarang.

## 10.6 Batas Integrasi

-   RL menentukan keputusan taktis, bukan mengendalikan animasi secara
    langsung.
-   Unity tetap menangani NavMesh, pergerakan, hitbox, animasi, dan
    collision.
-   Gunakan satu kebijakan bersama untuk companion pada MVP.
-   Hindari training langsung di dalam game untuk versi awal.
-   Perilaku Follow, Defend, dan Gather dapat menggunakan FSM atau
    aturan biasa.

## 10.7 Evaluasi RL

Bandingkan tiga pendekatan dalam skenario yang sama: 1. Agen random. 2.
Agen tanpa training atau baseline berbasis aturan. 3. Agen Q-Learning
terlatih.

Metrik: - Win rate. - Damage yang diberikan. - Damage yang diterima. -
Durasi pertarungan. - Total reward.

Q-table yang terisi bukan bukti bahwa agen telah belajar dengan baik.
Kebijakan terlatih harus menunjukkan hasil yang lebih baik secara
konsisten dibanding baseline.

------------------------------------------------------------------------

# 11. Procedural Content Generation (PCG)

## 11.1 Tujuan PCG

PCG digunakan untuk menghasilkan variasi lingkungan dan penempatan objek
tanpa harus membuat setiap susunan dunia secara manual.

PCG dalam proyek ini bukan generator open world tanpa batas. Sistem
menggunakan terrain, prefab, dan aturan penempatan yang telah disiapkan.

## 11.2 Komponen PCG

1.  Terrain generation atau pemilihan terrain yang telah disiapkan.
2.  Penentuan elevasi dan bentuk medan.
3.  Penempatan objek lingkungan.
4.  Penempatan struktur dan outpost.
5.  Penempatan spawn point musuh.
6.  Validasi jarak dan navigasi.

## 11.3 Struktur Generasi Lingkungan

Tahapan generasi yang disarankan:

1.  Tentukan seed.
2.  Tentukan batas area dan zona.
3.  Bentuk permukaan medan menggunakan noise atau terrain template.
4.  Tentukan area yang layak untuk jalur, bangunan, dan spawn.
5.  Tempatkan objek besar seperti tebing, batu besar, dan pohon.
6.  Tempatkan objek menengah seperti semak, batu kecil, dan dekorasi.
7.  Tempatkan objek kecil seperti rumput, jamur, dan kerikil.
8.  Tempatkan struktur outpost dan desa pada area yang telah divalidasi.
9.  Tempatkan spawn point musuh.
10. Jalankan validasi navigasi dan jarak ant objek.

## 11.4 Aset Atomik Lingkungan

Untuk MVP, siapkan aset atomik inti yang dapat digunakan berulang di berbagai bagian medan. Aset dekoratif tambahan tidak perlu ditentukan sekarang dan dapat dipilih setelah layout serta kebutuhan visual setiap wilayah lebih jelas.

### Aset inti yang perlu disiapkan

- **Pohon:** satu hingga tiga variasi ukuran/bentuk.
- **Semak dan rumput:** beberapa prefab vegetasi sederhana.
- **Batu:** batu kecil, sedang, dan besar dengan bentuk bervariasi.
- **Tebing modular:** bagian atas, tengah, dan bawah untuk membentuk lereng atau dinding batu.
- **Ground cover:** material atau prefab permukaan seperti rumput, tanah, batu, dan variasi permukaan khas tiap wilayah.
- **Objek penghalang:** batang pohon tumbang atau batu besar untuk membentuk batas dan jalur.
- **Struktur sederhana:** bagian modular dasar untuk outpost atau permukiman, misalnya dinding, lantai, pagar, dan atap.

### Variasi khusus per wilayah

- **Greenwood (Goblin):** pohon, semak, rumput, batu berlumut, dan batang pohon tumbang.
- **Bloomfield (Monster Love Bomb):** rumput, bunga atau tanaman berbentuk sederhana, semak, dan batu.
- **Mycelium Hollow (Monster Fungi):** jamur kecil dan besar, batu, akar, serta ground cover lembap/berlumut.

Daftar ini adalah kebutuhan minimum untuk membangun variasi lingkungan. Tengkorak, peti, tong, reruntuhan, obor, kristal, dan dekorasi tematik lain dapat ditambahkan belakangan sesuai kebutuhan visual; semuanya bukan prasyarat sistem PCG.

## 11.5 Aturan Penempatan pada Medan Tidak Datar

Penempatan objek tidak boleh sekadar memilih koordinat X-Z secara acak.
Setiap objek harus divalidasi terhadap permukaan medan.

Aturan yang disarankan: - Gunakan raycast ke bawah untuk memperoleh
titik permukaan. - Sesuaikan posisi objek terhadap normal permukaan. -
Batasi kemiringan maksimum berdasarkan kategori objek. - Pohon dan
bangunan sebaiknya memiliki batas kemiringan lebih ketat daripada batu
kecil. - Hindari objek saling bertumpuk melalui pemeriksaan jarak atau
bounding volume. - Gunakan aturan jarak minimum dan maksimum
antarkelompok objek. - Hindari penempatan di jalur utama, area spawn,
dan area pertarungan boss. - Gunakan NavMesh atau validasi navigasi
untuk memastikan jalur tetap dapat dilalui. - Variasikan skala dan
rotasi dalam rentang yang telah ditentukan. - Jangan mengubah skala
secara ekstrem karena dapat merusak proporsi dan collider.

**Catatan teknis:** Jangan memiringkan semua objek mengikuti normal
terrain. Pohon, bangunan, tiang, dan objek vertikal umumnya perlu tetap
tegak. Penyesuaian normal lebih cocok untuk batu, rumput, dan objek yang
memang mengikuti permukaan.

## 11.6 Pengelompokan dan Distribusi

Agar hasil acak tetap terlihat teratur: - Gunakan cluster untuk vegetasi
dan bebatuan. - Gunakan density map atau noise untuk mengatur
kepadatan. - Buat exclusion zone untuk jalur, bangunan, dan arena
boss. - Gunakan aturan biome agar objek sesuai dengan wilayah. - Atur
variasi ukuran dan jarak agar tidak terlihat seperti pola grid. -
Gunakan seed agar hasil generasi dapat direproduksi saat debugging.

## 11.7 Batas PCG untuk MVP

Prioritaskan: 1. Variasi elevasi medan. 2. Penempatan pohon, batu,
semak, dan rumput. 3. Penempatan outpost dan struktur sederhana. 4.
Spawn point musuh. 5. Validasi agar area penting tetap dapat dilalui.

Tidak perlu membuat generator sungai, gua kompleks, ekosistem, atau
struktur desa yang sepenuhnya prosedural jika waktu tidak mencukupi.
Struktur besar dapat dibuat sebagai prefab lalu ditempatkan secara
prosedural.

------------------------------------------------------------------------

# 12. Dynamic Difficulty Adjustment (DDA)

## 12.1 Tujuan

DDA meningkatkan tantangan seiring perkembangan pemain. Dalam desain
ini, musuh yang ditemui kemudian dapat memiliki level lebih tinggi
setelah pemain mengalahkan sejumlah musuh.

## 12.2 Pemisahan Level dan Threat

Gunakan dua variabel berbeda:

-   **Player Level:** Berkembang berdasarkan EXP.
-   **Threat Level:** Menggambarkan tingkat ancaman wilayah berdasarkan
    progres atau jumlah musuh yang dikalahkan.

Threat sebaiknya disimpan per wilayah atau per kelompok monster. Dengan
demikian, mengalahkan banyak Goblin tidak otomatis membuat Monster Love
Bomb dan Monster Fungi ikut menjadi lebih kuat.

## 12.3 Rumus Dasar

Contoh model:

\[ EnemyLevel = BaseLevel\_{region} + ThreatLevel\_{region} \]

Kemudian batasi level dengan nilai maksimum:

\[ EnemyLevel = `\min`{=tex}(EnemyLevel, EnemyLevel\_{cap}) \]

Threat dapat meningkat berdasarkan jumlah musuh yang dikalahkan atau
milestone penaklukan.

Parameter kenaikan dan batas level harus ditentukan melalui playtesting.
Hindari scaling tanpa batas karena dapat membuat progres pemain terasa
tidak berarti.

## 12.4 Data yang Dicatat

-   Jumlah musuh yang dikalahkan per wilayah.
-   Threat Level per wilayah.
-   Level musuh yang dihasilkan.
-   Milestone boss yang telah dikalahkan.

------------------------------------------------------------------------

# 13. Resource dan Reward

## 13.1 Resource

Resource awal yang direkomendasikan: - **Meat:** Digunakan untuk
memulihkan HP. - **Monster Material:** Material yang diperoleh dari
monster dan dapat digunakan untuk kebutuhan sederhana.

Crafting kompleks tidak termasuk scope MVP.

## 13.2 Reward

Reward utama: - EXP. - Resource. - Progress penaklukan. - Akses ke
companion boss setelah recruitment.

Reward harus memiliki fungsi jelas. Hindari menambahkan banyak jenis
item yang tidak memiliki kegunaan dalam gameplay.

------------------------------------------------------------------------

# 14. UI dan UX

## 14.1 UI Utama

-   Main Menu.
-   Pause Menu.
-   HUD HP pemain.
-   HUD EXP dan level.
-   HUD HP musuh atau boss.
-   Interaction prompt.
-   Companion command menu.
-   Companion status.
-   Resource counter.
-   Tidak ada layar Victory maupun Game Over; kondisi selesai dicatat sebagai achievement tersembunyi.

## 14.2 Prinsip UI

-   Informasi HP dan EXP harus mudah terlihat.
-   Status boss harus jelas selama pertarungan.
-   Perintah companion harus dapat diberikan dengan cepat.
-   Threat Level dapat ditampilkan jika membantu pemain memahami
    peningkatan kesulitan, tetapi bukan prioritas utama.

------------------------------------------------------------------------

# 15. Audio dan Visual Effects

## 15.1 Audio

Aset audio yang dibutuhkan: - Musik latar eksplorasi. - Musik
pertarungan boss. - Suara langkah kaki. - Suara serangan. - Suara
terkena damage. - Suara monster. - Suara boss. - Suara pengumpulan
resource. - Suara level-up. - Suara recruitment. - Suara UI.

## 15.2 Visual Effects

-   Efek serangan.
-   Efek hit.
-   Efek damage.
-   Efek proyektil.
-   Efek level-up.
-   Efek recruitment.
-   Efek regenerasi boss.
-   Efek lingkungan sederhana, seperti kabut, salju, atau partikel debu.

------------------------------------------------------------------------

# 16. Arsitektur Teknis

## 16.1 Teknologi

  Bagian               Teknologi
  -------------------- -------------------------------
  Game engine          Unity
  Bahasa pemrograman   C#
  Modeling             Blender
  Navigasi NPC         Unity NavMesh
  Enemy AI             FSM
  Boss AI              Behavior Tree atau Utility AI
  Companion RL         Q-Learning
  Training RL          Python
  PCG                  Unity C#
  DDA                  Sistem rule-based di C#

## 16.2 Struktur Folder Unity

``` text
Assets/
├── Art/
│   ├── Characters/
│   ├── Environment/
│   ├── Props/
│   ├── Materials/
│   └── VFX/
├── Animations/
├── Audio/
├── Prefabs/
│   ├── Player/
│   ├── Enemies/
│   ├── Bosses/
│   ├── Companions/
│   └── Environment/
├── Scenes/
├── Scripts/
│   ├── Player/
│   ├── Enemy/
│   ├── Boss/
│   ├── Companion/
│   ├── World/
│   ├── PCG/
│   ├── DDA/
│   ├── Combat/
│   ├── Progression/
│   └── UI/
├── Data/
│   ├── EnemyStats/
│   ├── BossStats/
│   ├── Items/
│   └── RLPolicy/
└── Settings/
```

## 16.3 Modul Sistem

  Modul                 Tanggung jawab
  --------------------- --------------------------------
  PlayerController      Input dan pergerakan pemain
  PlayerCombat          Serangan dan damage pemain
  PlayerStats           HP dan atribut
  LevelSystem           EXP dan leveling
  EnemyController       Pergerakan dan perilaku musuh
  EnemyFSM              Transisi state musuh
  BossAI                Pengambilan keputusan boss
  CompanionController   Pergerakan companion
  CompanionCommand      Eksekusi perintah pemain
  RLPolicy              Inferensi kebijakan Q-Learning
  TerrainGenerator      Pembuatan atau pemilihan medan
  EnvironmentSpawner    Penempatan prefab lingkungan
  SpawnManager          Spawn musuh
  ThreatManager         Threat Level per wilayah
  DDAController         Penyesuaian level musuh
  RecruitmentManager    Proses perekrutan boss

------------------------------------------------------------------------

# 17. Rencana Produksi 30 Hari

Rencana ini merupakan target kerja, bukan jaminan bahwa semua fitur
dapat selesai. Training RL harus dimulai sejak awal secara paralel,
bukan menunggu seluruh sistem companion selesai.

  -----------------------------------------------------------------------
  Hari                                Target
  ----------------------------------- -----------------------------------
  1--3                                Setup Unity, struktur proyek,
                                      prototipe terrain, import aset inti

  4--7                                Player movement, kamera, combat,
                                      HP, damage, EXP, leveling

  8--10                               Enemy FSM dan implementasi tipe
                                      musuh dasar

  11--14                              Tiga zona, PCG medan dan penempatan
                                      objek, spawn system

  15--17                              Boss AI, boss encounter,
                                      recruitment

  18--21                              Companion controller,
                                      Follow/Attack/Defend, command menu

  1--21 (paralel)                     Simulasi Python dan eksperimen
                                      Q-Learning

  22--24                              Integrasi Q-table/policy ke Unity
                                      dan evaluasi baseline

  25--26                              DDA dan balancing awal

  27--28                              Integrasi sistem, perbaikan bug,
                                      optimasi

  29--30                              Playtesting, dokumentasi, build
                                      final, dan persiapan presentasi
  -----------------------------------------------------------------------

## 17.1 Urutan Prioritas jika Terlambat

Jika waktu tidak mencukupi, gunakan urutan prioritas berikut:

1.  Player movement dan combat.
2.  Satu tipe musuh dengan FSM yang berfungsi.
3.  Boss encounter dan recruitment.
4.  Companion yang dapat mengikuti dan menyerang.
5.  Integrasi RL sederhana dan evaluasi.
6.  Tiga zona dengan variasi lingkungan.
7.  PCG tambahan dan DDA.
8.  Dekorasi, audio, serta polish.

Jangan mengorbankan gameplay inti demi menambah jumlah aset atau variasi
lingkungan.

------------------------------------------------------------------------

# 18. Pengujian dan Kriteria Keberhasilan

## 18.1 Gameplay

-   Pemain dapat bergerak dan menyerang.
-   HP dan damage bekerja dengan benar.
-   EXP dan level bertambah sesuai reward.
-   Musuh dapat mendeteksi dan menyerang pemain.
-   Boss dapat memilih aksi sesuai kondisi.
-   Boss berubah menjadi companion setelah dikalahkan.
-   Companion dapat menerima dan menjalankan perintah.

## 18.2 AI dan Reinforcement Learning

-   FSM musuh berpindah state sesuai kondisi.
-   Boss AI memilih aksi yang valid.
-   Companion dapat menggunakan kebijakan hasil training.
-   Agen terlatih dibandingkan dengan baseline dalam skenario identik.
-   Hasil evaluasi dicatat menggunakan metrik yang konsisten.

## 18.3 PCG

-   Terrain memiliki variasi elevasi.
-   Objek lingkungan ditempatkan sesuai aturan.
-   Objek tidak menumpuk secara tidak wajar.
-   Jalur penting dan arena boss tetap dapat dilalui.
-   Spawn point tidak berada pada lokasi yang tidak valid.
-   Seed yang sama menghasilkan layout yang dapat direproduksi.

## 18.4 DDA

-   Threat Level tercatat per wilayah.
-   Kenaikan Threat memengaruhi level musuh berikutnya.
-   Threat satu wilayah tidak mengubah wilayah lain tanpa aturan
    eksplisit.
-   Level musuh memiliki batas maksimum.

------------------------------------------------------------------------

# 19. Risiko Proyek

  -----------------------------------------------------------------------
  Risiko                  Dampak                  Mitigasi
  ----------------------- ----------------------- -----------------------
  Scope terlalu besar     Fitur inti tidak        Pertahankan MVP dan
                          selesai                 batasi fitur tambahan

  RL tidak menunjukkan    Komponen AI tidak dapat Mulai simulasi sejak
  hasil belajar           dibuktikan              minggu pertama dan
                                                  bandingkan dengan
                                                  baseline

  PCG menghasilkan medan  Objek melayang,         Gunakan raycast, slope
  tidak valid             tertanam, atau jalur    limit, exclusion zone,
                          tertutup                dan validasi NavMesh

  Terlalu banyak aset     Waktu modeling dan      Reuse base mesh,
  unik                    integrasi membengkak    variasi material,
                                                  skala, dan rotasi

  Animasi tidak lengkap   Combat terasa tidak     Prioritaskan animasi
                          responsif               locomotion, attack,
                                                  hit, dan death

  DDA terlalu agresif     Pemain tidak merasakan  Gunakan cap dan uji
                          perkembangan            kurva level
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 20. Keputusan Desain yang Masih Perlu Dikonfirmasi

Bagian ini mencatat keputusan yang belum final. Rekomendasi MVP
dicantumkan agar implementasi tidak tertahan.

  -----------------------------------------------------------------------
  Pertanyaan                          Rekomendasi MVP
  ----------------------------------- -----------------------------------
  Bagaimana detail spesies pemain?   Belum ditentukan; gunakan satu model
                                      karakter untuk MVP

  Apakah setiap companion punya       Ya, tetapi tetap sediakan perintah
  spesialisasi eksklusif?             dasar yang sama

  Apakah RL mempelajari combat dan    Combat saja; gathering menggunakan
  gathering?                          aturan biasa

  Apakah companion dapat mati?        Tidak untuk MVP

  Apakah companion dapat naik level?  Tidak perlu untuk MVP

  Apakah pemain dapat menyerang       Tidak
  companion?                          

  Apakah musuh respawn?               Ya, dengan aturan sederhana

  Apakah semua outpost wajib          Tidak
  dikalahkan?                         

  Apakah semua companion dapat aktif  Tidak; satu companion aktif untuk
  bersamaan?                          MVP

  Apakah urutan wilayah linear?       Gunakan urutan sederhana agar
                                      pacing dan balancing mudah
                                      dikontrol
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 21. Penutup

*Monster Conqueror* menggabungkan third-person action RPG, enemy AI,
companion decision-making, Reinforcement Learning, Procedural Content
Generation, dan Dynamic Difficulty Adjustment dalam skala yang dibatasi
untuk proyek satu bulan.

Keberhasilan proyek tidak ditentukan oleh banyaknya fitur, melainkan
oleh berfungsinya satu rangkaian gameplay secara utuh: pemain bertarung,
berkembang, mengalahkan boss, merekrutnya, lalu menggunakan companion
tersebut untuk menghadapi tantangan berikutnya.

Karena PCG dan Reinforcement Learning merupakan dua komponen dengan
risiko teknis terbesar, keduanya harus dibuat dalam bentuk prototipe
sedini mungkin. Semua fitur tambahan harus tunduk pada prioritas
penyelesaian gameplay inti.
