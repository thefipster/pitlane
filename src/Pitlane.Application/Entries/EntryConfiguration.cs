using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pitlane.Application.Cars;

namespace Pitlane.Application.Entries;

internal sealed class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("Entries");
        builder.HasOne(e => e.Car).WithMany().HasForeignKey(e => e.CarId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.CarId, e.Date });
        builder.HasOne<Entry>().WithMany().HasForeignKey(e => e.FollowsEntryId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(EntryInput.TitleMaxLength);
    }
}
