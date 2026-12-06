# ER Diyagramı

Güncel şema (v1.7.0): **11 tablo**. Hafta 4'teki ilk 8 tabloya sonradan eklenenler: stok hareketleri ve uyarıları (Hafta 11),
tahmin kayıtları (Hafta 10), doğrulama kodları (v1.1.0'da parola sıfırlama için; v1.5.0'da e-posta doğrulamayla ortak). Tam SQL: [db/schema.sql](db/schema.sql).

```mermaid
erDiagram
    KAN_GRUBU ||--o{ BAGISCI : "sahiptir"
    KAN_GRUBU ||--|| KAN_STOK : "stoğu tutulur"
    KAN_GRUBU ||--o{ KAN_TALEBI : "talep edilir"
    HASTANE ||--o{ KAN_TALEBI : "açar"
    HASTANE ||--o{ BAGIS : "kabul eder"
    BAGISCI ||--o{ BAGIS : "yapar"
    BAGISCI ||--o{ BILDIRIM : "alır"
    KAN_TALEBI ||--o{ BILDIRIM : "gönderilir"
    BAGISCI |o--o| KULLANICI : "hesabı"
    HASTANE ||--o{ KULLANICI : "personel hesabı"
    KAN_TALEBI |o--o{ BAGIS : "karşılanır"
    KAN_GRUBU ||--o{ STOK_HAREKETI : "giriş/çıkış"
    BAGIS |o--o| STOK_HAREKETI : "giriş olarak işlenir"
    HASTANE |o--o{ STOK_HAREKETI : "yapar"
    KULLANICI |o--o{ STOK_HAREKETI : "girer"
    KAN_GRUBU ||--o{ STOK_UYARISI : "uyarı"
    KULLANICI ||--o{ DOGRULAMA_KODU : "ister"

    KAN_GRUBU {
        int Id PK
        string Ad UK "A Rh+, 0 Rh- ..."
        string AboGrubu "A / B / AB / O"
        bool RhPozitif "(AboGrubu, RhPozitif) UK"
    }

    BAGISCI {
        int Id PK
        string TcKimlikNo UK "11 hane (CHECK)"
        string Ad
        string Soyad
        string Telefon
        string Eposta "boş olabilir"
        date DogumTarihi
        string Cinsiyet
        int Kilo "30-250 (CHECK)"
        string Sehir "81 il listesinden"
        string AnlikBildirimKanali "ntfy kanalı, boş olabilir"
        bool SmsIzni
        bool HatirlatmaIzni "varsayılan açık (v1.6.0)"
        datetime SonHatirlatmaTarihi "son bağıştan sonraysa yeniden gönderilmez"
        datetime SilinmeTarihi "hesabını sildiyse dolu; kişisel veriler anonim (v1.7.0)"
        int KanGrubuId FK
    }

    HASTANE {
        int Id PK
        string Ad
        string Sehir
        string Telefon
        string OnayDurumu "Beklemede / Onaylandi / Reddedildi (v1.4.0)"
        datetime OnayTarihi "Beklemede değilse dolu (CHECK)"
        string RedNedeni "Reddedildi ise zorunlu (CHECK)"
    }

    KAN_STOK {
        int Id PK
        int KanGrubuId FK,UK "1-1"
        int UniteSayisi ">= 0 (CHECK)"
        int KritikEsik ">= 0"
        int UyariEsigi ">= KritikEsik (CHECK)"
        datetime GuncellemeTarihi
    }

    KAN_TALEBI {
        int Id PK
        int HastaneId FK
        int KanGrubuId FK
        int UniteSayisi "> 0 (CHECK)"
        string Aciliyet "Normal / Acil"
        string Durum "Acik / Karsilandi / Iptal; hastane+grup başına tek Acik (UK, filtreli)"
        string Aciklama "en fazla 300"
        datetime OlusturmaTarihi
        datetime KapanisTarihi "Durum<>Acik ise dolu (CHECK)"
    }

    BAGIS {
        int Id PK
        int BagisciId FK
        int HastaneId FK
        int KanTalebiId FK "gönüllü bağışta boş"
        datetime BagisTarihi
        int UniteSayisi "> 0 (CHECK)"
    }

    BILDIRIM {
        int Id PK
        int BagisciId FK
        int KanTalebiId FK
        string Mesaj
        datetime GonderimTarihi
        bool Okundu
        string Yanit "Beklemede / Kabul / Red"
        datetime YanitTarihi "Yanit<>Beklemede ise dolu (CHECK)"
        string DisKanalDurumu "Yok / Kuyrukta / Gonderildi / Basarisiz"
        int DisKanalDeneme
        string DisKanalHata "boş olabilir"
        datetime DisKanalTarihi "boş olabilir"
    }

    KULLANICI {
        int Id PK
        string Eposta UK
        string ParolaHash "PBKDF2 + tuz"
        string Rol "Bagisci / Kurum / Yonetici (v1.4.0)"
        int BasarisizGirisSayisi
        datetime KilitBitisTarihi "boş olabilir"
        datetime OlusturmaTarihi
        datetime SonGirisTarihi "boş olabilir"
        bool EpostaDogrulandi "kayıtta koda kadar false (v1.5.0)"
        int BagisciId FK,UK "Rol=Bagisci ise dolu"
        int HastaneId FK "Rol=Kurum ise dolu; Yonetici: ikisi de boş"
    }

    STOK_HAREKETI {
        int Id PK
        int KanGrubuId FK
        string Tur "Giris / Cikis"
        string Neden "türle uyumlu (CHECK)"
        int Miktar "> 0 (CHECK)"
        int OncekiStok ">= 0"
        int SonrakiStok "= Onceki ± Miktar (CHECK)"
        string Aciklama "imha/sayımda zorunlu"
        datetime Tarih
        int HastaneId FK "boş olabilir"
        int KullaniciId FK "boş olabilir"
        int BagisId FK,UK "Neden=Bagis ise dolu"
    }

    STOK_UYARISI {
        int Id PK
        int KanGrubuId FK "grup başına tek açık uyarı (UK, filtreli)"
        string Seviye "Dusuk / Kritik"
        int StokDegeri
        int Esik
        datetime AcilisTarihi
        datetime GuncellemeTarihi
        datetime KapanisTarihi "boşsa açık"
    }

    TAHMIN_KAYDI {
        int Id PK
        datetime Tarih
        string Kaynak "Istatistik / YapayZeka / YapayZekaDuzeltildi"
        string Model "boş olabilir"
        string Istem "modele gönderilen"
        string HamCikti "doğrulamadan önce"
        string DogrulamaNotlari
        string SonucJson
        int SureMilisaniye ">= 0 (CHECK)"
    }

    DOGRULAMA_KODU {
        int Id PK
        string Amac "ParolaSifirlama / EpostaDogrulama"
        int KullaniciId FK "kullanıcı + amaç başına tek açık kod (UK, filtreli)"
        string KodHash "kodun kendisi saklanmaz"
        datetime OlusturmaTarihi
        datetime SonKullanmaTarihi "> Olusturma (CHECK)"
        int DenemeSayisi ">= 0"
        datetime KapanisTarihi "boşsa açık"
    }
```

