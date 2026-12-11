# HTTP Uç Noktaları

Uygulama sunucu tarafında sayfa üreten bir MVC uygulamasıdır; ayrı bir JSON API'si yoktur. Aşağıdaki adresler
tarayıcıdan çağrılır. Kural: **GET** yalnızca okur, **POST** veriyi değiştirir ve **CSRF belirteci** ister
(`AutoValidateAntiforgeryToken`, belirteç yoksa 400). Yetkisiz istekte giriş yapılmamışsa `/Hesap/Giris`'e, rol uymuyorsa
`/Hesap/ErisimEngellendi`'ye yönlendirilir. Başka hastanenin kaydı ya da olmayan kayıt **404** döner (kayıt olup olmadığı sızdırılmaz).

Rol: **Herkes** · **Bağışçı** · **Kurum**. Kimlik (bağışçı/hastane numarası) her zaman oturum çerezinden okunur.

## Genel

| Yöntem | Adres | Rol | Açıklama |
|---|---|---|---|
| GET | `/` | Herkes | Ana sayfa |
| GET | `/KanGrubu` | Herkes | Kan grubu uyumluluk tablosu |
| GET | `/saglik` | Herkes | Sağlık kontrolü: `Healthy` (200) ya da `Unhealthy` (503); veritabanı erişimini de denetler |
| GET | `/Home/Durum?kod=404` | Herkes | 400/403/404/429/500 için Türkçe açıklama sayfası (durum kodu korunur) |
| GET | `/Home/Error` | Herkes | Beklenmeyen hata sayfası (yalnızca istek numarası gösterilir) |

## Hesap

