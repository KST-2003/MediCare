using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthCare.Models
{
    public class Feedback
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string PatientID { get; set; }
        [Required]
        public string DoctorID { get; set; }
        public int? AppointmentID { get; set; }
        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }
        [StringLength(1000)]
        public string? Message { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public PatientProfile Patient { get; set; }
        public DoctorProfile Doctor { get; set; }
        public Appointment? Appointment { get; set; }
    }
}