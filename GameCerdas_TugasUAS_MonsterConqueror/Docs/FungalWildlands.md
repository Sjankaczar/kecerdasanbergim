# Fungal Wildlands

## Integrasi

Fungal Wildlands memakai generator yang sudah ada di `Assets/Scripts/PCG/WorldGenerator.cs`.
Territory partition Voronoi, heightmap Perlin, road A*, hutan, penempatan musuh, dan bake NavMesh
tetap dikerjakan oleh alur lama. `FungiBiomeBuilder` menambahkan prefab fungi hanya pada satu
`areaId`; nilai awalnya Area 3 (`territoryAreaId = 2`). Area lain tetap menggunakan bangunan dan
vegetasi generik.

Warna tanah fungi dan lantai hutannya hanya diterapkan di territory itu. Mask hutan, clearance
jalan/desa/posko, pengecekan lereng, variasi skala, dan pilihan prefab menggunakan seed dunia
agar hasilnya deterministik. Dekorasi memasang `NavMeshModifier.ignoreFromBuild`, sehingga bentuk
mesh kecil tidak memecah permukaan navigasi. Rumah, menara, batu besar, dan jamur pohon memakai
collider sederhana.

Desa fungi mengganti rumah kubus generik dengan enam posisi rumah yang sudah dihitung generator,
satu rumah chieftain, perimeter akar, dan gerbang pada sisi jalan terdekat. Arena boss memakai lantai
jamur di tengah desa, dengan empat pilar kristal bioluminesen CC0 di sekelilingnya. Titik tengah lantai
dikosongkan dan menjadi titik spawn `FungiBoss_MyceliumWarden`; fountain dan bangku berada di luar
lantai duel. Posko pada territory fungi memakai rumah jamur, menara, pagar akar tiga sisi, gerbang, dan
props. Penempatan hutan memakai sel hutan dari generator, bukan posisi yang ditempel manual di
scene. Semua objek tambahan berada di bawah `LevelRoot/Fungal_Wildlands`, sehingga ikut dibersihkan
saat seed diganti.

## Prefab dan material

Editor factory `Assets/Editor/FungiAssetFactory.cs` membuat ulang asset yang belum ada. Prefab
dirakit dari mesh primitive Unity dengan material bersama bergaya low-poly; material disetel agar
bisa di-instantiate. Ini adalah model rakitan sederhana untuk MVP, bukan hasil ekspor Blender atau
model tekstur buatan tangan. MCP Blender dicoba, tetapi addon Blender tidak tersambung ke servernya.

Prefab ada di `Assets/Prefabs/Biomes/Fungi/`:

- Vegetasi: empat giant mushroom, tiga mushroom cluster, tiga fungal plant.
- Batu: tiga variasi rock.
- Bangunan: dua huts dan satu chieftain house.
- Struktur: root fence, gate, watchtower, dan barrier.
- Props: lantern, spore pod, crate, dan stump.
- Arena boss: pilar dari model Alien Crystal Cluster CC0 oleh Mint, dan spring dari Rock Bubbling
  Fountain CC0 oleh Mint. Sumber dan lisensi tercatat di `Assets/Art/Biomes/Fungi/External/ASSET_CREDITS.md`.

Lima material bersama ada di `Assets/Art/Biomes/Fungi/Materials/`. Pengaturan warna, daftar prefab,
densitas, jarak minimum, toleransi lereng, serta area target disimpan pada
`Assets/Resources/FungiBiomeConfig.asset`, yang dicari runtime oleh `WorldGenerator`.

## Enemy Fungi

Tiga prefab enemy dibuat di `Assets/Prefabs/Biomes/Fungi/Enemies/` berdasarkan referensi konsep:

- `FungiEnemy_Sporeling`: kecil dan relatif imut; 5 spawn, 45 HP, damage 6.
- `FungiEnemy_Capmauler`: sedang, bertanduk dan menyerang dengan gigitan; 3 spawn, 125 HP, damage 12.
- `FungiBoss_MyceliumWarden`: boss ungu terbesar dengan mahkota jamur dan sulur; maksimal 1 spawn, 520 HP, damage 20.