| Yöntem | Adres | Rol | Açıklama |
|---|---|---|---|
| GET/POST | `/Hesap/Giris` | Herkes | Giriş. 5 hatalı denemede 15 dk kilit. `returnUrl` yalnızca site içi adres olabilir |
| POST | `/Hesap/Cikis` | Giriş yapmış | Oturumu kapatır |
| GET/POST | `/Hesap/KayitBagisci` | Herkes | Bağışçı kaydı (TC algoritması, 18 yaş, il listesi) |
| GET/POST | `/Hesap/KayitKurum` | Herkes | Kurum (hastane) kaydı; kurum **beklemede** başlar (v1.4.0) |
| GET | `/Hesap/ErisimEngellendi` | Herkes | Rol yetmediğinde gösterilir |
| GET/POST | `/Hesap/ParolamiUnuttum` | Herkes | E-posta girilir; hesap varsa 6 haneli kod gönderilir. Hesap olsa da olmasa da **aynı** mesaj; aynı hesaba 60 sn'de bir kod |
| GET/POST | `/Hesap/HesabimiSil` | Bağışçı | Parola + onay kutusu; hesap silinir, kişisel veriler anonimleşir, oturum kapanır (KVKK, v1.7.0) |
| POST | `/BagisciPanel/HatirlatmaIzni` | Bağışçı | Yeniden bağış hatırlatmasını aç/kapat (`izin=true/false`, v1.6.0) |
| GET/POST | `/Hesap/EpostaDogrula` | Giriş yapmış | Kayıttan sonra e-postaya gelen 6 haneli kod; doğrulanınca çerez yenilenir, panele gidilir (v1.5.0) |
| POST | `/Hesap/DogrulamaKoduGonder` | Giriş yapmış | Doğrulama kodunu yeniden gönderir (60 sn'de bir) |
| GET/POST | `/Hesap/ParolaDegistir` | Giriş yapmış (her rol) | Mevcut parola + yeni parola. Yanlış mevcut parola giriş sayacına eklenir (5'te kilit + çıkış); başarılı olunca bu oturum yenilenir, diğer oturumlar düşer |
| GET/POST | `/Hesap/ParolaYenile` | Herkes | E-posta + kod + yeni parola. Kod 15 dk geçerli, 5 yanlış denemede iptal, tek kullanımlık; başarılı olunca giriş kilidi açılır |

## Bağışçı

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/BagisciPanel` | Uygunluk durumu, gelen çağrılar (yol mesafesiyle), bağış geçmişi |
| POST | `/BagisciPanel/Yanitla` | `bildirimId`, `yanit=Kabul\|Red`. Kabulde uygunluk ve "aynı anda tek kabul" kuralı |
| GET/POST | `/BagisciPanel/Profil` | Telefon, il, kilo, (bağışı yoksa) kan grubu |
| POST | `/BagisciPanel/AnlikBildirim` | `ac=true/false`: ntfy kanalı aç/kapat |
| POST | `/BagisciPanel/SmsIzni` | `izin=true/false` |

## Kurum

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/KurumPanel` | Talepler, kan grubu stok durumu, ildeki uygun bağışçı sayısı, stok uyarıları |
| GET/POST | `/KurumTalep/Yeni` | Talep aç (`KanGrubuId`, `UniteSayisi` 1–10, `Aciliyet`, `Aciklama`); aynı grupta ikinci açık talep reddedilir |
| GET | `/KurumTalep/Detay/{id}` | Talep, yanıtlar, kabul edenlerin iletişim bilgisi (yalnızca talebin hastanesi) |
| POST | `/KurumTalep/DahaFazlaBildir/{id}` | Henüz bildirim gitmemiş uygun bağışçılara gönder |
| POST | `/KurumTalep/BagisKaydet/{id}` | `bildirimId`: bağış + stok girişi + gerekirse talebi kapat (tek transaction) |
| POST | `/KurumTalep/Kapat/{id}` | `durum=Karsilandi\|Iptal` (geri alınamaz; arayüz onay sorar) |
| GET | `/Stok` | Stoklar, eşikler, açık uyarılar, giriş/çıkış formu |
| POST | `/Stok/Hareket` | `KanGrubuId`, `Neden`, `Miktar` 1–50, `Aciklama`, `KritikOnayi` |
| POST | `/Stok/Esik` | `kanGrubuId`, `kritikEsik`, `uyariEsigi` (0–500, düşük > kritik) |
| GET | `/Stok/Hareketler` | `?kanGrubuId=&tur=Giris\|Cikis&yalnizcaBenim=true` |
| GET | `/Stok/Uyarilar` | Uyarı geçmişi |
| GET | `/Tahmin` | Son tahmin (önbellek), şeffaflık notu |
| POST | `/Tahmin/Calistir` | Yeni tahmin (yapay zekâ ya da istatistik) |
| POST | `/Tahmin/SentetikGecmis` | Demo için işaretli sentetik talep geçmişi |
| GET | `/Tahmin/Gunluk`, `/Tahmin/Kayit/{id}` | AI kullanım günlüğü: istem, ham çıktı, doğrulama notları |
| GET | `/Istatistik` | `?gun=7\|30\|90\|365&hastanem=true&sentetik=true` |
| GET | `/Istatistik/Csv` | Aynı süzgeçle CSV dosyası (`text/csv`, UTF-8 BOM, `;`) |
| GET | `/Istatistik/Pdf` | Aynı süzgeçle yazdırılabilir PDF raporu (`application/pdf`, v1.9.0) |

## Uygulamanın çağırdığı dış API'ler

| Servis | Adres | Ne için | Ayrıntı |
|---|---|---|---|
| OSRM | `GET {TemelAdres}/table/v1/driving/{koordinatlar}` | İller arası yol mesafesi/süresi | [Harici-API.md](Harici-API.md) |
| ntfy | `POST {TemelAdres}` (JSON) | Telefona anlık bildirim | [Harici-API.md](Harici-API.md) |
| Twilio | `POST /2010-04-01/Accounts/{Sid}/Messages.json` | SMS | [Harici-API.md](Harici-API.md) |
| Anthropic | Messages API (resmî C# SDK) | Talep/stok tahmini | [Yapay-Zeka-Bileseni.md](Yapay-Zeka-Bileseni.md) |

## Yönetici (v1.4.0)

Tümü `[Authorize(Roles = Yonetici)]`; POST'lar CSRF belirteci ister. Yönetici hesabı web'den açılamaz (`yonetici-ekle` komutu).

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/Yonetici?durum=Beklemede\|Onaylandi\|Reddedildi\|tumu` | Kurum listesi (varsayılan: bekleyenler), telefon ve hesap e-postaları |
| POST | `/Yonetici/Onayla/{id}` | Bekleyen ya da reddedilmiş kurumu onaylar, kuruma e-posta gider |
| POST | `/Yonetici/Reddet/{id}` | `neden` zorunlu (≤ 300 karakter); yalnızca bekleyen kurum. Kuruma e-posta gider, neden panelde gösterilir |

**Onaylı kurum filtresi (`[OnayliKurum]`):** `/KurumTalep/*`, `/Stok/*`, `/Tahmin/*`, `/Istatistik/*` onaysız kurumu `/KurumPanel`'e yönlendirir
(onay durumu her istekte veritabanından okunur). `/KurumPanel` onaysız kuruma yalnızca onay durumunu gösterir.

**E-posta doğrulama filtresi (v1.5.0, genel):** giriş yapmış ama e-postasını doğrulamamış kullanıcı `/Hesap/*`, `/` ve `/KanGrubu`
dışındaki her sayfadan `/Hesap/EpostaDogrula`'ya yönlendirilir.
