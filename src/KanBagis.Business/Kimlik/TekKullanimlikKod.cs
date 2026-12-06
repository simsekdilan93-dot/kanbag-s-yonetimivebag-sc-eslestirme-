using System.Security.Cryptography;
using KanBagis.Business.Guvenlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;

namespace KanBagis.Business.Kimlik;

public enum KodKontrolSonucu { Gecerli, Hatali, CokDenendi }

/// <summary>
/// E-postayla gönderilen 6 haneli kodların ortak kuralları (parola sıfırlama ve e-posta doğrulama aynı kuralları kullanır):
///   • Kod kriptografik rastgele (RandomNumberGenerator), yalnızca hash'i saklanır, 15 dakika geçerli.
///   • Bir kodla en fazla 5 yanlış deneme; sonra kod iptal (6 hane = 1.000.000 olasılık, 5 denemede tahmin şansı 1/200.000).
///   • Yeni kod istenince eski kod geçersiz; aynı hesaba aynı amaçla 60 saniyede bir kod (e-posta bombardımanına karşı).
/// </summary>
public static class TekKullanimlikKod
{
    public static readonly TimeSpan GecerlilikSuresi = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan IstekAraligi = TimeSpan.FromSeconds(60);
    public const int MaksimumDeneme = 5;
    public const int Uzunluk = 6;

    /// <summary>000000–999999 arası, kriptografik olarak rastgele (Random değil: Random'un çıktısı tahmin edilebilir).</summary>
    public static string Uret() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    /// <summary>Son kod <see cref="IstekAraligi"/> içinde istendiyse yeni kod gönderilmez.</summary>
    public static async Task<bool> CokSikMiAsync(IDogrulamaKoduRepository kodlar, int kullaniciId, KodAmaci amac, DateTime simdi) =>
        await kodlar.SonIstekTarihiAsync(kullaniciId, amac) is { } son && simdi - son < IstekAraligi;

    public static DogrulamaKodu Olustur(int kullaniciId, KodAmaci amac, string kodHash, DateTime simdi) => new()
    {
        KullaniciId = kullaniciId,
        Amac = amac,
        KodHash = kodHash,
        OlusturmaTarihi = simdi,
        SonKullanmaTarihi = simdi + GecerlilikSuresi,
    };

    /// <summary>
    /// Girilen kodu açık kodla karşılaştırır. Süresi dolan kod kapatılır; yanlış denemeler sayılır ve
    /// <see cref="MaksimumDeneme"/>'ye ulaşınca kod iptal edilir. Kodun kullanılması (kapatılması) çağıranın işidir.
    /// </summary>
    public static async Task<KodKontrolSonucu> KontrolEtAsync(
        DogrulamaKodu? acik, string kod, IParolaHasher hasher, IDogrulamaKoduRepository kodlar, DateTime simdi)
    {
        kod = (kod ?? "").Trim().Replace(" ", "");

        if (acik is null || acik.SonKullanmaTarihi <= simdi)
        {
            if (acik is not null) { acik.KapanisTarihi = simdi; await kodlar.KaydetAsync(); }   // süresi dolan kod kapanır
            return KodKontrolSonucu.Hatali;
        }

        if (kod.Length == Uzunluk && kod.All(char.IsAsciiDigit) && hasher.Dogrula(kod, acik.KodHash))
            return KodKontrolSonucu.Gecerli;

        acik.DenemeSayisi++;
        var iptal = acik.DenemeSayisi >= MaksimumDeneme;
        if (iptal) acik.KapanisTarihi = simdi;
        await kodlar.KaydetAsync();
        return iptal ? KodKontrolSonucu.CokDenendi : KodKontrolSonucu.Hatali;
    }
}
