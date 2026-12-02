using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;
using KutuphaneOtomasyonu.Theme;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Ödünç verme (stok -1) ve iade alma (stok +1) ekranı.</summary>
public class OduncIslemlerForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<OduncIslem> _kayitlar = new();

    private readonly ComboBox _cmbUye = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbKitap = new() { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 460 };
    private readonly KoyuTarihSecici _dtpOdunc = new();
    private readonly NumericUpDown _numSure = new() { Minimum = 1, Maximum = 90, Value = 15 };
    private readonly Label _lblSonTeslim = new();
    private readonly Label _lblSeciliKayit = new();
    private readonly Button _btnOduncVer = Tema.BirincilButon("Ödünç Ver", 220);
    private readonly Button _btnIadeAl = Tema.GuncelleButonu("Seçili Kaydı İade Al", 220);
    private readonly ComboBox _cmbGorunum = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtAra = Tema.MetinKutusu("Üye veya kitap adı ile ara…");
    private readonly Label _lblSayac = new();
    private readonly DataGridView _grid = new();

    public OduncIslemlerForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Ödünç İşlemleri", new Size(1280, 780));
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
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(24, 18, 24, 16) };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        // ---------- Üst: 2 satırlı kompakt ödünç/iade kartı ----------
        _dtpOdunc.MaxDate = DateTime.Today;
        _dtpOdunc.Value = DateTime.Today;
        _lblSonTeslim.Font = Tema.NormalKalin;
        _lblSonTeslim.ForeColor = Tema.Zumrut;
        _lblSeciliKayit.Font = Tema.Normal;

        var kart = Tema.KompaktFormKarti(3, 236);
        kart.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 30);
        kart.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 40);
        kart.ColumnStyles[2] = new ColumnStyle(SizeType.Percent, 30);

        // 1. satır: üye, kitap, son teslim → Ödünç Ver
        kart.Controls.Add(Tema.AlanBlogu("Üye *", _cmbUye), 0, 0);
        kart.Controls.Add(Tema.AlanBlogu("Kitap *  (yalnızca stokta olanlar)", _cmbKitap), 1, 0);
        kart.Controls.Add(Tema.AlanBlogu("Son Teslim Tarihi", _lblSonTeslim), 2, 0);
        kart.Controls.Add(Tema.ButonGrubu(_btnOduncVer), 3, 0);

        // 2. satır: ödünç tarihi + süre, iade için seçili kayıt → İade Al
        var tarihSure = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = Tema.Kart };
        tarihSure.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tarihSure.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        tarihSure.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        tarihSure.Controls.Add(Tema.AlanBlogu("Ödünç Tarihi", _dtpOdunc), 0, 0);
        tarihSure.Controls.Add(Tema.AlanBlogu("Süre (gün)", _numSure), 1, 0);
        kart.Controls.Add(tarihSure, 0, 1);

        var seciliBlok = Tema.AlanBlogu("İade için seçili kayıt  (tablodan seçin)", _lblSeciliKayit);
        kart.Controls.Add(seciliBlok, 1, 1);
        kart.SetColumnSpan(seciliBlok, 2);
        kart.Controls.Add(Tema.ButonGrubu(_btnIadeAl), 3, 1);
        govde.Controls.Add(kart, 0, 0);

        // ---------- Araç çubuğu: görünüm + arama ----------
        _cmbGorunum.Items.AddRange(new object[] { "Ödünçte olanlar", "Gecikenler", "Tüm işlemler" });
        _cmbGorunum.SelectedIndex = 0;
        var cubuk = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
        cubuk.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 14));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cubuk.Controls.Add(Tema.GirisCercevesi(_cmbGorunum), 0, 0);
        cubuk.Controls.Add(Tema.GirisCercevesi(_txtAra), 2, 0);
        _lblSayac.AutoSize = true;
        _lblSayac.Font = Tema.NormalKalin;
        _lblSayac.ForeColor = Tema.Zumrut;
        _lblSayac.Anchor = AnchorStyles.Right;
        cubuk.Controls.Add(_lblSayac, 3, 0);
        govde.Controls.Add(cubuk, 0, 1);

        // ---------- Tam genişlik tablo ----------
        Tema.GridStili(_grid);
        _grid.SelectionChanged += (_, _) => SeciliKaydiGoster();
        _grid.CellFormatting += (_, e) => Tema.OduncSatiriBoya(_grid, e);
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) IadeAl(); };
        govde.Controls.Add(_grid, 0, 2);

        govde.Controls.Add(new Label
        {
            Text = "Kırmızı satırlar: son teslim tarihi geçmiş kayıtlar. Bir satıra çift tıklayarak da iade alabilirsiniz.",
            ForeColor = Tema.Soluk, Font = Tema.Kucuk, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 3);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Ödünç İşlemleri", "Üyeye kitap ödünç verin veya teslim edilen kitabın iadesini alın."));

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
        _lblSonTeslim.Text = sonTeslim.ToString("d MMMM yyyy, ddd", Tema.Tr);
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
            _lblSeciliKayit.Text = "Kayıt seçilmedi";
            _lblSeciliKayit.ForeColor = Tema.Soluk;
            _btnIadeAl.Enabled = false;
            return;
        }
        _lblSeciliKayit.Text = $"#{islem.Id}  ·  {islem.KitapAdi}  ·  {islem.UyeAdSoyad}  ·  son teslim {islem.SonTeslimTarihi:dd.MM.yyyy}";
        _lblSeciliKayit.ForeColor = islem.GecikmedeMi ? Tema.GecikmeMetin : Tema.Baslik;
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
}
