using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KanBagis.DataAccess.Configurations;

public class DogrulamaKoduConfiguration : IEntityTypeConfiguration<DogrulamaKodu>
{
    public void Configure(EntityTypeBuilder<DogrulamaKodu> builder)
    {
        builder.ToTable("DogrulamaKodlari", t =>
        {
            t.HasCheckConstraint("CK_DogrulamaKodu_Deneme", "DenemeSayisi >= 0");
            t.HasCheckConstraint("CK_DogrulamaKodu_Sure", "SonKullanmaTarihi > OlusturmaTarihi");
        });

        builder.HasKey(k => k.Id);
        builder.Property(k => k.KodHash).IsRequired().HasMaxLength(200);

        // Bir kullanıcının her amaç için aynı anda yalnızca BİR açık kodu olur (yeni kod isteyince eskisi kapatılır).
        builder.HasIndex(k => new { k.KullaniciId, k.Amac }).IsUnique().HasFilter("KapanisTarihi IS NULL");

        // Hesap silinirse kodları da silinir (kodun hesaptan bağımsız anlamı yok).
        builder.HasOne(k => k.Kullanici).WithMany().HasForeignKey(k => k.KullaniciId).OnDelete(DeleteBehavior.Cascade);
    }
}
