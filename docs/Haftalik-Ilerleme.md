# Haftalık İlerleme

Bilgisayar Uygulamaları I — proje tabanlı ders paketi, P08 (Kan Bağışı Yönetimi ve Bağışçı Eşleştirme Sistemi).
Her haftanın kodu git geçmişinde, sürümler etiket (tag) olarak durur: [Sürüm notları](../CHANGELOG.md).

- [x] **Hafta 3:** Kurulum, katmanlı proje iskeleti, ER diyagramı, GitHub deposu
- [x] **Hafta 4:** Veritabanı şeması (migration), ilişkiler/kısıtlar/indeksler, sentetik örnek veri, CRUD veri erişim katmanı, testler
- [x] **Hafta 5:** Kayıt/giriş, PBKDF2 parola hash'i + tuz, hesap kilitleme, çerez oturumu, rol tabanlı erişim (Bağışçı/Kurum), güvenlik notu
- [x] **Hafta 6:** Bağışçı kaydı ve kan grubu yönetimi: ABO/Rh modeli ve uyumluluk, bağış uygunluk kuralı, TC algoritması, 81 il listesi, profil düzenleme (sahiplik kontrolü), kan grubu kilidi
- [x] **Hafta 7:** Talep ve grup/konum eşleştirme: talep açma, uyumlu + uygun bağışçıları mesafeye göre sıralama (Haversine), aciliyete göre yarıçap ve bildirim kotası, Kabul/Red yanıtı, kurumun kabul edenleri görmesi
- [x] **Hafta 8 (VİZE):** Uçtan uca entegrasyon (bağış kaydı → stok → talep kapanışı), bilinen hataların giderilmesi, entegrasyon testleri, `v0.1.0`, demo senaryosu
- [x] **Hafta 9:** Harici API entegrasyonu: OSRM ile yol mesafesi ve yol tarifi, ntfy ile anlık bildirim, Twilio ile SMS, arka planda gönderim kuyruğu, zaman aşımı / yeniden deneme / hız sınırı, anahtarların ortam değişkeninde saklanması (`v0.2.0`, [Harici-API.md](Harici-API.md))
- [x] **Hafta 10:** Yapay zekâ bileşeni: istatistiksel tahmin + Claude ile talep/stok tahmini, istem tasarımı, çıktı doğrulama, AI kullanım günlüğü, şeffaflık notu (`v0.3.0`, [Yapay-Zeka-Bileseni.md](Yapay-Zeka-Bileseni.md))
- [x] **Hafta 11:** Stok Takip ve Uyarı Modülü: kritik/düşük eşik, giriş/çıkış kaydı (atomik, silinemez), kritik eşik uyarısı, bağış kaydıyla entegrasyon (`v0.4.0`, [moduller/Stok-Takip-ve-Uyari-Modulu.md](moduller/Stok-Takip-ve-Uyari-Modulu.md))
- [x] **Hafta 12:** İstatistik Panosu ve Bildirimler: toplulaştırma sorguları, SVG grafikler, bildirim özeti, CSV dışa aktarma (`v0.5.0`, [moduller/Istatistik-Panosu.md](moduller/Istatistik-Panosu.md))
- [x] **Hafta 13:** Test ve hata ayıklama: sınır ve eşzamanlılık testleri, 6 hatanın ayıklanıp düzeltilmesi, test piramidi ve kapsam raporu (`v0.6.0`, `v0.6.1`, [test/Test-Raporu.md](test/Test-Raporu.md), [test/Hata-Kayitlari.md](test/Hata-Kayitlari.md))
- [x] **Hafta 14:** Dokümantasyon, arayüz iyileştirme ve dağıtım hazırlığı: README ve kurulum yönergesi (temiz ortamda doğrulandı), teknik dokümantasyon (mimari, modüller, uç noktalar), erişilebilirlik denetimi ve düzeltmeleri, sağlık kontrolü, ortam değişkenleri, yayın betikleri (`v0.7.0`–`v0.7.3`, [Dagitim.md](Dagitim.md), [Erisilebilirlik.md](Erisilebilirlik.md))
- [x] **Hafta 15:** Final entegrasyon ve savunma hazırlığı: 16 adımlı uçtan uca senaryo doğrulaması (provada bulunan H15-01 düzeltildi), final sürüm, final teknik özet, sunum ve demo (`v1.0.0`, [Final-Savunma.md](Final-Savunma.md))
- [x] **Final sonrası (v1.1.0):** Parolamı unuttum: e-postaya gelen tek kullanımlık 6 haneli kodla parola yenileme (hash'li saklama, 15 dk geçerlilik, 5 deneme, istek sınırı), SMTP / Gmail desteği ([Guvenlik-Notu.md](Guvenlik-Notu.md) §9)
- [x] **Final sonrası (v1.2.0):** Arayüz yenileme: renk teması, yapışkan menü, ana sayfa tanıtım bölümü, giriş/kayıt kartları; erişilebilirlik denetimi yeniden 0 ihlal ([Erisilebilirlik.md](Erisilebilirlik.md))
- [x] **Final sonrası (v1.3.0):** Parolamı değiştir: giriş yapmış kullanıcı mevcut parolasıyla parolasını değiştirir; parola değişince diğer cihazlardaki oturumlar kapanır ([Guvenlik-Notu.md](Guvenlik-Notu.md) §10)
- [x] **Final sonrası (v1.4.0):** Kurum onayı ve yönetici rolü: yeni kurumlar yönetici onayına kadar talep açamaz; yönetici hesabı sunucuda komutla açılır ([Guvenlik-Notu.md](Guvenlik-Notu.md) §11)
- [x] **Final sonrası (v1.5.0):** Kayıtta e-posta doğrulama: kod girilmeden hesap kullanılamaz, doğrulanmamış bağışçıya çağrı gitmez; kod tablosu ortaklaştırıldı ([Guvenlik-Notu.md](Guvenlik-Notu.md) §12)
- [x] **Final sonrası (v1.5.1):** A-01 düzeltmesi: istatistik ve tahmin gün/hafta sınırları Türkiye saatine göre ([test/Hata-Kayitlari.md](test/Hata-Kayitlari.md))
- [x] **Final sonrası (v1.6.0):** Yeniden bağış hatırlatması: bekleme süresi dolan bağışçıya bir kez e-posta / anlık bildirim ([Guvenlik-Notu.md](Guvenlik-Notu.md) §13)
- [x] **Final sonrası (v1.7.0):** Hesabımı sil (KVKK): kişisel veriler silinir/anonimleşir, bağış kayıtları kişiye bağlanamadan kalır ([Guvenlik-Notu.md](Guvenlik-Notu.md) §14)
- [x] **Final sonrası (v1.8.0):** Parola alanlarında göster/gizle düğmesi ([Erisilebilirlik.md](Erisilebilirlik.md))
- [x] **Final sonrası (v1.9.0):** İstatistik panosunu PDF olarak indirme ([moduller/Istatistik-Panosu.md](moduller/Istatistik-Panosu.md))
