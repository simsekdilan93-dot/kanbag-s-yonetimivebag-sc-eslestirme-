# Güvenlik Notu: Kimlik Doğrulama ve Yetkilendirme

**Kimlik doğrulama (authentication):** "Sen kimsin?" sorusunu yanıtlar. Örnek: e-posta ve parolayla giriş.
**Yetkilendirme (authorization):** "Bunu yapmaya iznin var mı?" sorusunu yanıtlar. Örnek: Kurum panelini yalnızca Kurum rolü görebilir.

## 1. Parola saklama

| Uygulanan | Nerede |
|---|---|
| Parola **asla düz metin saklanmaz**. Yalnızca hash'i tutulur. | `Kullanicilar.ParolaHash` |
| Algoritma: **PBKDF2-HMAC-SHA256**, **600.000 iterasyon** (OWASP önerisi) | [ParolaHasher.cs](../src/KanBagis.Business/Guvenlik/ParolaHasher.cs) |
| Her parola için **16 baytlık rastgele tuz (salt)** üretilir | `RandomNumberGenerator.GetBytes` |
| Karşılaştırma **sabit sürelidir** (timing attack koruması) | `CryptographicOperations.FixedTimeEquals` |
| Parola kuralı: en az 8 karakter, en az bir harf ve bir rakam. Kural **sunucuda** da denetlenir. | `KimlikService.ParolaKuralHatasi` |

Saklanan biçim: `PBKDF2-SHA256$600000$<tuz>$<hash>`. İterasyon sayısı kayıtla birlikte saklandığı için ileride artırılırsa eski parolalar da doğrulanmaya devam eder.

**Neden hash?** Veritabanı çalınsa bile parolalar okunamaz. Hash tek yönlüdür, geri çözülemez.
**Neden tuz?** Tuz olmasaydı aynı parolayı kullanan herkesin hash'i aynı olurdu. Bu durumda önceden hesaplanmış tablolarla (rainbow table) binlerce parola aynı anda kırılabilirdi.
**Neden yavaş algoritma?** SHA-256 tek başına çok hızlıdır, saldırgan saniyede milyarlarca tahmin dener. PBKDF2 her denemeyi yaklaşık 600.000 kat yavaşlatır.

## 2. Giriş akışı

| Durum | Davranış |
|---|---|
| Doğru e-posta ve parola | Yeni oturum çerezi oluşturulur, kullanıcı rolüne göre kendi paneline yönlendirilir. |
| Yanlış parola **veya** olmayan e-posta | İkisinde de **aynı mesaj** gösterilir: "E-posta veya parola hatalı." Saldırgan hangi e-postaların kayıtlı olduğunu öğrenemez. Olmayan e-postada da bir hash hesaplanır, böylece yanıt süresi de bir ipucu vermez. |
| Arka arkaya **5 hatalı deneme** | Hesap **15 dakika kilitlenir**. Kilitliyken doğru parola da kabul edilmez. Bu, kaba kuvvet (brute force) saldırısını yavaşlatır. |
| Başarılı giriş | Hatalı deneme sayacı sıfırlanır, `SonGirisTarihi` kaydedilir. |

## 3. Oturum yönetimi: neden çerez, neden JWT değil?

| | **Çerez (cookie) oturumu**: kullanılan | **JWT (token)** |
|---|---|---|
| Nerede saklanır | Tarayıcı çerezi otomatik gönderir | İstemci saklar ve her isteğe `Authorization` başlığı olarak ekler |
| Uygun olduğu yer | Sunucu taraflı sayfalar (MVC), aynı alan adı | Mobil uygulama, SPA, servisten servise API |
| Çıkış | Çerez silinir | Token süresi dolana kadar geçerli kalır (ek mekanizma gerekir) |
| Bu projede | ✅ MVC sayfaları sunucuda üretildiği için uygun olan bu | İleride bir mobil uygulama ya da API eklenirse kullanılabilir |

Çerez ayarları ([Program.cs](../src/KanBagis.Web/Program.cs)):
- **HttpOnly:** JavaScript çereze erişemez, XSS saldırısıyla çalınamaz.
- **SameSite=Lax:** Başka sitelerden gelen POST isteklerinde çerez gönderilmez.
- **Secure:** Canlı ortamda çerez yalnızca HTTPS üzerinden gönderilir.
- **Süre:** 30 dakika işlem yapılmazsa oturum düşer. İşlem yapıldıkça süre uzar (sliding expiration).
- Çerez içeriği sunucunun anahtarıyla **şifrelenir ve imzalanır**. Kullanıcı rolünü değiştirmeye çalışırsa çerez geçersiz olur.
- Her girişte **yeni** çerez üretilir (session fixation koruması). Çıkış `POST` ile yapılır ve çerezi siler.

