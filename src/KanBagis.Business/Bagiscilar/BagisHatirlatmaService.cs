using KanBagis.Business.DisServisler;
using KanBagis.Business.Eposta;
using KanBagis.DataAccess.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KanBagis.Business.Bagiscilar;

/// <summary>
/// "Yeniden bağış yapabilirsiniz" hatırlatması (v1.6.0). Bekleme süresi (erkek 90 / kadın 120 gün) dolan ve yaş/kilo
/// koşullarını sağlayan bağışçıya bir kez e-posta, anlık bildirimi açıksa telefon bildirimi gider.
///   • Yalnızca hatırlatma izni açık ve e-postası doğrulanmış hesaplar (profilden kapatılabilir).
///   • Her bağıştan sonra bir hatırlatma (SonHatirlatmaTarihi son bağıştan sonraysa tekrar gönderilmez).
///   • Türkiye saatiyle 09:00–21:00 dışında gönderilmez; gece insanları uyandırmasın.
///   • Telefon mesajında kişisel veri yok (KVKK); SMS kullanılmaz (ücretli, acil olmayan mesaj için gereksiz).
/// </summary>
public sealed class BagisHatirlatmaService(
    IBagisciRepository bagiscilar,
    BagisUygunlukKurali kural,
    IEpostaGonderici eposta,
    IBildirimKanali? anlikBildirim,
    TimeProvider zaman)
{
    public const int GonderimBaslangicSaati = 9;
    public const int GonderimBitisSaati = 21;
    public const int PartiBoyutu = 200;

    /// <summary>Bir tur çalışır; gönderilen hatırlatma sayısını döner.</summary>
    public async Task<int> CalistirAsync(CancellationToken ct = default)
    {
        var simdi = zaman.GetUtcNow().UtcDateTime;
        var saat = TurkiyeZamani.Yerel(simdi).Hour;
        if (saat < GonderimBaslangicSaati || saat >= GonderimBitisSaati) return 0;

        // Ön süzme: en kısa bekleme süresi (90 gün) dolmamış olan kimse aday değil; kesin karar kuralda.
        var enGec = simdi.AddDays(-(BagisUygunlukKurali.ErkekBagisAraligiGun - 1));
        var sayi = 0;
        foreach (var aday in await bagiscilar.HatirlatmaAdaylariAsync(enGec, PartiBoyutu))
        {
            ct.ThrowIfCancellationRequested();
            var b = aday.Bagisci;
            if (!kural.Degerlendir(b, aday.SonBagisTarihi).Uygun) continue;

            var gitti = await eposta.GonderAsync(aday.Eposta, "Kan Bağışı — yeniden bağış yapabilirsiniz", EpostaMetni(b.Ad), ct);
            if (anlikBildirim is { Etkin: true } && anlikBildirim.BagisciIcinAcikMi(b))
            {
                var sonuc = await anlikBildirim.GonderAsync(b, new DisMesaj("Yeniden bağış yapabilirsiniz",
                    "Son bağışınızın üzerinden yeterli süre geçti. Kan bağışı için uygunsunuz; ayrıntı için siteye girin.", Acil: false), ct);
                gitti |= sonuc.Tur == KanalSonucTuru.Basarili;
            }

            // Hiçbir kanal ulaşamadıysa işaretlenmez: bir sonraki turda yeniden denenir.
            if (!gitti) continue;
            await bagiscilar.HatirlatildiAsync(b.Id, simdi);
            sayi++;
        }
        return sayi;
    }

    public static string EpostaMetni(string ad) => $"""
        Merhaba {ad},

        Son kan bağışınızın üzerinden yeterli süre geçti; yeniden bağış yapabilirsiniz.
        Bir bağış üç hayat kurtarabilir. Yakınınızdaki acil çağrıları görmek için sitedeki panelinize bakabilirsiniz.

        Bu hatırlatmayı istemiyorsanız sitede Profil sayfasından kapatabilirsiniz.

        Kan Bağışı Yönetim Sistemi
        """;
}

/// <summary>Hatırlatma servisini saatte bir çalıştırır. İlk tur uygulama açıldıktan birkaç dakika sonra.</summary>
public sealed class BagisHatirlatmaArkaPlanServisi(IServiceScopeFactory kapsamlar, ILogger<BagisHatirlatmaArkaPlanServisi> log) : BackgroundService
{
    public static readonly TimeSpan IlkGecikme = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan Aralik = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        try { await Task.Delay(IlkGecikme, durdur); } catch (OperationCanceledException) { return; }
        using var zamanlayici = new PeriodicTimer(Aralik);
        do
        {
            try
            {
                using var kapsam = kapsamlar.CreateScope();
                var sayi = await kapsam.ServiceProvider.GetRequiredService<BagisHatirlatmaService>().CalistirAsync(durdur);
                if (sayi > 0) log.LogInformation("{Sayi} bağışçıya yeniden bağış hatırlatması gönderildi.", sayi);
            }
            catch (OperationCanceledException) when (durdur.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogError(ex, "Yeniden bağış hatırlatması turunda beklenmeyen hata.");
            }
        } while (await zamanlayici.WaitForNextTickAsync(durdur).ConfigureAwait(false));
    }
}
