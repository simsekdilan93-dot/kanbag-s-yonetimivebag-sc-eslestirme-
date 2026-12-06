using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;

namespace KanBagis.DataAccess.Repositories;

/// <summary>Eşleştirme adayı: bağışçı ve son bağış tarihi (uygunluk kuralı iş katmanında uygulanır).</summary>
public record BagisciAdayi(Bagisci Bagisci, DateTime? SonBagisTarihi);

/// <summary>Yeniden bağış hatırlatması adayı: bağışçı, son bağış tarihi ve doğrulanmış hesap e-postası.</summary>
public record HatirlatmaAdayi(Bagisci Bagisci, DateTime SonBagisTarihi, string Eposta);

public interface IBagisciRepository : IRepository<Bagisci>
{
    Task<Bagisci?> TcIleGetirAsync(string tcKimlikNo);
    Task<List<BagisciAdayi>> AdaylariGetirAsync(IReadOnlyCollection<int> kanGrubuIdleri, IReadOnlyCollection<string> iller);

    /// <summary>
    /// Hatırlatma izni açık, e-postası doğrulanmış, son bağışı <paramref name="enGecSonBagis"/>'ten önce olan ve son bağıştan sonra
    /// henüz hatırlatılmamış bağışçılar (en eski bağış önce). Asıl uygunluk kararı iş katmanında (yaş, kilo, cinsiyete göre süre).
    /// </summary>
    Task<List<HatirlatmaAdayi>> HatirlatmaAdaylariAsync(DateTime enGecSonBagis, int enFazla);

    Task HatirlatildiAsync(int bagisciId, DateTime zaman);

    /// <summary>
    /// KVKK — hesabı sil (tek transaction): açık taleplerdeki bildirimleri silinir, bağışçının kişisel verileri anonimleştirilir,
    /// giriş hesabı (ve doğrulama kodları) silinir. Bağış kayıtları kişiye bağlanamaz hâlde istatistik için kalır.
    /// </summary>
    Task HesabiSilVeAnonimlestirAsync(int kullaniciId, int bagisciId, DateTime simdi);
    Task<DateTime?> SonBagisTarihiAsync(int bagisciId);
    Task<int> BagisSayisiAsync(int bagisciId);
    Task<Bagisci?> KanGrubuylaGetirAsync(int id);
    Task<List<Bildirim>> BildirimleriGetirAsync(int bagisciId);
}

public class BagisciRepository(KanBagisDbContext context) : EfRepository<Bagisci>(context), IBagisciRepository
{
    public Task<Bagisci?> TcIleGetirAsync(string tcKimlikNo) =>
        Tablo.Include(b => b.KanGrubu)
             .FirstOrDefaultAsync(b => b.TcKimlikNo == tcKimlikNo);

    /// <summary>
    /// Eşleştirme adayları: verilen kan gruplarından birine sahip ve verilen illerden birinde yaşayan
    /// bağışçılar, son bağış tarihleriyle birlikte. (KanGrubuId, Sehir) bileşik indeksini kullanır.
    /// Tek sorguda gelir: son bağış tarihi alt sorgu (MAX) olarak hesaplanır.
    /// </summary>
    public Task<List<BagisciAdayi>> AdaylariGetirAsync(IReadOnlyCollection<int> kanGrubuIdleri, IReadOnlyCollection<string> iller) =>
        Tablo.AsNoTracking()
             .Where(b => kanGrubuIdleri.Contains(b.KanGrubuId) && iller.Contains(b.Sehir))
             // v1.5.0: e-postasını doğrulamamış hesaba çağrı gitmez (başkasının adına açılmış olabilir).
             // Hesabı olmayan bağışçılar (örnek veri) etkilenmez.
             .Where(b => !Context.Kullanicilar.Any(k => k.BagisciId == b.Id && !k.EpostaDogrulandi))
             .Where(b => b.SilinmeTarihi == null)   // v1.7.0: hesabını silen bağışçıya çağrı gitmez
             .OrderBy(b => b.Ad)
             .Select(b => new BagisciAdayi(b, b.Bagislar.Max(x => (DateTime?)x.BagisTarihi)))
             .ToListAsync();