## 4. Rol tabanlı erişim

| Rol | Erişebildiği | Uygulandığı yer |
|---|---|---|
| `Bagisci` | `/BagisciPanel` | `[Authorize(Roles = Roller.Bagisci)]`: [BagisciPanelController.cs](../src/KanBagis.Web/Controllers/BagisciPanelController.cs) |
| `Kurum` | `/KurumPanel` | `[Authorize(Roles = Roller.Kurum)]`: [KurumPanelController.cs](../src/KanBagis.Web/Controllers/KurumPanelController.cs) |

- Kontrol **sunucuda** yapılır. Menüde bağlantının gizlenmesi tek başına koruma değildir: adres elle yazılsa bile filtre isteği durdurur.
- **Giriş yapmamış** kullanıcı korumalı sayfaya giderse giriş sayfasına yönlendirilir (`302 → /Hesap/Giris?ReturnUrl=...`). Giriş yaptıktan sonra gitmek istediği sayfaya geri döner.
- **Rolü yetmeyen** kullanıcı (ör. bağışçının kurum paneline girmeye çalışması) "Erişim engellendi" sayfasına yönlendirilir (403).
- Bağışçı ve hastane kimliği adresten (URL) değil **imzalı çerezden** okunur. Kullanıcı adresteki numarayı değiştirerek başkasının verisine ulaşamaz (IDOR koruması).
- Veritabanında da bir CHECK kısıtı var: bağışçı hesabı hastaneye, kurum hesabı bağışçıya bağlanamaz.

## 5. Diğer korumalar (OWASP Top 10)

| Risk (OWASP) | Önlem |
|---|---|
| A01 Erişim kontrolü hataları | Sunucu taraflı `[Authorize]`, kimliğin çerezden okunması |
| A02 Kriptografik hatalar | PBKDF2 ve tuz, HTTPS'te `Secure` çerez, HSTS |
| A03 Enjeksiyon (SQL, XSS) | EF Core parametreli sorgular üretir. Razor çıktıyı HTML olarak kodlar (`<script>` çalışmaz). |
| A07 Kimlik doğrulama hataları | Hesap kilitleme, genel hata mesajı, parola kuralı, oturum süresi |
| CSRF | Tüm POST formlarında antiforgery belirteci zorunlu (`AutoValidateAntiforgeryToken`) |
| Açık yönlendirme | `ReturnUrl` yalnızca sitenin kendi adresiyse kullanılır (`Url.IsLocalUrl`) |

## 6. Testlerle kanıt

`dotnet test` komutu 49 testi çalıştırır. Bunların güvenlikle ilgili olanları:
- [ParolaHasherTestleri.cs](../tests/KanBagis.Tests/ParolaHasherTestleri.cs): hash'in parolayı içermediği, tuz sayesinde aynı parolanın farklı hash ürettiği, yanlış parolanın reddedildiği
- [KimlikServiceTestleri.cs](../tests/KanBagis.Tests/KimlikServiceTestleri.cs): kayıt, zayıf parolanın reddi, 5 hatalı denemede kilit ve kilidin 15 dakika sonra açılması
- [YetkilendirmeTestleri.cs](../tests/KanBagis.Tests/YetkilendirmeTestleri.cs): siteyi gerçekten başlatıp yetkisiz erişim, rol kontrolü, çerez ayarları, CSRF, açık yönlendirme ve çıkış davranışını HTTP istekleriyle doğrular

## 7. Bilinen sınırlamalar (sonraki adımlar)

- **Kurum hesabı onayı yok:** Şu an herkes kurum olarak kayıt olabilir. Gerçek bir sistemde kurum hesapları bir yönetici tarafından onaylanmalıdır.
- E-posta doğrulama ve "parolamı unuttum" akışı yok.
- Parola değiştirildiğinde açık olan diğer oturumlar kapanmıyor. İleride güvenlik damgası (security stamp) eklenebilir.
- Kilitleme hesap bazlı çalışıyor. IP bazlı istek sınırlama (rate limiting) eklenebilir.

## 8. Dağıtım güvenliği (Hafta 14)

