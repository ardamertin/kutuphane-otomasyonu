using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Forms;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Taşınabilir SQLite veritabanı: uygulamanın çalıştığı klasörde kutuphane.db
        var dbYolu = Path.Combine(AppContext.BaseDirectory, "kutuphane.db");
        var baglantiDizesi = new SqliteConnectionStringBuilder { DataSource = dbYolu }.ToString();
        var veritabani = new VeritabaniYoneticisi(baglantiDizesi);

        try
        {
            veritabani.VeritabaniniHazirla();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veritabanı hazırlanırken hata oluştu:\n\n" + ex.Message, "Kütüphane Otomasyonu",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new AnaForm(veritabani));
    }
}
