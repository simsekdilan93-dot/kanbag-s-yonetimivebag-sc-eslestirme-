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
