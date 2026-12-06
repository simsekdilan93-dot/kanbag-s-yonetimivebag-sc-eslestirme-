using KanBagis.Entities;

namespace KanBagis.Business.Kimlik;

public record BagisciKayitIstegi(
    string Eposta,
    string Parola,
    string TcKimlikNo,
    string Ad,
    string Soyad,
    string Telefon,
    DateOnly DogumTarihi,
    Cinsiyet Cinsiyet,
    int Kilo,
    string Il,
    int KanGrubuId);

public record KurumKayitIstegi(
    string Eposta,
    string Parola,
    string HastaneAdi,
    string Il,
    string Telefon);

public record KayitSonucu(bool Basarili, string? Hata, Kullanici? Kullanici)
{
    public static KayitSonucu Tamam(Kullanici kullanici) => new(true, null, kullanici);
    public static KayitSonucu Hatali(string hata) => new(false, hata, null);
}

public enum GirisDurumu { Basarili, HataliBilgi, HesapKilitli }

public record GirisSonucu(GirisDurumu Durum, Kullanici? Kullanici = null, DateTime? KilitBitisTarihi = null);

public enum HesapSilmeDurumu { Silindi, ParolaHatali, HesapKilitli, Desteklenmiyor }

public record HesapSilmeSonucu(HesapSilmeDurumu Durum, string? Mesaj = null);

public enum ParolaDegistirmeDurumu { Basarili, MevcutParolaHatali, HesapKilitli, ParolaGecersiz }

public record ParolaDegistirmeSonucu(ParolaDegistirmeDurumu Durum, string? Mesaj = null, Kullanici? Kullanici = null);
