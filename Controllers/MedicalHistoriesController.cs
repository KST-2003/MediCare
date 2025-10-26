using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Linq;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    // Authorize attribute moved to individual actions for clarity
    public class MedicalHistoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MedicalHistoriesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // --- PATIENT ACTION ---
        // GET: MedicalHistories (Patient views their own)
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Index() // <<< THIS IS THE CORRECT ACTION FOR PATIENTS
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var medicalHistories = await _context.MedicalHistories
                .Where(m => m.PatientID == userId) // Filters by logged-in patient
                .OrderByDescending(m => m.DiagnosisDate)
                .ToListAsync();

            // Pass Patient name to the view (optional but nice)
            var patient = await _context.PatientProfiles.FindAsync(userId);
            ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "My";

            return View(medicalHistories); // Returns Views/MedicalHistories/Index.cshtml
        }

        // --- DOCTOR ACTIONS (Create, Edit, Delete) remain the same ---
        // ... (Code from previous response) ...

        // GET: MedicalHistories/Create?patientId=...
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Create(string patientId)
        {
            // ... (Code from previous response) ...
            if (string.IsNullOrEmpty(patientId)) return BadRequest("Patient ID is required.");
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, patientId);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            var patient = await _context.PatientProfiles.FindAsync(patientId);
            if (patient == null) return NotFound("Patient not found.");
            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            ViewBag.PatientId = patientId;
            var model = new MedicalHistory { PatientID = patientId };
            return View(model);
        }

        // POST: MedicalHistories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Create([Bind("PatientID,Condition,DiagnosisDate,Treatment,BloodType,ChronicConditions,KnownAllergies,PastSurgeries")] MedicalHistory medicalHistory)
        {
            // ... (Code from previous response) ...
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, medicalHistory.PatientID);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            ModelState.Remove("Patient");
            if (ModelState.IsValid)
            {
                medicalHistory.CreatedAt = DateTime.UtcNow;
                medicalHistory.UpdatedAt = DateTime.UtcNow;
                _context.Add(medicalHistory);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Medical record added successfully.";
                return RedirectToAction("PatientDetails", "DoctorPatients", new { id = medicalHistory.PatientID });
            }
            var patient = await _context.PatientProfiles.FindAsync(medicalHistory.PatientID);
            ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "Unknown";
            ViewBag.PatientId = medicalHistory.PatientID;
            return View(medicalHistory);
        }

        // GET: MedicalHistories/Edit/5
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Edit(int? id)
        {
            // ... (Code from previous response) ...
            if (id == null) return NotFound();
            var medicalHistory = await _context.MedicalHistories.Include(mh => mh.Patient).FirstOrDefaultAsync(mh => mh.MedicalHistoryID == id);
            if (medicalHistory == null) return NotFound();
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, medicalHistory.PatientID);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            ViewBag.PatientName = $"{medicalHistory.Patient.FirstName} {medicalHistory.Patient.LastName}";
            return View(medicalHistory);
        }

        // POST: MedicalHistories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Edit(int id, [Bind("MedicalHistoryID,PatientID,Condition,DiagnosisDate,Treatment,BloodType,ChronicConditions,KnownAllergies,PastSurgeries")] MedicalHistory medicalHistory)
        {
            // ... (Code from previous response) ...
            if (id != medicalHistory.MedicalHistoryID) return NotFound();
            var originalHistory = await _context.MedicalHistories.AsNoTracking().FirstOrDefaultAsync(mh => mh.MedicalHistoryID == id);
            if (originalHistory == null) return NotFound();
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, originalHistory.PatientID);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            if (originalHistory.PatientID != medicalHistory.PatientID) return BadRequest("Cannot change Patient ID.");
            ModelState.Remove("Patient");
            if (ModelState.IsValid)
            {
                try
                {
                    medicalHistory.UpdatedAt = DateTime.UtcNow;
                    medicalHistory.CreatedAt = originalHistory.CreatedAt;
                    _context.Update(medicalHistory);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.MedicalHistories.AnyAsync(e => e.MedicalHistoryID == medicalHistory.MedicalHistoryID)) return NotFound();
                    else throw;
                }
                TempData["SuccessMessage"] = "Medical record updated successfully.";
                return RedirectToAction("PatientDetails", "DoctorPatients", new { id = medicalHistory.PatientID });
            }
            var patient = await _context.PatientProfiles.FindAsync(medicalHistory.PatientID);
            ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "Unknown";
            return View(medicalHistory);
        }

        // GET: MedicalHistories/Delete/5
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Delete(int? id)
        {
            // ... (Code from previous response) ...
            if (id == null) return NotFound();
            var medicalHistory = await _context.MedicalHistories.Include(mh => mh.Patient).FirstOrDefaultAsync(mh => mh.MedicalHistoryID == id);
            if (medicalHistory == null) return NotFound();
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, medicalHistory.PatientID);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            return View(medicalHistory);
        }

        // POST: MedicalHistories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // ... (Code from previous response) ...
            var medicalHistory = await _context.MedicalHistories.FindAsync(id);
            if (medicalHistory == null) return NotFound();
            var doctorId = _userManager.GetUserId(User);
            bool hasSeenPatient = await HasDoctorSeenPatient(doctorId, medicalHistory.PatientID);
            if (!hasSeenPatient) return Forbid("You are not authorized to manage this patient's records.");
            var patientId = medicalHistory.PatientID;
            _context.MedicalHistories.Remove(medicalHistory);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Medical record deleted successfully.";
            return RedirectToAction("PatientDetails", "DoctorPatients", new { id = patientId });
        }

        // --- Helper Method ---
        private Task<bool> HasDoctorSeenPatient(string doctorId, string patientId)
        {
            if (string.IsNullOrEmpty(doctorId) || string.IsNullOrEmpty(patientId))
            {
                return Task.FromResult(false);
            }
            return _context.Appointments
                   .AnyAsync(a => a.DoctorID == doctorId && a.PatientID == patientId);
        }
    }
}