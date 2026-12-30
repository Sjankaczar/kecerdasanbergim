# Kebutuhan UI — Monster Conqueror

Dokumen ini merangkum elemen UI yang diperlukan untuk MVP berdasarkan `Monster_Conqueror_Implementation_Plan.md`, serta usulan indikator pendukung agar status aksi dan gameplay mudah dipahami. Penanda **[Plan]** berarti disebut langsung atau diwajibkan oleh implementation plan. **[Usulan]** berarti pelengkap UI yang disarankan; bentuk dan penempatannya masih dapat ditentukan saat implementasi.

## 1. HUD saat bermain

- **HP pemain** — tampilkan HP saat ini terhadap maksimum dan berikan feedback saat menerima damage atau heal. **[Plan]**
- **Stamina pemain** — tampilkan nilai saat ini terhadap maksimum, perubahan saat digunakan, serta pemulihannya. Stamina adalah atribut player; heavy attack dan dodge dapat menggunakannya sesuai aturan balancing final. **[Plan: atribut dan mekanik; Usulan: bar HUD]**
- **Level dan EXP pemain** — tampilkan level, EXP saat ini, ambang/progres menuju level berikutnya. **[Plan]**
- **HP target** — tampilkan HP musuh atau boss yang sedang menjadi target/bertarung. **[Plan]** Untuk musuh biasa, indikator dapat dibatasi pada target atau jarak tertentu agar layar tidak penuh. **[Usulan]**
- **Prompt interaksi kontekstual** — tampilkan aksi dan tombol yang tersedia saat dekat objek, resource, atau boss yang dapat direkrut. **[Plan]**
- **Penghitung resource** — tampilkan jumlah Meat dan Monster Material. Meat digunakan untuk pemulihan HP dan Monster Material untuk upgrade atribut sederhana. **[Plan]**
- **Status companion aktif** — tunjukkan companion yang sedang aktif dan status/perintahnya, misalnya Follow, Attack, atau Defend. **[Plan]**
- **Feedback aksi dan kondisi** — beri feedback yang terbaca untuk serangan/hit, penggunaan atau stamina tidak cukup, pengumpulan resource, level-up, recruitment, perintah companion, serta barrier/zona terkunci bila relevan. **[Plan: feedback aksi penting; Usulan: rincian indikator]**
- **Kesiapan heavy attack dan dodge** — bila mekanik memakai cooldown, tampilkan cooldown atau status siap. Bila mekanik hanya memakai stamina, bar stamina dan feedback saat stamina tidak cukup dapat menjadi indikatornya. **[Usulan; mengikuti aturan mekanik final]**
- **Threat Level per wilayah** — boleh ditampilkan sebagai informasi tambahan, tetapi tidak wajib. Jika tidak ditampilkan, progres ancaman tetap perlu dipahami lewat feedback gameplay. **[Plan: opsional]**

## 2. Petunjuk kontrol

Sediakan petunjuk tombol untuk aksi berikut, misalnya pada HUD awal, layar bantuan, atau Pause Menu:

- Gerak dan kontrol kamera.
- Serangan biasa dan heavy attack.
- Dodge dan sprint.
- Interaksi/pengumpulan resource/recruitment.
- Membuka menu perintah/roster companion (**Q** menurut keputusan plan).
- Pause.

Implementation plan meminta input aksi dipisahkan dengan jelas, tetapi belum menetapkan seluruh pemetaan tombol final. Tampilkan pemetaan yang benar-benar dipakai game; jangan mengunci tombol pada dokumen ini sebelum implementasi kontrol diputuskan.

## 3. Menu dan layar

- **Main Menu** — titik awal untuk masuk ke permainan dan mengakses pilihan dasar. **[Plan]**
- **Pause Menu** — menghentikan simulasi gameplay saat terbuka dan tetap menerima input UI untuk melanjutkan permainan. **[Plan]**
- **Menu roster/perintah companion** — dibuka/ditutup dengan **Q**; memilih satu companion aktif dari roster dan memberi perintah Follow, Attack, atau Defend. Companion lain dalam roster nonaktif. **[Plan]**
- **Panel upgrade atribut** — memilih atribut yang ditingkatkan, menampilkan biaya Monster Material dan saldo, memvalidasi kecukupan saldo, serta memberi feedback hasil pembelian. Biaya meningkat bertahap pada pembelian berikutnya. **[Plan]**
- **Panel Developer Mode** — alat pengembangan dalam game untuk mengatur level/EXP, atribut, material, status boss/roster, threat, dan zona terbuka. Bukan bagian dari HUD pemain biasa. **[Plan]**

## 4. Layar yang tidak dibuat untuk MVP

- Tidak ada layar **Victory** atau **Game Over**.
- Perekrutan boss Fungi dicatat sebagai achievement tersembunyi tanpa layar atau notifikasi tamat.

## 5. Prinsip tata letak

- Informasi penting harus terbaca pada resolusi target dan tidak menutupi aksi permainan.
- Bedakan informasi permanen (HP, stamina, level/EXP, resource) dari informasi kontekstual (HP target, prompt interaksi, feedback sementara).
- Tampilkan hanya indikator aksi yang sesuai dengan aturan mekanik yang aktif: bar stamina untuk biaya stamina, atau cooldown bila memakai cooldown.
- Perubahan nilai dan status penting perlu memiliki feedback visual yang jelas.

## 6. Rujukan

Rincian kebutuhan gameplay terdapat pada bagian Tahap 1 (player, atribut, combat, EXP/level), Tahap 3 (roster dan perintah companion), Tahap 7 (threat), serta Tahap 8 (resource, UI, audio, VFX, dan hasil permainan) di `Monster_Conqueror_Implementation_Plan.md`.
