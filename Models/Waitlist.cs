using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthCare.Models
{
    public enum WaitlistStatus
    {
        Pending,
        Assigned,
        Cancelled
    }

    public class Waitlist
    {
        [Key]
        public int WaitlistID { get; set; }

        [Required]
        [ForeignKey("Patient")]
        public string PatientID { get; set; }

        [Required]
        [ForeignKey("Doctor")]
        public string DoctorID { get; set; }

        [Required]
        [ForeignKey("Clinic")]
        public int ClinicID { get; set; }

        [Required]
        public DateOnly DesiredDate { get; set; }
        public TimeSpan? PreferredStartTime { get; set; }

        // --- ADD THIS LINE ---
        [StringLength(500)]
        public string? ReasonForVisit { get; set; } // Optional reason

        [Required]
        public WaitlistStatus Status { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual PatientProfile Patient { get; set; }
        public virtual DoctorProfile Doctor { get; set; }
        public virtual Clinic Clinic { get; set; }
    }
}