Semua prefab memakai health bar, NavMesh patrol/chase, melee AI, dan reward EXP. Factory
`Assets/Editor/FungiEnemyAssetFactory.cs` membuat prefab dan materialnya lewat menu **Monster
Conqueror > Fungi > Generate Enemy Prefabs**. Model saat ini adalah blockout low-poly dari mesh
primitive Unity, supaya ukuran dan siluet bisa langsung diuji; mesh sculpt khusus, rig, serta animasi
belum dibuat.

## Mengubah konfigurasi

Pilih `FungiBiomeConfig.asset` di Unity Inspector:

- `enabled`: mengaktif/nonaktifkan biome fungi.
- `territoryAreaId`: `0`, `1`, atau `2` untuk Area 1, Area 2, atau Area 3.
- `terrainColor` dan `forestFloorColor`: warna tanah territory dan lantai hutan fungi.
- Array prefab: ganti atau tambah variasi untuk tiap kelompok.
- Nilai placement: atur peluang spawn, jarak objek besar, clearance jalan/desa, skala, dan lereng.

## Menjalankan

1. Buka `Assets/Scenes/SampleScene.unity` di project Monster Conqueror.
2. Tunggu import asset dan kompilasi selesai.
3. Tekan **Play**. Territory Area 3 akan memakai fungi secara default.
4. Gerak dengan WASD atau tombol panah; arah gerak mengikuti kamera. Tahan klik kanan dan gerakkan
   mouse untuk memutar kamera.
5. Tekan **R** untuk regenerasi dengan seed berikutnya.

## EXP HUD

Setelah player dibuat atau ditemukan oleh `ForestEnemySpawner`, HUD EXP muncul di bawah tengah
layar. Bar menampilkan level dan XP saat ini terhadap ambang level berikutnya. Komponen
`PlayerExperience` mulai pada Level 1 dengan ambang 100 XP; ambang naik 50 XP tiap level.
Sistem combat/quest dapat memberi XP melalui `PlayerExperience.AddExperience(amount)`.
Project belum memiliki event musuh kalah, jadi XP belum bertambah otomatis dari musuh.

![EXP HUD in Play Mode](ExperienceBar_Runtime.png)

Jika asset perlu dibuat ulang pada clone project yang masih memiliki factory tetapi belum memiliki
asset fungi, jalankan menu **Monster Conqueror > Fungi > Generate Fungal Wildlands Assets**.

## Validasi

- Unity `6000.6.0f1`, URP `17.6.0`, dan AI Navigation `2.0.14`.
- Script recompile Unity Pipeline selesai tanpa error.
- Play Mode menghasilkan dunia dan NavMesh pada seed `12345` sampai `12350`.
- Keenam seed melaporkan tiga desa, 12 posko, serta jumlah jalan dan sel hutan yang berubah sesuai
  seed.
- Pemeriksaan runtime menemukan satu `Fungal_Wildlands` root setelah regenerasi; tidak ditemukan
  akumulasi root biome.
- Pada seed `12350`, terdapat tujuh enemy, 16 giant mushrooms, dan 15 rock; jarak XZ minimum dari
  enemy ke giant mushroom terdekat sekitar 3.34 m dan ke rock sekitar 2.27 m.
- Visual diperiksa lewat Game View dengan giant mushrooms, cluster, batu, tanaman, dan tanah ungu.
- Belum diverifikasi: jalur companion AI (belum ada di project), akses navigasi ke chieftain/posko
  tertentu, dan build Player. Bake NavMesh Runtime sukses; pengujian tiga seed tidak membuktikan
  semua lokasi bebas dari overlap di seluruh enam seed.

![Runtime Fungal Wildlands](FungalWildlands_Runtime.png)