- **Gizli değerler:** API anahtarları, Twilio bilgileri ve tokenlar yalnızca ortam değişkeninden okunur; `appsettings.json` ve
  [.env.example](../.env.example) gizli değer içermez, gerçek `.env` `.gitignore` ile dışarıdadır. `DagitimTestleri.Depoda_gizli_anahtar_yok`
  her test çalıştırmasında depodaki tüm metin dosyalarını anahtar biçimlerine karşı tarar.
- **Veri koruma anahtarları:** oturum çerezi ve CSRF belirteci bu anahtarlarla şifrelenir; `Dagitim__AnahtarKlasoru` ile kalıcı
  klasörde tutulur (yetkisiz kişilerin okuyamayacağı izinlerle).
- **Ters vekil başlıkları** (`X-Forwarded-*`) yalnızca `Dagitim__TersVekil=true` iken okunur; doğrudan internete açık bir sunucuda
  açılırsa istemci kendini HTTPS'ten gelmiş gibi gösterebilirdi.
- **Hata sayfaları** ve **sağlık kontrolü** ayrıntı (yığın izi, bağlantı dizesi) vermez; ayrıntı yalnızca loga yazılır.
- Sunucuda `ASPNETCORE_ENVIRONMENT=Production` zorunlu: `Development` ayrıntılı hata sayfası gösterir.

## 9. Parolamı unuttum (v1.1.0)

| Tehdit | Önlem |
|---|---|
| Veritabanı sızarsa kodların okunması | Kod düz metin saklanmaz; parola gibi PBKDF2 ile tuzlu hash'i saklanır |
| Kodun tahmin edilmesi | Kod kriptografik rastgele (`RandomNumberGenerator`), 6 hane; **5 yanlış denemede iptal** (tahmin şansı 1/200.000); 15 dakika geçerli |
| Kodun ikinci kez kullanılması | Kullanılınca kapanır; yeni kod istenince eskisi geçersiz; kullanıcı başına tek açık kod (filtreli benzersiz indeks) |
| Hangi e-postaların kayıtlı olduğunun öğrenilmesi | Hesap olsa da olmasa da aynı mesaj ve benzer yanıt süresi (hash her durumda hesaplanır) |
| E-posta bombardımanı | Aynı hesaba 60 saniyede bir kod |
| Kodun loglara sızması | E-posta içeriği loglanmaz; SMTP yokken yazılan `.eml` dosyalarının klasörü (`App_Data/`) `.gitignore` ile depo dışında |
| SMTP parolası | Yalnızca ortam değişkeninde (`DisServisler__Eposta__Parola`) |

Parola yenilenince hesabın giriş kilidi açılır (kodu e-postadan alan kişi hesabın sahibi olduğunu kanıtlamıştır).

## 10. Parolamı değiştir (v1.3.0)

| Tehdit | Önlem |
|---|---|
| Açık unutulmuş oturumu ele geçiren kişinin parolayı değiştirip hesabı alması | Mevcut parola sorulur |
| Bu form üzerinden mevcut parolanın tahmin edilmesi | Yanlış denemeler giriş sayacına eklenir; 5 yanlışta hesap 15 dk kilitlenir ve oturum kapatılır |
| Parola değiştikten sonra çalınmış/eski oturumların açık kalması | Çereze parola hash'inden türetilen 16 karakterlik **parola damgası** yazılır (hash'in kendisi değil); her istekte veritabanıyla karşılaştırılır, uyuşmazsa oturum düşer. E-posta koduyla yenilemede de geçerlidir |
| Başka sitenin kullanıcı adına parola değiştirmesi (CSRF) | Anti-forgery belirteci zorunlu |
| Girişsiz erişim | `[Authorize]`; denetim sırasında sınıftaki `[AllowAnonymous]` özniteliğinin bunu ezdiği fark edilip kaldırıldı (ASP0026) |

