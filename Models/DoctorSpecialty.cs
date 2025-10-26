namespace HealthCare.Models
{
    public class DoctorSpecialty
    {
        public int DoctorSpecialtyID { get; set; }
        public string DoctorID { get; set; }
        public int SpecialtyID { get; set; }
        public DoctorProfile Doctor { get; set; }
        public Specialty Specialty { get; set; }
    }
}