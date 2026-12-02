using System.Globalization;
using System.Reflection;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Tüm formlarda ortak kullanılan renkler, yazı tipleri ve kontrol üreticileri.</summary>
internal static class Tema
{
    public static readonly CultureInfo Tr = new("tr-TR");

    public static readonly Color Kenar = Color.FromArgb(17, 24, 39);
    public static readonly Color KenarHover = Color.FromArgb(31, 41, 55);
    public static readonly Color KenarMetin = Color.FromArgb(209, 213, 219);
    public static readonly Color Arkaplan = Color.FromArgb(243, 244, 246);
    public static readonly Color Kart = Color.White;
    public static readonly Color Birincil = Color.FromArgb(79, 70, 229);
    public static readonly Color Yesil = Color.FromArgb(5, 150, 105);
    public static readonly Color Turuncu = Color.FromArgb(217, 119, 6);
    public static readonly Color Kirmizi = Color.FromArgb(220, 38, 38);
    public static readonly Color Mavi = Color.FromArgb(2, 132, 199);
    public static readonly Color Mor = Color.FromArgb(124, 58, 237);
    public static readonly Color Gri = Color.FromArgb(107, 114, 128);
    public static readonly Color Cizgi = Color.FromArgb(229, 231, 235);
    public static readonly Color Metin = Color.FromArgb(17, 24, 39);
    public static readonly Color GecikmeArka = Color.FromArgb(254, 226, 226);
    public static readonly Color GecikmeMetin = Color.FromArgb(153, 27, 27);
    public static readonly Color IadeMetin = Color.FromArgb(4, 120, 87);
    public static readonly Color SecimArka = Color.FromArgb(224, 231, 255);

    public static readonly Font Yazi = new("Segoe UI", 10F);
    public static readonly Font YaziKalin = new("Segoe UI Semibold", 10F);
    public static readonly Font KucukYazi = new("Segoe UI", 9F);
    public static readonly Font KucukKalin = new("Segoe UI Semibold", 9F);
    public static readonly Font Baslik = new("Segoe UI Semibold", 18F);
    public static readonly Font BolumBasligi = new("Segoe UI Semibold", 12F);
    public static readonly Font KartDeger = new("Segoe UI Semibold", 26F);

    /// <summary>Formun temel görünümünü ayarlar. Yapıcı metotta SuspendLayout'tan sonra çağrılmalıdır.</summary>
    public static void FormHazirla(Form form, string baslik, Size boyut)
    {
        form.AutoScaleDimensions = new SizeF(96F, 96F);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.Text = baslik;
        form.BackColor = Arkaplan;
        form.ForeColor = Metin;
        form.Font = Yazi;
        form.ClientSize = boyut;
        form.MinimumSize = new Size(Math.Min(boyut.Width, 960), Math.Min(boyut.Height, 620));
        form.StartPosition = FormStartPosition.CenterParent;
        form.ShowIcon = false;
    }

    public static Color Koyulastir(Color renk, float oran) => Color.FromArgb(renk.A,
        (int)(renk.R * (1 - oran)), (int)(renk.G * (1 - oran)), (int)(renk.B * (1 - oran)));

