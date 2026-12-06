using KanBagis.Business.Yonetim;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace KanBagis.Web.Guvenlik;

/// <summary>
/// Yalnızca yönetici onayı almış kurum geçebilir (v1.4.0). Onay durumu çerezden değil her istekte veritabanından okunur:
/// yönetici onayladığı anda kurum yeniden giriş yapmadan kullanmaya başlar. Onaysız kurum panele yönlendirilir.
/// [Authorize(Roles = Kurum)] ile birlikte kullanılır; rol denetimi yerine geçmez.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class OnayliKurumAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext baglam, ActionExecutionDelegate devam)
    {
        var hastaneId = baglam.HttpContext.User.SayiGetir(KullaniciClaimleri.HastaneId);
        var onay = baglam.HttpContext.RequestServices.GetRequiredService<IKurumOnayService>();
        if (hastaneId is null || !await onay.OnayliMiAsync(hastaneId.Value))
        {
            var tempData = baglam.HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(baglam.HttpContext);
            tempData["Mesaj"] = "Bu sayfa için kurum kaydınızın yönetici tarafından onaylanması gerekiyor.";
            baglam.Result = new RedirectToActionResult("Index", "KurumPanel", null);
            return;
        }
        await devam();
    }
}