Bedeli: oturum açık her istekte kullanıcı tablosundan birincil anahtarla tek satır okunur (SQLite'ta mikro saniyeler).

## 11. Kurum onayı ve yönetici rolü (v1.4.0)

| Tehdit | Önlem |
|---|---|
| Biri kendini hastane diye kaydedip bağışçılara sahte acil çağrı göndermesi, bağışçıların adını/telefonunu görmesi | Yeni kurum **beklemede** başlar; yönetici doğrulayıp onaylamadan talep açamaz (`[OnayliKurum]` filtresi; talep, stok, tahmin, istatistik) |
| Onaysız kurumun stok ve "ildeki uygun bağışçı" sayılarını görmesi | Onaysız kurumun panelinde yalnızca onay durumu gösterilir |
| Onayın çerezde tutulup bayatlaması / onayı geri alınan kurumun eski çerezle devam etmesi | Onay durumu çerezde değil, **her istekte veritabanından** okunur |
| Web'den yönetici hesabı açılması | Yönetici yalnızca sunucuda `yonetici-ekle` komutuyla açılır; komut etkileşimli terminal ister, parola ekrana yazılmaz, dosyaya/loga yazılmaz. Veritabanı kısıtı: yönetici hastaneye ya da bağışçıya bağlanamaz |
| Kurumun kendi kaydını onaylaması | `/Yonetici/*` yalnızca Yönetici rolü; test edildi |
| Sahte ret / onay isteği (CSRF) | Anti-forgery belirteci |

Bilinçli sınırlar: onaylı bir kurumun onayı bu ekrandan geri alınmaz (açık talepleri ve bağış kayıtları var; gerekirse veritabanından
yapılır). Doğrulamanın kendisi (kurumu telefonla aramak) insan işidir; sistem yalnızca kararı kaydeder ve uygular.

## 12. Kayıtta e-posta doğrulama (v1.5.0)

| Tehdit | Önlem |
|---|---|
| Başkasının e-posta adresiyle hesap açılması (o adrese bildirim/e-posta gitmesi, adresin "kapılması") | Kayıttan sonra e-postaya 6 haneli kod gider; kod girilmeden hesap yalnızca hesap sayfalarını kullanabilir (genel filtre) |
| Sahte bağışçı hesabına kan çağrısı gitmesi, kurumun sahte kişiyi araması | Doğrulanmamış hesabı olan bağışçı eşleştirmeye **aday olmaz** (sorgu düzeyinde) |
| Kodun tahmini / tekrar kullanımı / e-posta bombardımanı | "Parolamı unuttum" ile aynı kurallar (`TekKullanimlikKod`): hash, 15 dk, 5 deneme, tek kullanım, 60 sn sınırı |
| Parola sıfırlama kodunun doğrulamada (ya da tersi) kullanılması | Kodlar amaçla saklanır; her akış yalnızca kendi amacındaki kodu kabul eder (test edildi) |

Doğrulanmış bilgisi çerezde de tutulur; çerez "doğrulanmadı" diyorsa veritabanına bakılır (başka cihazda doğrulandıysa çerez yenilenir).
Doğrulama geri alınamadığı için doğrulanmış kullanıcıda her istekte veritabanına gidilmez.

## 13. Yeniden bağış hatırlatması (v1.6.0)

| Risk | Önlem |
|---|---|
| İstenmeyen ileti | İzin profilden kapatılabilir; her bağıştan sonra yalnızca bir hatırlatma; e-postada nasıl kapatılacağı yazar |
| Başkasının adresine ileti gitmesi | Yalnızca e-postası doğrulanmış hesaplar |
| Gece rahatsız etme | Türkiye saatiyle 09:00–21:00 dışında gönderilmez |
| Kişisel verinin telefon servisine gitmesi | Anlık bildirim metninde ad, telefon, kan grubu yok; SMS kullanılmaz |

## 14. Hesabımı sil — KVKK (v1.7.0)

| Gereksinim / tehdit | Önlem |
|---|---|
| Silme hakkı (KVKK m. 7, 11) | Bağışçı hesabını kendisi siler; giriş hesabı silinir, kişisel veriler (ad, TC, telefon, e-posta, bildirim kanalı) silinir, doğum tarihi yıla indirilir |
| Kan stoğu ve istatistiğin bozulmaması | Bağış kayıtları silinmez; bağışçı satırı "Silinmiş bağışçı" olarak, kişiye bağlanamayacak şekilde kalır (anonimleştirme) |
| Açık kalmış oturumdan başkasının hesabı silmesi | Parola sorulur; yanlışlar giriş sayacına eklenir (5'te kilit); onay kutusu zorunlu; CSRF belirteci |
| Silinen kişiye yeniden ileti gitmesi | Silinmiş bağışçı eşleştirmeye ve hatırlatmaya girmez; açık taleplerdeki bildirimleri silinir |
| Silinen hesabın açık oturumları | Hesap satırı silindiği için diğer cihazlardaki oturumlar ilk istekte düşer (parola damgası denetimi) |
| Benzersizlik | TC alanı "S" + Id ile doldurulur; harf içerdiği için gerçek TC ile çakışmaz, kişi aynı TC ile yeniden kayıt olabilir |

İşlem tek transaction'dadır: yarıda kalırsa hiçbir şey değişmez. Kurum hesabı kişisel veri değil kurum kaydı olduğu için bu yolla silinmez.
