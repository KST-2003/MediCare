using System.Collections.Generic; // Added for List
using System.ComponentModel.DataAnnotations;
namespace HealthCare.Models
{
    public class Clinic
    {
        public int ClinicID { get; set; }
        [Required]
        [StringLength(100)]
        public string Name { get; set; }
        [StringLength(200)]
        public string Address { get; set; }
        [StringLength(20)]
        public string PhoneNumber { get; set; }
        [StringLength(100)]
        public string OperatingHours { get; set; }

        // Added Inverse Navigation Properties
        public virtual List<Schedule> Schedules { get; set; } = new List<Schedule>();
        public virtual List<Appointment> Appointments { get; set; } = new List<Appointment>();
        public virtual List<Waitlist> WaitlistEntries { get; set; } = new List<Waitlist>();
    }
}