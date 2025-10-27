using System.ComponentModel.DataAnnotations;

namespace GolfService.Domain.Common
{
    public class BaseEntity<Tkey> : AuditedEntity
    {
        [Key]
        public required Tkey Id { get; set; }
    }
}