> **PK** birincil anahtar · **FK** yabancı anahtar · **UK** benzersiz (unique)

## Varlıklar

| Varlık | Açıklama |
|---|---|
| **KanGrubu** | 8 kan grubunun tutulduğu sabit tablo. ABO grubu ve Rh faktörü ayrı alanlarda tutulur; uyumluluk bu ikisinden hesaplanır (Hafta 6). |
| **Bagisci** | Sisteme kayıtlı gönüllü bağışçı. |
| **Hastane** | Kan talebi açan ve bağış kabul eden kurum. |
| **KanStok** | Her kan grubu için eldeki ünite sayısı. |
| **KanTalebi** | Hastanenin belirli bir kan grubu için açtığı talep. |
| **Bagis** | Bağışçının yaptığı her bağışın kaydı (bağış geçmişi). |
| **Bildirim** | Talebin uygun bağışçıya iletilmesi ve bağışçının yanıtı. |
| **Kullanici** | Sisteme giriş yapan hesap (Hafta 5). Rolüne göre bir bağışçıya ya da hastaneye bağlıdır; yönetici (v1.4.0) hiçbirine bağlı değildir. |
| **StokHareketi** | Stoğun her giriş/çıkışı; önceki ve sonraki stokla, silinmez (Hafta 11). Bağış da "Bağış" nedenli giriş olarak işlenir. |
| **StokUyarisi** | Stok eşiğin altına inince açılan, üstüne çıkınca kapanan uyarı (Hafta 11). |
| **TahminKaydi** | Her tahmin çalıştırmasının günlüğü: istem, ham çıktı, doğrulama notları (Hafta 10). Diğer tablolara bağlı değildir. |
| **DogrulamaKodu** | E-postaya gönderilen tek kullanımlık kodun hash'i: "Parolamı unuttum" (v1.1.0) ve kayıtta e-posta doğrulama (v1.5.0). |

