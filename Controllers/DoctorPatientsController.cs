using HealthCare.Data;
using HealthCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Doctor")] // Only Doctors access this controller
    public class DoctorPatientsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DoctorPatientsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: DoctorPatients
        // Shows a list of unique patients this doctor has had appointments with
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // Find all PatientProfiles for patients who have had an appointment with this doctor
            var patients = await _context.Appointments
                .Where(a => a.DoctorID == userId) // Filter appointments by current doctor
                .Select(a => a.Patient)           // Select the related PatientProfile
                .Distinct()                       // Get only unique patients
                .OrderBy(p => p.LastName)         // Order alphabetically
                .ThenBy(p => p.FirstName)
                .ToListAsync();                   // Execute the query

            return View(patients);
        }

        // GET: DoctorPatients/PatientDetails/{patientId}
        // Shows a specific patient's profile and their medical history
        public async Task<IActionResult> PatientDetails(string id) // id is the PatientID
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound("Patient ID not provided.");
            }

            var currentDoctorId = _userManager.GetUserId(User);

            // Security Check: Verify that the current doctor has had an appointment
            // with this patient before allowing access to their details.
            bool hasSeenPatient = await _context.Appointments
                .AnyAsync(a => a.DoctorID == currentDoctorId && a.PatientID == id);

            if (!hasSeenPatient)
            {
                // If the doctor hasn't seen this patient, deny access.
                // Redirecting to the Index page with an error might be user-friendly.
                TempData["ErrorMessage"] = "You do not have permission to view this patient's details.";
                return RedirectToAction(nameof(Index));
                // Alternatively: return Forbid();
            }

            // Fetch the Patient Profile including their associated User account (for email etc.)
            var patientProfile = await _context.PatientProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PatientID == id);

            if (patientProfile == null)
            {
                return NotFound($"Patient with ID {id} not found.");
            }

            // Fetch the Medical History records specifically for this patient
            var medicalHistories = await _context.MedicalHistories
                .Where(mh => mh.PatientID == id)
                .OrderByDescending(mh => mh.DiagnosisDate) // Show most recent first
                .ToListAsync();

            // Pass the fetched medical histories to the view using ViewBag
            ViewBag.MedicalHistories = medicalHistories;

            // Pass the patient profile as the main model to the view
            return View(patientProfile);
        }

        // --- Other actions related to managing patients from the doctor's perspective could go here ---
        // For example, if a doctor could directly edit a PatientProfile (though usually only Admins do this).
    }
}