    public async Task<List<HatirlatmaAdayi>> HatirlatmaAdaylariAsync(DateTime enGecSonBagis, int enFazla)
    {
        var satirlar = await (
            from b in Tablo.AsNoTracking()
            join k in Context.Kullanicilar on (int?)b.Id equals k.BagisciId
            let son = b.Bagislar.Max(x => (DateTime?)x.BagisTarihi)
            where b.HatirlatmaIzni && k.EpostaDogrulandi && son != null && son <= enGecSonBagis
                  && (b.SonHatirlatmaTarihi == null || b.SonHatirlatmaTarihi < son)
            orderby son
            select new { Bagisci = b, Son = son!.Value, k.Eposta })
            .Take(enFazla)
            .ToListAsync();
        return satirlar.Select(s => new HatirlatmaAdayi(s.Bagisci, s.Son, s.Eposta)).ToList();
    }

    public async Task HesabiSilVeAnonimlestirAsync(int kullaniciId, int bagisciId, DateTime simdi)
    {
        await using var islem = await Context.Database.BeginTransactionAsync();

        // Açık taleplerdeki bildirimler: kurum artık bu kişiyi "kabul eden" listesinde görmez, yeni çağrıya yanıt da veremez.
        // Kapanmış taleplerin bildirimleri istatistik (yanıt oranları) için kalır; kişiye bağlanamaz.
        await Context.Bildirimler
            .Where(b => b.BagisciId == bagisciId && b.KanTalebi.Durum == TalepDurumu.Acik)
            .ExecuteDeleteAsync();

        // TC benzersiz ve 11 karakter olmalı: "S" + Id. Harf içerdiği için gerçek bir TC ile asla çakışmaz.
        var anonimTc = "S" + bagisciId.ToString("D10");
        // Doğum tarihi yalnızca yıla indirgenir (yaş dağılımı istatistiği için yeterli, kişiyi belirlemez).
        var dogumYili = await Tablo.Where(b => b.Id == bagisciId).Select(b => b.DogumTarihi.Year).SingleAsync();
        await Tablo.Where(b => b.Id == bagisciId).ExecuteUpdateAsync(s => s
            .SetProperty(b => b.Ad, "Silinmiş")
            .SetProperty(b => b.Soyad, "bağışçı")
            .SetProperty(b => b.TcKimlikNo, anonimTc)
            .SetProperty(b => b.Telefon, "")
            .SetProperty(b => b.Eposta, (string?)null)
            .SetProperty(b => b.AnlikBildirimKanali, (string?)null)
            .SetProperty(b => b.SmsIzni, false)
            .SetProperty(b => b.HatirlatmaIzni, false)
            .SetProperty(b => b.DogumTarihi, new DateOnly(dogumYili, 1, 1))
            .SetProperty(b => b.SilinmeTarihi, (DateTime?)simdi));

        // Giriş hesabı silinir; doğrulama kodları Cascade ile gider.
        await Context.Kullanicilar.Where(k => k.Id == kullaniciId).ExecuteDeleteAsync();

        await islem.CommitAsync();
    }

    public Task HatirlatildiAsync(int bagisciId, DateTime zaman) =>
        Tablo.Where(b => b.Id == bagisciId).ExecuteUpdateAsync(s => s.SetProperty(b => b.SonHatirlatmaTarihi, (DateTime?)zaman));

    public Task<DateTime?> SonBagisTarihiAsync(int bagisciId) =>
        Context.Bagislar
               .Where(b => b.BagisciId == bagisciId)
               .MaxAsync(b => (DateTime?)b.BagisTarihi);

    public Task<int> BagisSayisiAsync(int bagisciId) =>
        Context.Bagislar.CountAsync(b => b.BagisciId == bagisciId);

    public Task<Bagisci?> KanGrubuylaGetirAsync(int id) =>
        Tablo.AsNoTracking()
             .Include(b => b.KanGrubu)
             .FirstOrDefaultAsync(b => b.Id == id);

    public Task<List<Bildirim>> BildirimleriGetirAsync(int bagisciId) =>
        Context.Bildirimler.AsNoTracking()
               .Include(b => b.KanTalebi).ThenInclude(t => t.Hastane)
               .Include(b => b.KanTalebi).ThenInclude(t => t.KanGrubu)
               .Where(b => b.BagisciId == bagisciId)
               .OrderByDescending(b => b.GonderimTarihi)
               .ToListAsync();
}
