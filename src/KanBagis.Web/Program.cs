using System.Text.Encodings.Web;
using System.Text.Unicode;
using KanBagis.Business;
using KanBagis.Business.DisServisler;
using KanBagis.Business.Eposta;
using KanBagis.Business.Tahmin;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using KanBagis.Web;
using KanBagis.Web.Guvenlik;
using KanBagis.Business.Kimlik;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Tüm POST isteklerinde CSRF (antiforgery) belirteci zorunlu: başka bir site kullanıcının
// tarayıcısı üzerinden onun adına form gönderemez.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<KanBagis.Web.Guvenlik.EpostaDogrulamaFiltresi>();   // v1.5.0: doğrulanmamış hesap yalnızca hesap sayfalarını kullanır
});

// Türkçe karakterler (ı, ş, ğ...) HTML'e &#x131; gibi kodlanmadan yazılsın.
// <, >, " gibi XSS açısından tehlikeli karakterler yine kodlanır.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// {ContentRoot} yer tutucusu, veritabanı dosyasının her zaman Web projesinin klasöründe oluşmasını sağlar.
var connectionString = builder.Configuration.GetConnectionString("KanBagis")!
    .Replace("{ContentRoot}", builder.Environment.ContentRootPath);
builder.Services.AddBusiness(connectionString);

// ---- Harici servis ayarları (Hafta 9) ----
// appsettings.json'da yalnızca gizli olmayan değerler var. Anahtarlar ORTAM DEĞİŞKENİNDEN gelir, örn.:
//   DisServisler__Twilio__AccountSid / DisServisler__Twilio__AuthToken / DisServisler__Twilio__Gonderen
//   DisServisler__Ntfy__Token
// ASP.NET Core ortam değişkenlerini appsettings'in ÜSTÜNE yazar; "__" bölüm ayırıcısıdır.
builder.Services.Configure<MesafeApiAyarlari>(builder.Configuration.GetSection(MesafeApiAyarlari.Bolum));
builder.Services.Configure<NtfyAyarlari>(builder.Configuration.GetSection(NtfyAyarlari.Bolum));
builder.Services.Configure<TwilioAyarlari>(builder.Configuration.GetSection(TwilioAyarlari.Bolum));
builder.Services.Configure<BildirimGonderimAyarlari>(builder.Configuration.GetSection(BildirimGonderimAyarlari.Bolum));

// ---- Yapay zekâ bileşeni (Hafta 10). Anahtar: ANTHROPIC_API_KEY ortam değişkeni (depoya girmez).
builder.Services.Configure<YapayZekaAyarlari>(builder.Configuration.GetSection(YapayZekaAyarlari.Bolum));

// ---- E-posta (parola yenileme kodu). SMTP parolası: DisServisler__Eposta__Parola ortam değişkeni.
// SMTP tanımlı değilse e-postalar gönderilmez, uygulama klasöründeki App_Data/epostalar'a .eml olarak yazılır.
builder.Services.Configure<EpostaAyarlari>(builder.Configuration.GetSection(EpostaAyarlari.Bolum));
builder.Services.PostConfigure<EpostaAyarlari>(a =>
{
    if (!Path.IsPathRooted(a.Klasor)) a.Klasor = Path.Combine(builder.Environment.ContentRootPath, a.Klasor);
});

// ---- Kimlik doğrulama: çerez (cookie) tabanlı oturum ----
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Hesap/Giris";                    // giriş yapmamış → buraya
        options.AccessDeniedPath = "/Hesap/ErisimEngellendi";  // rolü yetmiyor → buraya
        options.LogoutPath = "/Hesap/Cikis";

        // Oturum süresi: 30 dk işlem yapılmazsa oturum düşer; işlem yapıldıkça süre uzar.
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        options.Cookie.Name = "KanBagis.Oturum";
        options.Cookie.HttpOnly = true;                     // JavaScript çereze erişemez (XSS ile çalınamaz)
        options.Cookie.SameSite = SameSiteMode.Lax;         // başka sitelerden gelen POST'larda gönderilmez
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest              // yerelde http ile de çalışsın
            : CookieSecurePolicy.Always;                    // canlıda yalnızca HTTPS

        // Parola değişince (Parolamı değiştir / e-postayla yenile) diğer cihazlardaki oturumlar düşer:
        // çerezdeki parola damgası veritabanındaki parolayla her istekte karşılaştırılır.
        options.Events.OnValidatePrincipal = async baglam =>
        {
            var p = baglam.Principal!;
            var gecerli = p.SayiGetir(System.Security.Claims.ClaimTypes.NameIdentifier) is { } id
                && await baglam.HttpContext.RequestServices.GetRequiredService<IKimlikService>()
                       .OturumGecerliMiAsync(id, p.FindFirst(KullaniciClaimleri.ParolaDamgasi)?.Value);
            if (!gecerli)
            {
                baglam.RejectPrincipal();
                await baglam.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

// ---- Dağıtım hazırlığı (Hafta 14) ----
// 1) Veri koruma anahtarları: oturum çerezi ve CSRF belirteci bu anahtarlarla şifrelenir. Varsayılan olarak
//    kullanıcı profilinde/bellekte tutulur; sunucu ya da kapsayıcı (container) yeniden kurulunca kaybolur ve
//    herkesin oturumu düşer, açık formlar "400 Bad Request" verir. Kalıcı bir klasör verilirse orada saklanır.
var anahtarKlasoru = builder.Configuration["Dagitim:AnahtarKlasoru"];
var veriKoruma = builder.Services.AddDataProtection().SetApplicationName("KanBagis");
if (!string.IsNullOrWhiteSpace(anahtarKlasoru))
{
    veriKoruma.PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru.Replace("{ContentRoot}", builder.Environment.ContentRootPath)));
    // Anahtar dosyaları diskte şifresiz kalmasın: Windows'ta işletim sistemi (DPAPI) ile şifrelenir.
    // Linux'ta bu yoktur; klasör yalnızca hizmet kullanıcısının okuyabileceği izinle korunur (docs/Dagitim.md).
    if (OperatingSystem.IsWindows()) veriKoruma.ProtectKeysWithDpapi();
}

