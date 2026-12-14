# Monster Conqueror

Jalankan SampleScene. Mulai di Love Bomb, lanjut Goblin, lalu Fungi.
Kalahkan boss untuk membuka wilayah, lalu dekati boss dan tekan E untuk merekrut.
Q membuka roster. Pilih satu companion dan perintahnya. Follow menjaga jarak dekat
(2,5 unit), Attack mengejar musuh hingga 14 unit dengan prioritas target pemain,
Defend memprioritaskan musuh terdekat pemain dalam 6 unit. Companion yang kalah
pulih setelah 15 detik. F3 membuka panel pengembang. Menu ini tidak menjeda waktu.

R membuat dunia baru dan mereset roster, threat, zona dan boss. Level dan material
pemain tetap selama sesi. Rekrut Fungi lewat E untuk mengakhiri encounter dan
menyimpan achievement lokal MonsterConqueror.Hidden.Fungi. Tombol debug untuk
menandai status rekrutmen tidak memberi achievement.

**Meat dan pemulihan HP**

Ada satu paha ayam bercahaya di dekat checkpoint awal Love Bomb. Setiap
musuh biasa yang kalah juga menjatuhkan satu Meat selama 90 detik. Dekati
item lalu tekan E untuk menyimpannya. Jika ada boss yang bisa direkrut di
dekat item, E mendahulukan recruitment. Tekan H untuk memakan satu Meat
dan memulihkan 30% HP maksimum. Meat tetap tersimpan saat HP penuh atau
pemain mati. Jumlah Meat dan material ditampilkan di bawah bar EXP.

Setiap musuh biasa memberi satu material dan satu threat wilayah. Kemenangan
boss menambah lima threat lokal dan lima di wilayah berikutnya. Level musuh
biasa saat spawn adalah 1 + floor(threat / 5), maksimum 10. Satu kelompok
mengikuti parent di spawner. Boss dikecualikan dari respawn kelompok.

## Latihan dan pengujian

Dari root proyek jalankan `python Tools/train_companion.py` untuk melatih ulang
30.000 episode dan menulis Assets/Resources/CompanionPolicy.json. Setiap baris
Q memakai indeks 4 * HP rendah + 2 * bahaya + cooldown dodge aktif.
Aksi 0 menyerang, 1 parry, 2 dodge. Jika JSON tidak valid, companion menangkis
saat bahaya dan menyerang pada kesempatan lain.

Evaluasi menggunakan 5.000 duel berpasangan dengan musuh yang sama untuk
masing-masing kebijakan. Simulator memakai interval 0,6 detik dan tidak
memodelkan NavMesh, banyak lawan, animasi atau bantuan pemain. Hasilnya
tidak mengukur tingkat kemenangan di Unity.

Untuk pengujian otomatis saat proyek tertutup jalankan Unity Editor dengan
`-batchmode -nographics -projectPath <root> -executeMethod CampaignSmoke.Run`.
Tes masuk Play Mode dan keluar sendiri. Pengujian memeriksa checkpoint dan boss
pada tiga seed, lalu respawn pemain, pembukaan zona, roster dan respawn kawanan
pada seed terakhir. Tes berhenti sebelum achievement agar data lokal tidak berubah.

## Uji dari spawn sampai tamat

Dalam Play Mode SampleScene baru, jalankan `NormalRun.Run();` lewat Unity Pipeline
script eval. Pilot Editor memakai posisi boss, jalur NavMesh, dan waktu telegraph
untuk memilih input WASD, lompat, serangan ringan J, dan interaksi E. Jangan
beri input manual selama tes. Rekrutmen terakhir menyimpan achievement lokal.
Lihat log NORMAL untuk hasil. Batas waktu 420 detik.

| Seed | Queen | Goblin | Fungi | Jarak horizontal | Damage pemain | Mati | HP akhir |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 12345 | 33,9 s | 77,1 s | 109,7 s | 313,1 | 86 | 0 | 44/140 |
| 12346 | 36,8 s | 73,9 s | 126,4 s | 408,7 | 0 | 0 | 140/140 |

Waktu kumulatif dalam game untuk masing-masing rekrutmen. Kedua percobaan
mulai dengan 100 HP, ATK 12, DEF 2 dan stamina 100. Pemain mencapai level 5
dengan tiga boss dalam roster. Queen memakai HP 260, DEF 2 dan ATK 13.
Pilot memakai informasi yang lebih presisi daripada pemain manusia. Dua run
ini menguji keterjangkauan dan alur progres, bukan estimasi win rate.

## Uji eksplorasi dengan reaksi tertunda

Di Play Mode baru, jalankan `ExplorationRun.Run(481);` melalui script eval untuk
seed dunia 12345. Pengujian kedua memakai seed dunia 12346 dan parameter 482.
Parameter metode mengendalikan variasi input. Urutan frame dan gerakan AI
dapat membuat hasil berbeda. Tes bermain lewat keyboard virtual hingga tamat
atau 720 detik, termasuk penyimpanan achievement lokal saat berhasil.

Pilot memilih titik berdasarkan kerapatan jalan di tekstur peta dan wilayah.
NavMesh membantu menentukan arah jalan. Pilot mengenali collider boss lewat
pemeriksaan jarak sekitar 21 unit, arah hadap dan raycast. Dalam jarak 5 unit
ia juga menyadari objek di samping atau belakang. Pilot mengingat titik
terakhir terlihat. Untuk menghindar ia memeriksa titik garis peringatan
yang tampak, tanpa membaca hitungan waktu serangan. Keputusan diambil tiap
105–175 ms, jeda respons tambahan 270–550 ms, peluang abaikan sinyal 20%.
Ini model persepsi geometris, belum dikalibrasi dengan data pemain manusia.

| Dunia | Wilayah | Pencarian (s) | Terlihat hingga rekrut (s) | HP setelah rekrut | Kematian di tahap ini |
| --- | --- | ---: | ---: | ---: | ---: |
| 12345 | Queen | 2,0 | 44,4 | 94/120 | 1 |
| 12345 | Goblin | 21,7 | 39,7 | 89/130 | 1 |
| 12345 | Fungi | 36,5 | 32,8 | 10/140 | 0 |
| 12346 | Queen | 5,3 | 51,3 | 107/120 | 1 |
| 12346 | Goblin | 17,4 | 23,5 | 3/130 | 0 |
| 12346 | Fungi | 158,8 | 43,6 | 29/140 | 1 saat mencari |

Waktu dihitung sejak spawn atau rekrutmen sebelumnya. Durasi setelah terlihat
termasuk mendekat, percobaan ulang dan interaksi E. Keduanya tamat level 5,
tiga boss direkrut, nol musuh aktif. Run pertama berlangsung 177,3 detik
(648 unit horizontal, 334 damage diterima, 10/47 sinyal diabaikan). Run kedua
berlangsung 300 detik (1152 unit, 321 damage, 8/51 sinyal diabaikan).

Prioritas eksperimen berikutnya adalah petunjuk wilayah kasar untuk Fungi,
pemulihan terbatas setelah merekrut boss, dan pengujian toleransi kesalahan
pada Queen. Ubah satu faktor per percobaan. Statistik runtime tetap pada versi
sebelumnya agar kedua profil pilot dapat dibandingkan.
