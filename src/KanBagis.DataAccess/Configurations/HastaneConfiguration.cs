using KanBagis.DataAccess.Seed;
using KanBagis.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KanBagis.DataAccess.Configurations;

public class HastaneConfiguration : IEntityTypeConfiguration<Hastane>
{
    public void Configure(EntityTypeBuilder<Hastane> builder)
    {
        builder.ToTable("Hastaneler", t =>
        {
            // Reddedilen kuruma nedeni gösterilir; beklemedeki kurumun onay tarihi olmaz.
            t.HasCheckConstraint("CK_Hastane_RedNedeni", "OnayDurumu <> 'Reddedildi' OR (RedNedeni IS NOT NULL AND length(trim(RedNedeni)) > 0)");
            t.HasCheckConstraint("CK_Hastane_OnayTarihi", "(OnayDurumu = 'Beklemede') = (OnayTarihi IS NULL)");
        });
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Ad).IsRequired().HasMaxLength(100);
        builder.Property(h => h.Sehir).IsRequired().HasMaxLength(30);
        builder.Property(h => h.Telefon).IsRequired().HasMaxLength(15);
        builder.Property(h => h.RedNedeni).HasMaxLength(300);

        builder.HasIndex(h => new { h.Ad, h.Sehir }).IsUnique();
        builder.HasIndex(h => h.OnayDurumu);   // yönetici sayfası: bekleyen kurumlar

        builder.HasData(OrnekVeri.Hastaneler);
    }
}
