using System.Security.Cryptography;
using System.Text;
using KanBagis.Business.Bagiscilar;
using KanBagis.Business.Guvenlik;
using KanBagis.Business.Tanimlar;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;

namespace KanBagis.Business.Kimlik;

public interface IKimlikService
{
    Task<KayitSonucu> BagisciKaydetAsync(BagisciKayitIstegi istek);
    Task<KayitSonucu> KurumKaydetAsync(KurumKayitIstegi istek);
    Task<GirisSonucu> GirisYapAsync(string eposta, string parola);

    /// <summary>Giriş yapmış kullanıcının parolasını, mevcut parolasını doğrulayarak değiştirir.</summary>
    Task<ParolaDegistirmeSonucu> ParolaDegistirAsync(int kullaniciId, string mevcutParola, string yeniParola);

    /// <summary>KVKK: bağışçı kendi hesabını siler (parola sorulur). Kişisel veriler anonimleştirilir.</summary>
    Task<HesapSilmeSonucu> HesabiSilAsync(int kullaniciId, string parola);

    /// <summary>Oturum çerezindeki parola damgası hâlâ geçerli mi? (Parola değişince eski oturumlar düşer.)</summary>
    Task<bool> OturumGecerliMiAsync(int kullaniciId, string? parolaDamgasi);
}

