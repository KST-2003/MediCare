using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HealthCare.Models
{
    public enum PaymentStatus
    {
        Pending,
        Completed,
        Failed
    }
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Appointment")] // Explicit FK
        public int AppointmentID { get; set; }

        // PatientID removed (redundant)

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }
        [Required]
        public PaymentStatus Status { get; set; }
        [StringLength(100)]
        public string? PaymentMethod { get; set; }
        [StringLength(255)]
        public string? TransactionId { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Property
        public virtual Appointment Appointment { get; set; }

        // Patient navigation property removed
    }
}