# Rigging Playbook — Karakter Humanoid Blender → Unity

Berlaku untuk karakter humanoid apa pun di project ini, tidak bergantung pada ada/tidaknya
cape, pedang, atau aksesori lain. Angka contoh diambil dari karakter knight
(`Assets/material` + `Armature`, 10.185 vertex) tapi hanya sebagai orde besaran.

## 0. Tooling
Blender MCP addon di `127.0.0.1:9876`, kirim JSON `{"type":"execute_code","params":{"code":...}}`
lewat TCP. Jalankan sebagai skrip file dan `json.dumps` hasilnya — jauh lebih andal daripada
`bpy.ops` interaktif.

`get_viewport_screenshot` sering tidak men-draw mesh setelah topologi/rig diubah. Untuk
verifikasi visual, render pakai kamera sementara (`BLENDER_WORKBENCH`, ortho, ~560×720),
lalu hapus kamera itu lagi.

## 1. Ringankan mesh (urutan penting)

| Langkah | Efek di karakter knight |
|---|---|
| `Merge by Distance` 0.0001 | 2.552 pulau → 4, edge terbuka 34.724 → 56 |
| `Delete Loose` + `Interior Faces` | buang pelat armor yang saling menembus |
| `Decimate` Collapse 0.3–0.5, Triangulate on | 46.160 → 21.111 tris |
| Apply modifier (`Ctrl+A`) | statistik & viewport jadi sama |

- **Jangan `Voxel Remesh`** kalau tekstur mau dipakai: UV hilang, harus bake ulang.
- Area yang harus tetap detail: batasi Decimate lewat Vertex Group.
- Sisi Unity: tekstur 4K→2K, Mesh Compression Medium, Read/Write off, LOD Group.
- Tekstur: base color = sRGB; `_normal` / `_roughness` / `_metallic` = **Non-Color**.

## 2. Ukur karakter dulu, jangan berasumsi

Semua langkah di bawah butuh ini. Tanpa ini, bone Left/Right bisa tertukar dan filter
wilayah jadi sembarangan.

- **Arah hadap.** Cari klaster sepatu di `z` rendah; vektor dari pusat ankle ke ujung sepatu
  = arah depan. Untuk karakter yang duduk/pose aneh, pakai klaster hidung/wajah sebagai gantinya.
- **Kiri/kanan.** Dengan Z-up: `left = up × forward`. Karakter knight: forward `-Y`, jadi
  left `+X`. Kalau Left/Right tertukar, animasi Mixamo tetap jalan tapi mirror-nya salah —
  bug yang mahal ditemukan belakangan.
- **Simetri.** Bandingkan bbox `x` kiri vs kanan. Kalau pose-nya asimetris, ukur tiap sisi
  sendiri, jangan mirror otomatis.
- **Titik sendi.** Slice silhouette per 0.04 di `z`, klaster `x` dengan gap > 0.045. Abaikan
  geometri non-tubuh saat tracing (filter `y` yang cukup sempit di sekitar inti tubuh), lalu
  kalibrasi dengan render ortografi yang `ortho_scale`-nya diketahui.

## 3. Pasang armature

**Automatic Weights (Bone Heat) gagal senyap di mesh hasil generate.** Blender hanya mencetak
`Warning: Bone Heat Weighting: failed to find solution for one or more bones` di console,
vertex group terbentuk dengan nama benar, modifier benar, tapi semua group kosong (0 weight).
Penyebabnya topologi: edge non-manifold (dipakai 3+ face) sisa `Merge by Distance` dan edge
terbuka. Satu edge bercabang sudah cukup menggagalkan solver untuk semua bone.

**Jalan yang bekerja: weighting manual geometris.**

1. Ambil posisi world: `mw @ v.co`.
2. Hitung jarak ke setiap bone sebagai segmen garis, ambil dua bone terdekat. Kalau bone kedua
   jauh (>1.45× jarak pertama) beri 100% ke yang terdekat, kalau tidak blend proporsional
   (`w1 = d2/(d1+d2)`). Ini menghasilkan transisi halus tanpa seam di sendi.
3. Blend `smoothstep` di sekitar sendi untuk bagian yang harus lentur:

```python
def smoothstep(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)

w_lower = smoothstep((JOINT_Z + 0.02 - p.z) / BAND)   # BAND ≈ 0.08 × tinggi badan
vg_lower.add([v.index], w_lower, 'REPLACE')
vg_upper.add([v.index], 1.0 - w_lower, 'REPLACE')
```

4. Normalisasi: total weight tiap vertex harus 1.0.

