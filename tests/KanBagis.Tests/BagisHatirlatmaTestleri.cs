using KanBagis.Business.Bagiscilar;
using KanBagis.Business.DisServisler;
using KanBagis.Business.Guvenlik;
using KanBagis.Business.Kimlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;

namespace KanBagis.Tests;

/// <summary>v1.6.0 — "Yeniden bağış yapabilirsiniz" hatırlatması.</summary>
public class BagisHatirlatmaTestleri : IDisposable
{
    // 06.12.2026 10:00 UTC = 13:00 Türkiye (gönderim saatleri içinde)
    private static readonly DateTimeOffset Simdi = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private readonly TestVeritabani _db = new();
    private readonly AyarlanabilirZaman _zaman = new(Simdi);
    private readonly SahteEposta _eposta = new();
    private readonly SahteKanal _kanal = new();
    private readonly KimlikService _kimlik;
    private int _sayac;

    public BagisHatirlatmaTestleri()
    {
        _kimlik = new KimlikService(new KullaniciRepository(_db.Context), new BagisciRepository(_db.Context), new HastaneRepository(_db.Context),
            new EfRepository<KanGrubu>(_db.Context), new Pbkdf2ParolaHasher(iterasyon: 1_000), _zaman);
    }

    public void Dispose() => _db.Dispose();

    private BagisHatirlatmaService Servis(IBildirimKanali? kanal = null) =>
        new(new BagisciRepository(_db.Context), new BagisUygunlukKurali(_zaman), _eposta, kanal ?? _kanal, _zaman);

    /// <summary>Hesabı olan bir bağışçı açar ve <paramref name="gunOnce"/> gün önce bağış yaptırır.</summary>
    private async Task<(int BagisciId, string Eposta)> BagisciAsync(int? gunOnce, Cinsiyet cinsiyet = Cinsiyet.Erkek,
        bool dogrulanmis = true, int kilo = 70, DateOnly? dogum = null)
    {
        var no = ++_sayac;
        var eposta = $"hatirlatma{no}@ornek.com";
        var sonuc = await _kimlik.BagisciKaydetAsync(new BagisciKayitIstegi(eposta, "Gizli1234", TestVerisi.GecerliTc(3000 + no), "Ayşe", "Test",
            "05550000000", dogum ?? new DateOnly(1990, 1, 1), cinsiyet, Math.Max(kilo, 30), "Bingöl", 1));
        Assert.True(sonuc.Basarili, sonuc.Hata);
        var k = sonuc.Kullanici!;
        k.EpostaDogrulandi = dogrulanmis;
        if (kilo < 30) k.Bagisci!.Kilo = kilo;
        if (gunOnce is { } g)
            _db.Context.Bagislar.Add(new Bagis { BagisciId = k.BagisciId!.Value, HastaneId = 1, UniteSayisi = 1, BagisTarihi = Simdi.UtcDateTime.AddDays(-g) });
        await _db.Context.SaveChangesAsync();
        _db.TakibiTemizle();
        return (k.BagisciId!.Value, eposta);
    }

    private int Gonderilen(string eposta) => _eposta.Gonderilenler.Count(g => g.Alici == eposta);

    [Fact]
    public async Task Bekleme_suresi_dolan_bagisciya_bir_kez_hatirlatma_gider()
    {
        var (id, eposta) = await BagisciAsync(gunOnce: 91);

        Assert.Equal(1, await Servis().CalistirAsync());
        Assert.Contains("yeniden bağış yapabilirsiniz", _eposta.Gonderilenler.Single().Konu);
        Assert.NotNull((await _db.Context.Bagiscilar.AsNoTracking().SingleAsync(b => b.Id == id)).SonHatirlatmaTarihi);

        _zaman.Ilerlet(TimeSpan.FromHours(1));
        Assert.Equal(0, await Servis().CalistirAsync());   // ikinci turda tekrar gönderilmez
        Assert.Equal(1, Gonderilen(eposta));
    }

    [Fact]
    public async Task Sure_dolmadan_hatirlatma_gitmez_erkek_90_kadin_120_gun()
    {
        var (_, erkek89) = await BagisciAsync(gunOnce: 89);
        var (_, kadin100) = await BagisciAsync(gunOnce: 100, cinsiyet: Cinsiyet.Kadin);
        var (_, kadin121) = await BagisciAsync(gunOnce: 121, cinsiyet: Cinsiyet.Kadin);

        await Servis().CalistirAsync();

        Assert.Equal(0, Gonderilen(erkek89));
        Assert.Equal(0, Gonderilen(kadin100));
        Assert.Equal(1, Gonderilen(kadin121));
    }

    [Fact]
    public async Task Hic_bagis_yapmamisa_dogrulanmamisa_ve_izni_kapaliya_gitmez()
    {
        var (_, bagissiz) = await BagisciAsync(gunOnce: null);
        var (_, dogrulanmamis) = await BagisciAsync(gunOnce: 200, dogrulanmis: false);
        var (kapaliId, kapali) = await BagisciAsync(gunOnce: 200);
        await _db.Context.Bagiscilar.Where(b => b.Id == kapaliId).ExecuteUpdateAsync(s => s.SetProperty(b => b.HatirlatmaIzni, false));

        Assert.Equal(0, await Servis().CalistirAsync());
        Assert.Equal(0, Gonderilen(bagissiz) + Gonderilen(dogrulanmamis) + Gonderilen(kapali));
    }

