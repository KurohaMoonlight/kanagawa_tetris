# Kanagawa Tetris — Rencana Eksekusi Bertahap

Dokumen ini membagi pengembangan **Kanagawa Tetris** ke dalam tahapan bertahap agar setiap modul bisa diuji dan diverifikasi sebelum lanjut ke tahap berikutnya.

---

## Tahap 1: Setup Proyek, Import Settings & Scene Dasar
**Tujuan:** Menyiapkan struktur folder, pengaturan import sprite, kamera, dan tampilan papan dasar di `SampleScene`.

- [x] Buat struktur folder skrip & prefab:
  - `Assets/Scripts/Core/`
  - `Assets/Scripts/UI/`
  - `Assets/Scripts/FX/`
  - `Assets/Prefabs/`
- [x] Atur **Sprite Import Settings** di `Assets/Art/`:
  - `Tiles/64px/*.png` → **Pixels Per Unit = `64`** (atau `128` jika pakai `Tiles/128px/`)
  - `UI/grid_cell_64.png` → **Pixels Per Unit = `64`**
  - `UI/board_frame_10x20.png` → **Pixels Per Unit = `32`** (sesuai `cell_size: 32` di `manifest.json` agar inner playfield `320×640` pas `10×20` unit)
  - `UI/panel_urushi_9slice.png` → aktifkan **9-Slice** dengan border `32` px di Sprite Editor
  - `FX/line_clear_4frames_320x48.png` → **Sprite Mode = Multiple**, slice `320×48` (4 frame vertikal)
  - `FX/particles_4x64.png` → **Sprite Mode = Multiple**, slice `64×64` (4 frame: `sunago_spark`, `sakura_petal`, `aqua_droplet`, `kintsugi_shard`)
- [x] Setup `SampleScene`:
  - Atur `Main Camera` (Orthographic, ukuran disesuaikan agar papan `10×20` unit + UI nyaman dilihat)
  - Pasang `Backgrounds/bg_kanagawa_sakura_1920x1080.png` di layer paling belakang
  - Pasang `UI/board_frame_10x20.png` dan grid cell `10×20` di tengah scene
- [x] **Verifikasi:** Masuk Play Mode — background, bingkai papan, dan grid `10×20` tampil rapi dan presisi.

---

## Tahap 2: Data Tetromino, Board & Sistem Grid
**Tujuan:** Membangun representasi data papan `10×20` dan 7 bentuk tetromino standar.

- [x] Buat `TetrominoData.cs` (`I, O, T, S, Z, J, L`):
  - Koordinat sel relatif tiap bentuk
  - Mapping ke sprite tile masing-masing (`tile_I` s/d `tile_L`)
  - Tabel rotasi & **Wall Kick (SRS)**
- [x] Buat `BoardManager.cs`:
  - Grid logika `10×20` (plus buffer baris atas untuk spawn)
  - Cek validitas posisi (`IsValidPosition`) terhadap batas papan dan blok yang sudah terkunci
  - Fungsi mengunci blok ke grid (`LockPiece`)
- [x] Buat prefab `TilePrefab` (SpriteRenderer) untuk merender sel papan secara dinamis atau via `Tilemap`.
- [x] **Verifikasi:** Papan dapat menampung dan merender blok di koordinat `(x, y)` dengan tepat.

---

## Tahap 3: Kontrol Piece, Rotasi, Drop & Ghost Piece
**Tujuan:** Membuat tetromino bisa dimainkan dengan responsif.

- [x] Buat `ActivePiece.cs`:
  - Spawn piece dengan sistem **7-Bag Randomizer** (agar distribusi 7 bentuk adil)
  - Gerak kiri/kanan dengan **DAS / ARR** (tahan tombol untuk geser cepat yang nyaman)
  - Rotasi searah & berlawanan arah jarum jam (dengan SRS Wall Kick)
  - **Gravity** (turun otomatis per interval), **Soft Drop**, dan **Hard Drop** (langsung jatuh ke bawah)
  - **Lock Delay** singkat sebelum piece terkunci permanen
- [x] Buat `GhostPiece.cs`:
  - Menampilkan bayangan posisi jatuh menggunakan `tile_ghost.png`
- [x] Hubungkan kontrol ke `InputSystem_Actions.inputactions` (atau Input System baru).
- [x] **Verifikasi:** Semua 7 bentuk bisa digerakkan, diputar (termasuk di dekat dinding), hard drop, dan ghost piece akurat.

---

## Tahap 4: Line Clear, Skor, Level & Game Over
**Tujuan:** Menyempurnakan aturan inti game Tetris.

- [x] Implementasi deteksi dan penghapusan baris penuh di `BoardManager`:
  - Mendukung Single, Double, Triple, dan Tetris (4 baris)
  - Menggeser baris di atasnya turun ke bawah
- [x] Buat `GameManager.cs`:
  - Perhitungan **Score**, **Lines**, dan **Level** (kecepatan gravity meningkat tiap naik level)
  - Kondisi **Game Over** (jika spawn terhalang) dan fungsi **Restart**
  - State **Pause / Resume**
- [x] **Verifikasi:** Baris penuh terhapus dengan benar, skor & level bertambah, dan Game Over memicu state akhir yang bersih.

---

## Tahap 5: Fitur Hold, Next Queue & UI Tema Kanagawa
**Tujuan:** Menghubungkan logika game dengan antarmuka bertema *Urushi Lacquer & Sakura*.

- [x] Tambah sistem **Next Queue** (tampilkan 1–3 piece berikutnya di `panel_next_hold.png`)
- [x] Tambah sistem **Hold Piece** (tukar piece aktif dengan slot Hold, maksimal 1× per giliran)
- [x] Bangun **HUD & Menu UI** menggunakan aset di `Assets/Art/UI/`:
  - Kartu skor, level, dan lines (`panel_tanzaku_card.png` / `panel_urushi_9slice.png`)
  - Tombol Start, Pause, Restart (`button_normal`, `button_hover`, `button_pressed`)
  - Gunakan palet warna dari `Assets/Art/manifest.json` (misal `cream_ivory` `#F0EBD7` untuk teks, `gold_bright` `#E6C384` untuk aksen)
- [x] **Verifikasi:** Next & Hold berfungsi tanpa bug, seluruh tombol UI responsif, dan layout tidak terpotong di resolusi 16:9.

---

## Tahap 6: Efek Visual (FX), Partikel & Polish
**Tujuan:** Memberikan *game feel* yang memuaskan saat bermain.

- [x] Tambahkan animasi **Line Clear** menggunakan `FX/line_clear_4frames_320x48.png` di baris yang terhapus
- [x] Tambahkan sistem partikel menggunakan `FX/particles_4x64.png`:
  - `sakura_petal` melayang lembut di background
  - `sunago_spark` / `kintsugi_shard` saat Hard Drop atau Tetris (4-line clear)
- [ ] (Opsional) Tambahkan efek audio (SFX gerak, rotasi, lock, line clear, level up, game over) & BGM
- [x] **Verifikasi:** Full playthrough dari Start → bermain → Line Clear + FX → Game Over → Restart berjalan mulus tanpa error di Console.
