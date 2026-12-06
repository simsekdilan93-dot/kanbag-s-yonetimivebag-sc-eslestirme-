namespace KanBagis.Entities;

/// <summary>Kodun ne için gönderildiği. Bir amaçla gönderilen kod diğerinde kullanılamaz.</summary>
public enum KodAmaci { ParolaSifirlama, EpostaDogrulama }

/// <summary>
/// E-postaya gönderilen tek kullanımlık 6 haneli kod: "Parolamı unuttum" (v1.1.0) ve kayıtta e-posta doğrulama (v1.5.0).
/// Kodun KENDİSİ saklanmaz, yalnızca tuzlu hash'i (parola gibi): veritabanı ele geçirilse bile kod okunamaz.
/// Kod kısa süre geçerlidir, sınırlı sayıda denenebilir ve bir kez kullanılabilir.
/// </summary>
public class DogrulamaKodu : IEntity
{
    public int Id { get; set; }
    public KodAmaci Amac { get; set; }
    public string KodHash { get; set; } = string.Empty;
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime SonKullanmaTarihi { get; set; }
    public int DenemeSayisi { get; set; }

    /// <summary>Kod kullanıldığında ya da yeni kod istendiğinde/çok denendiğinde doldurulur; dolu kod artık geçersizdir.</summary>
    public DateTime? KapanisTarihi { get; set; }

    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
}
