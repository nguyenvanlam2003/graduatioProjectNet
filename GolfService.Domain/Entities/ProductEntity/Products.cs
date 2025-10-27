using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace GolfService.Domain.Entities.ProductEntity
{
    public class Products
    {
        [Key]
        public int id { get; set; }
        [Description("Product Name")]
        [MaxLength(100)]
        public string? name { get; set; }
        [Description("Product Code")]
        [MaxLength(50)]
        public string? code { get; set; }
        [Description("Product tenant")]
        public int? tenant_id { get; set; }
    }
}
