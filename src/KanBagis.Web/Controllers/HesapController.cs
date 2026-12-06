using KanBagis.Business.Kimlik;
using KanBagis.Business.Tanimlar;
using KanBagis.Entities;
using KanBagis.Web.Guvenlik;
using KanBagis.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KanBagis.Web.Controllers;

// Sınıfta [AllowAnonymous] YOK: varsa aksiyondaki [Authorize]'ı ezer (ASP0026) ve "Parolamı değiştir" girişsiz açılırdı.
// Genel bir yetki politikası olmadığı için giriş, kayıt ve parola yenileme aksiyonları zaten herkese açıktır.
public class HesapController(IKimlikService kimlik, ITanimService tanimlar, IParolaSifirlamaService parolaSifirlama) : Controller
{
    // ---------------- GİRİŞ ----------------

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return PaneleYonlendir();

        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await kimlik.GirisYapAsync(model.Eposta, model.Parola);

        switch (sonuc.Durum)
        {
            case GirisDurumu.HesapKilitli:
                ModelState.AddModelError(string.Empty,
                    $"Çok sayıda hatalı deneme yapıldı. Hesap {sonuc.KilitBitisTarihi!.Value.ToLocalTime():HH:mm} saatine kadar kilitli.");
                return View(model);

            case GirisDurumu.HataliBilgi:
                // Bilerek genel mesaj: "e-posta yok" ya da "parola yanlış" ayrımı yapılmaz,
                // aksi halde saldırgan hangi e-postaların kayıtlı olduğunu öğrenir.
                ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
                return View(model);
        }

        await OturumAcAsync(sonuc.Kullanici!);

