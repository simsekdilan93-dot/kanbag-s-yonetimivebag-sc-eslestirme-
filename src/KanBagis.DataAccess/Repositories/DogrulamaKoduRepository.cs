using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;

namespace KanBagis.DataAccess.Repositories;

public interface IDogrulamaKoduRepository : IRepository<DogrulamaKodu>
{
    /// <summary>Kullanıcının bu amaçla açık (kapanmamış) kodu; izlenir, çünkü deneme sayısı güncellenir.</summary>
    Task<DogrulamaKodu?> AcikKoduGetirAsync(int kullaniciId, KodAmaci amac);

    /// <summary>Kullanıcının bu amaçla en son istediği kodun zamanı (sık istek sınırı için).</summary>
    Task<DateTime?> SonIstekTarihiAsync(int kullaniciId, KodAmaci amac);

    /// <summary>Aynı amaçlı eski açık kodu kapatıp yenisini ekler (tek transaction).</summary>
    Task YeniKodEkleAsync(DogrulamaKodu yeni, DateTime simdi);

    /// <summary>Kodu kapatır ve kullanıcının parolasını değiştirir; ikisi birlikte kaydedilir.</summary>
    Task KoduKullanVeParolayiDegistirAsync(DogrulamaKodu kod, string yeniParolaHash, DateTime simdi);

    /// <summary>Kodu kapatır ve kullanıcının e-postasını doğrulanmış işaretler; ikisi birlikte kaydedilir.</summary>
    Task KoduKullanVeEpostayiDogrulaAsync(DogrulamaKodu kod, DateTime simdi);

    Task KaydetAsync();
}

public class DogrulamaKoduRepository(KanBagisDbContext context) : EfRepository<DogrulamaKodu>(context), IDogrulamaKoduRepository
{
    public Task<DogrulamaKodu?> AcikKoduGetirAsync(int kullaniciId, KodAmaci amac) =>
        Tablo.FirstOrDefaultAsync(k => k.KullaniciId == kullaniciId && k.Amac == amac && k.KapanisTarihi == null);

    public async Task<DateTime?> SonIstekTarihiAsync(int kullaniciId, KodAmaci amac) =>
        await Tablo.Where(k => k.KullaniciId == kullaniciId && k.Amac == amac)
                   .OrderByDescending(k => k.OlusturmaTarihi)
                   .Select(k => (DateTime?)k.OlusturmaTarihi)
                   .FirstOrDefaultAsync();

    public async Task YeniKodEkleAsync(DogrulamaKodu yeni, DateTime simdi)
    {
        await using var islem = await Context.Database.BeginTransactionAsync();
        // Önce eski açık kod kapatılır ve kaydedilir; aksi hâlde "kullanıcı + amaç başına tek açık kod" indeksi ihlal edilir.
        await Tablo.Where(k => k.KullaniciId == yeni.KullaniciId && k.Amac == yeni.Amac && k.KapanisTarihi == null)
                   .ExecuteUpdateAsync(s => s.SetProperty(k => k.KapanisTarihi, (DateTime?)simdi));
        Tablo.Add(yeni);
        await Context.SaveChangesAsync();
        await islem.CommitAsync();
    }

    public async Task KoduKullanVeParolayiDegistirAsync(DogrulamaKodu kod, string yeniParolaHash, DateTime simdi)
    {
        var kullanici = await Context.Kullanicilar.FirstAsync(k => k.Id == kod.KullaniciId);
        kullanici.ParolaHash = yeniParolaHash;
        // Parolasını yenileyen kişi hesabın sahibi olduğunu kanıtladı: giriş kilidi açılır, e-postası da doğrulanmış olur
        // (kodu o e-postadan okudu).
        kullanici.BasarisizGirisSayisi = 0;
        kullanici.KilitBitisTarihi = null;
        kullanici.EpostaDogrulandi = true;
        kod.KapanisTarihi = simdi;
        await Context.SaveChangesAsync();
    }

    public async Task KoduKullanVeEpostayiDogrulaAsync(DogrulamaKodu kod, DateTime simdi)
    {
        var kullanici = await Context.Kullanicilar.FirstAsync(k => k.Id == kod.KullaniciId);
        kullanici.EpostaDogrulandi = true;
        kod.KapanisTarihi = simdi;
        await Context.SaveChangesAsync();
    }

    public Task KaydetAsync() => Context.SaveChangesAsync();
}
