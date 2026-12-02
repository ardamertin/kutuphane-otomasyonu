using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Ödünç verme (stok -1) ve iade alma (stok +1) ekranı.</summary>
public class OduncIslemlerForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<OduncIslem> _kayitlar = new();

    private readonly ComboBox _cmbUye = new() { Width = 310, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10.5F) };
    private readonly ComboBox _cmbKitap = new() { Width = 310, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10.5F), DropDownWidth = 420 };
    private readonly DateTimePicker _dtpOdunc = new() { Width = 180, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 10.5F) };
    private readonly NumericUpDown _numSure = new() { Width = 110, Minimum = 1, Maximum = 90, Value = 15, Font = new Font("Segoe UI", 10.5F) };
    private readonly Label _lblSonTeslim = new();
    private readonly Label _lblSeciliKayit = new();
    private readonly Button _btnOduncVer = Tema.Buton("Ödünç Ver", Tema.Turuncu, 310, 44);
    private readonly Button _btnIadeAl = Tema.Buton("Seçili Kaydı İade Al", Tema.Yesil, 310, 44);
    private readonly ComboBox _cmbGorunum = new() { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtAra = Tema.MetinKutusu(260, "Üye veya kitap ara...");
    private readonly Label _lblSayac = new();
    private readonly DataGridView _grid = new();

    public OduncIslemlerForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Ödünç İşlemleri", new Size(1280, 740));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) =>
        {
            SecimListeleriniDoldur();
            KayitlariListele();
            SonTeslimGoster();
            SeciliKaydiGoster();
        };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(20) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 392));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // ---------- Sol: ödünç verme ve iade kartı ----------
        var solKart = Tema.KartPaneli(new Padding(24, 20, 20, 20));
        solKart.Margin = new Padding(0, 0, 18, 0);
        var alanlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
        };

        alanlar.Controls.Add(Tema.BolumEtiketi("Ödünç Ver"));
        alanlar.Controls.Add(Tema.AlanEtiketi("Üye *"));
        alanlar.Controls.Add(_cmbUye);
        alanlar.Controls.Add(Tema.AlanEtiketi("Kitap *  (yalnızca stokta olanlar)"));
        alanlar.Controls.Add(_cmbKitap);

        _dtpOdunc.MaxDate = DateTime.Today;
        _dtpOdunc.Value = DateTime.Today;
        var tarihSatiri = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Width = 316, Height = 64, Margin = new Padding(0) };
        tarihSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196));
        tarihSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tarihSatiri.Controls.Add(Tema.AlanEtiketi("Ödünç Tarihi"), 0, 0);
        tarihSatiri.Controls.Add(Tema.AlanEtiketi("Süre (gün)"), 1, 0);
        tarihSatiri.Controls.Add(_dtpOdunc, 0, 1);
        tarihSatiri.Controls.Add(_numSure, 1, 1);
        alanlar.Controls.Add(tarihSatiri);

        _lblSonTeslim.AutoSize = true;
        _lblSonTeslim.Font = Tema.YaziKalin;
        _lblSonTeslim.ForeColor = Tema.Turuncu;
        _lblSonTeslim.Margin = new Padding(0, 10, 0, 12);
        alanlar.Controls.Add(_lblSonTeslim);
        alanlar.Controls.Add(_btnOduncVer);

        alanlar.Controls.Add(new Panel { Width = 310, Height = 1, BackColor = Tema.Cizgi, Margin = new Padding(0, 18, 0, 18) });

        alanlar.Controls.Add(Tema.BolumEtiketi("İade Al"));
        alanlar.Controls.Add(new Label
        {
            Text = "Sağdaki tablodan \"Ödünçte\" durumundaki\nbir kaydı seçip aşağıdaki butona basın.",
            ForeColor = Tema.Gri, Font = Tema.KucukYazi, AutoSize = true, Margin = new Padding(0, 0, 0, 8)
        });
        _lblSeciliKayit.AutoSize = false;
        _lblSeciliKayit.Size = new Size(310, 64);
        _lblSeciliKayit.BackColor = Color.FromArgb(249, 250, 251);
        _lblSeciliKayit.Padding = new Padding(10, 8, 10, 8);
        _lblSeciliKayit.Margin = new Padding(0, 0, 0, 12);
        alanlar.Controls.Add(_lblSeciliKayit);
        alanlar.Controls.Add(_btnIadeAl);
        solKart.Controls.Add(alanlar);

        // ---------- Sağ: kayıt listesi ----------
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        var ustKart = Tema.KartPaneli(new Padding(18, 0, 18, 0));
        ustKart.Margin = new Padding(0, 0, 0, 14);
        var ustAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 15, 0, 0) };
        _cmbGorunum.Items.AddRange(new object[] { "Ödünçte olanlar", "Gecikenler", "Tüm işlemler" });
        _cmbGorunum.SelectedIndex = 0;
        ustAkis.Controls.Add(new Label { Text = "Göster", Font = Tema.YaziKalin, AutoSize = true, Margin = new Padding(0, 4, 10, 0) });
        ustAkis.Controls.Add(_cmbGorunum);
        ustAkis.Controls.Add(new Label { Text = "Ara", Font = Tema.YaziKalin, AutoSize = true, Margin = new Padding(20, 4, 10, 0) });
        ustAkis.Controls.Add(_txtAra);
        _lblSayac.AutoSize = true;
        _lblSayac.ForeColor = Tema.Gri;
        _lblSayac.Margin = new Padding(16, 5, 0, 0);
        ustAkis.Controls.Add(_lblSayac);
        ustKart.Controls.Add(ustAkis);

        Tema.GridStili(_grid);
        _grid.Margin = new Padding(0);
        _grid.SelectionChanged += (_, _) => SeciliKaydiGoster();
        _grid.CellFormatting += SatirRenklendir;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) IadeAl(); };

        sag.Controls.Add(ustKart, 0, 0);
        sag.Controls.Add(_grid, 0, 1);
        sag.Controls.Add(new Label
        {
            Text = "Kırmızı satırlar: son teslim tarihi geçmiş kayıtlar. Bir satıra çift tıklayarak da iade alabilirsiniz.",
            ForeColor = Tema.Gri, Font = Tema.KucukYazi, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 2);

        govde.Controls.Add(solKart, 0, 0);
        govde.Controls.Add(sag, 1, 0);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Ödünç İşlemleri", "Üyeye kitap ödünç verin veya teslim edilen kitabın iadesini alın.", Tema.Turuncu));

        _btnOduncVer.Click += (_, _) => OduncVer();
        _btnIadeAl.Click += (_, _) => IadeAl();
        _dtpOdunc.ValueChanged += (_, _) => SonTeslimGoster();
        _numSure.ValueChanged += (_, _) => SonTeslimGoster();
        _cmbGorunum.SelectedIndexChanged += (_, _) => KayitlariListele();
        _txtAra.TextChanged += (_, _) => Filtrele();
    }

    private void SecimListeleriniDoldur()
    {
        try
        {
            var seciliUye = (_cmbUye.SelectedItem as Uye)?.Id;
            var uyeler = _db.UyeleriGetir()
                .OrderBy(u => u.AdSoyad, StringComparer.Create(Tema.Tr, true)).ToList();
            _cmbUye.DataSource = uyeler;
            var uyeIndeks = uyeler.FindIndex(u => u.Id == seciliUye);
            _cmbUye.SelectedIndex = uyeIndeks >= 0 ? uyeIndeks : (uyeler.Count > 0 ? 0 : -1);

            var kitaplar = _db.StoktakiKitaplariGetir();
            _cmbKitap.DataSource = kitaplar;
            _cmbKitap.SelectedIndex = kitaplar.Count > 0 ? 0 : -1;
            _btnOduncVer.Enabled = uyeler.Count > 0 && kitaplar.Count > 0;
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void SonTeslimGoster()
    {
        var sonTeslim = _dtpOdunc.Value.Date.AddDays((double)_numSure.Value);
        _lblSonTeslim.Text = "Son teslim tarihi: " + sonTeslim.ToString("dd MMMM yyyy, dddd", Tema.Tr);
    }

    private void OduncVer()
    {
        if (_cmbUye.SelectedItem is not Uye uye) { Tema.Uyari(this, "Lütfen bir üye seçin."); return; }
        if (_cmbKitap.SelectedItem is not Kitap kitap) { Tema.Uyari(this, "Stokta ödünç verilebilecek kitap yok."); return; }

        try
        {
            var oduncTarihi = _dtpOdunc.Value.Date;
            var islem = new OduncIslem(kitap.Id, uye.Id, oduncTarihi, oduncTarihi.AddDays((double)_numSure.Value));
            _db.OduncVer(islem);

            SecimListeleriniDoldur();
            KayitlariListele();
            Tema.Bilgi(this, $"\"{kitap.KitapAdi}\" kitabı {uye.AdSoyad} adlı üyeye ödünç verildi.\n" +
                             $"Son teslim tarihi: {islem.SonTeslimTarihi:dd.MM.yyyy}");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void IadeAl()
    {
        if (SeciliKayit() is not { } islem) { Tema.Uyari(this, "Lütfen tablodan iade alınacak kaydı seçin."); return; }
        if (islem.Durum != OduncIslem.DurumOduncte) { Tema.Uyari(this, "Seçili kitap zaten iade edilmiş."); return; }

        var gecikme = islem.GecikmeGunu > 0 ? $"\n\nDikkat: Teslim {islem.GecikmeGunu} gün gecikmiş." : string.Empty;
        if (!Tema.Onayla(this, $"\"{islem.KitapAdi}\" kitabının {islem.UyeAdSoyad} adlı üyeden iadesi alınsın mı?{gecikme}")) return;

        try
        {
            _db.IadeAl(islem.Id, DateTime.Today);
            SecimListeleriniDoldur();
            KayitlariListele();
            Tema.Bilgi(this, $"\"{islem.KitapAdi}\" iade alındı. Kitap stoğu 1 artırıldı.");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private OduncIslem? SeciliKayit() =>
        _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as OduncIslem : null;

    private void SeciliKaydiGoster()
    {
        var islem = SeciliKayit();
        if (islem == null)
        {
            _lblSeciliKayit.Text = "Kayıt seçilmedi.";
            _lblSeciliKayit.ForeColor = Tema.Gri;
            _btnIadeAl.Enabled = false;
            return;
        }
        _lblSeciliKayit.Text = $"#{islem.Id}  {islem.KitapAdi}\n{islem.UyeAdSoyad} · Son teslim {islem.SonTeslimTarihi:dd.MM.yyyy}";
        _lblSeciliKayit.ForeColor = islem.GecikmedeMi ? Tema.GecikmeMetin : Tema.Metin;
        _btnIadeAl.Enabled = islem.Durum == OduncIslem.DurumOduncte;
    }

    private void KayitlariListele()
    {
        try
        {
            var durum = _cmbGorunum.SelectedIndex switch
            {
                0 => RaporDurumu.Oduncte,
                1 => RaporDurumu.Geciken,
                _ => RaporDurumu.Tumu
            };
            _kayitlar = _db.OduncIslemleriniGetir(durum);
            Filtrele();
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void Filtrele()
    {
        var aranan = _txtAra.Text.Trim().ToLower(Tema.Tr);
        var sonuc = aranan.Length == 0
            ? _kayitlar
            : _kayitlar.Where(o => Tema.IcerirMi(o.UyeAdSoyad, aranan) || Tema.IcerirMi(o.KitapAdi, aranan)).ToList();

        _grid.DataSource = sonuc;
        Tema.KolonlariDuzenle(_grid, "Id", "UyeAdSoyad", "KitapAdi", "OduncTarihi", "SonTeslimTarihi",
                              "IadeTarihi", "Durum", "GecikmeGunu");
        _lblSayac.Text = $"{sonuc.Count} kayıt";
        _grid.ClearSelection();
        SeciliKaydiGoster();
    }

    private void SatirRenklendir(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not OduncIslem islem || e.CellStyle == null) return;
        if (islem.GecikmedeMi)
        {
            e.CellStyle.BackColor = Tema.GecikmeArka;
            e.CellStyle.ForeColor = Tema.GecikmeMetin;
        }
        else if (_grid.Columns[e.ColumnIndex].Name == nameof(OduncIslem.Durum))
        {
            e.CellStyle.ForeColor = islem.Durum == OduncIslem.DurumIadeEdildi ? Tema.IadeMetin : Tema.Turuncu;
            e.CellStyle.Font = Tema.YaziKalin;
        }
    }
}
