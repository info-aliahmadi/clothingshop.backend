using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration;

public sealed class ProductAttributeTypeConfiguration : IEntityTypeConfiguration<ProductAttributeType>
{
    public void Configure(EntityTypeBuilder<ProductAttributeType> entity)
    {
        entity.ToTable("ProductAttributeType", "Sale");
        // Color has ID zero. Only -1 means an unsaved type, including across repository contexts.
        entity.Property(t => t.Id).HasSentinel(-1).UseIdentityByDefaultColumn()
            .HasIdentityOptions(startValue: ProductAttributeType.IdentityStart);
        entity.Property(t => t.Key).HasMaxLength(64).IsRequired();
        entity.Property(t => t.DisplayName).HasMaxLength(100).IsRequired();
        entity.HasIndex(t => t.Key).IsUnique();
        entity.HasMany<ProductAttribute>().WithOne()
            .HasForeignKey(a => a.AttributeType).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(Enum.GetValues<AttributeType>().Where(type => type != AttributeType.Color).Select(type => new ProductAttributeType
        {
            Id = (int)type,
            IsVariant = type == AttributeType.Size,
            Filterable = type is AttributeType.Size or AttributeType.Gender or AttributeType.AgeRange or AttributeType.Occasion,
            Key = type.ToString().ToLowerInvariant(),
            DisplayName = type.ToString(),
            DisplayOrder = (int)type
        }));
    }
}
