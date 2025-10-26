using System;
using System.ComponentModel.DataAnnotations.Schema; // Added for ForeignKey

namespace HealthCare.Models
{
    public class Schedule
    {
        public int ScheduleID { get; set; }

        [ForeignKey("Doctor")] // Explicit FK
        public string DoctorID { get; set; }

        [ForeignKey("Clinic")] // Explicit FK
        public int ClinicID { get; set; }

        public DateOnly ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // Added default value
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow; // Added default value

        public virtual DoctorProfile Doctor { get; set; } // Made virtual
        public virtual Clinic Clinic { get; set; } // Made virtual
    }
}