using KanBagis.Business.Eposta;
using KanBagis.Business.Guvenlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;

namespace KanBagis.Business.Kimlik;

public enum SifirlamaDurumu
{
    Basarili,
    KodHatali,          // kod yanlış, süresi dolmuş, kullanılmış ya da hiç istenmemiş — kullanıcıya hepsi aynı mesaj
    CokDenendi,         // bu kodla çok sayıda yanlış deneme yapıldı; kod iptal edildi
    ParolaGecersiz,
}

public sealed record SifirlamaSonucu(SifirlamaDurumu Durum, string? Mesaj = null);

public interface IParolaSifirlamaService
{
    /// <summary>
    /// E-posta kayıtlıysa yeni kod üretip gönderir. Kayıtlı olsa da olmasa da AYNI şekilde döner (sonuç dönmez):
    /// böylece formdan hangi e-postaların kayıtlı olduğu öğrenilemez.
    /// </summary>
    Task KodGonderAsync(string eposta);

    Task<SifirlamaSonucu> ParolayiYenileAsync(string eposta, string kod, string yeniParola);
}

/// <summary>
/// "Parolamı unuttum" akışı:
///   1) Kullanıcı e-postasını girer → 6 haneli rastgele kod üretilir, yalnızca hash'i saklanır, kod e-postayla gönderilir.
///   2) Kullanıcı kodu ve yeni parolayı girer → kod doğruysa parola değişir, kod bir daha kullanılamaz.
/// Güvenlik kuralları: kod üretimi, süre, deneme ve istek sınırları TekKullanimlikKod sınıfında; ayrıca
///   • Kayıtlı olmayan e-posta için de aynı yanıt ve benzer süre (hesap varlığı sızmaz).
///   • Parola yenilenince giriş kilidi açılır ve e-posta doğrulanmış sayılır.
/// </summary>
public sealed class ParolaSifirlamaService(
    IKullaniciRepository kullanicilar,
    IDogrulamaKoduRepository kodlar,
    IParolaHasher hasher,
    IEpostaGonderici eposta,
    TimeProvider zaman) : IParolaSifirlamaService
{
    public static readonly TimeSpan KodGecerlilikSuresi = TekKullanimlikKod.GecerlilikSuresi;
    public static readonly TimeSpan IstekAraligi = TekKullanimlikKod.IstekAraligi;
    public const int MaksimumDeneme = TekKullanimlikKod.MaksimumDeneme;
    public const int KodUzunlugu = TekKullanimlikKod.Uzunluk;

    public async Task KodGonderAsync(string epostaAdresi)
    {
        var kullanici = await kullanicilar.EpostaIleGetirAsync(KimlikService.EpostaNormallestir(epostaAdresi ?? ""));
        var simdi = zaman.GetUtcNow().UtcDateTime;
        var kod = KodUret();
        var kodHash = hasher.Hashle(kod);   // hesap yoksa da hesaplanır: yanıt süresi hesabın varlığını ele vermesin

        if (kullanici is null) return;
        if (await TekKullanimlikKod.CokSikMiAsync(kodlar, kullanici.Id, KodAmaci.ParolaSifirlama, simdi)) return;

        await kodlar.YeniKodEkleAsync(TekKullanimlikKod.Olustur(kullanici.Id, KodAmaci.ParolaSifirlama, kodHash, simdi), simdi);
        await eposta.GonderAsync(kullanici.Eposta, "Kan Bağışı — parola yenileme kodu", EpostaMetni(kod));
    }

    public async Task<SifirlamaSonucu> ParolayiYenileAsync(string epostaAdresi, string kod, string yeniParola)
    {
        if (KimlikService.ParolaKuralHatasi(yeniParola) is { } parolaHatasi)
            return new SifirlamaSonucu(SifirlamaDurumu.ParolaGecersiz, parolaHatasi);

        var kullanici = await kullanicilar.EpostaIleGetirAsync(KimlikService.EpostaNormallestir(epostaAdresi ?? ""));
        var acik = kullanici is null ? null : await kodlar.AcikKoduGetirAsync(kullanici.Id, KodAmaci.ParolaSifirlama);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        switch (await TekKullanimlikKod.KontrolEtAsync(acik, kod, hasher, kodlar, simdi))
        {
            case KodKontrolSonucu.CokDenendi:
                return new SifirlamaSonucu(SifirlamaDurumu.CokDenendi,
                    "Çok sayıda yanlış kod girildi; bu kod iptal edildi. Lütfen yeni kod isteyin.");
            case KodKontrolSonucu.Hatali:
                return Hatali();
        }

        await kodlar.KoduKullanVeParolayiDegistirAsync(acik!, hasher.Hashle(yeniParola), simdi);
        return new SifirlamaSonucu(SifirlamaDurumu.Basarili);
    }

    private static SifirlamaSonucu Hatali() =>
        new(SifirlamaDurumu.KodHatali, "Kod hatalı ya da süresi dolmuş. Kodu kontrol edin veya yeni kod isteyin.");

    public static string KodUret() => TekKullanimlikKod.Uret();

    public static string EpostaMetni(string kod) => $"""
        Merhaba,

        Kan Bağışı Yönetim Sistemi hesabınız için parola yenileme isteği aldık.

        Parola yenileme kodunuz:  {kod}

        Kod {(int)KodGecerlilikSuresi.TotalMinutes} dakika geçerlidir ve yalnızca bir kez kullanılabilir.
        Kodu kimseyle paylaşmayın; sistem çalışanları bu kodu asla sizden istemez.

        Bu isteği siz yapmadıysanız bu e-postayı dikkate almayın; parolanız değişmez.

        Kan Bağışı Yönetim Sistemi
        """;
}
