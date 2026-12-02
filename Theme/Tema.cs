using System.Drawing.Text;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Theme;

/// <summary>
/// "Koyu Antrasit &amp; Zümrüt Yeşili" (Modern Nordik Kütüphane) teması:
/// renk paleti, yazı tipi hiyerarşisi ve tüm formlarda ortak kullanılan kontrol üreticileri.
/// </summary>
public static class Tema
{
    public static readonly CultureInfo Tr = new("tr-TR");

    #region Renk paleti

    public static readonly Color Arkaplan = Hex("#181A1F");     // Koyu Antrasit
    public static readonly Color Kart = Hex("#22252C");         // Kömür Grisi
    public static readonly Color KartAcik = Hex("#2A2E37");     // Zebra satır / giriş alanı
    public static readonly Color GirisOdak = Hex("#30343E");
    public static readonly Color Cizgi = Hex("#343842");
    public static readonly Color Zumrut = Hex("#10B981");       // Vurgu / ana buton
    public static readonly Color ZumrutHover = Hex("#059669");
    public static readonly Color ZumrutKoyu = Hex("#047857");   // Seçili satır
    public static readonly Color ZumrutAcik = Hex("#34D399");
    public static readonly Color Kehribar = Hex("#F59E0B");     // İkincil vurgu / güncelleme
    public static readonly Color KehribarHover = Hex("#D97706");
    public static readonly Color Mercan = Hex("#EF4444");       // Silme / uyarı
    public static readonly Color MercanHover = Hex("#DC2626");
    public static readonly Color Notr = Hex("#3A3F4A");
    public static readonly Color NotrHover = Hex("#474D5A");
    public static readonly Color Baslik = Hex("#F9FAFB");       // Kırık Beyaz
    public static readonly Color Ikincil = Hex("#9CA3AF");
    public static readonly Color Soluk = Hex("#6B7280");
    public static readonly Color KoyuMetin = Hex("#0B1410");    // Zümrüt/kehribar buton üstü yazı
    public static readonly Color GecikmeArka = Hex("#3A2327");
    public static readonly Color GecikmeMetin = Hex("#FCA5A5");

    public static Color Hex(string hex) => ColorTranslator.FromHtml(hex);

    #endregion

    #region Yazı tipleri

    private static readonly HashSet<string> YukluAileler =
        new InstalledFontCollection().Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Aile(string tercih, string yedek) => YukluAileler.Contains(tercih) ? tercih : yedek;

    private static readonly string MetinAilesi = Aile("Segoe UI Variable Text", "Segoe UI");
    private static readonly string MetinKalinAilesi = Aile("Segoe UI Variable Text Semibold", "Segoe UI Semibold");
    private static readonly string BaslikAilesi = Aile("Segoe UI Variable Display Semib", "Segoe UI Semibold");

    public static Font Yazi(float punto = 10F) => new(MetinAilesi, punto);
    public static Font Kalin(float punto = 10F) => new(MetinKalinAilesi, punto);
    public static Font Gosterim(float punto) => new(BaslikAilesi, punto);

    public static readonly Font Normal = Yazi(10F);
    public static readonly Font NormalKalin = Kalin(10F);
    public static readonly Font Kucuk = Yazi(9F);
    public static readonly Font KucukKalin = Kalin(8.5F);
    public static readonly Font GirisYazisi = Yazi(10.5F);

    #endregion