        // Açık yönlendirme (open redirect) koruması: yalnızca sitenin kendi adreslerine dönülür.
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return PaneleYonlendir(sonuc.Kullanici!.Rol);
    }

    // ---------------- PAROLAMI UNUTTUM ----------------

    [HttpGet]
    public IActionResult ParolamiUnuttum() => View(new ParolamiUnuttumViewModel());

    [HttpPost]
    public async Task<IActionResult> ParolamiUnuttum(ParolamiUnuttumViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        await parolaSifirlama.KodGonderAsync(model.Eposta);

        // Hesap olsa da olmasa da aynı mesaj: formdan kayıtlı e-postalar öğrenilemez.
        TempData["Mesaj"] = "Bu e-posta adresiyle kayıtlı bir hesap varsa 6 haneli bir kod gönderildi. Kod 15 dakika geçerlidir; gelmediyse istenmeyen (spam) klasörüne bakın.";
        return RedirectToAction(nameof(ParolaYenile), new { eposta = model.Eposta.Trim() });
    }

    [HttpGet]
    public IActionResult ParolaYenile(string? eposta = null) => View(new ParolaYenileViewModel { Eposta = eposta ?? "" });

    [HttpPost]
    public async Task<IActionResult> ParolaYenile(ParolaYenileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await parolaSifirlama.ParolayiYenileAsync(model.Eposta, model.Kod, model.YeniParola);
        if (sonuc.Durum != SifirlamaDurumu.Basarili)
        {
            ModelState.AddModelError(sonuc.Durum == SifirlamaDurumu.ParolaGecersiz ? nameof(model.YeniParola) : string.Empty, sonuc.Mesaj!);
            model.Kod = string.Empty;
            return View(model);
        }

        TempData["Mesaj"] = "Parolanız yenilendi. Yeni parolanızla giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Giris));
    }

    // ---------------- PAROLAMI DEĞİŞTİR (giriş yapmış kullanıcı) ----------------

    [Authorize]
    [HttpGet]
    public IActionResult ParolaDegistir() => View(new ParolaDegistirViewModel());

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> ParolaDegistir(ParolaDegistirViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullaniciId = User.SayiGetir(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
        var sonuc = await kimlik.ParolaDegistirAsync(kullaniciId, model.MevcutParola, model.YeniParola);

        if (sonuc.Durum == ParolaDegistirmeDurumu.HesapKilitli)
        {
            // Hesap kilitlendi: oturum da kapatılır, kilit süresi bitince yeniden giriş yapılır.
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Mesaj"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Giris));
        }
        if (sonuc.Durum != ParolaDegistirmeDurumu.Basarili)
        {
            ModelState.AddModelError(sonuc.Durum == ParolaDegistirmeDurumu.ParolaGecersiz ? nameof(model.YeniParola) : nameof(model.MevcutParola), sonuc.Mesaj!);
            return View(model);
        }

        // Yeni parola damgasıyla yeni çerez: bu oturum açık kalır, diğer cihazlardaki oturumlar düşer.
        await OturumAcAsync(sonuc.Kullanici!);
        TempData["Mesaj"] = "Parolanız değiştirildi. Diğer cihazlardaki oturumlarınız kapatıldı.";
        return PaneleYonlendir(sonuc.Kullanici!.Rol);
    }

    // ---------------- ÇIKIŞ ----------------

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ---------------- KAYIT ----------------

    [HttpGet]
    public async Task<IActionResult> KayitBagisci() =>
        View(await KanGruplariniDoldurAsync(new BagisciKayitViewModel()));

    [HttpPost]
    public async Task<IActionResult> KayitBagisci(BagisciKayitViewModel model)
    {
        if (KimlikService.ParolaKuralHatasi(model.Parola) is { } parolaHatasi)
            ModelState.AddModelError(nameof(model.Parola), parolaHatasi);

        if (!ModelState.IsValid)
            return View(await KanGruplariniDoldurAsync(model));

        var sonuc = await kimlik.BagisciKaydetAsync(new BagisciKayitIstegi(
            model.Eposta, model.Parola, model.TcKimlikNo, model.Ad, model.Soyad, model.Telefon,
            model.DogumTarihi!.Value, model.Cinsiyet!.Value, model.Kilo!.Value, model.Il, model.KanGrubuId!.Value));

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(await KanGruplariniDoldurAsync(model));
        }

        await OturumAcAsync(sonuc.Kullanici!);
        return PaneleYonlendir(KullaniciRolu.Bagisci);
    }

    [HttpGet]
    public IActionResult KayitKurum() => View(new KurumKayitViewModel());

    [HttpPost]
    public async Task<IActionResult> KayitKurum(KurumKayitViewModel model)
    {
        if (KimlikService.ParolaKuralHatasi(model.Parola) is { } parolaHatasi)
            ModelState.AddModelError(nameof(model.Parola), parolaHatasi);

        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await kimlik.KurumKaydetAsync(new KurumKayitIstegi(
            model.Eposta, model.Parola, model.HastaneAdi, model.Il, model.Telefon));

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        await OturumAcAsync(sonuc.Kullanici!);
        TempData["Mesaj"] = "Kaydınız alındı. Kurumunuz yönetici tarafından doğrulandıktan sonra kan talebi açabilirsiniz; onaylanınca e-posta alacaksınız.";
        return PaneleYonlendir(KullaniciRolu.Kurum);
    }

    // ---------------- YETKİSİZ ERİŞİM ----------------

    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // ---------------- YARDIMCILAR ----------------

    private Task OturumAcAsync(Kullanici kullanici) =>
        // Her girişte YENİ bir çerez üretilir; giriş öncesi çerez kullanılmaz (session fixation koruması).
        HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, KullaniciClaimleri.Olustur(kullanici));

    private IActionResult PaneleYonlendir(KullaniciRolu? rol = null)
    {
        rol ??= Enum.TryParse<KullaniciRolu>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value, out var r) ? r : null;

        return rol switch
        {
            KullaniciRolu.Bagisci => RedirectToAction("Index", "BagisciPanel"),
            KullaniciRolu.Kurum => RedirectToAction("Index", "KurumPanel"),
            KullaniciRolu.Yonetici => RedirectToAction("Index", "Yonetici"),
            _ => RedirectToAction("Index", "Home"),
        };
    }

    private async Task<BagisciKayitViewModel> KanGruplariniDoldurAsync(BagisciKayitViewModel model)
    {
        model.KanGruplari = (await tanimlar.KanGruplariAsync())
            .Select(k => new SelectListItem(k.Ad, k.Id.ToString()))
            .ToList();
        return model;
    }
}
