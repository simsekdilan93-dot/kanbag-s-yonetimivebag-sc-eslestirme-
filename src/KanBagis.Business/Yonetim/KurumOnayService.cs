using System.Net.Mail;
using KanBagis.Business.Eposta;
using KanBagis.Business.Guvenlik;
using KanBagis.Business.Kimlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;

namespace KanBagis.Business.Yonetim;

public sealed record OnayIslemSonucu(bool Basarili, string Mesaj);

public interface IKurumOnayService
{
    Task<List<KurumKaydi>> KurumlarAsync(KurumOnayDurumu? durum = null);
    Task<int> BekleyenSayisiAsync();
    Task<bool> YoneticiVarMiAsync();

    /// <summary>Kurum talep açabilir, stok/tahmin/istatistik sayfalarına girebilir mi?</summary>
    Task<bool> OnayliMiAsync(int hastaneId);

    Task<OnayIslemSonucu> OnaylaAsync(int hastaneId);
    Task<OnayIslemSonucu> ReddetAsync(int hastaneId, string neden);

    /// <summary>Yönetici hesabı açar (yalnızca sunucudaki komut satırından: <c>dotnet KanBagis.Web.dll yonetici-ekle</c>).</summary>
    Task<KayitSonucu> YoneticiEkleAsync(string eposta, string parola);
}

/// <summary>
/// Kurum onayı (v1.4.0). Kayıt formu herkese açık olduğu için biri kendini "hastane" diye kaydedip bağışçılara sahte
/// acil çağrı gönderebilirdi. Artık yeni kurum <see cref="KurumOnayDurumu.Beklemede"/> başlar; yönetici kurumu
/// (ör. telefonla arayarak) doğrulayıp onaylayana kadar talep açamaz. Karar kuruma e-postayla bildirilir.
/// </summary>
public sealed class KurumOnayService(
    IHastaneRepository hastaneler,
    IKullaniciRepository kullanicilar,
    IParolaHasher hasher,
    IEpostaGonderici eposta,
    TimeProvider zaman) : IKurumOnayService
{
    public const int RedNedeniEnUzun = 300;

    public Task<List<KurumKaydi>> KurumlarAsync(KurumOnayDurumu? durum = null) => hastaneler.KurumKayitlariAsync(durum);

    public Task<int> BekleyenSayisiAsync() => hastaneler.SayAsync(KurumOnayDurumu.Beklemede);

    public async Task<bool> YoneticiVarMiAsync() => (await kullanicilar.RolSayisiAsync(KullaniciRolu.Yonetici)) > 0;

    public async Task<bool> OnayliMiAsync(int hastaneId) =>
        await hastaneler.OnayDurumuAsync(hastaneId) == KurumOnayDurumu.Onaylandi;

    public async Task<OnayIslemSonucu> OnaylaAsync(int hastaneId)
    {
        var hastane = await hastaneler.IdIleGetirAsync(hastaneId);
        if (hastane is null) return new(false, "Kurum bulunamadı.");
        if (hastane.OnayDurumu == KurumOnayDurumu.Onaylandi) return new(false, $"{hastane.Ad} zaten onaylı.");

        hastane.OnayDurumu = KurumOnayDurumu.Onaylandi;
        hastane.OnayTarihi = zaman.GetUtcNow().UtcDateTime;
        hastane.RedNedeni = null;
        await hastaneler.GuncelleAsync(hastane);

        var gitti = await BildirAsync(hastane, "Kan Bağışı — kurum kaydınız onaylandı", $"""
            Merhaba,

            {hastane.Ad} ({hastane.Sehir}) kurum kaydınız onaylandı. Artık kan talebi açabilir,
            stok takibi, tahmin ve istatistik sayfalarını kullanabilirsiniz.

            Kan Bağışı Yönetim Sistemi
            """);
        return new(true, $"{hastane.Ad} onaylandı.{EpostaNotu(gitti)}");
    }

    public async Task<OnayIslemSonucu> ReddetAsync(int hastaneId, string neden)
    {
        neden = (neden ?? "").Trim();
        if (neden.Length == 0) return new(false, "Ret nedeni yazın; kuruma gösterilecek.");
        if (neden.Length > RedNedeniEnUzun) return new(false, $"Ret nedeni en fazla {RedNedeniEnUzun} karakter olabilir.");

        var hastane = await hastaneler.IdIleGetirAsync(hastaneId);
        if (hastane is null) return new(false, "Kurum bulunamadı.");
        // Onaylı kurumun onayı bu ekrandan geri alınmaz: açık talepleri ve bağış kayıtları vardır (bilinçli sınır).
        if (hastane.OnayDurumu != KurumOnayDurumu.Beklemede) return new(false, $"{hastane.Ad} beklemede değil; yalnızca bekleyen kayıt reddedilebilir.");

        hastane.OnayDurumu = KurumOnayDurumu.Reddedildi;
        hastane.OnayTarihi = zaman.GetUtcNow().UtcDateTime;
        hastane.RedNedeni = neden;
        await hastaneler.GuncelleAsync(hastane);

        var gitti = await BildirAsync(hastane, "Kan Bağışı — kurum kaydınız onaylanmadı", $"""
            Merhaba,

            {hastane.Ad} ({hastane.Sehir}) kurum kaydınız onaylanmadı.

            Neden: {neden}

            Bir yanlışlık olduğunu düşünüyorsanız sistem yöneticisiyle iletişime geçin.

            Kan Bağışı Yönetim Sistemi
            """);
        return new(true, $"{hastane.Ad} reddedildi.{EpostaNotu(gitti)}");
    }

    public async Task<KayitSonucu> YoneticiEkleAsync(string epostaAdresi, string parola)
    {
        var adres = KimlikService.EpostaNormallestir(epostaAdresi ?? "");
        if (!MailAddress.TryCreate(adres, out var m) || m.Address != adres || !adres.Contains('.'))
            return KayitSonucu.Hatali("Geçerli bir e-posta girin.");
        if (KimlikService.ParolaKuralHatasi(parola) is { } hata)
            return KayitSonucu.Hatali(hata);
        if (await kullanicilar.EpostaKayitliMiAsync(adres))
            return KayitSonucu.Hatali("Bu e-posta adresiyle kayıtlı bir hesap var.");

        var kullanici = new Kullanici
        {
            Eposta = adres,
            ParolaHash = hasher.Hashle(parola),
            Rol = KullaniciRolu.Yonetici,
            EpostaDogrulandi = true,   // sunucuda komutla açıldı
            OlusturmaTarihi = zaman.GetUtcNow().UtcDateTime,
        };
        await kullanicilar.EkleAsync(kullanici);
        return KayitSonucu.Tamam(kullanici);
    }

    private async Task<bool?> BildirAsync(Hastane hastane, string konu, string metin)
    {
        var kayit = (await hastaneler.KurumKayitlariAsync()).FirstOrDefault(k => k.Hastane.Id == hastane.Id);
        if (kayit is null || kayit.Epostalar.Count == 0) return null;   // örnek veri: hesabı olmayan hastane
        var hepsi = true;
        foreach (var adres in kayit.Epostalar)
            hepsi &= await eposta.GonderAsync(adres, konu, metin);
        return hepsi;
    }

    private static string EpostaNotu(bool? gitti) => gitti switch
    {
        true => " Kuruma e-posta gönderildi.",
        false => " Uyarı: kuruma e-posta gönderilemedi (SMTP ayarlarını kontrol edin).",
        null => "",
    };
}
