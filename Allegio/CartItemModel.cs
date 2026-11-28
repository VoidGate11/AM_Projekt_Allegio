namespace Allegio.Models;

public sealed class CartItemModel
{
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
