using System.Security.Claims;
using KanBagis.Business.Kimlik;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KanBagis.Web.Guvenlik;

/// <summary>Bu controller/aksiyon e-postası doğrulanmamış hesaba da açıktır (hesap sayfaları, ana sayfa, kan grupları).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class EpostaDogrulamasiGerekmezAttribute : Attribute;

/// <summary>
/// Genel filtre (v1.5.0): giriş yapmış ama e-postasını doğrulamamış kullanıcıyı doğrulama sayfasına yönlendirir.
/// Çerezde "doğrulanmadı" yazıyorsa veritabanına bakılır: başka bir cihazda doğrulandıysa çerez yenilenir ve devam edilir.
/// Doğrulanmış kullanıcı için veritabanına gidilmez (claim yeterli; doğrulama geri alınamaz).
/// </summary>
public sealed class EpostaDogrulamaFiltresi : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext baglam, ActionExecutionDelegate devam)
    {
        var kullanici = baglam.HttpContext.User;
        var muaf = baglam.ActionDescriptor.EndpointMetadata.OfType<EpostaDogrulamasiGerekmezAttribute>().Any();
        if (muaf || kullanici.Identity?.IsAuthenticated != true || kullanici.FindFirstValue(KullaniciClaimleri.EpostaDogrulandi) == "1")
        {
            await devam();
            return;
        }

        var id = kullanici.SayiGetir(ClaimTypes.NameIdentifier);
        var hesap = id is null ? null
            : await baglam.HttpContext.RequestServices.GetRequiredService<IEpostaDogrulamaService>().DogrulanmisHesapAsync(id.Value);
        if (hesap is not null)
        {
            await baglam.HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, KullaniciClaimleri.Olustur(hesap));
            await devam();
            return;
        }

        baglam.Result = new RedirectToActionResult("EpostaDogrula", "Hesap", null);
    }
}
