using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Kitap ekleme, güncelleme, silme, listeleme ve anlık arama ekranı.</summary>
public class KitapIslemleriForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<Kitap> _tumKitaplar = new();
    private int _seciliId;

    private readonly TextBox _txtKitapAdi = Tema.MetinKutusu(310, "Örn. Suç ve Ceza");
    private readonly TextBox _txtYazar = Tema.MetinKutusu(310, "Örn. Fyodor Dostoyevski");
    private readonly ComboBox _cmbKategori = new() { Width = 310, Font = new Font("Segoe UI", 10.5F) };
    private readonly TextBox _txtYayinevi = Tema.MetinKutusu(310, "Örn. Can Yayınları");
    private readonly NumericUpDown _numYil = new() { Width = 150, Font = new Font("Segoe UI", 10.5F), Minimum = 1450 };
    private readonly NumericUpDown _numStok = new() { Width = 150, Font = new Font("Segoe UI", 10.5F), Minimum = 0, Maximum = 10000 };
    private readonly TextBox _txtAra = Tema.MetinKutusu(380, "Kitap adı, yazar veya kategori yazın...");
    private readonly DataGridView _grid = new();
    private readonly Label _lblSecili = new();
    private readonly Label _lblSayac = new();
    private readonly Button _btnEkle = Tema.Buton("Ekle", Tema.Yesil, 150);
    private readonly Button _btnGuncelle = Tema.Buton("Güncelle", Tema.Mavi, 150);
    private readonly Button _btnSil = Tema.Buton("Sil", Tema.Kirmizi, 150);
    private readonly Button _btnTemizle = Tema.Buton("Temizle", Tema.Gri, 150);

    public KitapIslemleriForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Kitap İşlemleri", new Size(1220, 720));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) => { Listele(); FormuTemizle(); };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(20)
        };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 392));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // ---------- Sol: giriş kartı ----------
        var solKart = Tema.KartPaneli(new Padding(24, 20, 20, 20));
        solKart.Margin = new Padding(0, 0, 18, 0);
        var alanlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
        };
        alanlar.Controls.Add(Tema.BolumEtiketi("Kitap Bilgileri"));
        _lblSecili.AutoSize = true;
        _lblSecili.Font = Tema.KucukYazi;
        _lblSecili.Margin = new Padding(0, 0, 0, 6);
        alanlar.Controls.Add(_lblSecili);

        _cmbKategori.Items.AddRange(new object[]
            { "Roman", "Öykü", "Şiir", "Tarih", "Bilim", "Felsefe", "Distopya", "Yazılım", "Çocuk", "Biyografi", "Kişisel Gelişim" });
        _numYil.Maximum = DateTime.Today.Year;

        alanlar.Controls.Add(Tema.AlanEtiketi("Kitap Adı *"));
        alanlar.Controls.Add(_txtKitapAdi);
        alanlar.Controls.Add(Tema.AlanEtiketi("Yazar *"));
        alanlar.Controls.Add(_txtYazar);
        alanlar.Controls.Add(Tema.AlanEtiketi("Kategori *  (listeden seçin veya yazın)"));
        alanlar.Controls.Add(_cmbKategori);
        alanlar.Controls.Add(Tema.AlanEtiketi("Yayınevi"));
        alanlar.Controls.Add(_txtYayinevi);

        var sayilar = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Width = 316, Height = 64, Margin = new Padding(0) };
        sayilar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        sayilar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        sayilar.Controls.Add(Tema.AlanEtiketi("Basım Yılı *"), 0, 0);
        sayilar.Controls.Add(Tema.AlanEtiketi("Stok Adedi *"), 1, 0);
        sayilar.Controls.Add(_numYil, 0, 1);
        sayilar.Controls.Add(_numStok, 1, 1);
        alanlar.Controls.Add(sayilar);

        var butonlar = new FlowLayoutPanel { Width = 322, Height = 110, Margin = new Padding(0, 22, 0, 0) };
        butonlar.Controls.AddRange(new Control[] { _btnEkle, _btnGuncelle, _btnSil, _btnTemizle });
        alanlar.Controls.Add(butonlar);
        solKart.Controls.Add(alanlar);

        // ---------- Sağ: arama + liste ----------
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        var aramaKart = Tema.KartPaneli(new Padding(18, 0, 18, 0));
        aramaKart.Margin = new Padding(0, 0, 0, 14);
        var aramaAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 15, 0, 0) };
        aramaAkis.Controls.Add(new Label
        {
            Text = "Ara", Font = Tema.YaziKalin, AutoSize = true, Margin = new Padding(0, 4, 10, 0)
        });
        aramaAkis.Controls.Add(_txtAra);
        _lblSayac.AutoSize = true;
        _lblSayac.ForeColor = Tema.Gri;
        _lblSayac.Margin = new Padding(16, 5, 0, 0);
        aramaAkis.Controls.Add(_lblSayac);
        aramaKart.Controls.Add(aramaAkis);

        Tema.GridStili(_grid);
        _grid.Margin = new Padding(0);
        _grid.CellClick += GridSatirSecildi;
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == nameof(Kitap.StokAdedi)
                && e.Value is int stok && stok == 0 && e.CellStyle != null)
            {
                e.CellStyle.ForeColor = Tema.Kirmizi;
                e.CellStyle.Font = Tema.YaziKalin;
            }
        };

        sag.Controls.Add(aramaKart, 0, 0);
        sag.Controls.Add(_grid, 0, 1);
        sag.Controls.Add(new Label
        {
            Text = "İpucu: Düzenlemek veya silmek için tablodan bir satıra tıklayın. Stoğu tükenen kitaplar kırmızı gösterilir.",
            ForeColor = Tema.Gri, Font = Tema.KucukYazi, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 2);

        govde.Controls.Add(solKart, 0, 0);
        govde.Controls.Add(sag, 1, 0);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Kitap İşlemleri", "Kitap ekleyin, bilgilerini güncelleyin, silin ve anlık arama yapın.", Tema.Birincil));

        _btnEkle.Click += (_, _) => KitapEkle();
        _btnGuncelle.Click += (_, _) => KitapGuncelle();
        _btnSil.Click += (_, _) => KitapSil();
        _btnTemizle.Click += (_, _) => FormuTemizle();
        _txtAra.TextChanged += (_, _) => Filtrele();
    }

    /// <summary>Form alanlarından yeni bir Kitap nesnesi üretir (parametreli constructor ile).</summary>
    private Kitap FormdanKitapOlustur(int id = 0)
    {
        var kitap = new Kitap(_txtKitapAdi.Text, _txtYazar.Text, _cmbKategori.Text, _txtYayinevi.Text,
                              (int)_numYil.Value, (int)_numStok.Value);
        if (id > 0) kitap.Id = id;
        return kitap;
    }

    private void KitapEkle()
    {
        try
        {
            var kitap = FormdanKitapOlustur();
            _db.KitapEkle(kitap);
            Listele();
            FormuTemizle();
            Tema.Bilgi(this, $"\"{kitap.KitapAdi}\" başarıyla eklendi.");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void KitapGuncelle()
    {
        if (_seciliId == 0) { Tema.Uyari(this, "Lütfen önce tablodan güncellenecek kitabı seçin."); return; }
        try
        {
            var kitap = FormdanKitapOlustur(_seciliId);
            _db.KitapGuncelle(kitap);
            Listele();
            SatiriSec(kitap.Id);
            Tema.Bilgi(this, $"\"{kitap.KitapAdi}\" güncellendi.");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void KitapSil()
    {
        if (_seciliId == 0) { Tema.Uyari(this, "Lütfen önce tablodan silinecek kitabı seçin."); return; }
        if (!Tema.Onayla(this, $"\"{_txtKitapAdi.Text}\" kitabı ve geçmiş ödünç kayıtları silinecek.\nEmin misiniz?")) return;
        try
        {
            _db.KitapSil(_seciliId);
            Listele();
            FormuTemizle();
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void GridSatirSecildi(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not Kitap kitap) return;
        _seciliId = kitap.Id;
        _txtKitapAdi.Text = kitap.KitapAdi;
        _txtYazar.Text = kitap.Yazar;
        _cmbKategori.Text = kitap.Kategori;
        _txtYayinevi.Text = kitap.Yayinevi;
        _numYil.Value = Math.Clamp(kitap.BasimYili, (int)_numYil.Minimum, (int)_numYil.Maximum);
        _numStok.Value = Math.Clamp(kitap.StokAdedi, 0, (int)_numStok.Maximum);
        SeciliDurumunuGoster();
    }

    private void FormuTemizle()
    {
        _seciliId = 0;
        _txtKitapAdi.Clear();
        _txtYazar.Clear();
        _cmbKategori.Text = string.Empty;
        _txtYayinevi.Clear();
        _numYil.Value = DateTime.Today.Year;
        _numStok.Value = 1;
        _grid.ClearSelection();
        SeciliDurumunuGoster();
        _txtKitapAdi.Focus();
    }

    private void SeciliDurumunuGoster()
    {
        var secili = _seciliId > 0;
        _lblSecili.Text = secili ? $"Seçili kayıt: #{_seciliId} — düzenleme modu" : "Yeni kayıt — alanları doldurup Ekle'ye basın";
        _lblSecili.ForeColor = secili ? Tema.Mavi : Tema.Gri;
        _btnGuncelle.Enabled = secili;
        _btnSil.Enabled = secili;
    }

    private void Listele()
    {
        try
        {
            _tumKitaplar = _db.KitaplariGetir();
            Filtrele();
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    /// <summary>Arama kutusuna yazıldıkça kitap adı, yazar veya kategoriye göre anlık filtreler.</summary>
    private void Filtrele()
    {
        var aranan = _txtAra.Text.Trim().ToLower(Tema.Tr);
        var sonuc = aranan.Length == 0
            ? _tumKitaplar
            : _tumKitaplar.Where(k => Tema.IcerirMi(k.KitapAdi, aranan) || Tema.IcerirMi(k.Yazar, aranan)
                                      || Tema.IcerirMi(k.Kategori, aranan)).ToList();

        _grid.DataSource = sonuc;
        Tema.KolonlariDuzenle(_grid, "Id", "KitapAdi", "Yazar", "Kategori", "Yayinevi", "BasimYili", "StokAdedi");
        _grid.Columns["KitapAdi"]!.FillWeight = 160;
        _grid.Columns["BasimYili"]!.FillWeight = 70;
        _grid.Columns["StokAdedi"]!.FillWeight = 55;
        _lblSayac.Text = $"{sonuc.Count} / {_tumKitaplar.Count} kitap";
        if (_seciliId > 0) SatiriSec(_seciliId); else _grid.ClearSelection();
    }

    private void SatiriSec(int id)
    {
        _grid.ClearSelection();
        foreach (DataGridViewRow satir in _grid.Rows)
        {
            if (satir.DataBoundItem is Kitap k && k.Id == id)
            {
                satir.Selected = true;
                _grid.CurrentCell = satir.Cells[_grid.Columns["KitapAdi"]!.Index];
                break;
            }
        }
    }
}
