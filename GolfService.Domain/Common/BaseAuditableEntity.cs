namespace GolfService.Domain.Common
{
    public interface IAuditedEntity
    {
        string? CreatedBy { get; set; }
        string? LastModifiedBy { get; set; }
        DateTime? CreatedDate { get; set; }
        DateTime? LastModifiedDate { get; set; }
    }
}