// 2) Ters vekil (nginx, IIS, Cloudflare tüneli): istemci HTTPS ile gelir ama uygulamaya HTTP ile ulaşır.
//    X-Forwarded-Proto/For başlıkları okunmazsa uygulama isteği HTTP sanar (yanlış yönlendirme, güvenli çerez sorunu).
//    Başlıklar sahte gönderilebileceği için yalnızca vekil arkasındayken açılmalı.
var tersVekil = builder.Configuration.GetValue<bool>("Dagitim:TersVekil");
if (tersVekil)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();   // vekil aynı makinede değilse (kapsayıcı ağı) adresi bilinmez
        o.KnownProxies.Clear();
    });
}

// 3) Sağlık kontrolü: yük dengeleyici / izleme aracı /saglik adresine bakar ("Healthy" ya da 503).
builder.Services.AddHealthChecks().AddCheck<VeritabaniSaglikKontrolu>("veritabani");

var app = builder.Build();

if (tersVekil) app.UseForwardedHeaders();

// Uygulama açılırken bekleyen migration'lar uygulanır; veritabanı yoksa oluşturulur.
await DependencyInjection.VeritabaniniHazirlaAsync(app.Services);

// Yönetici hesabı web'den açılamaz; sunucuda komutla açılır (parola ekrana yazılmadan sorulur, diske/loga yazılmaz):
//   dotnet run --project src/KanBagis.Web -- yonetici-ekle      (yayımlanmış sürümde: dotnet KanBagis.Web.dll yonetici-ekle)
if (args.Contains(YoneticiKomutu.Ad))
{
    Environment.ExitCode = await YoneticiKomutu.CalistirAsync(app.Services);
    return;
}

// Hangi harici servislerin açık olduğu loglanır (anahtarların KENDİSİ asla loglanmaz).
{
    var log = app.Services.GetRequiredService<ILogger<Program>>();
    var mesafe = app.Services.GetRequiredService<IOptions<MesafeApiAyarlari>>().Value;
    var ntfy = app.Services.GetRequiredService<IOptions<NtfyAyarlari>>().Value;
    var twilio = app.Services.GetRequiredService<IOptions<TwilioAyarlari>>().Value;
    var yz = app.Services.GetRequiredService<IOptions<YapayZekaAyarlari>>().Value;
    var ep = app.Services.GetRequiredService<IOptions<EpostaAyarlari>>().Value;
    log.LogInformation("Harici servisler — Yol mesafesi: {Mesafe}, Anlık bildirim (ntfy): {Ntfy}{Token}, SMS (Twilio): {Sms}",
        mesafe.Etkin ? "açık" : "kapalı (kuş uçuşu)",
        ntfy.Etkin ? "açık" : "kapalı",
        string.IsNullOrEmpty(ntfy.Token) ? "" : " (erişim belirteci tanımlı)",
        twilio.Etkin ? "açık" : "kapalı (ortam değişkenleri tanımlı değil)");
    log.LogInformation("E-posta: {Durum}", ep.SmtpEtkin
        ? $"SMTP açık ({ep.SmtpSunucu}:{ep.Port})"
        : $"SMTP tanımlı değil — e-postalar klasöre yazılır: {ep.Klasor}");
    log.LogInformation("Yapay zekâ tahmini: {Durum}",
        yz.Kullanilabilir ? $"açık ({yz.Model})" : "kapalı (ANTHROPIC_API_KEY yok) — istatistiksel tahmin kullanılır");

    using var kapsam = app.Services.CreateScope();
    var onay = kapsam.ServiceProvider.GetRequiredService<KanBagis.Business.Yonetim.IKurumOnayService>();
    if (!args.Contains(YoneticiKomutu.Ad) && !await onay.YoneticiVarMiAsync())
        log.LogWarning("Yönetici hesabı yok: yeni kurum kayıtları onaylanamaz. Açmak için: dotnet run --project src/KanBagis.Web -- {Komut}", YoneticiKomutu.Ad);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// 404, 403, 400 gibi gövdesi boş yanıtlarda tarayıcının boş sayfası yerine Türkçe açıklama sayfası (durum kodu korunur).
app.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}");

// HTTPS yönlendirmesi sunucuda (Production) açık. Geliştirmede README'deki gibi yalnızca http ile çalışılır;
// orada açık olsaydı her açılışta "HTTPS portu bulunamadı" uyarısı basardı (temiz kurulum denemesinde görüldü).
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseRouting();

// Sıra önemli: önce "kimsin?" (authentication), sonra "yetkin var mı?" (authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHealthChecks("/saglik").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

// Entegrasyon testlerinin (WebApplicationFactory) uygulamayı başlatabilmesi için.
public partial class Program;
