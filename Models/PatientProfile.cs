using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthCare.Models
{
    public class PatientProfile
    {
        [Key]
        [ForeignKey("User")]
        public string PatientID { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        [Required]
        public DateOnly DateOfBirth { get; set; }

        // --- CHANGES ARE HERE ---

        [StringLength(10)]
        public string? Gender { get; set; } // Removed [Required] and added '?' to make it nullable

        [StringLength(200)]
        public string? Address { get; set; } // Added '?' to make it nullable

        [StringLength(15)]
        public string? PhoneNumber { get; set; } // Added '?' to make it nullable

        // --- END OF CHANGES ---

        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Property
        public virtual ApplicationUser User { get; set; }

        // Added Inverse Navigation Properties
        public virtual List<Appointment> Appointments { get; set; } = new List<Appointment>();
        public virtual List<MedicalHistory> MedicalHistories { get; set; } = new List<MedicalHistory>();
        public virtual List<Consultation> Consultations { get; set; } = new List<Consultation>();
        public virtual List<Payment> Payments { get; set; } = new List<Payment>();
        public virtual List<Feedback> Feedbacks { get; set; } = new List<Feedback>();
        public virtual List<Waitlist> WaitlistEntries { get; set; } = new List<Waitlist>();
    }
}