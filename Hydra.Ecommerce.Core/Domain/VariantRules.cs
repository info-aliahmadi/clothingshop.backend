using Hydra.Kernel.Interface;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Ecommerce.Core.Domain;

public static class VariantRules
{
    // Resolve the authoritative type of each value instead of trusting posted type IDs.
    public static async Task<bool> ValidAsync(IQueryRepository query, IEnumerable<IEnumerable<int>> variants)
    {
        var groups = variants.Select(values => values.ToArray()).ToArray();
        var ids = groups.SelectMany(group => group).Distinct().ToArray();
        if (ids.Length == 0) return true;
        var allowed = await (from value in query.Table<ProductAttribute>()
                             join type in query.Table<ProductAttributeType>() on value.AttributeType equals type.Id
                             where ids.Contains(value.Id) && type.IsEnabled && type.IsVariant
                             select new { value.Id, typeId = type.Id }).ToDictionaryAsync(a => a.Id, a => a.typeId);
        return allowed.Count == ids.Length &&
            groups.All(group => group.Select(id => allowed[id]).Distinct().Count() == group.Length);
    }
}
