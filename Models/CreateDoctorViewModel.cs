using Microsoft.AspNetCore.Mvc.Rendering; // <-- ADD THIS for SelectListItem
using System.Collections.Generic; // <-- ADD THIS for IEnumerable
using System.ComponentModel.DataAnnotations;

namespace HealthCare.Models
{
    public class CreateDoctorViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [Required]
        [Display(Name = "License Number")]
        public string LicenseNumber { get; set; }

        public string? Bio { get; set; }

        [Required]
        [Display(Name = "Consultation Fee")]
        [Range(0, 10000, ErrorMessage = "Fee must be a positive value.")]
        public decimal ConsultationFee { get; set; }

        // --- NEW PROPERTIES FOR SPECIALTIES ---

        [Display(Name = "Specialties")]
        public int[] SelectedSpecialtyIds { get; set; } = []; // Holds the selected IDs

        // Holds the list of all specialties to display in the dropdown
        public IEnumerable<SelectListItem> SpecialtyList { get; set; } = [];
    }
}