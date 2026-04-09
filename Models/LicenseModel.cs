using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;

namespace OpticaPro.Models
{
    [Table("licenses")]
    public class LicenseModel : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; }

        [Column("license_key")]
        public string LicenseKey { get; set; }

        [Column("client_name")]
        public string ClientName { get; set; }

        [Column("hardware_id")]
        public string HardwareId { get; set; }

        [Column("type")]
        public string Type { get; set; }

        [Column("status")]
        public string Status { get; set; }

        [Column("duration_days")]
        public int DurationDays { get; set; }

        [Column("expiry_date")]
        public DateTime ExpiryDate { get; set; }

        [Column("activated_at")]
        public DateTime? ActivatedAt { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; }

        [Column("notes")]
        public string Notes { get; set; }
    }
}