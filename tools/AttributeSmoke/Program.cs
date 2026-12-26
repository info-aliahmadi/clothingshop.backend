using Hydra.Ecommerce.Core;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Data;
using Hydra.Kernel.GeneralModels;
using Hydra.Product.Api.Handler;
using Hydra.Product.Api.Services;
using Hydra.Product.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

// Run from the backend root after migrating the local development database.
var connection = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("Hydra.Web/appsettings.Development.json").Build().GetConnectionString("DefaultConnection");
var settings = new Npgsql.NpgsqlConnectionStringBuilder(connection);
if (settings.Host is not ("localhost" or "127.0.0.1")) throw new Exception("Local PostgreSQL only.");
var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql(connection).UseSnakeCaseNamingConvention().Options;
await using var db = new ApplicationDbContext(options);
await using var transaction = await db.Database.BeginTransactionAsync();
var query = new QueryRepository(db);
var command = new CommandRepository(db, null!);
var service = new ProductAttributeService(query, command, null!);
var products = new ProductService(new CatalogGrouping(AttributeType.Style), query, command, null!);
var key = "test-" + Guid.NewGuid().ToString("N");
var input = new AttributeTypeHandler.Input(null, key, "Test weave", true, 3);

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
    Console.WriteLine("Passed " + name);
}

static Result<ProductAttributeType> Read(IResult result) =>
    (Result<ProductAttributeType>)((IValueHttpResult)result).Value!;

var created = Read(await AttributeTypeHandler.Save(input, query, command));
var id = created.Data.Id;
Check(created.Succeeded && id >= 1000, "custom ID allocation");
db.ChangeTracker.Clear();
Check(Read(await AttributeTypeHandler.Save(input with { Id = id, DisplayName = "Weave" }, query, command)).Succeeded, "rename");
db.ChangeTracker.Clear();
Check(await db.Set<ProductAttributeType>().AnyAsync(t => t.Id == id && t.DisplayName == "Weave" && t.Filterable), "saved settings");
Check(Read(await AttributeTypeHandler.Save(input, query, command)).Status == ResultStatusEnum.ItsDuplicate, "duplicate key protection");
db.ChangeTracker.Clear();
var color = await db.Set<ProductAttributeType>().AsNoTracking().SingleAsync(t => t.Id == 0);
Check(Read(await AttributeTypeHandler.Save(new(0, color.Key, "Test Color", true, 5), query, command)).Succeeded,
    "edit type zero without inserting a new row");
db.ChangeTracker.Clear();
Check(await db.Set<ProductAttributeType>().AnyAsync(t => t.Id == 0 && t.DisplayName == "Test Color"), "saved type zero");
Check(Read(await AttributeTypeHandler.Delete(0, query, command)).Status == ResultStatusEnum.IsNotAllowed, "linked color protection");
var unused = await db.Set<ProductAttributeType>().FirstAsync(t => t.Id < 1000 &&
    !db.Set<ProductAttribute>().Any(a => a.AttributeType == t.Id));
Check(((IValueHttpResult)await AttributeTypeHandler.Delete(unused.Id, query, command)).Value is Result { Succeeded: true },
    "delete unused seeded type");
Check(!await db.Set<ProductAttributeType>().AnyAsync(t => t.Id == unused.Id), "seeded type removed");
var value = await service.Add(new ProductAttributeModel { AttributeType = id, Key = key, DisplayName = key });
Check(value.Succeeded, "add option");
Check(Read(await AttributeTypeHandler.Delete(id, query, command)).Status == ResultStatusEnum.IsNotAllowed, "unassigned value protection");
var variant = await db.Set<ProductVariant>().FirstAsync(v => v.Product.Published && !v.Product.Deleted);
db.Add(new ProductVariantAttribute { VariantId = variant.Id, AttributeId = value.Data.Id });
await db.SaveChangesAsync();
db.ChangeTracker.Clear();
var matches = await products.GetPublishedProducts(new ProductFilterDisplayModel {
    PageIndex = 1, PageSize = 10, AttributeKeys = [key]
});
Check(matches.Data.Items.Single().Id == variant.ProductId, "filter by variant value");
Check(Read(await AttributeTypeHandler.Delete(id, query, command)).Status == ResultStatusEnum.IsNotAllowed, "in-use type protection");
db.ChangeTracker.Clear();
await db.Set<ProductAttribute>().Where(a => a.Id == value.Data.Id).ExecuteDeleteAsync();
Check(((IValueHttpResult)await AttributeTypeHandler.Delete(id, query, command)).Value is Result { Succeeded: true }, "delete unused type");
await transaction.RollbackAsync();
Console.WriteLine("Test data rolled back.");
