using System.Collections.Generic;

namespace HealthCare.Models
{
    public class Specialty
    {
        public int SpecialtyID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<DoctorSpecialty> DoctorSpecialties { get; set; } = new List<DoctorSpecialty>();
    }
}