# Medical Reimbursement System (HES - Smart Assistance)

Aplikasi berbasis web untuk pengelolaan klaim **Medical Reimbursement** dan **Guarantee Letter** karyawan, dibangun menggunakan **ASP.NET Core MVC (.NET 9.0)**, **Entity Framework Core**, **DevExtreme**, dan **Microsoft SQL Server**.

## Fitur Utama
- **Reimbursement Request**: Pengajuan klaim berobat & kacamata, validasi plafon/usia tanggungan, dan cetak formulir reimbursement ber-barcode.
- **Diagnose Request**: Verifikasi dan input diagnosa medis oleh Dokter.
- **Verify Request**: Verifikasi dan validasi klaim oleh HRD Remuneration (*Approve* / *Reject* beserta alasan).
- **Receipt File Verification**: Verifikasi berkas fisik formulir melalui input nomor klaim atau *Scan QR/Barcode*.
- **Guarantee Letter**: Pembuatan dan cetak PDF Surat Jaminan Rawat Inap rumah sakit rekanan.
- **Reimbursement Limit**: Pemantauan sisa plafon tahunan serta limit kacamata (*Frame* & *Lens*).
- **Recap & Report Reimbursement**: Rekapitulasi dan laporan detail klaim berdasarkan periode *cutoff* dengan fitur *Export to Excel*.
- **Master Data & Administration**: Pengelolaan data *Employee*, *Employee Family*, *Grade*, *Cost Code*, *Disease Category*, *Diagnose*, *Medical Provider*, *Family Relation*, *Benefit Config*, serta *Role & Data Role*.

---

## Prasyarat (Prerequisites)
1. [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
2. **Microsoft SQL Server** atau **SQL Server LocalDB** (`MSSQLLocalDB`)
3. **Visual Studio 2022** / **VS Code**

---

## Konfigurasi (`appsettings.json`)
Sesuaikan *connection string* pada file `appsettings.json` jika menggunakan instance SQL Server selain LocalDB:

```json
{
  "ConnectionStrings": {
    "Koneksi": "Server=(localdb)\\MSSQLLocalDB;Database=MedicalReimbursementDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;Encrypt=False;Connect Timeout=120"
  },
  "Auth": {
    "Username": "admin",
    "Password": "admin12345",
    "Name": "Administrator"
  }
}
```

---

## Cara Menjalankan Aplikasi

1. Pastikan instance LocalDB aktif (jika menggunakan LocalDB):
   ```powershell
   sqllocaldb start MSSQLLocalDB
   ```
2. Masuk ke direktori proyek dan jalankan aplikasi:
   ```powershell
   dotnet restore
   dotnet run
   ```
3. **Auto-Migration & Seeding**:
   Saat pertama kali dijalankan, `DataSeeder` akan otomatis membuat database `MedicalReimbursementDb`, tabel skema `Admin` & `HR`, *views*, menu navigasi, master data (45 Grade, Cost Code, Diagnose, Medical Provider, dll.), serta 150 data dummy karyawan beserta keluarga.
   *(Opsional: jalankan `dotnet run -- --seed-only` jika hanya ingin menjalankan proses seeding database).*
4. Buka browser dan akses URL yang tertera di terminal (misal `https://localhost:7021` atau `http://localhost:5293`).
5. Login menggunakan akun default:
   - **Username**: `admin`
   - **Password**: `admin12345`
