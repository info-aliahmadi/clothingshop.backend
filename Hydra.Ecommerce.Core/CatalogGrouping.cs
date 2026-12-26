using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Ecommerce.Core;

// Shared by curated collections and shopping recommendations.
public sealed record CatalogGrouping(AttributeType Attribute)
{
    public string Key => Attribute.ToString().ToLowerInvariant();

    public static CatalogGrouping Parse(string? name)
    {
        if (name is null) return new(AttributeType.Style);
        if (!Enum.GetNames<AttributeType>().Contains(name, StringComparer.OrdinalIgnoreCase)
            || !Enum.TryParse<AttributeType>(name, true, out var type)
            || type == AttributeType.AgeRange)
            throw new InvalidOperationException("Catalog:GroupingAttribute must name a product attribute other than AgeRange.");

        return new(type);
    }
}