    public static Button Buton(string metin, Color renk, int genislik = 140, int yukseklik = 40)
    {
        var buton = new Button
        {
            Text = metin,
            BackColor = renk,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = YaziKalin,
            Size = new Size(genislik, yukseklik),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0, 0, 10, 10)
        };
        buton.FlatAppearance.BorderSize = 0;
        buton.FlatAppearance.MouseOverBackColor = Koyulastir(renk, 0.12f);
        buton.FlatAppearance.MouseDownBackColor = Koyulastir(renk, 0.25f);
        // Pasif butonlar soluk görünsün
        buton.EnabledChanged += (_, _) => buton.BackColor = buton.Enabled
            ? renk
            : Color.FromArgb((renk.R + 2 * 229) / 3, (renk.G + 2 * 231) / 3, (renk.B + 2 * 235) / 3);
        return buton;
    }

    /// <summary>Formun üstündeki renkli başlık bandı.</summary>
    public static Panel BaslikPaneli(string baslik, string aciklama, Color renk)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = renk };
        var lblBaslik = new Label
        {
            Text = baslik, Font = Baslik, ForeColor = Color.White, AutoSize = true,
            Location = new Point(26, 14), BackColor = Color.Transparent
        };
        var lblAciklama = new Label
        {
            Text = aciklama, Font = Yazi, ForeColor = Color.FromArgb(230, 255, 255, 255), AutoSize = true,
            Location = new Point(28, 52), BackColor = Color.Transparent
        };
        panel.Controls.Add(lblBaslik);
        panel.Controls.Add(lblAciklama);
        return panel;
    }

    /// <summary>Beyaz, kenar boşluklu "kart" paneli.</summary>
    public static Panel KartPaneli(Padding? icBosluk = null) => new()
    {
        BackColor = Kart,
        Dock = DockStyle.Fill,
        Padding = icBosluk ?? new Padding(20),
        Margin = new Padding(0)
    };

    public static Label AlanEtiketi(string metin) => new()
    {
        Text = metin,
        Font = KucukKalin,
        ForeColor = Gri,
        AutoSize = true,
        Margin = new Padding(0, 8, 0, 4)
    };

    public static Label BolumEtiketi(string metin) => new()
    {
        Text = metin,
        Font = BolumBasligi,
        ForeColor = Metin,
        AutoSize = true,
        Margin = new Padding(0, 0, 0, 6)
    };

    public static TextBox MetinKutusu(int genislik, string ipucu = "") => new()
    {
        Width = genislik,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 10.5F),
        PlaceholderText = ipucu,
        Margin = new Padding(0, 0, 0, 2)
    };

    /// <summary>DataGridView için modern, düz görünüm.</summary>
    public static void GridStili(DataGridView grid)
    {
        grid.BackgroundColor = Kart;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Cizgi;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 42;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(249, 250, 251),
            ForeColor = Gri,
            Font = KucukKalin,
            SelectionBackColor = Color.FromArgb(249, 250, 251),
            SelectionForeColor = Gri,
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Kart,
            ForeColor = Metin,
            Font = Yazi,
            SelectionBackColor = SecimArka,
            SelectionForeColor = Metin,
            Padding = new Padding(8, 0, 8, 0)
        };
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
        grid.RowTemplate.Height = 36;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.Dock = DockStyle.Fill;

        // Kaydırırken titremeyi önlemek için çift tamponlama
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(grid, true);
    }

    /// <summary>Kolonları verilen sıraya dizer; tarih kolonlarını gg.aa.yyyy biçiminde gösterir.</summary>
    public static void KolonlariDuzenle(DataGridView grid, params string[] sira)
    {
        for (var i = 0; i < sira.Length; i++)
        {
            var kolon = grid.Columns[sira[i]];
            if (kolon != null) kolon.DisplayIndex = i;
        }
        foreach (DataGridViewColumn kolon in grid.Columns)
        {
            if (kolon.ValueType == typeof(DateTime) || kolon.ValueType == typeof(DateTime?))
                kolon.DefaultCellStyle.Format = "dd.MM.yyyy";
        }
        var id = grid.Columns["Id"];
        if (id != null)
        {
            id.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            id.Width = 60;
        }
        if (grid.Columns["UyeAdSoyad"] is { } uye) uye.FillWeight = 130;
        if (grid.Columns["KitapAdi"] is { } kitap) kitap.FillWeight = 150;
        if (grid.Columns["GecikmeGunu"] is { } gecikme) gecikme.MinimumWidth = 118;
    }

    public static bool IcerirMi(string? kaynak, string aranan) =>
        !string.IsNullOrEmpty(kaynak) && kaynak.ToLower(Tr).Contains(aranan);

    public static void Bilgi(IWin32Window sahip, string mesaj) =>
        MessageBox.Show(sahip, mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Uyari(IWin32Window sahip, string mesaj) =>
        MessageBox.Show(sahip, mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void Hata(IWin32Window sahip, Exception ex) =>
        MessageBox.Show(sahip, ex is InvalidOperationException ? ex.Message : "Beklenmeyen bir hata oluştu:\n\n" + ex.Message,
                        ex is InvalidOperationException ? "İşlem yapılamadı" : "Hata",
                        MessageBoxButtons.OK,
                        ex is InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);

    public static bool Onayla(IWin32Window sahip, string mesaj) =>
        MessageBox.Show(sahip, mesaj, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}

/// <summary>Ana formdaki istatistik kartı: renkli şerit, başlık, büyük değer ve açıklama.</summary>
internal class IstatistikKarti : Panel
{
    private readonly Label _deger;
    private readonly Label _aciklama;

    public IstatistikKarti(string baslik, Color renk)
    {
        BackColor = Tema.Kart;
        Dock = DockStyle.Fill;
        Margin = new Padding(0, 0, 16, 0);

        var serit = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = renk };
        var lblBaslik = new Label
        {
            Text = baslik.ToUpper(Tema.Tr), Font = Tema.KucukKalin, ForeColor = Tema.Gri,
            AutoSize = true, Location = new Point(24, 16)
        };
        _deger = new Label
        {
            Text = "0", Font = Tema.KartDeger, ForeColor = renk, AutoSize = true, Location = new Point(20, 36)
        };
        _aciklama = new Label
        {
            Text = string.Empty, Font = Tema.KucukYazi, ForeColor = Tema.Gri, AutoSize = true,
            Location = new Point(24, 90)
        };
        Controls.Add(_aciklama);
        Controls.Add(_deger);
        Controls.Add(lblBaslik);
        Controls.Add(serit);
    }

    public void Guncelle(int deger, string aciklama)
    {
        _deger.Text = deger.ToString("N0", Tema.Tr);
        _aciklama.Text = aciklama;
    }
}
