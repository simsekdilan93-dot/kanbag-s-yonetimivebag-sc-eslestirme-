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
[EpostaDogrulamasiGerekmez]   // hesap sayfaları (giriş, kayıt, doğrulama, parola) doğrulanmamış hesaba da açık
public class HesapController(IKimlikService kimlik, ITanimService tanimlar, IParolaSifirlamaService parolaSifirlama,
    IEpostaDogrulamaService epostaDogrulama) : Controller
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

    // ---------------- E-POSTA DOĞRULAMA (v1.5.0) ----------------

    [Authorize]
    [HttpGet]
    public IActionResult EpostaDogrula()
    {
        if (User.FindFirst(KullaniciClaimleri.EpostaDogrulandi)?.Value == "1") return PaneleYonlendir();
        ViewBag.Eposta = User.Identity?.Name;
        return View(new EpostaDogrulaViewModel());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> EpostaDogrula(EpostaDogrulaViewModel model)
    {
        ViewBag.Eposta = User.Identity?.Name;
        if (!ModelState.IsValid) return View(model);

        var sonuc = await epostaDogrulama.DogrulaAsync(KullaniciId(), model.Kod);
        if (sonuc.Durum is EpostaDogrulamaDurumu.KodHatali or EpostaDogrulamaDurumu.CokDenendi)
        {
            ModelState.AddModelError(nameof(model.Kod), sonuc.Mesaj!);
            model.Kod = string.Empty;
            return View(model);
        }

        // Çerez "doğrulandı" bilgisiyle yenilenir.
        await OturumAcAsync(sonuc.Kullanici!);
        TempData["Mesaj"] = sonuc.Kullanici!.Rol == KullaniciRolu.Kurum
            ? "E-posta adresiniz doğrulandı. Kurumunuz yönetici tarafından onaylanınca kan talebi açabilirsiniz."
            : "E-posta adresiniz doğrulandı. Hoş geldiniz!";
        return PaneleYonlendir(sonuc.Kullanici.Rol);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> DogrulamaKoduGonder()
    {
        var durum = await epostaDogrulama.KodGonderAsync(KullaniciId());
        if (durum == KodGonderimDurumu.ZatenDogrulanmis) return PaneleYonlendir();
        TempData[durum == KodGonderimDurumu.Gonderilemedi ? "Hata" : "Mesaj"] = DogrulamaKoduMesaji(durum);
        return RedirectToAction(nameof(EpostaDogrula));
    }

    private static string DogrulamaKoduMesaji(KodGonderimDurumu durum) => durum switch
    {
        KodGonderimDurumu.Gonderildi => "Doğrulama kodu e-posta adresinize gönderildi. Gelmediyse istenmeyen (spam) klasörüne bakın.",
        KodGonderimDurumu.CokSik => "Kod az önce gönderildi; yeni kod için 1 dakika bekleyin.",
        _ => "E-posta gönderilemedi. Biraz sonra \"Kodu yeniden gönder\" ile tekrar deneyin.",
    };

    private int KullaniciId() => User.SayiGetir(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;

    // ---------------- HESABIMI SİL (KVKK, v1.7.0) ----------------

    [Authorize(Roles = Roller.Bagisci)]
    [HttpGet]
    public IActionResult HesabimiSil() => View(new HesabimiSilViewModel());

    [Authorize(Roles = Roller.Bagisci)]
    [HttpPost]
    public async Task<IActionResult> HesabimiSil(HesabimiSilViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await kimlik.HesabiSilAsync(KullaniciId(), model.Parola);
        switch (sonuc.Durum)
        {
            case HesapSilmeDurumu.ParolaHatali:
                ModelState.AddModelError(nameof(model.Parola), sonuc.Mesaj!);
                return View(model);
            case HesapSilmeDurumu.HesapKilitli:
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Giris));
            case HesapSilmeDurumu.Desteklenmiyor:
                ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
                return View(model);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Mesaj"] = "Hesabınız silindi ve kişisel verileriniz kaldırıldı. Bağışlarınız için teşekkür ederiz.";
        return RedirectToAction("Index", "Home");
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

        return await DogrulamayaGonderAsync(sonuc.Kullanici!);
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

        return await DogrulamayaGonderAsync(sonuc.Kullanici!);
    }

    // ---------------- YETKİSİZ ERİŞİM ----------------

    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // ---------------- YARDIMCILAR ----------------

    /// <summary>Kayıttan sonra: oturum açılır, doğrulama kodu gönderilir, doğrulama sayfasına gidilir.</summary>
    private async Task<IActionResult> DogrulamayaGonderAsync(Kullanici kullanici)
    {
        await OturumAcAsync(kullanici);
        var durum = await epostaDogrulama.KodGonderAsync(kullanici.Id);
        TempData[durum == KodGonderimDurumu.Gonderilemedi ? "Hata" : "Mesaj"] = durum == KodGonderimDurumu.Gonderildi
            ? $"Hesabınız açıldı. {kullanici.Eposta} adresine 6 haneli bir doğrulama kodu gönderdik."
            : DogrulamaKoduMesaji(durum);
        return RedirectToAction(nameof(EpostaDogrula));
    }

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
