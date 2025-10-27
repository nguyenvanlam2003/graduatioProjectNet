using System.ComponentModel.DataAnnotations;

namespace GolfService.Domain.Entities.UserEntity;
public class Tenants
{
    [Key]
    public required int id { get; set; }
    public required string name { get; set; }
    public required string tenant_code { get; set; }
    public string? email { get; set; }
    public string? address { get; set; }
    public string? tel { get; set; }
    public string? description { get; set; }
    public string? avatar { get; set; }
    public DateTime? created_at { get; set; }
    public DateTime? updated_at { get; set; }
    public int? subscription { get; set; }
    public DateTime? subscription_expired { get; set; }
    public string? website { get; set; }
    public required int enable { get; set; }
    public string? urlQrCheck { get; set; }
    public int? industry_id { get; set; }
    public int? city { get; set; }
    public string? hot_line { get; set; }
    public string? business_key { get; set; }
    public string? secret_key { get; set; }
    public required int is_gym { get; set; }
    public required int is_edu { get; set; }
    public required int is_crm { get; set; }
    public required int is_sell { get; set; }
    public string? tax_code { get; set; }
    public string? account_no { get; set; }
    public string? represented_by { get; set; }
    public string? represented_position { get; set; }
    public required int is_use_loyalty_app { get; set; }
    public string? account_name { get; set; }
    public string? account_address { get; set; }
    public required int is_auto_fix_stock { get; set; }
    public string? industry_code { get; set; }
    public required int enable_export_excel { get; set; }
    public string? client_secret { get; set; }
    public required int enable_api_connect { get; set; }
    public required int enable_sensitive_api { get; set; }
    public string? app_name { get; set; }
    public required int is_send_zalo { get; set; }
    public required int num_users { get; set; }
    public required int num_branches { get; set; }
    public required int num_stores { get; set; }
    public required int is_dms { get; set; }
    public required int num_facebook_pages { get; set; }
    public required int num_facebook_instagram { get; set; }
    public required int num_zalo_oa { get; set; }
    public DateTime? start_date { get; set; }
    public required int is_call { get; set; }
    public required int enable_2fa { get; set; }
}
