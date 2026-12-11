using KanBagis.Business;
using KanBagis.Business.Istatistik;
using KanBagis.Business.Stok;
using KanBagis.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KanBagis.Web.Raporlar;

/// <summary>
/// İstatistik panosunun PDF raporu (v1.9.0): ekrandaki panonun yazdırılabilir hâli. Aynı süzgeç ve aynı sayılar
/// (<see cref="Pano"/>) kullanılır; PDF kendi hesabını yapmaz. Yalnızca toplu sayılar vardır (KVKK: bağışçı adı yok).
/// Grafikler basit yatay çubuklarla çizilir; eksen 0'dan başlar, oranlar pay/payda ile yazılır (panodaki ilkeler).
/// QuestPDF "Community" lisansıyla kullanılır (eğitim ve küçük projeler için ücretsiz).
/// </summary>
public static class IstatistikPdf
{
    private const string Kirmizi = "#b3141f", KoyuKirmizi = "#8a0f18", AcikKirmizi = "#fdecee";
    private const string TalepRengi = "#b91c1c", BagisRengi = "#2563eb", Cizgi = "#d9d9e0", Ikincil = "#5a5f69";

    static IstatistikPdf() => QuestPDF.Settings.License = LicenseType.Community;

    public static byte[] Olustur(Pano p, DateTime olusturmaUtc)
    {
        var donem = $"{p.Baslangic:dd.MM.yyyy} – {p.Bitis.AddDays(-1):dd.MM.yyyy}";
        var olusturma = TurkiyeZamani.Yerel(olusturmaUtc);

        return Document.Create(belge => belge.Page(sayfa =>
        {
            sayfa.Size(PageSizes.A4);
            sayfa.Margin(16, Unit.Millimetre);
            sayfa.DefaultTextStyle(t => t.FontFamily(Fonts.Arial).FontSize(9.5f).FontColor("#1d1f24"));

            sayfa.Header().PaddingBottom(8).Column(c =>
            {
                c.Item().Row(r =>
                {
                    r.RelativeItem().Text("İstatistik Panosu").FontSize(18).Bold().FontColor(KoyuKirmizi);
                    r.AutoItem().AlignBottom().Text("Kan Bağışı Yönetim Sistemi").FontSize(9).FontColor(Ikincil);
                });
                c.Item().Text($"{p.Kapsam} · {donem} (son {p.Filtre.Gun} gün)" + (p.Filtre.SentetikDahil ? " · sentetik geçmiş dahil" : ""))
                    .FontColor(Ikincil);
                c.Item().PaddingTop(4).LineHorizontal(1.5f).LineColor(Kirmizi);
            });

            sayfa.Content().Column(c =>
            {
                c.Spacing(10);
                c.Item().Background(AcikKirmizi).Padding(8).Text(t => { t.Span("Özet: ").Bold(); t.Span(p.OzetMetni); });

                c.Item().Row(r =>
                {
                    r.Spacing(8);
                    Kart(r.RelativeItem(), "Talep", p.Talep.TalepSayisi.ToString(),
                        $"{p.Talep.TalepEdilenUnite} ünite · açık {p.Talep.Acik} · acil {p.Talep.AcilOrani.Metin}");
                    Kart(r.RelativeItem(), "Karşılanma oranı", p.Talep.KarsilanmaOrani.Deger is { } k ? $"%{k * 100:0}" : "—",
                        $"{p.Talep.KarsilanmaOrani.Pay} / {p.Talep.KarsilanmaOrani.Payda} sonuçlanan talep" + AzVeri(p.Talep.KarsilanmaOrani));
                    Kart(r.RelativeItem(), "Karşılanma süresi (medyan)", Saat(p.Talep.MedyanKarsilanmaSaat),
                        $"ortalama {Saat(p.Talep.OrtalamaKarsilanmaSaat)}");
                    Kart(r.RelativeItem(), "Bağış", $"{p.Bagis.BagisUnite} ünite",
                        $"{p.Bagis.BagisSayisi} bağış · talebe bağlı {p.Bagis.TalebeBagli} · gönüllü {p.Bagis.Gonullu}");
                });

                c.Item().Element(e => Baslik(e, "Haftalık talep ve bağış (ünite)"));
                c.Item().Element(e => CiftCubuk(e, p.Haftalar.Select(h => (h.Baslangic.ToString("dd.MM"), h.TalepUnite, h.BagisUnite)).ToList()));
                c.Item().Text("Her satır haftanın ilk gününden başlayan 7 günü gösterir; kaydı olmayan haftalar 0 olarak yer alır.").FontSize(8).FontColor(Ikincil);

                c.Item().Element(e => Baslik(e, "Kan grubuna göre talep ve bağış (ünite)"));
                c.Item().Element(e => CiftCubuk(e, p.KanGruplari.Select(g => (g.KanGrubu, g.TalepUnite, g.BagisUnite)).ToList()));

                // Tablo (8 satır) iki sayfaya bölünmesin: sığmazsa başlığıyla birlikte sonraki sayfaya geçer.
                c.Item().ShowEntire().Column(kt => {
                kt.Item().Element(e => Baslik(e, "Kan grubu tablosu"));
                kt.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd => { cd.RelativeColumn(1.2f); cd.RelativeColumn(); cd.RelativeColumn(); cd.RelativeColumn(); cd.RelativeColumn(); cd.RelativeColumn(1.2f); });
                    t.Header(h =>
                    {
                        foreach (var (ad, sag) in new[] { ("Kan grubu", false), ("Talep edilen", true), ("Bağışlanan", true), ("Fark", true), ("Güncel stok", true), ("Stok durumu", false) })
                            Hucre(h.Cell(), ad, sag, baslik: true);
                    });
                    foreach (var g in p.KanGruplari)
                    {
                        var fark = g.BagisUnite - g.TalepUnite;
                        Hucre(t.Cell(), g.KanGrubu, false, kalin: true);
                        Hucre(t.Cell(), g.TalepUnite.ToString(), true);
                        Hucre(t.Cell(), g.BagisUnite.ToString(), true);
                        Hucre(t.Cell(), fark.ToString("+0;-0;0"), true, renk: fark < 0 ? TalepRengi : null);
                        Hucre(t.Cell(), g.Stok.ToString(), true);
                        Hucre(t.Cell(), StokService.DurumAdi(g.StokDurumu), false,
                            renk: g.StokDurumu == StokDurumu.Kritik ? TalepRengi : g.StokDurumu == StokDurumu.Dusuk ? "#b45309" : null);
                    }
                });
                kt.Item().PaddingTop(4).Text($"Açık stok uyarısı: {p.AcikStokUyarisi}").FontSize(8.5f);
                });

                c.Item().Element(e => Baslik(e, "Bildirim özeti"));
                c.Item().Text(t =>
                {
                    t.Span($"{p.Bildirim.Gonderilen} bildirim gönderildi · kabul {p.Bildirim.Kabul}, red {p.Bildirim.Red}, beklemede {p.Bildirim.Beklemede}. ");
                    t.Span("Yanıt oranı ").FontColor(Ikincil); t.Span(p.Bildirim.YanitOrani.Metin).Bold();
                    t.Span(" · kabul oranı ").FontColor(Ikincil); t.Span(p.Bildirim.KabulOrani.Metin).Bold();
                    t.Span(" · telefona gönderim başarısı ").FontColor(Ikincil); t.Span(p.Bildirim.TelefonBasariOrani.Metin).Bold();
                });

                if (p.VeriNotlari.Count > 0)
                    c.Item().Background("#f4f4f6").Padding(8).Column(n =>
                    {
                        n.Item().Text("Veri notları").Bold();
                        foreach (var not in p.VeriNotlari) n.Item().Text("• " + not).FontSize(8.5f);
                    });

                c.Item().Column(m =>
                {
                    m.Item().Text("Metrik tanımları").Bold().FontSize(8.5f);
                    foreach (var tanim in new[]
                    {
                        "Karşılanma oranı = karşılanan / (karşılanan + iptal); açık talepler dahil değildir.",
                        "Karşılanma süresi = kapanış − oluşturma (yalnızca karşılanan talepler); medyan uç değerlerden etkilenmez.",
                        "Yanıt oranı = (kabul + red) / gönderilen bildirim. Kabul oranı = kabul / (kabul + red).",
                        "Telefon başarı oranı = gönderildi / (gönderildi + başarısız).",
                        "Bağışlanan kan bağışçının kan grubuna sayılır. Payda 5'ten küçükse \"az veri\", 0 ise \"veri yok\" yazılır.",
                    })
                        m.Item().Text("• " + tanim).FontSize(8).FontColor(Ikincil);
                });
            });

            sayfa.Footer().Row(r =>
            {
                r.RelativeItem().Text($"Oluşturma: {olusturma:dd.MM.yyyy HH:mm} · yalnızca toplu sayılar (KVKK)").FontSize(7.5f).FontColor(Ikincil);
                r.AutoItem().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Ikincil));
                    t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                });
            });
        })).GeneratePdf();
    }

    private static string Saat(double? s) => s is null ? "veri yok" : s < 48 ? $"{s:0.#} sa" : $"{s / 24:0.#} gün";

    private static string AzVeri(Oran o) => o.AzVeri && o.Payda > 0 ? " (az veri)" : "";

    private static void Kart(IContainer e, string baslik, string deger, string alt) =>
        e.Border(1).BorderColor(Cizgi).Padding(7).Column(c =>
        {
            c.Item().Text(baslik).FontSize(8).FontColor(Ikincil);
            c.Item().Text(deger).FontSize(15).Bold();
            c.Item().Text(alt).FontSize(7.5f);
        });

    private static void Baslik(IContainer e, string metin) =>
        e.PaddingTop(4).Text(metin).FontSize(12).Bold().FontColor(KoyuKirmizi);

    private static void Hucre(IContainer e, string metin, bool sag, bool baslik = false, bool kalin = false, string? renk = null)
    {
        var k = e.BorderBottom(0.5f).BorderColor(Cizgi).Background(baslik ? AcikKirmizi : Colors.White).PaddingVertical(3).PaddingHorizontal(5);
        var hizali = sag ? k.AlignRight() : k.AlignLeft();
        var t = hizali.Text(metin).FontSize(baslik ? 8.5f : 9);
        if (baslik || kalin) t.Bold();
        if (renk is not null) t.FontColor(renk);
    }

    /// <summary>
    /// Her etiket için iki yatay çubuk (talep, bağış). Ölçek tüm çubuklarda ortak ve 0'dan başlar, böylece
    /// satırlar birbiriyle karşılaştırılabilir; değer çubuğun yanında yazılıdır.
    /// </summary>
    private static void CiftCubuk(IContainer e, IReadOnlyList<(string Etiket, int Talep, int Bagis)> satirlar)
    {
        var enBuyuk = Math.Max(1, satirlar.Count == 0 ? 0 : satirlar.Max(s => Math.Max(s.Talep, s.Bagis)));
        e.Column(c =>
        {
            c.Spacing(2);
            c.Item().Row(r =>
            {
                r.Spacing(10);
                r.AutoItem().Text(t => { t.Span("■ ").FontColor(TalepRengi); t.Span("Talep edilen").FontSize(8); });
                r.AutoItem().Text(t => { t.Span("■ ").FontColor(BagisRengi); t.Span("Bağışlanan").FontSize(8); });
            });
            if (satirlar.Count == 0)
            {
                c.Item().Text("Bu dönemde kayıt yok.").FontColor(Ikincil);
                return;
            }
            foreach (var (etiket, talep, bagis) in satirlar)
                c.Item().Row(r =>
                {
                    r.ConstantItem(52).AlignMiddle().Text(etiket).FontSize(8);
                    r.RelativeItem().Column(cc =>
                    {
                        cc.Item().Element(x => Cubuk(x, talep, enBuyuk, TalepRengi));
                        cc.Item().Element(x => Cubuk(x, bagis, enBuyuk, BagisRengi));
                    });
                });
        });
    }

    /// <summary>Çubuk alanı ve değer ayrı sütunlarda: en uzun çubukta da değerin yeri sabit kalır.</summary>
    private static void Cubuk(IContainer e, int deger, int enBuyuk, string renk) =>
        e.Row(r =>
        {
            var oran = (float)deger / enBuyuk;
            r.RelativeItem().AlignMiddle().Height(7).Row(alan =>
            {
                if (deger > 0) alan.RelativeItem(oran).Background(renk);
                if (oran < 1) alan.RelativeItem(1 - oran);
            });
            r.ConstantItem(26).PaddingLeft(3).AlignMiddle().Text(deger.ToString()).FontSize(7);
        });
}