## İlişkiler

| İlişki | Tür | Silme davranışı | Açıklama |
|---|---|---|---|
| KanGrubu – KanStok | **1-1** | Restrict | `KanStok.KanGrubuId` benzersiz olduğu için her kan grubunun tek bir stok kaydı vardır. |
| KanGrubu – Bagisci | **1-N** | Restrict | Bağışçısı olan kan grubu silinemez. |
| KanGrubu – KanTalebi | **1-N** | Restrict | |
| Hastane – KanTalebi | **1-N** | Restrict | |
| Hastane – Bagis | **1-N** | Restrict | |
| Bagisci – Bagis | **1-N** | Restrict | Bağış geçmişi kayıt niteliğindedir, silinmez. |
| Bagisci – Kullanici | **1-1** (isteğe bağlı) | Cascade | Her bağışçının en fazla bir hesabı olur (`BagisciId` benzersiz). Örnek veri bağışçılarının hesabı yoktur. |
| Hastane – Kullanici | **1-N** | Restrict | Bir hastanenin birden çok personel hesabı olabilir. |
| Bagisci – KanTalebi | **N-N** | Cascade | **Bildirim** ara tablosuyla çözülür. `(BagisciId, KanTalebiId)` benzersizdir. |
| KanTalebi – Bagis | **1-N** (isteğe bağlı) | Restrict | Talebe yanıt olarak yapılan bağış talebe bağlanır; gönüllü bağışta boş. Aynı bağışçı aynı talep için iki bağış alamaz. |
| KanGrubu – StokHareketi | **1-N** | Restrict | Hareketler denetim kaydıdır; bağlı kayıtların silinmesini engeller. |
| Bagis – StokHareketi | **1-1** (isteğe bağlı) | Restrict | Her bağış tek bir giriş hareketi oluşturur (`BagisId` benzersiz). |
| Hastane / Kullanici – StokHareketi | **1-N** (isteğe bağlı) | Restrict | Hareketi yapan kurum ve personel; oturumdan alınır. |
| KanGrubu – StokUyarisi | **1-N** | Restrict | Bir grubun geçmişte çok uyarısı olabilir, aynı anda yalnızca biri açık. |
| Kullanici – DogrulamaKodu | **1-N** | Cascade | Hesap silinirse kodları da silinir; her amaç için aynı anda yalnızca bir açık kod. |

## Hafta 4'te yapılan model düzeltmeleri

| Değişiklik | Neden |
|---|---|
| `Hastane` tablosu eklendi; `KanTalebi`'nden `HastaneAdi` ve `Sehir` çıkarıldı | **3NF ihlali vardı:** Şehir bilgisi talebe değil hastaneye bağlıydı (geçişli bağımlılık), aynı hastane bilgisi her talepte tekrar ediyordu. |
| `Bagis` tablosu eklendi; `Bagisci.SonBagisTarihi` kaldırıldı | Son bağış tarihi bağış kayıtlarından hesaplanabilir. Ayrıca saklamak **gereksiz tekrar (denormalizasyon)** olur ve iki değer zamanla tutarsızlaşabilir. Bağış geçmişi de kayda geçmiş olur. |

## Anahtarlar ve normalizasyon

- Her tablonun **birincil anahtarı (PK)** `Id`'dir. TC kimlik no gibi doğal anahtarlar PK yapılmaz, **benzersiz (unique)** kısıtla korunur. Böyle anahtarlar değişebilir ve gizli kalması gereken bilgi içerir.
- İlişkiler **yabancı anahtarlarla (FK)** kurulur. Yabancı anahtar, olmayan bir kayda bağlantı yapılmasını engeller (**referans bütünlüğü**).
- **1NF:** Her alan tek bir değer tutar.
- **2NF:** Tekli PK kullanıldığı için kısmi bağımlılık oluşmaz.
- **3NF:** Anahtar olmayan alanlar başka bir anahtar olmayan alana bağlı değildir. Kan grubu ve hastane bilgisi ayrı tablolarda tutulur, diğer tablolarda yalnızca Id'leri bulunur.
