using KanBagis.Business.Yonetim;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;

namespace KanBagis.Web.ViewComponents;

/// <summary>Yönetici menüsünde onay bekleyen kurum sayısı rozeti.</summary>
public class BekleyenKurumRozetiViewComponent(IKurumOnayService onay) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var sayi = await onay.BekleyenSayisiAsync();
        return new HtmlContentViewComponentResult(sayi == 0
            ? HtmlString.Empty
            : new HtmlString($"<span class=\"badge rounded-pill text-bg-danger ms-1\">{sayi}<span class=\"visually-hidden\"> onay bekleyen kurum</span></span>"));
    }
}
