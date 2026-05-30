using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AllergySafeAPI.Models
{
    [Table("product_ingredients")]
    public class ProductIngredient
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("product_id")]
        public int ProductId { get; set; }

        [Column("ingredient_name")]
        public string IngredientName { get; set; } = string.Empty;
    }
}