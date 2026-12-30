# Daftar Aset Buatan Tim (P) dan Elemen Godot
## 3% Lagi — StopKontak (Tim StopKontak)

Dokumen ini berisi inventaris aset yang digunakan dalam pengembangan game **3% Lagi — StopKontak**, meliputi model 3D buatan internal tim, elemen visual yang dibuat langsung menggunakan Godot Engine, serta dokumentasi aset eksternal.

Pengembangan aset internal dilakukan oleh dua anggota Tim StopKontak, yaitu Rama dan Rena, menggunakan Python dan Godot Engine.

### Ketentuan Aset Berdasarkan GDD

1. Minimal aset buatan sendiri adalah `P = 10` model.
2. Batas maksimal aset eksternal adalah `E ≤ 3 × P`.
3. Target minimal aset internal telah terpenuhi dengan `10` model `.glb` aktif terpakai.
4. Komposisi aset internal terdiri dari `5` model buatan Rama dan `5` model buatan Rena.

**Status pemenuhan ketentuan:**

| Kategori | Jumlah | Keterangan |
|---|---:|---|
| Aset model 3D internal (P) | 10 | Memenuhi ketentuan minimum |
| Aset model cadangan | 1 | Tidak digunakan dalam scene |
| Aset eksternal (E) | Lihat KREDIT.md | Didokumentasikan terpisah |
| Elemen native Godot | 201 komponen | Dibuat langsung dalam Godot Engine |

## 1. Aset Buatan Rama

Lokasi: `assets/models/rama/`

| No. | Nama File | Objek / Fungsi | Status | Penggunaan |
|---|---|---|---|---|
| 1 | `kursi.glb` | Kursi ruang kelas dan belajar | Aktif | Kelas 1–4, Lorong, ruang belajar |
| 2 | `lemari.glb` | Lemari penyimpanan | Aktif | Kelas 4, Kelas 5, Lorong, ruang belajar |
| 3 | `meja_dosen.glb` | Meja dosen atau pengajar | Aktif | Kelas 1–4, Lorong |
| 4 | `stopkontak.glb` | Stopkontak dinding sebagai objek interaksi utama | Aktif | Kelas 1–5, Lorong, ruang belajar |
| 5 | `tumpukan_kardus.glb` | Properti dan rintangan lingkungan | Aktif | Kelas 3, Lorong, ruang belajar |

**Total aset buatan Rama: 5 model `.glb`.**

## 2. Aset Buatan Rena

Lokasi: `assets/models/rena/`

| No. | Nama File | Objek / Fungsi | Status | Penggunaan |
|---|---|---|---|---|
| 1 | `charger.glb` | Charger laptop yang muncul pada akhir permainan | Aktif | ruang belajar |
| 2 | `lampu_meja.glb` | Lampu meja dan dekorasi | Aktif | Lorong, ruang belajar |
| 3 | `meja_belajar_2.glb` | Meja belajar mahasiswa | Aktif | Kelas 4, Kelas 5, ruang belajar |
| 4 | `papan_arah.glb` | Papan penunjuk arah ruangan | Aktif | PapanArah |
| 5 | `rak_buku.glb` | Rak buku kelas dan perpustakaan | Aktif | Kelas 1, Kelas 2, Kelas 4, Kelas 5, ruang belajar |

**Total aset buatan Rena: 5 model `.glb`.**

### Catatan Aset Cadangan

Terdapat satu model tambahan yang tidak termasuk dalam perhitungan aset aktif:

- `meja_belajar.glb`: versi awal meja belajar yang tidak digunakan dalam scene karena telah digantikan oleh `meja_belajar_2.glb`.

Dengan demikian, jumlah keseluruhan file model internal adalah 11 model, tetapi hanya 10 model yang aktif digunakan dalam permainan.

## 3. Elemen yang Dibuat Langsung di Godot Engine

Selain model 3D berbentuk `.glb`, tim juga mengembangkan elemen lingkungan, pencahayaan, material, dan antarmuka secara langsung menggunakan Godot Editor.

Elemen-elemen ini tersimpan sebagai node atau subresource dalam file scene `.tscn`, sehingga tidak dihitung sebagai aset model `.glb` maupun aset eksternal.

| No. | Komponen Godot | Jumlah | Fungsi |
|---|---|---:|---|
| 1 | `CSGBox3D` | 122 | Struktur bangunan, dinding, lantai, plafon, partisi, dan podium |
| 2 | `StandardMaterial3D` | 33 | Material warna dinding, lantai, plafon, karpet, dan permukaan ruangan |
| 3 | `ProceduralSkyMaterial` dan `DirectionalLight3D` | 1 | Lingkungan langit senja dan pencahayaan matahari utama |
| 4 | `OmniLight3D` | 27 | Pencahayaan area kelas, lorong, dan perpustakaan |
| 5 | `StyleBoxFlat` dan `SystemFont` | 18 | Tampilan HUD, progress bar, crosshair, notifikasi, menu pause, layar akhir, dan tombol main menu |

**Total elemen native Godot: 201 komponen.**

Catatan: jumlah di atas mengikuti inventaris komponen yang dicatat tim. Angka tersebut merupakan jumlah komponen/node dan subresource, bukan jumlah file aset terpisah.

## 4. Aset Eksternal

Aset eksternal merupakan aset yang diperoleh dari sumber pihak ketiga dan digunakan untuk mendukung pengembangan lingkungan serta elemen permainan.

Daftar aset eksternal mencakup nama aset, sumber unduhan, dan informasi lisensinya.

Dokumentasi lengkap dapat dilihat pada:

[`assets/eksternal/KREDIT.md`](../eksternal/KREDIT.md)

Jumlah aset eksternal (`E`) dicatat berdasarkan inventaris pada dokumen tersebut.

## 5. Ringkasan Distribusi Aset

| Kategori | Jumlah |
|---|---:|
| Model 3D buatan Rama | 5 |
| Model 3D buatan Rena | 5 |
| **Total model 3D internal aktif (P)** | **10** |
| Model internal cadangan | 1 |
| Elemen native Godot | 201 |
| Aset eksternal (E) | Lihat `KREDIT.md` |

### Kesimpulan

Pengembangan game **3% Lagi — StopKontak** telah memenuhi ketentuan minimal pembuatan aset internal berdasarkan GDD, yaitu sebanyak 10 model 3D `.glb` yang aktif digunakan dalam permainan.

Kontribusi aset internal dibagi secara merata antara dua anggota tim, masing-masing menghasilkan lima model 3D.

Selain itu, tim juga membuat 201 komponen visual dan lingkungan secara langsung menggunakan Godot Engine, yang mencakup struktur bangunan, material, pencahayaan, dan elemen antarmuka permainan.

Aset eksternal didokumentasikan secara terpisah melalui `assets/eksternal/KREDIT.md` untuk memastikan sumber dan lisensi penggunaannya tercatat dengan jelas.