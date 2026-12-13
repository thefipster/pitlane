using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Pitlane.Application.Cars;

internal sealed class CarConfiguration : IEntityTypeConfiguration<Car>
{
    public void Configure(EntityTypeBuilder<Car> builder)
    {
        builder.ToTable("Cars");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(CarInput.NameMaxLength);
        builder.Property(c => c.Make).HasMaxLength(CarInput.TextMaxLength);
        builder.Property(c => c.Model).HasMaxLength(CarInput.TextMaxLength);
        builder.Property(c => c.LicensePlate).HasMaxLength(CarInput.TextMaxLength);
        builder.Property(c => c.Vin).HasMaxLength(CarInput.TextMaxLength);
        builder.Property(c => c.FuelType).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.IsArchived).HasDefaultValue(false);
    }
}
