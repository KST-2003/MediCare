using Microsoft.AspNetCore.Identity;

namespace HealthCare.Models
{
    public class ApplicationUser : IdentityUser
    {
        public DoctorProfile? DoctorProfile { get; set; }
        public PatientProfile? PatientProfile { get; set; }
    }
}