# Sürüm Notları

Sürümleme: [Semantic Versioning](https://semver.org/lang/tr/) — `MAJOR.MINOR.PATCH`

- **MAJOR:** geriye uyumsuz büyük değişiklik (1.0.0: ilk kararlı sürüm)
- **MINOR:** yeni özellik (0.1.0 → 0.2.0)
- **PATCH:** yalnızca hata düzeltmesi (0.1.0 → 0.1.1)

Her sürüm git'te aynı adla etiketlenir (`git tag v0.1.0`).

---

## [1.9.0] — 2026-12-11 · İstatistik panosunu PDF olarak indirme

### Eklendi
- İstatistik panosunda **"PDF indir"** düğmesi (`/Istatistik/Pdf`, "CSV indir"in yanında): seçili dönem ve süzgeçlerle (son 7/30/90/365 gün, yalnızca hastanem, sentetik geçmiş) yazdırılabilir A4 rapor. İçerik: özet, metrik kartları, haftalık ve kan grubuna göre talep/bağış grafikleri, kan grubu tablosu, bildirim özeti, veri notları ve metrik tanımları; sayfa numarası ve oluşturma zamanı.
- PDF panoyla aynı veriyi kullanır, kendi hesabını yapmaz; yalnızca toplu sayılar içerir (KVKK). Grafiklerde eksen 0'dan başlar, oranlar pay/payda ile yazılır.
- PDF sunucuda **QuestPDF** (Community lisansı: eğitim ve küçük projeler için ücretsiz) ile üretilir.

### Testler
- 5 yeni test (indirme, dosya adı ve türü, geçersiz dönemin 90 güne düşmesi, bağışçı ve onaysız kurum engeli, boş ve çok sayfalı veriyle üretim); toplam 461 test geçiyor.

---

## [1.8.0] — 2026-12-06 · Parolayı göster / gizle

### Eklendi
- Tüm parola alanlarının (giriş, kayıt, parola yenile/değiştir, hesabımı sil) yanında **göz düğmesi**: yazılan parola görülebilir, tekrar tıklanınca gizlenir. Telefonda yazarken yanlış harfi görmeyi kolaylaştırır.
- Erişilebilirlik: düğmenin adı "Parolayı göster / gizle", durumu `aria-pressed` ile duyurulur; form gönderilmeden önce alan yeniden gizlenir. JavaScript kapalıysa form eskisi gibi çalışır.
- Tarayıcıda denendi: davranış, gönderimde gizlenme, hata durumunda kenar rengi, telefon genişliği; axe-core 0 ihlal. Kod değişikliği yalnızca `site.js` ve `site.css`'te; 456 test geçiyor.

---

## [1.7.0] — 2026-12-06 · Hesabımı sil (KVKK)

### Eklendi
- **Hesabımı sil** (`/Hesap/HesabimiSil`, profil sayfasının altındaki bağlantı): bağışçı, parolasını girip onay kutusunu işaretleyerek hesabını kalıcı olarak siler. Giriş hesabı ve doğrulama kodları silinir; ad, TC, telefon, e-posta ve telefon bildirim ayarları silinir, doğum tarihi yıla indirilir; açık taleplerdeki bildirimleri kaldırılır; tüm cihazlardaki oturumlar kapanır.
- Geçmiş bağışlar stok ve istatistik doğruluğu için **"Silinmiş bağışçı"** olarak, kişiye bağlanamayacak şekilde kalır. Silinmiş bağışçı eşleştirmeye ve hatırlatmaya girmez; aynı kişi aynı e-posta ve TC ile yeniden kayıt olabilir.
- Yanlış parola giriş sayacına eklenir (5'te kilit). Kurum ve yönetici hesapları bu yolla silinemez.
- Veritabanı: `Bagiscilar.SilinmeTarihi`.

### Düzeltildi
- Onay kutusundaki `[Range(typeof(bool), "true", "true")]` kuralı tarayıcı doğrulamasında kutu işaretliyken de formu engelliyordu (tarayıcı denemesinde bulundu, sunucu testleri yakalamamıştı). Yalnızca sunucuda çalışan `[IsaretliOlmali]` kuralıyla değiştirildi.

### Testler
- 10 yeni test (anonimleştirme, bildirimlerin silinmesi ve bağışların kalması, eşleştirme dışı kalma, yeniden kayıt, kilit, kurum hesabı, kod silme, oturumların düşmesi, CSRF); toplam 456 test geçiyor. Erişilebilirlik denetimi yeni sayfada 0 ihlal.

---

## [1.6.0] — 2026-12-06 · Yeniden bağış hatırlatması

### Eklendi
- **"Yeniden bağış yapabilirsiniz" hatırlatması:** son bağıştan sonra bekleme süresi (erkek 90 / kadın 120 gün) dolan ve yaş/kilo koşullarını sağlayan bağışçıya **bir kez** e-posta, anlık bildirimi açıksa telefon bildirimi gider. Arka plan servisi saatte bir çalışır; Türkiye saatiyle 09:00–21:00 dışında gönderim yapılmaz.
- Yalnızca e-postası doğrulanmış ve hatırlatma izni açık bağışçılar; izin profilden kapatılıp açılabilir (varsayılan açık). Panelde uygun olunacak tarihin altında "O gün size hatırlatacağız" notu.
- Hiçbir kanal ulaşamazsa hatırlatma yapılmış sayılmaz, sonraki turda yeniden denenir. Telefon mesajında kişisel veri yok; SMS kullanılmaz.
- Veritabanı: `Bagiscilar.HatirlatmaIzni`, `SonHatirlatmaTarihi` (mevcut bağışçılarda izin açık).

### Testler
- 14 yeni test (90/120 gün sınırı, yaş/kilo, gece saatleri, tek hatırlatma, yeni bağıştan sonra yeniden hatırlatma, kanal hatasında yeniden deneme, profil düğmesi); toplam 446 test geçiyor.

---

## [1.5.1] — 2026-12-06 · Gün sınırı düzeltmesi (A-01)

### Düzeltildi
- **A-01:** İstatistik panosu ve stok tahmini dönem ve hafta sınırlarını UTC gece yarısına göre çiziyordu. Türkiye'de 00:00–03:00 arası açılan talep bir önceki güne/haftaya sayılıyordu. Sınırlar artık Türkiye gece yarısının UTC karşılığı (`TurkiyeZamani.GunBaslangiciUtc`); ekrandaki dönem ve grafik etiketleri Türkiye tarihi.
- CSV dosya adındaki tarih ve kayıt formundaki en geç doğum tarihi sınırı da sunucunun saat dilimine göre değil Türkiye tarihine göre.

### Testler
- 4 regresyon testi (`A01_*`); üçü düzeltme geri alınınca kırmızı (doğrulandı). Toplam 432 test geçiyor.

---

## [1.5.0] — 2026-12-06 · Kayıtta e-posta doğrulama

### Eklendi
- **E-posta doğrulama:** kayıttan sonra e-postaya 6 haneli kod gider (`/Hesap/EpostaDogrula`, "Kodu yeniden gönder"). Kod girilene kadar hesap yalnızca hesap sayfalarını, ana sayfayı ve kan grubu tablosunu kullanabilir; **doğrulanmamış bağışçıya kan çağrısı gitmez**. Böylece başkasının e-posta adresiyle hesap açılamaz.
- Kod kuralları "Parolamı unuttum" ile aynı: hash'li saklama, 15 dakika, 5 deneme, tek kullanım, 60 saniyede bir kod. Başka cihazda doğrulanınca açık oturum da yeniden giriş yapmadan açılır.
- "Parolamı unuttum" ile parolasını yenileyen kullanıcının e-postası doğrulanmış sayılır (kodu o adresten okudu). Komutla açılan yönetici doğrulanmış başlar. Yönetici listesinde doğrulanmamış kurum e-postaları işaretlenir.

### Değişti
- `ParolaSifirlamaKodlari` tablosu, amaç sütunuyla (`ParolaSifirlama` / `EpostaDogrulama`) ortak **`DogrulamaKodlari`** tablosu oldu; kod kuralları tek yerde (`TekKullanimlikKod`). Migration açık parola kodlarını yeni tabloya taşır, **mevcut hesapları doğrulanmış sayar**.
- Test kodunda ham SQL'e değer gömen üç satır parametreli sorguya çevrildi (EF1002 uyarısı).

### Testler
- 24 yeni test (amaçların karışmaması, deneme/süre/istek sınırları, migration'ın veriyi taşıması, doğrulanmamış bağışçının aday olmaması, sayfa engelleri, CSRF); toplam 428 test geçiyor. Erişilebilirlik denetimi yeni sayfada 0 ihlal.

---

## [1.4.0] — 2026-12-06 · Kurum onayı ve yönetici rolü

### Eklendi
- **Kurum onayı:** kayıt formu herkese açık olduğu için biri kendini hastane diye kaydedip bağışçılara sahte acil çağrı gönderebiliyordu. Yeni kurum kayıtları artık **beklemede** başlar; yönetici onaylayana kadar talep açamaz, stok takibi, tahmin ve istatistik sayfalarına giremez, panelinde stok ve bağışçı sayılarını görmez. Onay durumu her istekte veritabanından okunur: onaylanan kurum yeniden giriş yapmadan kullanmaya başlar.
- **Yönetici rolü ve "Kurum onayları" sayfası** (`/Yonetici`): bekleyen / onaylı / reddedilen / tüm kurumlar, telefon ve hesap e-postaları; **Onayla** ve gerekçeli **Reddet**. Karar kuruma e-postayla bildirilir; reddedilen kurum nedeni panelinde görür. Menüde bekleyen kurum sayısı rozeti.
- **Yönetici hesabı komutla açılır:** `dotnet run --project src/KanBagis.Web -- yonetici-ekle` (parola ekrana yazılmadan iki kez sorulur, hiçbir dosyaya yazılmaz). Web'den yönetici hesabı açılamaz. Yönetici yoksa açılışta uyarı loglanır.
- Veritabanı: `Hastaneler.OnayDurumu`, `OnayTarihi`, `RedNedeni` (CHECK: reddin nedeni zorunlu, onay tarihi durumla tutarlı); `Kullanicilar` rol kısıtına `Yonetici` eklendi. **Migration bu sürümden önce kaydolmuş kurumları onaylı sayar** (çalışan kurumlar kesintiye uğramaz).

### Değişti
- Tablo kutularında yalnızca yatay kaydırma (1 px yuvarlama taşmasının açtığı dikey kaydırma çubuğu giderildi).

### Testler
- 32 yeni test (migration'ın eski kurumları onaylı sayması, veritabanı kısıtları, yönetici hesabı, onaysız kurumun 4 sayfaya ve POST ile talebe erişememesi, kurumun kendini onaylayamaması, CSRF, süzme); toplam 404 test geçiyor. Erişilebilirlik denetimi yeni sayfalarda 0 ihlal.

---

## [1.3.0] — 2026-12-06 · Parolamı değiştir

### Eklendi
- **Parolamı değiştir:** giriş yapmış kullanıcı üst menüdeki anahtar düğmesiyle (`/Hesap/ParolaDegistir`) mevcut parolasını ve yeni parolasını girerek parolasını değiştirir.
- Güvenlik: mevcut parola sorulur; yanlış denemeler giriş sayacına eklenir, 5 yanlışta hesap 15 dakika kilitlenir ve oturum kapanır; yeni parola kurallara uymalı ve eskisiyle aynı olamaz; CSRF korumalı.
- **Parola değişince diğer oturumlar kapanır:** oturum çerezine parolanın hash'inden türetilmiş bir damga yazılır ve her istekte kontrol edilir. Parola değiştirilince ya da e-posta koduyla yenilenince diğer cihazlardaki oturumlar düşer, değiştirilen cihazda oturum açık kalır.

### Düzeltildi
- `HesapController` sınıfındaki `[AllowAnonymous]` kaldırıldı: aksiyon düzeyindeki `[Authorize]` özniteliğini geçersiz kılıyordu (derleyici uyarısı ASP0026). Testle kanıtlandı: sayfa girişsiz açılmıyor.

### Testler
- 14 yeni test (8 servis, 6 uçtan uca); toplam 372 test geçiyor. Erişilebilirlik denetimi yeni sayfada 0 ihlal.

---

## [1.2.0] — 2026-12-03 · Yeni arayüz

### Değişti
- **Tema:** kan kırmızısı marka rengi, yumuşak sayfa zemini, gölgeli ve yuvarlak köşeli kartlar, beyaz kutu içinde tablolar, tutarlı butonlar ve belirgin odak halkası (renkler WCAG AA karşıtlığına göre seçildi).
- **Menü:** sabit (yapışkan) üst menü, SVG damla logosu, açık sayfa için yumuşak vurgu, kullanıcı baş harfi rozeti; dar ekranlarda e-posta gizlenir (ekran okuyucuya okunur).
- **Ana sayfa:** kırmızı tonlu karşılama alanı, "Nasıl çalışır?" dört adımı, bağışçı ve kurum kartları.
- **Giriş ve kayıt sayfaları:** ortalanmış kart görünümü; hata yokken boş doğrulama kutusu artık görünmüyor.
- Yeni alt bilgi.
- Erişilebilirlik denetimi (axe-core, 17 sayfa) yeni tasarımda da 0 ihlal; 358 test geçiyor.

---

## [1.1.0] — 2026-11-28 · Parolamı unuttum

### Eklendi
- **Parolamı unuttum:** giriş sayfasındaki bağlantıyla e-posta girilir, 6 haneli kod e-postayla gelir, kod ve yeni parola girilerek parola yenilenir (`/Hesap/ParolamiUnuttum`, `/Hesap/ParolaYenile`).
- Güvenlik: kod kriptografik rastgele ve yalnızca hash'i saklanır; 15 dakika geçerli, 5 yanlış denemede iptal, tek kullanımlık; yeni kod eskisini geçersiz kılar; aynı hesaba 60 saniyede bir kod; kayıtlı olmayan e-postaya da aynı yanıt; parola yenilenince giriş kilidi açılır.
- **E-posta gönderimi (SMTP):** `DisServisler__Eposta__*` ortam değişkenleri (parola yalnızca ortam değişkeninde). SMTP tanımlı değilse e-posta `App_Data/epostalar` klasörüne `.eml` olarak yazılır (klasör depoya girmez).
- `ParolaSifirlamaKodlari` tablosu (kullanıcı başına tek açık kod); 21 yeni test (toplam 358).
- Belgeler: README (Gmail örneği), Dağıtım, Uç noktalar, Güvenlik notu, `.env.example`.

---

## [1.0.0] — 2026-11-28 · Final sürüm

İlk kararlı sürüm. Tüm modüller entegre: kimlik ve yetki, bağışçı ve kan grubu, talep ve eşleştirme, harici servisler
(yol mesafesi, anlık bildirim, SMS), yapay zekâ destekli tahmin, stok takip ve uyarı, istatistik panosu.

### Doğrulama
- 16 adımlı uçtan uca savunma senaryosu (kayıt → talep → eşleştirme → kabul → bağış → stok → uyarı → tahmin → istatistik → CSV → 404/sağlık) tarayıcıda otomatik oynatıldı: 16/16.
- 337 test (birim, entegrasyon, uçtan uca), satır kapsamı %92.

### Düzeltildi
- **H15-01:** Kritik stok uyarısı mesajında "KRİTİK" yerine "KRITIK" yazıyordu (`ToUpperInvariant`); Türkçe kültürle büyük harf. Final provada bulundu, regresyon testi eklendi.

### Eklendi
- `docs/Final-Savunma.md`: sistemin uçtan uca anlatımı, mimari kararların artı/eksileri, yapay zekâ kullanımı, ölçeklendirme, yeniden yapsam, 8 dakikalık demo planı, olası jüri soruları.

---

## [0.7.3] — 2026-11-27 · Yama

### Düzeltildi
- 404/hata sayfalarında menüde "Ana sayfa" açık sayfa olarak işaretleniyordu (sayfalar Home controller'ında). Test eklendi.
- "Ana içeriğe geç" bağlantısı odaklanınca koyu zemin üzerinde mavi yazıyla görünüyordu; beyaz yazı.

---

## [0.7.2] — 2026-11-27 · Yama

### Düzeltildi
- Production'da veri koruma anahtarları diskte şifresiz yazılıyordu ("No XML encryptor configured"). Windows'ta DPAPI ile şifreleniyor; Linux için klasör izni (`chmod 700`) belgelendi.
- Dağıtım belgesine açılışta görülebilecek iki uyarının anlamı ve çözümü eklendi.

---

## [0.7.1] — 2026-11-27 · Temiz kurulum bulguları

Depo GitHub'dan boş bir klasöre klonlanıp README adımlarıyla kurulurken görülenler:

### Düzeltildi
- İlk açılışta her migration için EF uyarısı basılıyordu (SQLite tablo yeniden kurma: `NonTransactionalMigrationOperationWarning`, `TableRebuildPendingWarning`). Gerekçesiyle kapatıldı; dağıtım belgesine "yeni sürümden önce yedek" uyarısı eklendi.
- Her SQL komutu loglanıyordu (ilk açılışta ~190 satır); varsayılan log düzeyi `Warning`, gerekirse ortam değişkeniyle açılır.
- Geliştirme ortamında (yalnızca http) her açılışta "HTTPS portu bulunamadı" uyarısı; HTTPS yönlendirmesi yalnızca Production'da.

---

## [0.7.0] — 2026-11-27 · Dokümantasyon, arayüz iyileştirme ve dağıtım hazırlığı

### Eklendi
- **README** baştan yazıldı: kurulum (gereksinimler, adımlar, sık sorunlar), kullanım, yapılandırma tablosu, testler, dağıtım, belge dizini. Kurulum, depo GitHub'dan boş klasöre klonlanarak doğrulandı.
- **Teknik dokümantasyon:** `docs/Mimari.md` (tüm modüller, istek akışı, tasarım kararları), `docs/Uc-Noktalar.md` (HTTP adresleri, yöntem, rol), `docs/Dagitim.md` (ortam değişkenleri, systemd/nginx örneği, yedekleme, olası sorunlar), `docs/Erisilebilirlik.md`, `docs/Haftalik-Ilerleme.md`; demo senaryosu ve güvenlik notu güncellendi.
- **Dağıtım:** `/saglik` sağlık kontrolü (veritabanı erişimi dahil), kalıcı veri koruma anahtarları (`Dagitim__AnahtarKlasoru`), ters vekil desteği (`Dagitim__TersVekil`), `.env.example`, `scripts/yayinla.ps1` ve `scripts/yayinla.sh` (testler geçmezse paket oluşturmaz).
- **Arayüz / erişilebilirlik:** "Ana içeriğe geç" bağlantısı, menüde açık sayfa (`aria-current`), Türkçe 404/403/400 sayfaları, geri alınamayan talep kapatmada onay, çift gönderim kilidi, kapatılabilir mesajlar. axe-core denetimi: 11 ihlal → 0 (17 sayfa).
- `DagitimTestleri`: depoda gizli anahtar yok, örnek ortam dosyası boş, belgeler güncel (koddaki her yapılandırma bölümü belgede). Toplam 336 test.

### Değişti
- Renk karşıtlığı yetersiz iki düğme koyulaştırıldı.

---

## [0.6.1] — 2026-11-27 · Yama

### Düzeltildi
- **H13-06:** Giriş formunun istemci doğrulaması (yalnızca ASCII) "İlker@…" gibi Türkçe "İ" içeren e-postayı sunucuya hiç göndermiyordu (H13-03'ün arayüz tarafı). Girişte biçim kontrolü kaldırıldı; e-posta alanlarında telefonun ilk harfi büyütmesi kapatıldı. Uçtan uca regresyon testi eklendi (toplam 317).

---

## [0.6.0] — 2026-11-26 · Test ve hata ayıklama

### Düzeltildi
- **H13-01:** "Bugün" UTC'ye göre hesaplanıyordu; Türkiye saatiyle 00:00–03:00 arası yaş ve 90/120 gün kuralı bir gün kayıyordu. Takvim günü soruları artık Türkiye saatine göre (`TurkiyeZamani`).
- **H13-02:** 29 Şubat doğumlulara gösterilen "sonraki uygun tarih" bir gün erkendi.
- **H13-03:** Türkçe "İ" ile yazılan e-posta (ör. "İlker@…") eşleşmiyordu; aynı adresle ikinci hesap açılabiliyordu.
- **H13-04:** Aynı anda gelen isteklerle aynı kan grubu için birden çok açık talep açılabiliyordu. Veritabanına filtreli benzersiz indeks eklendi; mükerrer kayıtlar migration'da iptal ediliyor.
- **H13-05:** Başarısız talep eklemede "Collection was modified" istisnası.

### Eklendi
- `HataRegresyonTestleri` (her hata için önce kırmızı, sonra yeşil test), hata yolları için web testleri, uçtan uca akış stok hareketi ve istatistik panosuna kadar uzatıldı. Toplam 316 test.
- `docs/test/Test-Raporu.md` (piramit, kapsam, sınır senaryoları), `docs/test/Hata-Kayitlari.md` (düzeltilen ve bilinen hatalar).
- Kapsam ölçümü: `tests/kapsam.runsettings`, `tests/araclar/kapsam_ozet.py`, `tests/araclar/test_piramidi.py`.

---

## [0.5.0] — 2026-11-26 · İstatistik Panosu ve Bildirim Özeti

### Eklendi
- **İstatistik panosu (kurum):** talep sayısı/ünite, karşılanma oranı (açık talepler hariç), karşılanma süresi (medyan + ortalama), acil oranı, bağış sayısı/ünite, kan grubu bazında talep–bağış farkı ve stok durumu.
- **Toplulaştırma sorguları:** sayma/toplama veritabanında (GROUP BY + COUNT/SUM); dönem, hastane ve sentetik veri süzgeçleri.
- **Grafikler:** sunucuda üretilen SVG (haftalık sütun, kan grubu çubuk, yanıt ve telefon kanalı yığılmış çubuk); eksen 0'dan, değer etiketli, boş hafta 0, "veri yok" durumu.
- **Bildirim özeti:** yanıt ve kabul oranı, telefon gönderim başarısı; sayılardan üretilen kısa özet metni ve veri notları (az veri, açık talep, sentetik veri).
- **CSV dışa aktarma** (Türkçe Excel uyumlu, formül enjeksiyonuna karşı korumalı).
- `docs/moduller/Istatistik-Panosu.md`; 33 yeni test (toplam 295).

---

## [0.4.0] — 2026-11-26 · Stok Takip ve Uyarı Modülü

### Eklendi
- **Stok modeli:** her kan grubu için kritik ve düşük eşik (`KritikEsik`, `UyariEsigi`); durum Normal / Düşük / Kritik.
- **Giriş/çıkış kaydı:** `StokHareketleri` tablosu (tür, neden, miktar, önceki/sonraki stok, yapan kurum/kullanıcı). Atomik güncelleme ile stok asla eksiye düşmez; kayıtlar silinmez.
- **Kritik eşik uyarısı:** `StokUyarilari` tablosu; eşik altına inince açılır, seviye değişince güncellenir, stok normale dönünce kapanır. Kan grubu başına tek açık uyarı.
- İş kuralları: miktar 1–50, elle bağış girişi yok, imha/sayımda açıklama zorunlu, kritik seviyeye indiren çıkışta onay, eşik doğrulaması, kimlik oturumdan.
- Stok takibi, hareket geçmişi ve uyarı geçmişi sayfaları; menüde açık uyarı sayısı; kurum panelinde uyarı şeridi.
- `docs/moduller/Stok-Takip-ve-Uyari-Modulu.md`; 34 yeni test (toplam 262).

### Değişti
- Bağış kaydı stoğu artık "Bağış" nedenli giriş hareketiyle artırıyor (aynı transaction).
- Kurum panelindeki sabit "5 ünite altı" kuralı yerine kan grubunun eşikleri kullanılıyor.

---

## [0.3.0] — 2026-11-16 · Yapay zekâ bileşeni: talep ve stok tahmini

### Eklendi
- **Stok tahmini sayfası (kurum):** kan grubu başına gelecek hafta talep tahmini, stok karşılama süresi ve risk (Kritik/Yüksek/Orta/Düşük).
- **İstatistiksel taban tahmin:** 12 haftalık ortalama + doğrusal eğilim; az veride "veri yetersiz".
- **Yapay zekâ katmanı:** Anthropic Claude (`claude-opus-5-5`), resmî C# SDK, JSON şemalı yapılandırılmış çıktı, ret yedeği (`fallbacks: "default"`). Modele yalnızca toplu sayılar gider.
- **Çıktı doğrulama:** bozuk/boş/eksik çıktı reddedilir, uçuk değerler düzeltilir; yapay zekâ taban tahminin kritik/yüksek uyarısını düşüremez. Hata, zaman aşımı ve retlerde istatistiksel tahmine dönülür.
- **AI kullanım günlüğü:** `TahminKayitlari` tablosu; istem, ham çıktı, doğrulama notları, model, süre. `/Tahmin/Gunluk` sayfası.
- Şeffaflık notu ve kaynak etiketi; demo için işaretli sentetik talep geçmişi.
- `docs/Yapay-Zeka-Bileseni.md`; 38 yeni test (toplam 228).

---

## [0.2.0] — 2026-11-16 · Harici API entegrasyonu

### Eklendi
- **Harita / yol mesafesi (OSRM):** Eşleştirme adayları gerçek **yol** mesafesine göre sıralanıyor; bağışçı panelinde hastaneye yol mesafesi, süresi ve OpenStreetMap yol tarifi bağlantısı var. Sonuçlar önbelleğe alınıyor.
- **Telefona bildirim:** ntfy ile anlık bildirim (push; bağışçı rastgele kanalına abone olur) ve Twilio ile SMS (yalnızca izin verilirse). Gönderim arka planda, kuyrukla yapılıyor.
- **Hata yönetimi:** zaman aşımı, ağ hatası, 5xx, 4xx, 429 (Retry-After), bozuk JSON. Mesafede kuş uçuşuna dönülüyor; bildirimde üstel geri çekilmeyle yeniden deneniyor. Gönderim durumu, deneme sayısı ve son hata kaydediliyor.
- Bağışçı profilinde "Telefon bildirimleri" bölümü; kurum talep sayfasında telefon gönderim özeti.
- Anahtarlar yalnızca ortam değişkeninden okunuyor (`DisServisler__…`); `appsettings.json`'da gizli değer yok.
- `docs/Harici-API.md`; 36 yeni test (toplam 190).

### Değişti
- Eşleştirme sıralamasında kuş uçuşu yerine yol mesafesi kullanılıyor (API yanıt vermezse kuş uçuşu).

---

## [0.1.0] — 2026-11-12 · Vize ara sürümü

İlk çalışan ara sürüm: kullanıcı, veritabanı ve iki çekirdek modül uçtan uca entegre.

### Eklendi
- **Hafta 8: Entegrasyon.** Kurum, talebi kabul eden bağışçı için **"Bağış alındı"** kaydı yapabiliyor. Tek transaction içinde bağış kaydediliyor, kan stoğu artıyor ve istenen ünite sayısına ulaşılınca talep **kendiliğinden kapanıyor**. Bağışçının uygunluğu yeni bağışa göre güncelleniyor.
- `Bagis.KanTalebiId` ve `(BagisciId, KanTalebiId)` için filtreli UNIQUE indeks (aynı talep için ikinci bağış engelleniyor).
- Alt bilgide sürüm numarası (`Directory.Build.props`).
- Demo senaryosu (`docs/Demo-Senaryosu.md`) ve vize sözlü hazırlık notu (`docs/Vize-Hazirlik.md`).
- 10 yeni entegrasyon testi (toplam 154).
- **Hafta 7: Modül B (Talep ve grup/konum eşleştirme).** Talep açma; uyumlu gruplar, aciliyete göre yarıçap (100/300 km) ve uygunluk kuralıyla eşleştirme; mesafeye göre sıralama; bildirim ve Kabul/Red.
- **Hafta 6: Modül A (Bağışçı ve kan grubu).** ABO/Rh modeli ve uyumluluk; bağış uygunluk kuralı (yaş 18–65, kilo ≥ 50, 90/120 gün); TC algoritması; 81 il; profil düzenleme.
- **Hafta 5: Kimlik doğrulama.** Kayıt/giriş, PBKDF2 + tuz, hesap kilidi, çerez oturumu, rol tabanlı erişim, CSRF koruması.
- **Hafta 4: Veritabanı.** 7 tablo, ilişkiler (1-1, 1-N, N-N), kısıtlar, indeksler, migration, sentetik veri, CRUD.
- **Hafta 3: Kurulum.** Katmanlı iskelet, ER diyagramı, mimari şema.

### Düzeltildi
- Kabul edilen talepten sonra akış kopuyordu: bağış ve stok güncellenmiyordu.
- Karşılanmış talep açık kalıyor ve bağışçılara çağrı gitmeye devam ediyordu.
- Şablondan kalan İngilizce `Privacy` sayfası kaldırıldı.
- Hata sayfası Türkçeleştirildi. Ziyaretçiye geliştirme moduna nasıl geçileceğini anlatan metin (bilgi sızıntısı riski) kaldırıldı.

### Bilinen sınırlamalar
- Kurum hesapları için yönetici onayı yok.
- Bildirimler yalnızca sistem içinde; e-posta/SMS gönderilmiyor.
- Konum il düzeyinde, mesafeler kuş uçuşu.
