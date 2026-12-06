namespace KanBagis.Entities;

public class Bagisci : IEntity
{
    public int Id { get; set; }
    public string TcKimlikNo { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string? Eposta { get; set; }
    public DateOnly DogumTarihi { get; set; }
    public Cinsiyet Cinsiyet { get; set; }
    public int Kilo { get; set; }

    /// <summary>İl adı; 81 il listesinden seçilir (eşleştirme bu alana göre yapılır).</summary>
    public string Sehir { get; set; } = string.Empty;

    /// <summary>
    /// Telefona anlık bildirim (push) kanalı. Bağışçı açarsa rastgele, tahmin edilemez bir ad üretilir;
    /// bağışçı telefonundaki ntfy uygulamasında bu kanala abone olur. Boşsa anlık bildirim kapalıdır.
    /// </summary>
    public string? AnlikBildirimKanali { get; set; }

    /// <summary>Bağışçı SMS ile bildirim almayı kabul etti mi (açık rıza).</summary>
    public bool SmsIzni { get; set; }

    /// <summary>Bekleme süresi dolunca "yeniden bağış yapabilirsiniz" hatırlatması gönderilsin mi (v1.6.0, profilden kapatılabilir).</summary>
    public bool HatirlatmaIzni { get; set; } = true;

    /// <summary>Son hatırlatmanın zamanı. Son bağıştan sonra hatırlatma yapıldıysa bir daha yapılmaz (her bağışa bir hatırlatma).</summary>
    public DateTime? SonHatirlatmaTarihi { get; set; }

    /// <summary>
    /// Bağışçı hesabını sildiğinde (KVKK, v1.7.0) doldurulur. Kişisel veriler silinir/anonimleştirilir; satır, bağış
    /// kayıtları (stok hareketi, istatistik) kişiye bağlanamayacak şekilde kalsın diye durur. Silinmiş bağışçı eşleştirmeye girmez.
    /// </summary>
    public DateTime? SilinmeTarihi { get; set; }

    public int KanGrubuId { get; set; }
    public KanGrubu KanGrubu { get; set; } = null!;

    public ICollection<Bagis> Bagislar { get; set; } = new List<Bagis>();
    public ICollection<Bildirim> Bildirimler { get; set; } = new List<Bildirim>();
}