    #region Windows koyu mod yardımcıları

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);

    private static void KoyuBaslikCubugu(Form form)
    {
        try
        {
            var acik = 1;
            if (DwmSetWindowAttribute(form.Handle, 20, ref acik, sizeof(int)) != 0) // Windows 11 / 10 20H1+
                DwmSetWindowAttribute(form.Handle, 19, ref acik, sizeof(int));      // eski Windows 10
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    /// <summary>Kaydırma çubuklarını Windows'un koyu stiline geçirir.</summary>
    public static void KoyuKaydirma(Control kontrol)
    {
        void Uygula()
        {
            try
            {
                SetWindowTheme(kontrol.Handle, "DarkMode_Explorer", null);
                foreach (var cubuk in kontrol.Controls.OfType<ScrollBar>())
                    SetWindowTheme(cubuk.Handle, "DarkMode_Explorer", null);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }
        if (kontrol.IsHandleCreated) Uygula();
        kontrol.HandleCreated += (_, _) => Uygula();
    }

    /// <summary>ComboBox'ı Windows'un yerel koyu stiline (DarkMode_CFD) geçirir.</summary>
    public static void KoyuAcilirListe(ComboBox liste)
    {
        void Uygula()
        {
            try { SetWindowTheme(liste.Handle, "DarkMode_CFD", null); }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }
        if (liste.IsHandleCreated) Uygula();
        liste.HandleCreated += (_, _) => Uygula();
    }

    #endregion

    #region Form ve kart yapı taşları

    /// <summary>Formun temel görünümünü ayarlar. Yapıcı metotta SuspendLayout'tan sonra çağrılmalıdır.</summary>
    public static void FormHazirla(Form form, string baslik, Size boyut)
    {
        form.AutoScaleDimensions = new SizeF(96F, 96F);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.Text = baslik;
        form.BackColor = Arkaplan;
        form.ForeColor = Baslik;
        form.Font = Normal;
        form.ClientSize = boyut;
        form.MinimumSize = new Size(Math.Min(boyut.Width, 1040), Math.Min(boyut.Height, 640));
        form.StartPosition = FormStartPosition.CenterParent;
        form.ShowIcon = false;
        form.HandleCreated += (_, _) => KoyuBaslikCubugu(form);

        // Küçük ekranlarda / yüksek ölçeklemede pencere çalışma alanından taşmasın
        form.Load += (_, _) =>
        {
            var alan = Screen.FromControl(form).WorkingArea;
            if (form.Width > alan.Width) form.Width = alan.Width;
            if (form.Height > alan.Height) form.Height = alan.Height;
            if (form.Bottom > alan.Bottom) form.Top = Math.Max(alan.Top, alan.Bottom - form.Height);
            if (form.Right > alan.Right) form.Left = Math.Max(alan.Left, alan.Right - form.Width);
        };
    }

    /// <summary>Alt formların üstündeki ince başlık şeridi: zümrüt vurgu çizgisi, başlık ve açıklama.</summary>
    public static Panel BaslikPaneli(string baslik, string aciklama)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Arkaplan };
        panel.Controls.Add(new Panel { BackColor = Zumrut, Location = new Point(24, 20), Size = new Size(4, 38) });
        panel.Controls.Add(new Label
        {
            Text = baslik, Font = Gosterim(17F), ForeColor = Baslik, AutoSize = true, Location = new Point(38, 12)
        });
        panel.Controls.Add(new Label
        {
            Text = aciklama, Font = Yazi(9.5F), ForeColor = Ikincil, AutoSize = true, Location = new Point(40, 46)
        });
        panel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Cizgi });
        return panel;
    }

    public static Panel KartPaneli(Padding? icBosluk = null) => new()
    {
        BackColor = Kart,
        Dock = DockStyle.Fill,
        Padding = icBosluk ?? new Padding(20),
        Margin = new Padding(0)
    };

    /// <summary>
    /// Üst kısımdaki 2 satırlı kompakt form kartı: <paramref name="alanSutunu"/> eşit genişlikte giriş sütunu
    /// ve sağda sabit genişlikte bir buton sütunu.
    /// </summary>
    public static TableLayoutPanel KompaktFormKarti(int alanSutunu, int butonSutunuGenisligi)
    {
        var kart = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Kart,
            ColumnCount = alanSutunu + 1,
            RowCount = 2,
            Padding = new Padding(20, 14, 12, 4),
            Margin = new Padding(0, 0, 0, 14)
        };
        for (var i = 0; i < alanSutunu; i++)
            kart.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / alanSutunu));
        kart.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, butonSutunuGenisligi));
        kart.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        kart.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        return kart;
    }

    /// <summary>Etiket + koyu giriş kutusundan oluşan form alanı bloğu.</summary>
    public static TableLayoutPanel AlanBlogu(string etiket, Control giris)
    {
        var blok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 14, 0), BackColor = Kart
        };
        blok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        blok.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        blok.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        blok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        blok.Controls.Add(new Label
        {
            Text = etiket.ToUpper(Tr), Font = KucukKalin, ForeColor = Ikincil, AutoSize = true,
            Margin = new Padding(0, 2, 0, 0)
        }, 0, 0);
        blok.Controls.Add(GirisCercevesi(giris), 0, 1);
        return blok;
    }

    /// <summary>Giriş kontrolünü koyu, kenarlıksız bir çerçeveye yerleştirir; odaklanınca alt çizgi zümrüt olur.</summary>
    public static Panel GirisCercevesi(Control giris)
    {
        var dikeyBosluk = giris switch
        {
            TextBox => new Padding(10, 9, 10, 4),
            NumericUpDown => new Padding(8, 8, 2, 4),
            ComboBox => new Padding(4, 5, 4, 2),
            DateTimePicker => new Padding(0, 4, 0, 3),
            Label => new Padding(10, 0, 8, 0),
            CheckBox => new Padding(10, 0, 4, 0),
            _ => new Padding(6)
        };
        var cerceve = new Panel
        {
            Dock = DockStyle.Fill, BackColor = KartAcik, Padding = dikeyBosluk, Margin = new Padding(0)
        };
        giris.Dock = DockStyle.Fill;
        giris.Margin = new Padding(0);
        switch (giris)
        {
            case TextBox t:
                t.BorderStyle = BorderStyle.None;
                t.BackColor = KartAcik;
                t.ForeColor = Baslik;
                t.Font = GirisYazisi;
                break;
            case NumericUpDown n:
                n.BorderStyle = BorderStyle.None;
                n.BackColor = KartAcik;
                n.ForeColor = Baslik;
                n.Font = GirisYazisi;
                break;
            case ComboBox c:
                c.FlatStyle = FlatStyle.Standard;
                c.BackColor = KartAcik;
                c.ForeColor = Baslik;
                c.Font = GirisYazisi;
                KoyuAcilirListe(c);
                break;
            case Label l:
                l.BackColor = KartAcik;
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.AutoEllipsis = true;
                l.AutoSize = false;
                break;
            case CheckBox k:
                k.BackColor = KartAcik;
                k.ForeColor = Baslik;
                k.FlatStyle = FlatStyle.Flat;
                k.FlatAppearance.CheckedBackColor = Zumrut;
                k.FlatAppearance.BorderColor = Ikincil;
                break;
        }
        cerceve.Controls.Add(giris);

        var odakta = false;
        giris.Enter += (_, _) => { odakta = true; cerceve.Invalidate(); };
        giris.Leave += (_, _) => { odakta = false; cerceve.Invalidate(); };
        cerceve.Paint += (_, e) =>
        {
            using var firca = new SolidBrush(odakta ? Zumrut : Cizgi);
            e.Graphics.FillRectangle(firca, 0, cerceve.Height - 2, cerceve.Width, 2);
        };
        return cerceve;
    }

    public static TextBox MetinKutusu(string ipucu = "") => new() { PlaceholderText = ipucu };

    /// <summary>Buton sütunundaki yatay buton grubu (etiket satırı hizasında üst boşluklu).</summary>
    public static FlowLayoutPanel ButonGrubu(params Button[] butonlar)
    {
        var grup = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 22, 0, 0),
            Margin = new Padding(0), BackColor = Kart
        };
        grup.Controls.AddRange(butonlar);
        return grup;
    }

    public static Label BolumEtiketi(string metin) => new()
    {
        Text = metin, Font = Gosterim(12.5F), ForeColor = Baslik, AutoSize = true,
        Anchor = AnchorStyles.Left | AnchorStyles.Bottom, Margin = new Padding(0, 0, 0, 8)
    };

    #endregion

    #region Butonlar

    public static Button Buton(string metin, Color renk, Color hover, Color metinRengi, int genislik = 120, int yukseklik = 36)
    {
        var buton = new Button
        {
            Text = metin,
            BackColor = renk,
            ForeColor = metinRengi,
            FlatStyle = FlatStyle.Flat,
            Font = NormalKalin,
            Size = new Size(genislik, yukseklik),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0, 0, 10, 0)
        };
        buton.FlatAppearance.BorderSize = 0;
        buton.FlatAppearance.MouseOverBackColor = hover;
        buton.FlatAppearance.MouseDownBackColor = hover;
        buton.EnabledChanged += (_, _) => buton.BackColor = buton.Enabled ? renk : KartAcik;
        return buton;
    }

    public static Button BirincilButon(string metin, int genislik = 120) => Buton(metin, Zumrut, ZumrutHover, KoyuMetin, genislik);
    public static Button GuncelleButonu(string metin, int genislik = 120) => Buton(metin, Kehribar, KehribarHover, KoyuMetin, genislik);
    public static Button SilButonu(string metin, int genislik = 120) => Buton(metin, Mercan, MercanHover, Color.White, genislik);
    public static Button NotrButon(string metin, int genislik = 120) => Buton(metin, Notr, NotrHover, Baslik, genislik);

    #endregion

    #region Tablolar

    /// <summary>DataGridView için koyu tema: zebra satırlar, zümrüt seçim, kenarlıksız başlıklar.</summary>
    public static void GridStili(DataGridView grid)
    {
        grid.BackgroundColor = Kart;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Cizgi;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 44;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Arkaplan,
            ForeColor = Ikincil,
            Font = KucukKalin,
            SelectionBackColor = Arkaplan,
            SelectionForeColor = Ikincil,
            Padding = new Padding(10, 0, 10, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Kart,
            ForeColor = Baslik,
            Font = Normal,
            SelectionBackColor = ZumrutKoyu,
            SelectionForeColor = Color.White,
            Padding = new Padding(10, 0, 10, 0)
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = KartAcik };
        grid.RowTemplate.Height = 38;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.Dock = DockStyle.Fill;
        grid.Margin = new Padding(0);

        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(grid, true);
        KoyuKaydirma(grid);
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
        if (grid.Columns["Id"] is { } id)
        {
            id.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            id.Width = 64;
        }
        if (grid.Columns["UyeAdSoyad"] is { } uye) uye.FillWeight = 130;
        if (grid.Columns["KitapAdi"] is { } kitap) kitap.FillWeight = 160;
        if (grid.Columns["GecikmeGunu"] is { } gecikme) gecikme.MinimumWidth = 124;
    }

    /// <summary>Ödünç kayıtlarını gösteren tablolarda gecikmiş satırları ve durum hücresini renklendirir.</summary>
    public static void OduncSatiriBoya(DataGridView grid, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.CellStyle == null || grid.Rows[e.RowIndex].DataBoundItem is not OduncIslem islem) return;
        if (islem.GecikmedeMi)
        {
            e.CellStyle.BackColor = GecikmeArka;
            e.CellStyle.ForeColor = GecikmeMetin;
        }
        if (grid.Columns[e.ColumnIndex].Name == nameof(OduncIslem.Durum))
        {
            e.CellStyle.Font = NormalKalin;
            if (!islem.GecikmedeMi)
                e.CellStyle.ForeColor = islem.Durum == OduncIslem.DurumIadeEdildi ? ZumrutAcik : Kehribar;
        }
    }

    #endregion

    #region Ortak yardımcılar ve mesajlar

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

    #endregion
}
