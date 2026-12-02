namespace KutuphaneOtomasyonu.Theme;

/// <summary>
/// Yönetim panelindeki geniş özet kartı: başlık, büyük değer, açıklama, simge rozeti ve oran çubuğu.
/// Tamamı elle çizilir; böylece yüksek DPI'da da yazılar taşmaz.
/// </summary>
public class IstatistikKarti : Panel
{
    private readonly string _baslik;
    private readonly string _simge;
    private readonly Color _renk;
    private readonly Font _degerYazisi = Tema.Gosterim(28F);
    private readonly Font _simgeYazisi = Tema.Gosterim(13F);

    private int _deger;
    private string _aciklama = string.Empty;
    private float _oran;
    private string _oranEtiketi = string.Empty;

    public IstatistikKarti(string baslik, string simge, Color renk)
    {
        _baslik = baslik.ToUpper(Tema.Tr);
        _simge = simge;
        _renk = renk;
        BackColor = Tema.Kart;
        Dock = DockStyle.Fill;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public void Guncelle(int deger, string aciklama, float oran, string oranEtiketi)
    {
        _deger = deger;
        _aciklama = aciklama;
        _oran = Math.Clamp(oran, 0F, 1F);
        _oranEtiketi = oranEtiketi;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var s = DeviceDpi / 96F;
        int P(float v) => (int)Math.Round(v * s);

        // Sol vurgu şeridi
        using (var serit = new SolidBrush(_renk)) g.FillRectangle(serit, 0, 0, P(4), Height);

        // Başlık
        TextRenderer.DrawText(g, _baslik, Tema.KucukKalin, new Point(P(24), P(18)), Tema.Ikincil);

        // Simge rozeti (sağ üst)
        var rozet = new Rectangle(Width - P(24) - P(42), P(16), P(42), P(42));
        using (var rozetFirca = new SolidBrush(Color.FromArgb(38, _renk))) g.FillEllipse(rozetFirca, rozet);
        TextRenderer.DrawText(g, _simge, _simgeYazisi, rozet, _renk,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Büyük değer
        TextRenderer.DrawText(g, _deger.ToString("N0", Tema.Tr), _degerYazisi, new Point(P(20), P(38)), Tema.Baslik);

        // Açıklama ve oran etiketi
        var altSatir = Height - P(46);
        var oranMetni = $"{_oranEtiketi}  %{Math.Round(_oran * 100):0}";
        var oranBoyut = TextRenderer.MeasureText(oranMetni, Tema.Kucuk);
        TextRenderer.DrawText(g, _aciklama, Tema.Kucuk,
                              new Rectangle(P(24), altSatir, Width - P(48) - oranBoyut.Width - P(12), oranBoyut.Height),
                              Tema.Ikincil, TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
        TextRenderer.DrawText(g, oranMetni, Tema.Kucuk, new Point(Width - P(24) - oranBoyut.Width, altSatir), _renk);

        // Oran çubuğu
        var cubuk = new Rectangle(P(24), Height - P(22), Width - P(48), P(6));
        using (var zemin = new SolidBrush(Tema.KartAcik)) g.FillRectangle(zemin, cubuk);
        if (_oran > 0)
        {
            using var dolgu = new SolidBrush(_renk);
            g.FillRectangle(dolgu, cubuk.X, cubuk.Y, Math.Max(P(4), (int)(cubuk.Width * _oran)), cubuk.Height);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _degerYazisi.Dispose();
            _simgeYazisi.Dispose();
        }
        base.Dispose(disposing);
    }
}
