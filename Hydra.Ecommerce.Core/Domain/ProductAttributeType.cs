namespace Hydra.Ecommerce.Core.Domain;

public sealed class ProductAttributeType
{
    public const int IdentityStart = 1000;
    public int Id { get; set; } = -1;
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool Filterable { get; set; }
    public int DisplayOrder { get; set; }
}