public sealed class KimlikService(
    IKullaniciRepository kullanicilar,
    IBagisciRepository bagiscilar,
    IHastaneRepository hastaneler,
    IRepository<KanGrubu> kanGruplari,
    IParolaHasher hasher,
    TimeProvider zaman) : IKimlikService
{
    public const int MaksimumHataliDeneme = 5;
    public static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(15);
    public const int MinimumParolaUzunlugu = 8;

    // Olmayan e-postayla giriş denendiğinde de bir hash doğrulaması yapılır (aşağıya bakın).
    private static string? _sahteHash;

    public async Task<KayitSonucu> BagisciKaydetAsync(BagisciKayitIstegi istek)
    {
        var eposta = EpostaNormallestir(istek.Eposta);

        var tc = istek.TcKimlikNo.Trim();

        if (ParolaKuralHatasi(istek.Parola) is { } parolaHatasi)
            return KayitSonucu.Hatali(parolaHatasi);
        if (!BagisciDogrulama.TcKimlikNoGecerliMi(tc))
            return KayitSonucu.Hatali("TC kimlik numarası geçersiz.");
        if (BagisciDogrulama.YasHesapla(istek.DogumTarihi, Bugun()) < BagisciDogrulama.KayitIcinMinimumYas)
            return KayitSonucu.Hatali($"Bağışçı olarak kayıt için en az {BagisciDogrulama.KayitIcinMinimumYas} yaşında olmalısınız.");
        if (BagisciDogrulama.OrtakAlanHatasi(istek.Telefon.Trim(), istek.Il, istek.Kilo) is { } alanHatasi)
            return KayitSonucu.Hatali(alanHatasi);
        if (await kanGruplari.IdIleGetirAsync(istek.KanGrubuId) is null)
            return KayitSonucu.Hatali("Geçerli bir kan grubu seçin.");
        if (await kullanicilar.EpostaKayitliMiAsync(eposta))
            return KayitSonucu.Hatali("Bu e-posta adresiyle kayıtlı bir hesap var.");
        if (await bagiscilar.TcIleGetirAsync(tc) is not null)
            return KayitSonucu.Hatali("Bu TC kimlik numarasıyla kayıtlı bir bağışçı var.");

        // Kullanıcı ve bağışçı aynı SaveChanges içinde (tek transaction) eklenir:
        // biri başarısız olursa ikisi de kaydedilmez.
        var kullanici = new Kullanici
        {
            Eposta = eposta,
            ParolaHash = hasher.Hashle(istek.Parola),
            Rol = KullaniciRolu.Bagisci,
            OlusturmaTarihi = Simdi(),
            Bagisci = new Bagisci
            {
                TcKimlikNo = tc,
                Ad = istek.Ad.Trim(),
                Soyad = istek.Soyad.Trim(),
                Telefon = istek.Telefon.Trim(),
                Eposta = eposta,
                DogumTarihi = istek.DogumTarihi,
                Cinsiyet = istek.Cinsiyet,
                Kilo = istek.Kilo,
                Sehir = istek.Il,
                KanGrubuId = istek.KanGrubuId,
            },
        };

        await kullanicilar.EkleAsync(kullanici);
        return KayitSonucu.Tamam(kullanici);
    }

    public async Task<KayitSonucu> KurumKaydetAsync(KurumKayitIstegi istek)
    {
        var eposta = EpostaNormallestir(istek.Eposta);

        if (ParolaKuralHatasi(istek.Parola) is { } parolaHatasi)
            return KayitSonucu.Hatali(parolaHatasi);
        if (!Iller.GecerliMi(istek.Il))
            return KayitSonucu.Hatali("Geçerli bir il seçin.");
        if (!BagisciDogrulama.TelefonGecerliMi(istek.Telefon.Trim()))
            return KayitSonucu.Hatali("Telefon 0 ile başlayan 11 hane olmalıdır.");
        if (await kullanicilar.EpostaKayitliMiAsync(eposta))
            return KayitSonucu.Hatali("Bu e-posta adresiyle kayıtlı bir hesap var.");
        if (await hastaneler.AdVeSehirIleVarMiAsync(istek.HastaneAdi.Trim(), istek.Il))
            return KayitSonucu.Hatali("Bu hastane zaten kayıtlı.");

        var kullanici = new Kullanici
        {
            Eposta = eposta,
            ParolaHash = hasher.Hashle(istek.Parola),
            Rol = KullaniciRolu.Kurum,
            OlusturmaTarihi = Simdi(),
            Hastane = new Hastane
            {
                Ad = istek.HastaneAdi.Trim(),
                Sehir = istek.Il,
                Telefon = istek.Telefon.Trim(),
            },
        };

        await kullanicilar.EkleAsync(kullanici);
        return KayitSonucu.Tamam(kullanici);
    }

    public async Task<GirisSonucu> GirisYapAsync(string eposta, string parola)
    {
        var kullanici = await kullanicilar.EpostaIleGetirAsync(EpostaNormallestir(eposta));
        var simdi = Simdi();

        if (kullanici is null)
        {
            // Hesap yoksa da bir hash doğrulaması yapılır. Böylece "e-posta yok" yanıtı
            // "parola yanlış" yanıtından daha hızlı dönmez ve saldırgan cevap süresine bakarak
            // hangi e-postaların kayıtlı olduğunu anlayamaz.
            hasher.Dogrula(parola, _sahteHash ??= hasher.Hashle(Guid.NewGuid().ToString()));
            return new GirisSonucu(GirisDurumu.HataliBilgi);
        }

        if (kullanici.KilitBitisTarihi > simdi)
            return new GirisSonucu(GirisDurumu.HesapKilitli, KilitBitisTarihi: kullanici.KilitBitisTarihi);

        if (!hasher.Dogrula(parola, kullanici.ParolaHash))
        {
            kullanici.BasarisizGirisSayisi++;
            if (kullanici.BasarisizGirisSayisi >= MaksimumHataliDeneme)
            {
                // Kaba kuvvet (brute force) saldırısını yavaşlatmak için hesap geçici olarak kilitlenir.
                kullanici.KilitBitisTarihi = simdi + KilitSuresi;
                kullanici.BasarisizGirisSayisi = 0;
                await kullanicilar.GuncelleAsync(kullanici);
                return new GirisSonucu(GirisDurumu.HesapKilitli, KilitBitisTarihi: kullanici.KilitBitisTarihi);
            }

            await kullanicilar.GuncelleAsync(kullanici);
            return new GirisSonucu(GirisDurumu.HataliBilgi);
        }

        kullanici.BasarisizGirisSayisi = 0;
        kullanici.KilitBitisTarihi = null;
        kullanici.SonGirisTarihi = simdi;
        await kullanicilar.GuncelleAsync(kullanici);

        return new GirisSonucu(GirisDurumu.Basarili, kullanici);
    }

    public async Task<ParolaDegistirmeSonucu> ParolaDegistirAsync(int kullaniciId, string mevcutParola, string yeniParola)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId);
        if (kullanici is null)
            return new ParolaDegistirmeSonucu(ParolaDegistirmeDurumu.MevcutParolaHatali, "Mevcut parola hatalı.");

        var simdi = Simdi();
        if (kullanici.KilitBitisTarihi > simdi)
            return Kilitli(kullanici);

        // Mevcut parola sorulur: açık unutulmuş bir oturumu ele geçiren kişi parolayı değiştirip hesabı alamasın.
        // Yanlış denemeler giriş sayacına eklenir; oturum üzerinden de parola tahmin edilemez.
        if (!hasher.Dogrula(mevcutParola ?? "", kullanici.ParolaHash))
        {
            kullanici.BasarisizGirisSayisi++;
            if (kullanici.BasarisizGirisSayisi >= MaksimumHataliDeneme)
            {
                kullanici.KilitBitisTarihi = simdi + KilitSuresi;
                kullanici.BasarisizGirisSayisi = 0;
                await kullanicilar.GuncelleAsync(kullanici);
                return Kilitli(kullanici);
            }
            await kullanicilar.GuncelleAsync(kullanici);
            return new ParolaDegistirmeSonucu(ParolaDegistirmeDurumu.MevcutParolaHatali, "Mevcut parola hatalı.");
        }

        if (ParolaKuralHatasi(yeniParola) is { } parolaHatasi)
            return new ParolaDegistirmeSonucu(ParolaDegistirmeDurumu.ParolaGecersiz, parolaHatasi);
        if (hasher.Dogrula(yeniParola, kullanici.ParolaHash))
            return new ParolaDegistirmeSonucu(ParolaDegistirmeDurumu.ParolaGecersiz, "Yeni parola mevcut parolayla aynı olamaz.");

        kullanici.ParolaHash = hasher.Hashle(yeniParola);
        kullanici.BasarisizGirisSayisi = 0;
        await kullanicilar.GuncelleAsync(kullanici);
        return new ParolaDegistirmeSonucu(ParolaDegistirmeDurumu.Basarili, Kullanici: kullanici);
    }

    public async Task<HesapSilmeSonucu> HesabiSilAsync(int kullaniciId, string parola)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId);
        if (kullanici is null) return new(HesapSilmeDurumu.ParolaHatali, "Parola hatalı.");
        // Kurum hesabı kurumun (hastanenin) kaydıdır, kişisel veri değil; açık talepler ve bağış kayıtları ona bağlı.
        if (kullanici.Rol != KullaniciRolu.Bagisci || kullanici.BagisciId is not { } bagisciId)
            return new(HesapSilmeDurumu.Desteklenmiyor, "Kurum ve yönetici hesapları buradan silinemez; sistem yöneticisine başvurun.");

        var simdi = Simdi();
        if (kullanici.KilitBitisTarihi > simdi)
            return new(HesapSilmeDurumu.HesapKilitli, Kilitli(kullanici).Mesaj);

        // Parola sorulur: açık kalmış bir oturumdan hesabı başkası silemesin. Yanlışlar giriş sayacına eklenir.
        if (!hasher.Dogrula(parola ?? "", kullanici.ParolaHash))
        {
            kullanici.BasarisizGirisSayisi++;
            if (kullanici.BasarisizGirisSayisi >= MaksimumHataliDeneme)
            {
                kullanici.KilitBitisTarihi = simdi + KilitSuresi;
                kullanici.BasarisizGirisSayisi = 0;
                await kullanicilar.GuncelleAsync(kullanici);
                return new(HesapSilmeDurumu.HesapKilitli, Kilitli(kullanici).Mesaj);
            }
            await kullanicilar.GuncelleAsync(kullanici);
            return new(HesapSilmeDurumu.ParolaHatali, "Parola hatalı.");
        }

        await bagiscilar.HesabiSilVeAnonimlestirAsync(kullanici.Id, bagisciId, simdi);
        return new(HesapSilmeDurumu.Silindi);
    }

    public async Task<bool> OturumGecerliMiAsync(int kullaniciId, string? parolaDamgasi)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId);
        return kullanici is not null && parolaDamgasi == ParolaDamgasi(kullanici.ParolaHash);
    }

    /// <summary>
    /// Parola hash'inden türetilen kısa damga; oturum çerezine yazılır. Parola değişince (değiştirme ya da e-postayla
    /// yenileme) damga da değişir ve diğer cihazlardaki eski oturumlar geçersiz olur. Hash'in kendisi çereze konmaz.
    /// </summary>
    public static string ParolaDamgasi(string parolaHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(parolaHash)))[..16];

    private static ParolaDegistirmeSonucu Kilitli(Kullanici k) =>
        new(ParolaDegistirmeDurumu.HesapKilitli,
            $"Çok sayıda hatalı deneme yapıldı. Hesap {TurkiyeZamani.Yerel(k.KilitBitisTarihi!.Value):HH:mm} saatine kadar kilitli.");

    /// <summary>Parola kuralı iş katmanında da denetlenir; yalnızca formdaki doğrulamaya güvenilmez.</summary>
    public static string? ParolaKuralHatasi(string parola)
    {
        if (string.IsNullOrEmpty(parola) || parola.Length < MinimumParolaUzunlugu)
            return $"Parola en az {MinimumParolaUzunlugu} karakter olmalıdır.";
        if (!parola.Any(char.IsLetter) || !parola.Any(char.IsDigit))
            return "Parola en az bir harf ve bir rakam içermelidir.";
        return null;
    }

    /// <summary>
    /// E-posta karşılaştırması büyük/küçük harf duyarsızdır. Türkçe klavyede yazılan "İ" (U+0130) ToLowerInvariant ile
    /// "i̇" (i + birleşen nokta) olur ve "i" ile eşleşmez; bu yüzden önce "I"ya çevrilir (H13-03).
    /// </summary>
    public static string EpostaNormallestir(string eposta) => eposta.Trim().Replace('İ', 'I').ToLowerInvariant();

    private DateTime Simdi() => zaman.GetUtcNow().UtcDateTime;

    private DateOnly Bugun() => TurkiyeZamani.Bugun(zaman);
}
