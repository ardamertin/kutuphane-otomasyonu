namespace KutuphaneOtomasyonu.Theme;

/// <summary>
/// Standart DateTimePicker arka plan rengini desteklemediği için koyu temaya uygun olarak
/// kendini çizen tarih seçici. Tıklama, takvim açılması ve klavye davranışı aynen korunur.
/// </summary>
public class KoyuTarihSecici : DateTimePicker
{
    public KoyuTarihSecici()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "dd.MM.yyyy";
        Font = Tema.GirisYazisi;
        CalendarMonthBackground = Tema.Kart;
        CalendarForeColor = Tema.Baslik;
        CalendarTitleBackColor = Tema.ZumrutKoyu;
        CalendarTitleForeColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var s = DeviceDpi / 96F;
        g.Clear(Enabled ? Tema.KartAcik : Tema.Kart);

        var metin = Value.ToString("dd MMMM yyyy", Tema.Tr);
        TextRenderer.DrawText(g, metin, Font, new Rectangle((int)(10 * s), 0, Width - (int)(44 * s), Height),
                              Enabled ? Tema.Baslik : Tema.Soluk,
                              TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

        // Takvim simgesi
        var w = (int)(16 * s);
        var h = (int)(14 * s);
        var simge = new Rectangle(Width - w - (int)(12 * s), (Height - h) / 2, w, h);
        using var kalem = new Pen(Enabled ? Tema.Zumrut : Tema.Soluk, 1.5F * s);
        g.DrawRectangle(kalem, simge);
        g.DrawLine(kalem, simge.Left, simge.Top + (int)(4 * s), simge.Right, simge.Top + (int)(4 * s));
    }

    protected override void OnValueChanged(EventArgs eventargs)
    {
        base.OnValueChanged(eventargs);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