### Objek non-tubuh (cape, pedang, sayap, ekor, jubah, tas, rambut panjang)

Jangan ditebak dari nama atau dari asumsi bahwa karakternya punya aksesori tertentu.
**Deteksi, lalu putuskan.**

Setelah weighting awal, audit jarak: untuk tiap vertex, hitung jarak ke bone yang meng-assign
dirinya. Kumpulan vertex yang jaraknya jauh di luar distribusi normal — apalagi yang membentuk
pulau atau bbox terpisah dari inti tubuh — adalah attachment. Laporkan daftarnya (jumlah vertex
+ bbox) sebelum memutuskan.

Aturan penugasan:

- **Kaku** (pedang, perisai, helm dipegang/dipasang, tas): 100% ke satu bone — tangan, kepala,
  atau punggung. Jangan pernah biarkan nearest-bone memutuskan benda yang ujungnya jatuh dekat
  kaki atau tangan lain.
- **Panjang & fleksibel** (cape, jubah, ekor, rambut): blend ke rantai `Hips → Spine → Spine1 →
  Spine2 → Neck` berdasarkan `z`, jadi ikut menekuk bersama torso. Rigid 1 bone membuatnya
  terlihat seperti papan.
- **Kain yang menyeberangi dua kaki** (rok, tabard, kain pinggang): ke `Hips` (+`Spine`), jangan
  ke leg bones. Kalau masuk leg, kain akan terbelah dua saat kaki terbuka.

### Jebakan umum

- Filter wilayah harus punya **batas bawah dan atas di semua sumbu**. Batas satu sisi saja
  membuat geometri di belakang ikut tertangkap.
- Radius tangkap bone lebih longgar dari perkiraan: armor/rambut menonjol keluar.
- Vertex di sumbu tengah (`x ≈ 0`) rawan diambil bone yang salah; paksa ke chain yang benar.
- Objek yang menempel dekat kaki hampir selalu salah kalau diserahkan ke nearest-bone.

## 4. Skeleton humanoid (Mixamo)

Nama dan hierarki persis Mixamo supaya retargeting 1:1. 22 bone; jari tangan, rahang, dan mata
tidak diperlukan.

```
mixamorig:Hips
├── Spine → Spine1 → Spine2
│                      ├── Neck → Head
│                      ├── LeftShoulder  → LeftArm  → LeftForeArm  → LeftHand
│                      └── RightShoulder → RightArm → RightForeArm → RightHand
├── LeftUpLeg  → LeftLeg  → LeftFoot  → LeftToeBase
└── RightUpLeg → RightLeg → RightFoot  → RightToeBase
```

Proporsi knight dalam fraksi tinggi badan `H` (portabel antar karakter, `x` = offset lateral):

| Sendi | z | x |
|---|---|---|
| Hips | 0.416H | 0 |
| Spine / Spine1 / Spine2 | 0.49H / 0.567H / 0.642H | 0 |
| Neck / Head / HeadTop | 0.736H / 0.803H / 0.954H | 0 |
| Shoulder | 0.708H | ±0.14H |
| Elbow | 0.538H | ±0.23H |
| Wrist | 0.411H | ±0.27H |
| UpLeg (socket) | 0.416H | ±0.08H |
| Knee | 0.230H | ±0.13H |
| Ankle | 0.041H | ±0.13H |

Roll: `calculate_roll(GLOBAL_POS_Z)` cukup untuk semua arah bone.

Rest pose rig ini A-pose, Mixamo T-pose. **Jangan copy action Mixamo mentah-mentah** ke rig
ini — offset rest pose bikin hasil meleset. Untuk Unity: set Rig = **Humanoid**, bone ter-map
otomatis dari nama `mixamorig:*`, retargeting ditangani muscle space.

## 5. Verifikasi (jangan lapor selesai tanpa ini)

- Tiap bone punya vertex > 0, total weight tiap vertex = 1.0, hitung yang tidak ternormalisasi.
- Uji deformasi: snapshot posisi vertex, putar beberapa `pose_bone` ke sudut ekstrem, hitung
  vertex yang bergerak + `max_delta`. Klasifikasikan per wilayah (kiri/kanan/atas/objek
  non-tubuh) — wilayah yang tidak seharusnya bergerak harus 0.
- Render 2 sudut (depan + 3/4) dengan pose ekstrem: cari vertex meledak, bagian terlepas,
  atau kain/aksesori yang ikut bone salah.
- Reset pose ke identity; mesh harus identik dengan sebelum di-rig.
- Ingatkan user `Ctrl+S` — scene ini sering belum pernah disimpan.
