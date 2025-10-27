namespace GolfService.Domain.Common
{
    public class AuditedEntity : IAuditedEntity
    {   
        public string? CreatedBy { get; set; }
        public string? LastModifiedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? LastModifiedDate { get; set; }
    }
}