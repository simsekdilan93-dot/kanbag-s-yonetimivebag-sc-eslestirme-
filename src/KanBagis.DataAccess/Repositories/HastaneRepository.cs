using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;

namespace KanBagis.DataAccess.Repositories;

/// <summary>Yönetici listesindeki bir kurum: hastane, personel hesaplarının e-postaları ve ilk hesabın açılış tarihi.</summary>
public sealed record KurumKaydi(Hastane Hastane, List<string> Epostalar, DateTime? KayitTarihi, List<string> DogrulanmamisEpostalar);

public interface IHastaneRepository : IRepository<Hastane>
{
    Task<bool> AdVeSehirIleVarMiAsync(string ad, string sehir);

    /// <summary>Kurumlar (durum verilirse yalnızca o durumdakiler), en eski kayıt önce.</summary>
    Task<List<KurumKaydi>> KurumKayitlariAsync(KurumOnayDurumu? durum = null);

    Task<KurumOnayDurumu?> OnayDurumuAsync(int hastaneId);

    Task<int> SayAsync(KurumOnayDurumu durum);
}

public class HastaneRepository(KanBagisDbContext context) : EfRepository<Hastane>(context), IHastaneRepository
{
    public Task<bool> AdVeSehirIleVarMiAsync(string ad, string sehir) =>
        Tablo.AnyAsync(h => h.Ad == ad && h.Sehir == sehir);

    public async Task<List<KurumKaydi>> KurumKayitlariAsync(KurumOnayDurumu? durum = null)
    {
        var hastaneler = await Tablo.AsNoTracking()
            .Where(h => durum == null || h.OnayDurumu == durum)
            .ToListAsync();
        var ids = hastaneler.Select(h => h.Id).ToList();
        var hesaplar = await Context.Kullanicilar.AsNoTracking()
            .Where(k => k.HastaneId != null && ids.Contains(k.HastaneId.Value))
            .Select(k => new { HastaneId = k.HastaneId!.Value, k.Eposta, k.OlusturmaTarihi, k.EpostaDogrulandi })
            .ToListAsync();

        return hastaneler
            .Select(h =>
            {
                var hs = hesaplar.Where(k => k.HastaneId == h.Id).OrderBy(k => k.OlusturmaTarihi).ToList();
                return new KurumKaydi(h, hs.Select(k => k.Eposta).ToList(), hs.Count > 0 ? hs[0].OlusturmaTarihi : null,
                    hs.Where(k => !k.EpostaDogrulandi).Select(k => k.Eposta).ToList());
            })
            .OrderBy(k => k.KayitTarihi ?? DateTime.MinValue).ThenBy(k => k.Hastane.Id)
            .ToList();
    }

    public async Task<KurumOnayDurumu?> OnayDurumuAsync(int hastaneId) =>
        await Tablo.Where(h => h.Id == hastaneId).Select(h => (KurumOnayDurumu?)h.OnayDurumu).FirstOrDefaultAsync();

    public Task<int> SayAsync(KurumOnayDurumu durum) => Tablo.CountAsync(h => h.OnayDurumu == durum);
}