    [Fact]
    public async Task Yasi_ya_da_kilosu_uygun_olmayana_gitmez()
    {
        var (_, yasli) = await BagisciAsync(gunOnce: 200, dogum: new DateOnly(1955, 1, 1));   // 71 yaş
        var (_, zayif) = await BagisciAsync(gunOnce: 200, kilo: 45);

        Assert.Equal(0, await Servis().CalistirAsync());
        Assert.Equal(0, Gonderilen(yasli) + Gonderilen(zayif));
    }

    [Theory]
    [InlineData(5)]    // 08:00 Türkiye
    [InlineData(18)]   // 21:00 Türkiye
    [InlineData(23)]   // 02:00 Türkiye
    public async Task Gece_saatlerinde_gonderilmez(int utcSaat)
    {
        await BagisciAsync(gunOnce: 200);
        _zaman.Ilerlet(TimeSpan.FromHours(utcSaat - 10));

        Assert.Equal(0, await Servis().CalistirAsync());
        Assert.Empty(_eposta.Gonderilenler);
    }

    [Fact]
    public async Task Yeni_bagistan_sonra_sure_dolunca_yeniden_hatirlatilir()
    {
        var (id, eposta) = await BagisciAsync(gunOnce: 200);
        await Servis().CalistirAsync();

        // Hatırlatmadan sonra yeniden bağış yaptı; 91 gün sonra yine hatırlatılmalı.
        _db.Context.Bagislar.Add(new Bagis { BagisciId = id, HastaneId = 1, UniteSayisi = 1, BagisTarihi = _zaman.GetUtcNow().UtcDateTime.AddHours(1) });
        await _db.Context.SaveChangesAsync();
        _zaman.Ilerlet(TimeSpan.FromDays(45));
        Assert.Equal(0, await Servis().CalistirAsync());
        _zaman.Ilerlet(TimeSpan.FromDays(47));
        Assert.Equal(1, await Servis().CalistirAsync());
        Assert.Equal(2, Gonderilen(eposta));
    }

    [Fact]
    public async Task Anlik_bildirim_acik_olana_telefon_bildirimi_de_gider_kisisel_veri_icermez()
    {
        var (id, _) = await BagisciAsync(gunOnce: 200);
        _kanal.AcikIdler.Add(id);

        await Servis().CalistirAsync();

        var mesaj = Assert.Single(_kanal.Gonderilenler);
        Assert.False(mesaj.Acil);
        Assert.DoesNotContain("Ayşe", mesaj.Metin + mesaj.Baslik);
    }

    [Fact]
    public async Task Hicbir_kanal_ulasamazsa_isaretlenmez_sonraki_turda_yeniden_denenir()
    {
        var (id, eposta) = await BagisciAsync(gunOnce: 200);
        _eposta.Basarisiz = true;

        Assert.Equal(0, await Servis().CalistirAsync());
        Assert.Null((await _db.Context.Bagiscilar.AsNoTracking().SingleAsync(b => b.Id == id)).SonHatirlatmaTarihi);

        _eposta.Basarisiz = false;
        Assert.Equal(1, await Servis().CalistirAsync());
        Assert.Equal(2, Gonderilen(eposta));
    }

    [Fact]
    public async Task Eposta_gitmese_de_anlik_bildirim_gittiyse_hatirlatilmis_sayilir()
    {
        var (id, _) = await BagisciAsync(gunOnce: 200);
        _kanal.AcikIdler.Add(id);
        _eposta.Basarisiz = true;

        Assert.Equal(1, await Servis().CalistirAsync());
    }

    [Fact]
    public async Task Yeni_bagisci_icin_hatirlatma_varsayilan_acik()
    {
        var (id, _) = await BagisciAsync(gunOnce: null);
        Assert.True((await _db.Context.Bagiscilar.AsNoTracking().SingleAsync(b => b.Id == id)).HatirlatmaIzni);
    }

    [Fact]
    public void Eposta_metni_hatirlatmanin_nasil_kapatilacagini_soyler()
    {
        var metin = BagisHatirlatmaService.EpostaMetni("Ayşe");
        Assert.Contains("Merhaba Ayşe", metin);
        Assert.Contains("Profil sayfasından kapatabilirsiniz", metin);
    }

    private sealed class SahteKanal : IBildirimKanali
    {
        public HashSet<int> AcikIdler { get; } = [];
        public List<DisMesaj> Gonderilenler { get; } = [];
        public string Ad => "sahte";
        public bool Etkin => true;
        public bool BagisciIcinAcikMi(Bagisci b) => AcikIdler.Contains(b.Id);
        public Task<KanalSonucu> GonderAsync(Bagisci b, DisMesaj m, CancellationToken ct)
        {
            Gonderilenler.Add(m);
            return Task.FromResult(KanalSonucu.Tamam);
        }
    }
}
