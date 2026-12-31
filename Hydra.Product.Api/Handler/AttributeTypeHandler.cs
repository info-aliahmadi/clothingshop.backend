using Hydra.Ecommerce.Core.Domain;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.RegularExpressions;

namespace Hydra.Product.Api.Handler;

public static class AttributeTypeHandler
{
    public sealed record Input(int? Id, string Key, string DisplayName, bool Filterable, int DisplayOrder,
        bool? IsEnabled = null, bool? IsVariant = null, AttributeDisplayType? DisplayType = null);

    public static async Task<IResult> List(IQueryRepository query)
    {
        var items = await query.Table<ProductAttributeType>()
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Id).ToListAsync();
        return Results.Ok(new Result<List<ProductAttributeType>> { Data = items });
    }

    private static IResult Error(ResultStatusEnum status, string message) =>
        Results.Ok(new Result<ProductAttributeType> { Status = status, Message = message });

    public static async Task<IResult> Save(Input input, IQueryRepository query, ICommandRepository command)
    {
        var key = input.Key?.Trim().ToLowerInvariant() ?? "";
        var name = input.DisplayName?.Trim() ?? "";
        if (!Regex.IsMatch(key, @"^[a-z][a-z0-9_-]{0,63}$") || name.Length is < 1 or > 100 || input.DisplayOrder < 0)
            return Error(ResultStatusEnum.InvalidValidation, "Invalid type name, key or order.");

        var item = new ProductAttributeType { Key = key };
        if (input.Id.HasValue)
        {
            var existing = await query.Table<ProductAttributeType>().SingleOrDefaultAsync(t => t.Id == input.Id);
            if (existing == null || existing.Key != key)
                return Error(ResultStatusEnum.InvalidValidation, "The type key cannot be changed.");
            item = existing;
        }
        var enabled = input.IsEnabled ?? item.IsEnabled;
        var variant = input.IsVariant ?? item.IsVariant;
        var display = input.DisplayType ?? item.DisplayType;
        if (!Enum.IsDefined(display))
            return Error(ResultStatusEnum.InvalidValidation, "Invalid display type.");
        if (input.Id.HasValue && (!enabled || !variant) &&
            await query.Table<ProductVariantAttribute>().AnyAsync(a => a.Attribute.AttributeType == item.Id))
            return Error(ResultStatusEnum.IsNotAllowed, "This type is used by existing SKUs.");
        item.IsEnabled = enabled;
        item.IsVariant = variant;
        item.DisplayType = display;
        item.DisplayName = name;
        item.Filterable = input.Filterable;
        item.DisplayOrder = input.DisplayOrder;
        try
        {
            if (!input.Id.HasValue) await command.InsertAsync(item);
            else command.Update(item);
            await command.SaveChangesAsync();
            return Results.Ok(new Result<ProductAttributeType> { Data = item });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Error(ResultStatusEnum.ItsDuplicate, "This attribute key already exists.");
        }
    }

    public static async Task<IResult> Delete(int id, IQueryRepository query, ICommandRepository command)
    {
        var item = await query.Table<ProductAttributeType>().SingleOrDefaultAsync(t => t.Id == id);
        if (item == null) return Error(ResultStatusEnum.NotFound, "Type not found.");
        // Both product and SKU assignments go through ProductAttribute.
        // The restrictive FK also covers concurrent inserts after this check.
        if (await query.Table<ProductAttribute>().AnyAsync(a => a.AttributeType == id))
            return Error(ResultStatusEnum.IsNotAllowed, "Remove the attribute values first.");
        try
        {
            command.Delete(item);
            await command.SaveChangesAsync();
            return Results.Ok(new Result());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation })
        {
            return Error(ResultStatusEnum.IsNotAllowed, "Remove the attribute values first.");
        }
    }
}
