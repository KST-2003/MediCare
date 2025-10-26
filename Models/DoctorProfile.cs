using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HealthCare.Models
{
    public class DoctorProfile
    {
        [Key]
        [ForeignKey("User")]
        public string DoctorID { get; set; }
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }
        [Required]
        [StringLength(100)]
        public string LastName { get; set; }
        [Required]
        [StringLength(50)]
        public string LicenseNumber { get; set; }
        public string? Bio { get; set; }
        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal ConsultationFee { get; set; } = 0;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual List<DoctorSpecialty> DoctorSpecialties { get; set; } = new List<DoctorSpecialty>();

        // Added Inverse Navigation Properties
        public virtual List<Appointment> Appointments { get; set; } = new List<Appointment>();
        public virtual List<Consultation> Consultations { get; set; } = new List<Consultation>();
        public virtual List<Feedback> Feedbacks { get; set; } = new List<Feedback>();
        public virtual List<Schedule> Schedules { get; set; } = new List<Schedule>();
        public virtual List<Waitlist> WaitlistEntries { get; set; } = new List<Waitlist>();
    }
}