using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HealthCare.Models
{
    public class MedicalHistory
    {
        [Key]
        public int MedicalHistoryID { get; set; }

        [Required]
        [ForeignKey("Patient")] // Explicit FK
        public string PatientID { get; set; }

        [Required]
        [StringLength(100)]
        public string Condition { get; set; }
        [Required]
        public DateOnly DiagnosisDate { get; set; }
        [StringLength(500)]
        public string Treatment { get; set; }
        [StringLength(10)]
        public string BloodType { get; set; }
        [StringLength(500)]
        public string ChronicConditions { get; set; }
        [StringLength(500)]
        public string KnownAllergies { get; set; }
        [StringLength(500)]
        public string PastSurgeries { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public virtual PatientProfile Patient { get; set; } // Navigation property
    }
}