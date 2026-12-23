# Aplikasi String, Anagram & Perhitungan Diskon

---

## 1. Cara menjalankan

### Prasyarat
- [.NET SDK 8](https://dotnet.microsoft.com/download) (atau lebih baru)
- Untuk mode database penuh: SQL Server / LocalDB (bawaan Visual Studio) + SSMS — lihat §3. Tanpa SQL Server, aplikasi tetap jalan penuh dalam **mode demo InMemory**.

### Mode demo (langsung jalan, tanpa database) — default

```bash
cd StringAnagramDiscountApp
dotnet run --project src/StringAnagramDiscount.Api
```

Lalu buka **http://localhost:5080** (UI) · **http://localhost:5080/swagger** (dokumentasi API).

> Mode demo memakai `Database:Provider = "InMemory"` di `appsettings.json`: data transaksi tersimpan di memori dan hilang bila aplikasi berhenti. Logika perhitungan & penomoran Transaksi ID sama persis dengan mode SQL Server.


## 2. Mode SQL Server (penuh)

1. Jalankan kedua skrip di **SSMS** (atau `sqlcmd`), secara berurutan:
   - `database/01_CreateDatabaseAndTables.sql` — membuat database `DiskonDb`, tabel `TransaksiDiskon` & `CounterTransaksiHarian`
   - `database/02_StoredProcedure_usp_SimpanTransaksiDiskon.sql` — stored procedure penomoran + penyimpanan atomik
2. Ubah `appsettings.json`:
   ```json
   "Database": { "Provider": "SqlServer" },
   "ConnectionStrings": {
     "SqlServer": "Server=(localdb)\\MSSQLLocalDB;Database=DiskonDb;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
   Atau tanpa mengedit file — lewat environment variable saat menjalankan:
   ```bash
   # Windows (PowerShell)
   $env:Database__Provider="SqlServer"
   # Linux/macOS
   Database__Provider=SqlServer dotnet run --project src/StringAnagramDiscount.Api
   ```
   Sesuaikan connection string bila memakai SQL Server bernama (`.\SQLEXPRESS`), autentikasi SQL, atau Docker.
3. Jalankan aplikasi seperti biasa. Setiap klik **"Hitung & Simpan Diskon"** kini menulis satu baris ke `dbo.TransaksiDiskon` lewat `dbo.usp_SimpanTransaksiDiskon`, dengan Transaksi ID `yyyyMMdd_00001` yang unik (running number reset harian, aman saat banyak request bersamaan).

Cek provider aktif kapan pun di `GET /api/health`.

---

## 3. API

| Method | Endpoint | Contoh |
|---|---|---|
| POST | `/api/string/transform` | `{"input":"BA3&H-M"}` → `{"input":"BA3&H-M","output":"3AB&M-H"}` |
| POST | `/api/anagram/check` | `{"firstWords":["cinema","host","aba","train"],"secondWords":["iceman","shot","bab","rain"]}` → `{"results":[1,1,0,0],"resultString":"1100"}` |
| POST | `/api/discount/calculate` | `{"tipeCustomer":"Platinum","pointReward":200,"totalBelanja":500}` → `201` + `{"transaksiId":"20261222_00001","persenDiskon":50,"nominalTambahan":35,"jumlahDiskon":285,"totalBayar":215,…}` |
| GET | `/api/discount/{transaksiId}` | ambil kembali transaksi tersimpan |
| GET | `/api/discount?tanggal=2026-12-22` | riwayat transaksi satu tanggal (tanpa parameter = hari ini) |
| GET | `/api/health` | status + provider database aktif |

Contoh siap pakai juga ada di `src/StringAnagramDiscount.Api/StringAnagramDiscount.Api.http` (buka dengan REST Client di VS Code / Visual Studio).

Error validasi, misalnya tipe tidak dikenal:

```json
HTTP 400
{ "error": "VALIDATION_ERROR",
  "message": "Tipe Customer 'VIP' tidak dikenal. Pilihan: Platinum, Gold, Silver.",
  "fields": { "tipeCustomer": "Tipe Customer 'VIP' tidak dikenal. Pilihan: Platinum, Gold, Silver." } }
```

### Aturan diskon

`Diskon = TotalBelanja × Persen + Tambahan_tetap`, dibulatkan 2 desimal, dan tidak pernah melebihi Total Belanja:

| Tipe (persen) | 100–300 | 301–500 | > 500 |
|---|---|---|---|
| Platinum (50%) | +35 | +50 | +68 |
| Gold (25%) | +25 | +34 | +52 |
| Silver (10%) | +12 | +27 | +39 |

Point Reward < 100 → diskon 0.

---

## 4. Struktur proyek

```
StringAnagramDiscountApp/
├─ StringAnagramDiscountApp.sln
├─ README.md
├─ database/
│  ├─ 01_CreateDatabaseAndTables.sql        -- DiskonDb: TransaksiDiskon + CounterTransaksiHarian
│  └─ 02_StoredProcedure_usp_SimpanTransaksiDiskon.sql
├─ src/StringAnagramDiscount.Api/
│  ├─ Program.cs                            -- wiring DI, Swagger, static files
│  ├─ Controllers/
│  │  ├─ StringController.cs                -- FR-01  POST /api/string/transform
│  │  ├─ AnagramController.cs               -- FR-02  POST /api/anagram/check
│  │  ├─ DiscountController.cs              -- FR-03  POST /api/discount/calculate (+ GET, riwayat)
│  │  └─ HealthController.cs                -- GET  /api/health
│  ├─ Services/
│  │  ├─ SplitStringService.cs              -- logika FR-01 (pure function)
│  │  ├─ AnagramService.cs                  -- logika FR-02 (pure function)
│  │  └─ DiscountService.cs                 -- logika FR-03 + tabel aturan §3.4.2
│  ├─ Data/
│  │  ├─ IDiscountRepository.cs
│  │  ├─ SqlServerDiscountRepository.cs     -- ADO.NET berparameter via stored procedure
│  │  └─ InMemoryDiscountRepository.cs      -- mode demo (penomoran identik)
│  ├─ Models/                               -- DTO, ErrorResponse, entitas TransaksiDiskon
│  ├─ wwwroot/                              -- frontend: index.html, style.css, app.js
│  ├─ appsettings.json                      -- Database:Provider + ConnectionStrings:SqlServer
└─ └─ StringAnagramDiscount.Api.http        -- contoh request siap tembak
 
```

## 5. Desain database (ringkas)

- **`TransaksiDiskon`** — satu baris per perhitungan berhasil: `TransaksiID VARCHAR(14)` PK format `yyyyMMdd_00001`, `TipeCustomer`, `PointReward`, `TotalBelanja`, `PersenDiskon`, `NominalTambahan`, `JumlahDiskon`, `TotalBayar`, `DibuatPada`, `DibuatOleh` (opsional) + CHECK constraints (tipe sah, nilai ≥ 0, diskon ≤ total belanja).
- **`CounterTransaksiHarian`** — `TanggalTransaksi` PK + `NomorTerakhir`. Satu baris per hari; `usp_SimpanTransaksiDiskon` menaikkannya (`MERGE` + `UPDLOCK/HOLDLOCK`) **dalam satu transaksi** dengan `INSERT` transaksi, sehingga tidak pernah ada Transaksi ID ganda.
