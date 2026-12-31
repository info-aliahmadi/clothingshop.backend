using Hydra.Ecommerce.Core.Domain;
using Hydra.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Web.Installation;

internal static class VariantSeeder
{
    internal static async Task Apply(ApplicationDbContext db, VariantPlan plan)
    {
        if (plan.Types.Length > 50 || plan.Types.Select(x => x.Key).Distinct().Count() != plan.Types.Length)
            throw new InvalidOperationException();
        var types = await db.Set<ProductAttributeType>().ToDictionaryAsync(t => t.Key);
        // Keep reserved type IDs for integrations. Only selected types participate in this shop.
        foreach (var existing in types.Values) existing.IsEnabled = false;
        foreach (var option in plan.Types)
        {
            if (!Enum.IsDefined((AttributeDisplayType)option.DisplayType) || option.Values.Length > 100)
                throw new InvalidOperationException();
            if (!types.TryGetValue(option.Key, out var type))
            {
                type = new ProductAttributeType { Key = option.Key };
                db.Add(type);
                types.Add(option.Key, type);
            }
            type.DisplayName = option.DisplayName;
            type.DisplayOrder = option.DisplayOrder;
            type.DisplayType = (AttributeDisplayType)option.DisplayType;
            type.IsVariant = option.IsVariant;
            type.IsEnabled = option.IsEnabled;
            type.Filterable = option.Filterable;
        }
        await db.SaveChangesAsync();

        // Only replace migration template values in a newly claimed, unused catalog.
        if (await db.Set<ProductVariantAttribute>().AnyAsync() || await db.Set<ProductProductAttribute>().AnyAsync())
            throw new InvalidOperationException();
        var defaults = await db.Set<ProductAttribute>().ToListAsync();
        if (defaults.Any(value => value.Id is < 1 or > 37)) throw new InvalidOperationException();
        db.RemoveRange(defaults);
        await db.SaveChangesAsync();
        var keys = new HashSet<string>();
        foreach (var option in plan.Types)
        {
            var type = types[option.Key];
            for (var index = 0; index < option.Values.Length; index++)
            {
                var value = option.Values[index];
                var color = option.Colors?.GetValueOrDefault(value);
                var key = color ?? $"{type.Key}-{index + 1}";
                if (!keys.Add(key))
                {
                    key = $"{type.Key}-{index + 1}";
                    if (!keys.Add(key)) throw new InvalidOperationException();
                }
                db.Add(new ProductAttribute { AttributeType = type.Id, DisplayName = value,
                    DisplayOrder = index, Key = key, Description = color });
            }
        }
        await db.SaveChangesAsync();
    }
}
