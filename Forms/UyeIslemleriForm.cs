using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Üye kayıt, güncelleme, silme, arama ve listeleme ekranı.</summary>
public class UyeIslemleriForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<Uye> _tumUyeler = new();
    private int _seciliId;

    private readonly TextBox _txtAdSoyad = Tema.MetinKutusu(310, "Örn. Ayşe Yılmaz");
    private readonly TextBox _txtOgrenciNo = Tema.MetinKutusu(310, "Yalnızca rakam, örn. 170421006");
    private readonly TextBox _txtTelefon = Tema.MetinKutusu(310, "Örn. 0532 123 45 67");
    private readonly TextBox _txtEposta = Tema.MetinKutusu(310, "Örn. ad.soyad@ornek.edu.tr");
    private readonly DateTimePicker _dtpKayit = new()
    {
        Width = 310, Format = DateTimePickerFormat.Long, Font = new Font("Segoe UI", 10.5F)
    };
    private readonly TextBox _txtAra = Tema.MetinKutusu(380, "Ad, öğrenci no, telefon veya e-posta yazın...");
    private readonly DataGridView _grid = new();
    private readonly Label _lblSecili = new();
    private readonly Label _lblSayac = new();
    private readonly Button _btnEkle = Tema.Buton("Kaydet", Tema.Yesil, 150);
    private readonly Button _btnGuncelle = Tema.Buton("Güncelle", Tema.Mavi, 150);
    private readonly Button _btnSil = Tema.Buton("Sil", Tema.Kirmizi, 150);
    private readonly Button _btnTemizle = Tema.Buton("Temizle", Tema.Gri, 150);

    public UyeIslemleriForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Üye İşlemleri", new Size(1220, 720));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) => { Listele(); FormuTemizle(); };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(20) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 392));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // ---------- Sol: giriş kartı ----------
        var solKart = Tema.KartPaneli(new Padding(24, 20, 20, 20));
        solKart.Margin = new Padding(0, 0, 18, 0);
        var alanlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
        };
        alanlar.Controls.Add(Tema.BolumEtiketi("Üye Bilgileri"));
        _lblSecili.AutoSize = true;
        _lblSecili.Font = Tema.KucukYazi;
        _lblSecili.Margin = new Padding(0, 0, 0, 6);
        alanlar.Controls.Add(_lblSecili);

        _dtpKayit.MaxDate = DateTime.Today;

        alanlar.Controls.Add(Tema.AlanEtiketi("Ad Soyad *"));
        alanlar.Controls.Add(_txtAdSoyad);
        alanlar.Controls.Add(Tema.AlanEtiketi("Öğrenci No *"));
        alanlar.Controls.Add(_txtOgrenciNo);
        alanlar.Controls.Add(Tema.AlanEtiketi("Telefon"));
        alanlar.Controls.Add(_txtTelefon);
        alanlar.Controls.Add(Tema.AlanEtiketi("E-posta"));
        alanlar.Controls.Add(_txtEposta);
        alanlar.Controls.Add(Tema.AlanEtiketi("Kayıt Tarihi"));
        alanlar.Controls.Add(_dtpKayit);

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
        aramaAkis.Controls.Add(new Label { Text = "Ara", Font = Tema.YaziKalin, AutoSize = true, Margin = new Padding(0, 4, 10, 0) });
        aramaAkis.Controls.Add(_txtAra);
        _lblSayac.AutoSize = true;
        _lblSayac.ForeColor = Tema.Gri;
        _lblSayac.Margin = new Padding(16, 5, 0, 0);
        aramaAkis.Controls.Add(_lblSayac);
        aramaKart.Controls.Add(aramaAkis);

        Tema.GridStili(_grid);
        _grid.Margin = new Padding(0);
        _grid.CellClick += GridSatirSecildi;

        sag.Controls.Add(aramaKart, 0, 0);
        sag.Controls.Add(_grid, 0, 1);
        sag.Controls.Add(new Label
        {
            Text = "İpucu: Düzenlemek veya silmek için tablodan bir üyeye tıklayın. Elinde kitap olan üye silinemez.",
            ForeColor = Tema.Gri, Font = Tema.KucukYazi, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 2);

        govde.Controls.Add(solKart, 0, 0);
        govde.Controls.Add(sag, 1, 0);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Üye İşlemleri", "Öğrenci üyeleri kaydedin, bilgilerini güncelleyin ve arayın.", Tema.Mavi));

        _btnEkle.Click += (_, _) => UyeEkle();
        _btnGuncelle.Click += (_, _) => UyeGuncelle();
        _btnSil.Click += (_, _) => UyeSil();
        _btnTemizle.Click += (_, _) => FormuTemizle();
        _txtAra.TextChanged += (_, _) => Filtrele();
        _txtOgrenciNo.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        };
    }

    /// <summary>Form alanlarından yeni bir Uye nesnesi üretir (parametreli constructor ile).</summary>
    private Uye FormdanUyeOlustur(int id = 0)
    {
        var uye = new Uye(_txtAdSoyad.Text, _txtOgrenciNo.Text, _txtTelefon.Text, _txtEposta.Text, _dtpKayit.Value);
        if (id > 0) uye.Id = id;
        return uye;
    }

    private void UyeEkle()
    {
        try
        {
            var uye = FormdanUyeOlustur();
            _db.UyeEkle(uye);
            Listele();
            FormuTemizle();
            Tema.Bilgi(this, $"{uye.AdSoyad} başarıyla kaydedildi.");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void UyeGuncelle()
    {
        if (_seciliId == 0) { Tema.Uyari(this, "Lütfen önce tablodan güncellenecek üyeyi seçin."); return; }
        try
        {
            var uye = FormdanUyeOlustur(_seciliId);
            _db.UyeGuncelle(uye);
            Listele();
            Tema.Bilgi(this, $"{uye.AdSoyad} güncellendi.");
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void UyeSil()
    {
        if (_seciliId == 0) { Tema.Uyari(this, "Lütfen önce tablodan silinecek üyeyi seçin."); return; }
        if (!Tema.Onayla(this, $"{_txtAdSoyad.Text} adlı üye ve geçmiş ödünç kayıtları silinecek.\nEmin misiniz?")) return;
        try
        {
            _db.UyeSil(_seciliId);
            Listele();
            FormuTemizle();
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void GridSatirSecildi(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not Uye uye) return;
        _seciliId = uye.Id;
        _txtAdSoyad.Text = uye.AdSoyad;
        _txtOgrenciNo.Text = uye.OgrenciNo;
        _txtTelefon.Text = uye.Telefon;
        _txtEposta.Text = uye.Eposta;
        _dtpKayit.Value = uye.KayitTarihi > _dtpKayit.MaxDate ? _dtpKayit.MaxDate : uye.KayitTarihi;
        SeciliDurumunuGoster();
    }

    private void FormuTemizle()
    {
        _seciliId = 0;
        _txtAdSoyad.Clear();
        _txtOgrenciNo.Clear();
        _txtTelefon.Clear();
        _txtEposta.Clear();
        _dtpKayit.Value = DateTime.Today;
        _grid.ClearSelection();
        SeciliDurumunuGoster();
        _txtAdSoyad.Focus();
    }

    private void SeciliDurumunuGoster()
    {
        var secili = _seciliId > 0;
        _lblSecili.Text = secili ? $"Seçili üye: #{_seciliId} — düzenleme modu" : "Yeni üye — alanları doldurup Kaydet'e basın";
        _lblSecili.ForeColor = secili ? Tema.Mavi : Tema.Gri;
        _btnGuncelle.Enabled = secili;
        _btnSil.Enabled = secili;
    }

    private void Listele()
    {
        try
        {
            _tumUyeler = _db.UyeleriGetir();
            Filtrele();
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void Filtrele()
    {
        var aranan = _txtAra.Text.Trim().ToLower(Tema.Tr);
        var sonuc = aranan.Length == 0
            ? _tumUyeler
            : _tumUyeler.Where(u => Tema.IcerirMi(u.AdSoyad, aranan) || Tema.IcerirMi(u.OgrenciNo, aranan)
                                    || Tema.IcerirMi(u.Telefon, aranan) || Tema.IcerirMi(u.Eposta, aranan)).ToList();

        _grid.DataSource = sonuc;
        Tema.KolonlariDuzenle(_grid, "Id", "AdSoyad", "OgrenciNo", "Telefon", "Eposta", "KayitTarihi");
        _grid.Columns["Eposta"]!.FillWeight = 150;
        _lblSayac.Text = $"{sonuc.Count} / {_tumUyeler.Count} üye";

        _grid.ClearSelection();
        if (_seciliId <= 0) return;
        foreach (DataGridViewRow satir in _grid.Rows)
        {
            if (satir.DataBoundItem is Uye u && u.Id == _seciliId)
            {
                satir.Selected = true;
                break;
            }
        }
    }
}
