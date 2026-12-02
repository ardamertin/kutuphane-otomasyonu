using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;
using KutuphaneOtomasyonu.Theme;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Kitap ekleme, güncelleme, silme, listeleme ve anlık arama ekranı.</summary>
public class KitapIslemleriForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<Kitap> _tumKitaplar = new();
    private int _seciliId;

    private readonly TextBox _txtKitapAdi = Tema.MetinKutusu("Örn. Vakıf");
    private readonly TextBox _txtYazar = Tema.MetinKutusu("Örn. Isaac Asimov");
    private readonly ComboBox _cmbKategori = new() { DropDownStyle = ComboBoxStyle.DropDown };
    private readonly TextBox _txtYayinevi = Tema.MetinKutusu("Örn. İthaki Yayınları");
    private readonly NumericUpDown _numYil = new() { Minimum = 1450 };
    private readonly NumericUpDown _numStok = new() { Minimum = 0, Maximum = 10000 };
    private readonly TextBox _txtAra = Tema.MetinKutusu("Kitap adı, yazar veya kategori ile ara…");
    private readonly DataGridView _grid = new();
    private readonly Label _lblSecili = new();
    private readonly Label _lblSayac = new();
    private readonly Button _btnEkle = Tema.BirincilButon("Ekle");
    private readonly Button _btnGuncelle = Tema.GuncelleButonu("Güncelle");
    private readonly Button _btnSil = Tema.SilButonu("Sil");
    private readonly Button _btnTemizle = Tema.NotrButon("Temizle");

    public KitapIslemleriForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Kitap İşlemleri", new Size(1260, 780));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) => { Listele(); FormuTemizle(); };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(24, 18, 24, 16) };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 162)); // 2 satırlı kompakt form kartı
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));  // arama araç çubuğu
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // tam genişlik tablo
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));  // ipucu

        // ---------- Üst: 2 satırlı kompakt form kartı ----------
        _cmbKategori.Items.AddRange(new object[]
        {
            "Bilim Kurgu", "Yapay Zekâ", "Yazılım Mimarisi", "Modern Edebiyat", "Roman",
            "Bilim", "Felsefe", "Tarih", "Biyografi", "Kişisel Gelişim"
        });
        _numYil.Maximum = DateTime.Today.Year;

        var kart = Tema.KompaktFormKarti(3, 262);
        kart.Controls.Add(Tema.AlanBlogu("Kitap Adı *", _txtKitapAdi), 0, 0);
        kart.Controls.Add(Tema.AlanBlogu("Yazar *", _txtYazar), 1, 0);
        kart.Controls.Add(Tema.AlanBlogu("Kategori *", _cmbKategori), 2, 0);
        kart.Controls.Add(Tema.ButonGrubu(_btnEkle, _btnGuncelle), 3, 0);
        kart.Controls.Add(Tema.AlanBlogu("Yayınevi", _txtYayinevi), 0, 1);
        kart.Controls.Add(Tema.AlanBlogu("Basım Yılı *", _numYil), 1, 1);
        kart.Controls.Add(Tema.AlanBlogu("Stok Adedi *", _numStok), 2, 1);
        kart.Controls.Add(Tema.ButonGrubu(_btnSil, _btnTemizle), 3, 1);
        govde.Controls.Add(kart, 0, 0);

        // ---------- Arama araç çubuğu ----------
        govde.Controls.Add(AracCubugu(), 0, 1);

        // ---------- Tam genişlik tablo ----------
        Tema.GridStili(_grid);
        _grid.CellClick += GridSatirSecildi;
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == nameof(Kitap.StokAdedi)
                && e.Value is int stok && stok == 0 && e.CellStyle != null)
            {
                e.CellStyle.ForeColor = Tema.Mercan;
                e.CellStyle.Font = Tema.NormalKalin;
            }
        };
        govde.Controls.Add(_grid, 0, 2);

        govde.Controls.Add(new Label
        {
            Text = "İpucu: Düzenlemek veya silmek için tablodan bir satıra tıklayın. Stoğu tükenen kitapların stok değeri kırmızıdır.",
            ForeColor = Tema.Soluk, Font = Tema.Kucuk, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 3);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Kitap İşlemleri", "Koleksiyona kitap ekleyin, bilgilerini güncelleyin, silin ve anlık arama yapın."));

        _btnEkle.Click += (_, _) => KitapEkle();
        _btnGuncelle.Click += (_, _) => KitapGuncelle();
        _btnSil.Click += (_, _) => KitapSil();
        _btnTemizle.Click += (_, _) => FormuTemizle();
        _txtAra.TextChanged += (_, _) => Filtrele();
    }

    private TableLayoutPanel AracCubugu()
    {
        var cubuk = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
        cubuk.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cubuk.Controls.Add(Tema.GirisCercevesi(_txtAra), 0, 0);
        _lblSecili.AutoSize = true;
        _lblSecili.Font = Tema.Kucuk;
        _lblSecili.Anchor = AnchorStyles.Right;
        _lblSecili.Margin = new Padding(0, 0, 18, 0);
        cubuk.Controls.Add(_lblSecili, 1, 0);
        _lblSayac.AutoSize = true;
        _lblSayac.Font = Tema.NormalKalin;
        _lblSayac.ForeColor = Tema.Zumrut;
        _lblSayac.Anchor = AnchorStyles.Right;
        cubuk.Controls.Add(_lblSayac, 2, 0);
        return cubuk;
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
        _lblSecili.Text = secili ? $"Düzenleme modu  ·  kayıt #{_seciliId}" : "Yeni kayıt modu  ·  alanları doldurup Ekle'ye basın";
        _lblSecili.ForeColor = secili ? Tema.Kehribar : Tema.Ikincil;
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
        _grid.Columns["KitapAdi"]!.FillWeight = 190;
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
