using KanBagis.Business.Yonetim;
using KanBagis.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KanBagis.Web.Controllers;

/// <summary>Kurum onayları (v1.4.0). Yalnızca "Yonetici" rolü; yönetici hesabı web'den açılamaz, sunucuda komutla açılır.</summary>
[Authorize(Roles = Roller.Yonetici)]
public class YoneticiController(IKurumOnayService onay) : Controller
{
    /// <param name="durum">Beklemede (varsayılan), Onaylandi, Reddedildi ya da "tumu".</param>
    public async Task<IActionResult> Index(string? durum = null)
    {
        KurumOnayDurumu? secili = durum == "tumu" ? null
            : Enum.TryParse<KurumOnayDurumu>(durum, out var d) ? d : KurumOnayDurumu.Beklemede;
        return await ListeAsync(secili);
    }

    private async Task<IActionResult> ListeAsync(KurumOnayDurumu? durum)
    {
        ViewBag.Durum = durum;
        ViewBag.Bekleyen = await onay.BekleyenSayisiAsync();
        return View(await onay.KurumlarAsync(durum));
    }

    [HttpPost]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await onay.OnaylaAsync(id);
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reddet(int id, string? neden)
    {
        var sonuc = await onay.ReddetAsync(id, neden ?? "");
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}
