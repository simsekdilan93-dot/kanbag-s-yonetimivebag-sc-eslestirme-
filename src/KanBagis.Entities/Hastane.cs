namespace KanBagis.Entities;

/// <summary>Kurum kaydının yönetici onay durumu. Onaylanmamış kurum talep açamaz, stok ve istatistik sayfalarına giremez.</summary>
public enum KurumOnayDurumu { Beklemede, Onaylandi, Reddedildi }

public class Hastane : IEntity
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Sehir { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;

    // Kurum onayı (v1.4.0): herkes "hastane" olarak kayıt olabildiği için yeni kurumlar yönetici onayına kadar beklemede.
    public KurumOnayDurumu OnayDurumu { get; set; } = KurumOnayDurumu.Beklemede;
    public DateTime? OnayTarihi { get; set; }      // onaylandığı ya da reddedildiği an
    public string? RedNedeni { get; set; }          // Reddedildi ise zorunlu, kuruma gösterilir

    public ICollection<KanTalebi> Talepler { get; set; } = new List<KanTalebi>();
    public ICollection<Bagis> Bagislar { get; set; } = new List<Bagis>();
}
