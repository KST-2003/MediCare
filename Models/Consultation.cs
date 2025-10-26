using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; // Added for ForeignKey
namespace HealthCare.Models
{
    public class Consultation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Appointment")] // Explicit FK
        public int AppointmentID { get; set; }

        // DoctorID and PatientID removed (redundant)

        public string? Notes { get; set; }
        public string? Prescription { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Property
        public virtual Appointment Appointment { get; set; }

        // Doctor and Patient navigation properties removed
    }
}