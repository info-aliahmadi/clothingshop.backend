namespace Hydra.Ecommerce.Core.Domain;

public enum AttributeDisplayType { Dropdown = 1, Button = 2, ColorSwatch = 3, ImageSwatch = 4 }

public sealed class ProductAttributeType
{
    public const int IdentityStart = 1000;
    public int Id { get; set; } = -1;
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public bool IsVariant { get; set; }
    public AttributeDisplayType DisplayType { get; set; } = AttributeDisplayType.Button;
    public bool Filterable { get; set; }
    public int DisplayOrder { get; set; }
}
