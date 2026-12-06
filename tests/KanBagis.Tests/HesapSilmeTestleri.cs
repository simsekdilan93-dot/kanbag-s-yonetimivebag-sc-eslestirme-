using KanBagis.Business.Guvenlik;
using KanBagis.Business.Kimlik;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;

namespace KanBagis.Tests;

/// <summary>v1.7.0 — Hesabımı sil (KVKK): kişisel veriler silinir, bağış kayıtları kişiye bağlanamadan kalır.</summary>
public class HesapSilmeTestleri : IDisposable
{
    private const string Eposta = "silinecek@ornek.com";
    private const string Parola = "Gizli1234";
    private readonly TestVeritabani _db = new();
    private readonly AyarlanabilirZaman _zaman = new(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));
    private readonly KimlikService _kimlik;
    private readonly int _kullaniciId;
    private readonly int _bagisciId;

    public HesapSilmeTestleri()
    {
        _kimlik = new KimlikService(new KullaniciRepository(_db.Context), new BagisciRepository(_db.Context), new HastaneRepository(_db.Context),
            new EfRepository<KanGrubu>(_db.Context), new Pbkdf2ParolaHasher(iterasyon: 1_000), _zaman);
        var k = _kimlik.BagisciKaydetAsync(new BagisciKayitIstegi(Eposta, Parola, TestVerisi.GecerliTc(4001), "Zeynep", "Kaya",
            "05551112233", new DateOnly(1993, 7, 15), Cinsiyet.Kadin, 60, "Bingöl", 1)).Result.Kullanici!;
        _kullaniciId = k.Id;
        _bagisciId = k.BagisciId!.Value;
    }

    public void Dispose() => _db.Dispose();

    private async Task<Bagisci> BagisciAsync()
    {
        _db.TakibiTemizle();
        return await _db.Context.Bagiscilar.SingleAsync(b => b.Id == _bagisciId);
    }

    /// <summary>Açık bir talep (kabul edilmiş bildirimle) ve kapanmış bir talep (bildirim + bağış) oluşturur.</summary>
    private async Task<(int AcikTalep, int KapaliTalep)> GecmisOlusturAsync()
    {
        var simdi = _zaman.GetUtcNow().UtcDateTime;
        var acik = new KanTalebi { HastaneId = 3, KanGrubuId = 1, UniteSayisi = 2, Aciliyet = Aciliyet.Acil, Durum = TalepDurumu.Acik, OlusturmaTarihi = simdi.AddDays(-1) };
        var kapali = new KanTalebi { HastaneId = 3, KanGrubuId = 1, UniteSayisi = 1, Aciliyet = Aciliyet.Normal, Durum = TalepDurumu.Karsilandi,
            OlusturmaTarihi = simdi.AddDays(-200), KapanisTarihi = simdi.AddDays(-199) };
        _db.Context.KanTalepleri.AddRange(acik, kapali);
        await _db.Context.SaveChangesAsync();
        _db.Context.Bildirimler.AddRange(
            new Bildirim { Mesaj = "Acil", BagisciId = _bagisciId, KanTalebiId = acik.Id, GonderimTarihi = simdi.AddDays(-1), Yanit = BildirimYaniti.Kabul, YanitTarihi = simdi.AddHours(-20) },
            new Bildirim { Mesaj = "Normal", BagisciId = _bagisciId, KanTalebiId = kapali.Id, GonderimTarihi = simdi.AddDays(-200), Yanit = BildirimYaniti.Kabul, YanitTarihi = simdi.AddDays(-200) });
        _db.Context.Bagislar.Add(new Bagis { BagisciId = _bagisciId, HastaneId = 3, KanTalebiId = kapali.Id, UniteSayisi = 1, BagisTarihi = simdi.AddDays(-199) });
        await _db.Context.SaveChangesAsync();
        _db.TakibiTemizle();
        return (acik.Id, kapali.Id);
    }

    [Fact]
    public async Task Dogru_parolayla_hesap_silinir_kisisel_veriler_anonimlesir()
    {
        var sonuc = await _kimlik.HesabiSilAsync(_kullaniciId, Parola);

        Assert.Equal(HesapSilmeDurumu.Silindi, sonuc.Durum);
        Assert.False(await _db.Context.Kullanicilar.AnyAsync(k => k.Id == _kullaniciId));
        var b = await BagisciAsync();
        Assert.Equal(("Silinmiş", "bağışçı", "", null), (b.Ad, b.Soyad, b.Telefon, b.Eposta));
        Assert.Null(b.AnlikBildirimKanali);
        Assert.False(b.SmsIzni);
        Assert.False(b.HatirlatmaIzni);
        Assert.Equal(new DateOnly(1993, 1, 1), b.DogumTarihi);              // yalnızca yıl kalır
        Assert.Equal($"S{_bagisciId:D10}", b.TcKimlikNo);                    // gerçek TC silindi, benzersizlik korunur
        Assert.Equal(_zaman.GetUtcNow().UtcDateTime, b.SilinmeTarihi);
        Assert.Equal((1, Cinsiyet.Kadin, "Bingöl"), (b.KanGrubuId, b.Cinsiyet, b.Sehir));   // istatistik için kalan, kişiyi belirlemeyen alanlar
    }

    [Fact]
    public async Task Silinen_kisi_ayni_eposta_ve_tc_ile_yeniden_kayit_olabilir_eski_parola_calismaz()
    {
        await _kimlik.HesabiSilAsync(_kullaniciId, Parola);

        Assert.Equal(GirisDurumu.HataliBilgi, (await _kimlik.GirisYapAsync(Eposta, Parola)).Durum);
        var yeni = await _kimlik.BagisciKaydetAsync(new BagisciKayitIstegi(Eposta, "Yeni12345", TestVerisi.GecerliTc(4001), "Zeynep", "Kaya",
            "05551112233", new DateOnly(1993, 7, 15), Cinsiyet.Kadin, 60, "Bingöl", 1));
        Assert.True(yeni.Basarili, yeni.Hata);
        Assert.NotEqual(_bagisciId, yeni.Kullanici!.BagisciId);
    }

    [Fact]
    public async Task Acik_talep_bildirimleri_silinir_gecmis_bagis_ve_kapali_talep_bildirimi_kalir()
    {
        var (acik, kapali) = await GecmisOlusturAsync();

        await _kimlik.HesabiSilAsync(_kullaniciId, Parola);

        Assert.False(await _db.Context.Bildirimler.AnyAsync(b => b.KanTalebiId == acik));
        Assert.True(await _db.Context.Bildirimler.AnyAsync(b => b.KanTalebiId == kapali && b.BagisciId == _bagisciId));
        Assert.Equal(1, await _db.Context.Bagislar.CountAsync(b => b.BagisciId == _bagisciId));   // stok/istatistik bozulmaz
    }

    [Fact]
    public async Task Silinen_bagisci_eslestirmeye_girmez()
    {
        var depo = new BagisciRepository(_db.Context);
        await _db.Context.Kullanicilar.Where(k => k.Id == _kullaniciId).ExecuteUpdateAsync(s => s.SetProperty(k => k.EpostaDogrulandi, true));
        Assert.Contains(await depo.AdaylariGetirAsync([1], ["Bingöl"]), a => a.Bagisci.Id == _bagisciId);

        await _kimlik.HesabiSilAsync(_kullaniciId, Parola);

        Assert.DoesNotContain(await depo.AdaylariGetirAsync([1], ["Bingöl"]), a => a.Bagisci.Id == _bagisciId);
    }

    [Fact]
    public async Task Yanlis_parolayla_silinmez_bes_yanlista_hesap_kilitlenir()
    {
        for (var i = 1; i < KimlikService.MaksimumHataliDeneme; i++)
            Assert.Equal(HesapSilmeDurumu.ParolaHatali, (await _kimlik.HesabiSilAsync(_kullaniciId, $"Yanlis{i}000")).Durum);
        Assert.Equal(HesapSilmeDurumu.HesapKilitli, (await _kimlik.HesabiSilAsync(_kullaniciId, "Yanlis5000")).Durum);
        Assert.Equal(HesapSilmeDurumu.HesapKilitli, (await _kimlik.HesabiSilAsync(_kullaniciId, Parola)).Durum);

        Assert.Equal("Zeynep", (await BagisciAsync()).Ad);
        Assert.True(await _db.Context.Kullanicilar.AnyAsync(k => k.Id == _kullaniciId));
    }

    [Fact]
    public async Task Kurum_hesabi_bu_yolla_silinemez()
    {
        var kurum = (await _kimlik.KurumKaydetAsync(new KurumKayitIstegi("kurum@ornek.com", Parola, "Silinmez Hastanesi", "Van", "04320000000"))).Kullanici!;

        var sonuc = await _kimlik.HesabiSilAsync(kurum.Id, Parola);

        Assert.Equal(HesapSilmeDurumu.Desteklenmiyor, sonuc.Durum);
        Assert.True(await _db.Context.Kullanicilar.AnyAsync(k => k.Id == kurum.Id));
    }

    [Fact]
    public async Task Silmede_dogrulama_kodlari_da_silinir()
    {
        var simdi = _zaman.GetUtcNow().UtcDateTime;
        _db.Context.DogrulamaKodlari.Add(new DogrulamaKodu { KullaniciId = _kullaniciId, Amac = KodAmaci.ParolaSifirlama, KodHash = "x",
            OlusturmaTarihi = simdi, SonKullanmaTarihi = simdi.AddMinutes(15) });
        await _db.Context.SaveChangesAsync();

        await _kimlik.HesabiSilAsync(_kullaniciId, Parola);

        Assert.False(await _db.Context.DogrulamaKodlari.AnyAsync());
    }
}
