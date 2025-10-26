using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HealthCare.Models
{
    public enum AppointmentStatus
    {
        Pending = 0,
        Confirmed = 1,
        Cancelled = 2,
        Completed = 3 // --- ADDED THIS NEW STATUS ---
    }
    public class Appointment
    {
        public int AppointmentID { get; set; }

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
        public DateOnly AppointmentDate { get; set; }
        [Required]
        public TimeSpan StartTime { get; set; }
        [Required]
        public TimeSpan EndTime { get; set; }
        [StringLength(500)]
        public string ReasonForVisit { get; set; }
        public AppointmentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual PatientProfile Patient { get; set; }
        public virtual DoctorProfile Doctor { get; set; }
        public virtual Clinic Clinic { get; set; }

        public virtual Consultation? Consultation { get; set; }
        public virtual Payment? Payment { get; set; }
        public virtual List<Feedback> Feedbacks { get; set; } = new List<Feedback>();
    }
}