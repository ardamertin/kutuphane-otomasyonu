using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;
using KutuphaneOtomasyonu.Theme;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Üye kayıt, güncelleme, silme, arama ve listeleme ekranı.</summary>
public class UyeIslemleriForm : Form
{
    private readonly VeritabaniYoneticisi _db;
    private List<Uye> _tumUyeler = new();
    private int _seciliId;

    private readonly TextBox _txtAdSoyad = Tema.MetinKutusu("Örn. Defne Aksoy");
    private readonly TextBox _txtOgrenciNo = Tema.MetinKutusu("Yalnızca rakam, örn. 150125071");
    private readonly TextBox _txtTelefon = Tema.MetinKutusu("Örn. 0541 123 45 67");
    private readonly TextBox _txtEposta = Tema.MetinKutusu("Örn. ad.soyad@ogrenci.mtk.edu.tr");
    private readonly KoyuTarihSecici _dtpKayit = new();
    private readonly TextBox _txtAra = Tema.MetinKutusu("Ad, öğrenci no, telefon veya e-posta ile ara…");
    private readonly DataGridView _grid = new();
    private readonly Label _lblSecili = new();
    private readonly Label _lblSayac = new();
    private readonly Button _btnEkle = Tema.BirincilButon("Kaydet");
    private readonly Button _btnGuncelle = Tema.GuncelleButonu("Güncelle");
    private readonly Button _btnSil = Tema.SilButonu("Sil");
    private readonly Button _btnTemizle = Tema.NotrButon("Temizle");

    public UyeIslemleriForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Üye İşlemleri", new Size(1260, 780));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) => { Listele(); FormuTemizle(); };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(24, 18, 24, 16) };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        // ---------- Üst: 2 satırlı kompakt form kartı ----------
        _dtpKayit.MaxDate = DateTime.Today;

        var kart = Tema.KompaktFormKarti(3, 262);
        kart.Controls.Add(Tema.AlanBlogu("Ad Soyad *", _txtAdSoyad), 0, 0);
        kart.Controls.Add(Tema.AlanBlogu("Öğrenci No *", _txtOgrenciNo), 1, 0);
        kart.Controls.Add(Tema.AlanBlogu("Telefon", _txtTelefon), 2, 0);
        kart.Controls.Add(Tema.ButonGrubu(_btnEkle, _btnGuncelle), 3, 0);
        kart.Controls.Add(Tema.AlanBlogu("E-posta", _txtEposta), 0, 1);
        kart.Controls.Add(Tema.AlanBlogu("Kayıt Tarihi", _dtpKayit), 1, 1);
        kart.Controls.Add(new Label
        {
            Text = "* ile işaretli alanlar zorunludur.\nAynı öğrenci numarası iki kez kaydedilemez.",
            ForeColor = Tema.Soluk, Font = Tema.Kucuk, AutoSize = true, Margin = new Padding(0, 26, 0, 0)
        }, 2, 1);
        kart.Controls.Add(Tema.ButonGrubu(_btnSil, _btnTemizle), 3, 1);
        govde.Controls.Add(kart, 0, 0);

        // ---------- Arama araç çubuğu ----------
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
        govde.Controls.Add(cubuk, 0, 1);

        // ---------- Tam genişlik tablo ----------
        Tema.GridStili(_grid);
        _grid.CellClick += GridSatirSecildi;
        govde.Controls.Add(_grid, 0, 2);

        govde.Controls.Add(new Label
        {
            Text = "İpucu: Düzenlemek veya silmek için tablodan bir üyeye tıklayın. Elinde iade etmediği kitap olan üye silinemez.",
            ForeColor = Tema.Soluk, Font = Tema.Kucuk, AutoSize = true, Margin = new Padding(0, 8, 0, 0)
        }, 0, 3);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Üye İşlemleri", "Öğrenci üyeleri kaydedin, bilgilerini güncelleyin, silin ve arayın."));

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
        _lblSecili.Text = secili ? $"Düzenleme modu  ·  üye #{_seciliId}" : "Yeni üye modu  ·  alanları doldurup Kaydet'e basın";
        _lblSecili.ForeColor = secili ? Tema.Kehribar : Tema.Ikincil;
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
        _grid.Columns["Eposta"]!.FillWeight = 170;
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
