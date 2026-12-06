using KanBagis.Business.Eposta;
using KanBagis.Business.Guvenlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;

namespace KanBagis.Business.Kimlik;

public enum KodGonderimDurumu { Gonderildi, CokSik, ZatenDogrulanmis, Gonderilemedi }

public enum EpostaDogrulamaDurumu { Basarili, KodHatali, CokDenendi, ZatenDogrulanmis }

public sealed record EpostaDogrulamaSonucu(EpostaDogrulamaDurumu Durum, string? Mesaj = null, Kullanici? Kullanici = null);

public interface IEpostaDogrulamaService
{
    Task<KodGonderimDurumu> KodGonderAsync(int kullaniciId);
    Task<EpostaDogrulamaSonucu> DogrulaAsync(int kullaniciId, string kod);

    /// <summary>Doğrulanmışsa güncel hesabı döner (oturum çerezini yenilemek için), değilse null.</summary>
    Task<Kullanici?> DogrulanmisHesapAsync(int kullaniciId);
}

/// <summary>
/// Kayıtta e-posta doğrulama (v1.5.0): başkasının e-posta adresiyle hesap açılmasını engeller. Kayıttan sonra e-postaya
/// 6 haneli kod gider; kod girilene kadar hesap yalnızca hesap sayfalarını kullanabilir ve bağışçıya kan çağrısı gitmez.
/// Kod kuralları "Parolamı unuttum" ile aynıdır (<see cref="TekKullanimlikKod"/>).
/// </summary>
public sealed class EpostaDogrulamaService(
    IKullaniciRepository kullanicilar,
    IDogrulamaKoduRepository kodlar,
    IParolaHasher hasher,
    IEpostaGonderici eposta,
    TimeProvider zaman) : IEpostaDogrulamaService
{
    public async Task<KodGonderimDurumu> KodGonderAsync(int kullaniciId)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId);
        if (kullanici is null || kullanici.EpostaDogrulandi) return KodGonderimDurumu.ZatenDogrulanmis;

        var simdi = zaman.GetUtcNow().UtcDateTime;
        if (await TekKullanimlikKod.CokSikMiAsync(kodlar, kullaniciId, KodAmaci.EpostaDogrulama, simdi)) return KodGonderimDurumu.CokSik;

        var kod = TekKullanimlikKod.Uret();
        await kodlar.YeniKodEkleAsync(TekKullanimlikKod.Olustur(kullaniciId, KodAmaci.EpostaDogrulama, hasher.Hashle(kod), simdi), simdi);
        return await eposta.GonderAsync(kullanici.Eposta, "Kan Bağışı — e-posta doğrulama kodu", EpostaMetni(kod))
            ? KodGonderimDurumu.Gonderildi
            : KodGonderimDurumu.Gonderilemedi;
    }

    public async Task<EpostaDogrulamaSonucu> DogrulaAsync(int kullaniciId, string kod)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId);
        if (kullanici is null) return new(EpostaDogrulamaDurumu.KodHatali, "Kod hatalı ya da süresi dolmuş.");
        if (kullanici.EpostaDogrulandi) return new(EpostaDogrulamaDurumu.ZatenDogrulanmis, Kullanici: kullanici);

        var simdi = zaman.GetUtcNow().UtcDateTime;
        var acik = await kodlar.AcikKoduGetirAsync(kullaniciId, KodAmaci.EpostaDogrulama);
        switch (await TekKullanimlikKod.KontrolEtAsync(acik, kod, hasher, kodlar, simdi))
        {
            case KodKontrolSonucu.CokDenendi:
                return new(EpostaDogrulamaDurumu.CokDenendi, "Çok sayıda yanlış kod girildi; bu kod iptal edildi. Yeni kod isteyin.");
            case KodKontrolSonucu.Hatali:
                return new(EpostaDogrulamaDurumu.KodHatali, "Kod hatalı ya da süresi dolmuş. Kodu kontrol edin veya yeni kod isteyin.");
        }

        await kodlar.KoduKullanVeEpostayiDogrulaAsync(acik!, simdi);
        return new(EpostaDogrulamaDurumu.Basarili, Kullanici: await kullanicilar.IdIleGetirAsync(kullaniciId));
    }

    public async Task<Kullanici?> DogrulanmisHesapAsync(int kullaniciId) =>
        await kullanicilar.IdIleGetirAsync(kullaniciId) is { EpostaDogrulandi: true } k ? k : null;

    public static string EpostaMetni(string kod) => $"""
        Merhaba,

        Kan Bağışı Yönetim Sistemi'ne hoş geldiniz. Hesabınızı kullanmaya başlamak için e-posta adresinizi doğrulayın.

        Doğrulama kodunuz:  {kod}

        Kod {(int)TekKullanimlikKod.GecerlilikSuresi.TotalMinutes} dakika geçerlidir ve yalnızca bir kez kullanılabilir.
        Kodu kimseyle paylaşmayın.

        Bu hesabı siz açmadıysanız bu e-postayı dikkate almayın; adresiniz doğrulanmadıkça hesap kullanılamaz.

        Kan Bağışı Yönetim Sistemi
        """;
}
