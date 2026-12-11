# Test Sonuç Raporu (Hafta 13'te hazırlandı, güncel: v1.9.0)

| | |
|---|---|
| Tarih | 26.11.2026 (ilk sürüm) · 06.12.2026 (son çalıştırma) |
| Komut | `dotnet test` |
| Sonuç | **461 test, 461 geçti, 0 başarısız, 0 atlandı** (~30 sn) |
| Araçlar | xUnit 2.9, `WebApplicationFactory` (uçtan uca), bellek içi SQLite (gerçek migration'larla), coverlet (kapsam) |

## 1. Test piramidi

```
            ▲   Uçtan uca (HTTP)        86   %19   gerçek uygulama + gerçek HTTP isteği + çerez + CSRF
           ▲▲▲  Entegrasyon (veritabanı) 228  %49   servis + depo + gerçek SQLite (migration, kısıtlar, transaction)
         ▲▲▲▲▲  Birim                   147  %32   saf fonksiyonlar, sahte nesneler (HTTP, LLM, zaman)
```

Sınıflandırma testin gövdesine göre otomatik yapıldı (`tests/araclar/test_piramidi.py`).
Entegrasyon katmanı klasik piramitten biraz geniş: bellek içi SQLite her test için ~50 ms'de sıfırdan kurulduğu için
iş kurallarının bir kısmını veritabanı kısıtlarıyla **birlikte** sınamak ucuz. Uçtan uca testler en az ve en yavaş katman.

| Test sınıfı | Birim | Entegrasyon | Uçtan uca | Toplam |
|---|---:|---:|---:|---:|
| BagisUygunlukKuraliTestleri | 12 | | | 12 |
| BagisciDogrulamaTestleri | 14 | | | 14 |
| KanGrubuUyumlulukTestleri | 10 | | | 10 |
| KonumTestleri | 6 | | | 6 |
| ParolaHasherTestleri | 10 | | | 10 |
| OsrmMesafeTestleri | 12 | | | 12 |
| BildirimKanaliTestleri | 13 | | | 13 |
| IstatistikTestleri | 21 | 12 | | 33 |
| YapayZekaTestleri | 25 | 10 | | 35 |
| HataRegresyonTestleri | 8 | 10 | | 18 |
| DagitimTestleri | 15 | | | 15 |
| BagisciServiceTestleri | | 8 | | 8 |
| BildirimServiceTestleri | | 6 | | 6 |
| EslestirmeServiceTestleri | | 5 | | 5 |
| TalepServiceTestleri | | 13 | | 13 |
| KimlikServiceTestleri | | 29 | | 29 |
| CrudTestleri | | 7 | | 7 |
| KisitTestleri | | 11 | | 11 |
| EntegrasyonTestleri | | 8 | | 8 |
| StokModuluTestleri | | 30 | | 30 |
| DisBildirimGondericiTestleri | | 8 | | 8 |
| AnahtarVeTercihTestleri | | 3 | | 3 |
| ParolaSifirlamaTestleri | | 16 | | 16 |
| KurumOnayTestleri | | 19 | | 19 |
| EpostaDogrulamaTestleri | | 14 | | 14 |
| BagisHatirlatmaTestleri | 1 | 12 | | 13 |
| HesapSilmeTestleri | | 7 | | 7 |
| YetkilendirmeTestleri | | | 86 | 86 |
| **Toplam** | **147** | **228** | **86** | **461** |

## 2. Kritik akışlar → testler

| Akış | Nerede test ediliyor |
|---|---|
| Kayıt, giriş, kilitleme (5 hatalı deneme / 15 dk), parola hash | KimlikServiceTestleri, ParolaHasherTestleri, YetkilendirmeTestleri |
| Parolamı unuttum (kod hash'i, süre, 5 deneme, tek kullanım, istek sınırı) | ParolaSifirlamaTestleri, YetkilendirmeTestleri |
| Parolamı değiştir (mevcut parola, kilit, diğer oturumların düşmesi) | KimlikServiceTestleri, YetkilendirmeTestleri |
| Kurum onayı (onaysız kurumun engellenmesi, yönetici, migration) | KurumOnayTestleri, YetkilendirmeTestleri |
| E-posta doğrulama (kod amaçları, sınırlar, doğrulanmamış bağışçının aday olmaması) | EpostaDogrulamaTestleri, YetkilendirmeTestleri |
| Rol ve sahiplik (başka hastanenin talebi, bağışçı sayfaları, CSRF) | YetkilendirmeTestleri |
| Bağış uygunluğu (yaş, kilo, 90/120 gün) | BagisUygunlukKuraliTestleri, HataRegresyonTestleri |
| Talep → eşleştirme → bildirim → kabul → bağış → stok → hareket geçmişi → istatistik | `Talep_bildirim_kabul_akisi_uctan_uca` (tek test, 7 adım, 4 modül) |
| Stok giriş/çıkış, eksiye düşmeme, kritik eşik uyarısı | StokModuluTestleri, YetkilendirmeTestleri |
| Yapay zekâ çıktısının doğrulanması, hatalı çıktıda geri dönüş | YapayZekaTestleri |
| Harici API hataları (zaman aşımı, 5xx, 429, bozuk JSON) | OsrmMesafeTestleri, BildirimKanaliTestleri, DisBildirimGondericiTestleri |
| Eşzamanlı istekler (yarış durumu) | `H13_04_Ayni_anda_*`, `Depo_katmaninda_da_stok_eksiye_dusmez_*` |

## 3. Sınır ve hata senaryoları (örnekler)

Yalnızca mutlu yol değil; her kuralın iki yanı test edilir:

| Kural | Sınırın altı | Sınır | Üstü |
|---|---|---|---|
| Erkek bağış aralığı 90 gün | 89 → uygun değil | 90 → uygun | |
| Kadın bağış aralığı 120 gün | 119 → uygun değil | 120 → uygun | |
| Yaş 18–65 | 17 | 18 / 65 | 66 |
| Kilo ≥ 50 | 49 | 50 | |
| Talep ünitesi 1–10 | 0 | 1 / 10 | 11 |
| Stok çıkış miktarı 1–50 | 0, −2 | | 51 |
| Kritik eşik (stok ≤ eşik) | | 4 → kritik | 5 → düşük |
| Gün sınırı (Türkiye) | 20:59 UTC → 26'sı | 21:00 UTC → 27'si | |
| Artık yıl | 28.02.2026 → 17 yaş | 01.03.2026 → 18 yaş | |

Hata senaryoları: boş/bozuk JSON, CSRF belirteci yok, başka hastanenin kaydı, olmayan kayıt (404), stoktan fazla çıkış,
CHECK kısıtını bozan kayıt, ikinci açık uyarı, ikinci açık talep, eşzamanlı istek, ağ hatası, zaman aşımı, hız sınırı.

## 4. Kapsam (coverage)

```
dotnet test --settings tests/kapsam.runsettings --collect:"XPlat Code Coverage"
python tests/araclar/kapsam_ozet.py <coverage.cobertura.xml> --dosya
```

Son ölçüm: 06.12.2026, v1.8.0, 456 test.

| Proje | Satır | Dal |
|---|---:|---:|
| KanBagis.Business | %93,1 (1880/2020) | %82,7 (695/840) |
| KanBagis.DataAccess | %98,8 (754/763) | %90,0 (72/80) |
| KanBagis.Entities | %96,5 (139/144) | %100 (6/6) |
| KanBagis.Web | %80,8 (724/896) | %56,6 (250/442) |
| **Toplam** | **%91,5** (3497/3823) | **%74,8** (1023/1368) |

Gelişim: Hafta 12 satır %91,7 / dal %73,5 → Hafta 13 (v0.6.1) %92,4 / %75,5 → v1.8.0 %91,5 / %74,8.
Kod 2996 satırdan 3823 satıra çıktı; yeni kodun çoğu testle kapsandı (ör. `EpostaDogrulamaService`, `TekKullanimlikKod`,
`ParolaSifirlamaService` %100, `KurumOnayService` %98,8). Toplamdaki küçük düşüşün nedeni aşağıdaki iki yeni dosya.

**En düşük dosyalar ve neden:**

| Dosya | Satır | Açıklama |
|---|---:|---|
| `Web/YoneticiKomutu.cs` | %0 | Komut satırında parolayı gizli soran etkileşimli kod (`Console.ReadKey`); otomatik testte klavye yok. Asıl iş (`YoneticiEkleAsync`) servis testlerinde; "girdi yönlendirilirse parola sormadan çık" koruması elle denendi. |
| `Bagiscilar/BagisHatirlatmaService.cs` | %78 | Hatırlatma kuralları %100 test edildi; kapsanmayan kısım saatte bir çalışan arka plan döngüsü (zamanlayıcı). |
| `Tahmin/LlmIstemcisi.cs` | %16 | Gerçek Claude API çağrısı; anahtar ve ücret gerektirir. Davranışı sahte istemciyle test ediliyor (A-02). |
| `Web/Gorunum.cs` | %54 | Enum → Türkçe metin/renk eşlemeleri; her dalı tek tek test etmek değer katmıyor. |
| `Web/Controllers/*` | %64–77 | Kalan dallar çoğunlukla `Forbid()` (oturumda hastane kimliği yoksa), çerez bozulmadıkça oluşmuyor. |
| `Migrations/*` | hariç | Otomatik üretilmiş kod; her test zaten tüm migration'ları uygulayarak başlıyor. |

## 5. Neden %100 kapsam hedeflenmedi?

- **Kapsam, doğruluğu değil çalıştırılmayı ölçer.** Bir satır testte çalışıp hiçbir şeyi kontrol etmeyebilir.
  Bu haftaki H13-01…04 hatalarının **hepsi zaten "kapsanan" satırlardaydı**; onları kapsam değil, sınır değeri düşünmek buldu.
  H13-06 ise birim testleri yeşilken yalnızca tarayıcıda görüldü: kapsam yüksek olsa da katmanlar arası test gerekir.
- **Son %10'un maliyeti yüksek, faydası düşük:** basit eşlemeler (enum → metin), çerçevenin ürettiği kod, dış servis çağrıları.
- Bu yüzden hedef "kritik akışların ve iş kurallarının her iki yanının test edilmesi"; kapsam yalnızca **test edilmemiş yeri bulmak** için kullanıldı.

## 6. Regresyon

Her hafta tüm takım çalıştırılır; önceki haftaların testleri değiştirilmeden geçmelidir. Hafta 13'te bulunan her hata için
önce onu yeniden üreten (kırmızı) bir test yazıldı, sonra düzeltildi (yeşil): `HataRegresyonTestleri.cs`, kayıtlar `Hata-Kayitlari.md`.

| Hafta | Test sayısı |
|---|---:|
| 8 (v0.1.0) | 154 |
| 9 (v0.2.0) | 190 |
| 10 (v0.3.0) | 228 |
| 11 (v0.4.0) | 262 |
| 12 (v0.5.0) | 295 |
| 13 (v0.6.0 → v0.6.1) | 316 → 317 |
| 14–15 (v0.7.x → v1.0.0) | 337 |
| Final sonrası (v1.1.0 → v1.2.0) | 358 |
| v1.3.0 | 372 |
| v1.4.0 | 404 |
| v1.5.0 | 428 |
| v1.5.1 | 432 |
| v1.6.0 | 446 |
| v1.7.0 | 456 |
| v1.9.0 | **461** |
