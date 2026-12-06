using KanBagis.Business.Yonetim;

namespace KanBagis.Web;

/// <summary>Komut satırından yönetici hesabı açar. Parola gizli girilir (yıldızla gösterilir) ve iki kez sorulur.</summary>
public static class YoneticiKomutu
{
    public const string Ad = "yonetici-ekle";

    public static async Task<int> CalistirAsync(IServiceProvider servisler)
    {
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("Bu komut etkileşimli bir terminalde çalıştırılmalı (parola gizli sorulur).");
            return 2;
        }

        Console.WriteLine("Yönetici hesabı oluşturma");
        Console.Write("E-posta: ");
        var eposta = Console.ReadLine() ?? "";
        var parola = GizliOku("Parola (en az 8 karakter, harf ve rakam): ");
        if (parola != GizliOku("Parola (tekrar): "))
        {
            Console.Error.WriteLine("Parolalar eşleşmiyor; hesap açılmadı.");
            return 1;
        }

        using var kapsam = servisler.CreateScope();
        var sonuc = await kapsam.ServiceProvider.GetRequiredService<IKurumOnayService>().YoneticiEkleAsync(eposta, parola);
        if (!sonuc.Basarili)
        {
            Console.Error.WriteLine($"Hesap açılmadı: {sonuc.Hata}");
            return 1;
        }
        Console.WriteLine($"Yönetici hesabı açıldı: {sonuc.Kullanici!.Eposta}. Siteyi normal şekilde başlatıp bu hesapla giriş yapın.");
        return 0;
    }

    private static string GizliOku(string istem)
    {
        Console.Write(istem);
        var metin = new System.Text.StringBuilder();
        while (true)
        {
            var tus = Console.ReadKey(intercept: true);
            if (tus.Key == ConsoleKey.Enter) break;
            if (tus.Key == ConsoleKey.Backspace)
            {
                if (metin.Length > 0) { metin.Length--; Console.Write("\b \b"); }
                continue;
            }
            if (!char.IsControl(tus.KeyChar)) { metin.Append(tus.KeyChar); Console.Write('*'); }
        }
        Console.WriteLine();
        return metin.ToString();
    }
}
