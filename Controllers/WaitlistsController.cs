using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize] // All actions require login
    public class WaitlistsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        // Define appointment duration (used in Assign action)
        private readonly int _slotDurationMinutes = 30;

        public WaitlistsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // --- PATIENT ACTIONS ---

        // GET: Waitlists (Patient's "My Waitlist Requests")
        // Shows the patient their own waitlist entries
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var waitlistEntries = await _context.Waitlists
                .Where(w => w.PatientID == userId)
                .Include(w => w.Doctor) // Include doctor details
                .Include(w => w.Clinic) // Include clinic details
                .OrderBy(w => w.DesiredDate) // Order by requested date
                .ToListAsync();
            return View(waitlistEntries);
        }

        // GET: Waitlists/Create?doctorId=...&date=...&clinicId=...
        // This action receives parameters from the "Book Appointment" page link
        // when no slots are available.
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create(string doctorId, DateOnly? date, int? clinicId)
        {
            // Check if essential parameters are provided
            if (string.IsNullOrEmpty(doctorId) || date == null || clinicId == null)
            {
                // Show an error if parameters are missing
                ViewData["ErrorMessage"] = "Doctor, Date, or Clinic information is missing. Please select again on the booking page.";
            }

            // Fetch doctor and clinic details for display
            var doctor = await _context.DoctorProfiles.FindAsync(doctorId);
            var clinic = await _context.Clinics.FindAsync(clinicId);

            // Pre-fill the model with data from the URL
            var waitlist = new Waitlist
            {
                PatientID = _userManager.GetUserId(User), // Set patient from logged-in user
                DoctorID = doctorId,
                ClinicID = clinicId ?? 0, // Use 0 or handle error if clinicId is null
                DesiredDate = date ?? DateOnly.FromDateTime(DateTime.Now), // Default to today if date is null
                // Pass related objects to the view for display purposes
                Doctor = doctor,
                Clinic = clinic
            };

            // Prepare SelectLists in case parameters were missing and user needs to select
            ViewData["DoctorID"] = new SelectList(_context.DoctorProfiles, "DoctorID", "FirstName", doctorId); // Pre-select if available
            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name", clinicId); // Pre-select if available

            return View(waitlist);
        }

        // POST: Waitlists/Create
        // Handles the submission of the patient's waitlist request form
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create([Bind("DoctorID,ClinicID,DesiredDate,PreferredStartTime,ReasonForVisit")] Waitlist waitlist)
        {
            // Set properties not included in the form
            waitlist.PatientID = _userManager.GetUserId(User);
            waitlist.Status = WaitlistStatus.Pending; // New requests always start as Pending
            waitlist.CreatedAt = DateTime.UtcNow;

            // Remove navigation properties from validation
            ModelState.Remove("Patient");
            ModelState.Remove("Doctor");
            ModelState.Remove("Clinic");
            ModelState.Remove("PatientID"); // PatientID is set from logged-in user

            if (ModelState.IsValid)
            {
                _context.Add(waitlist);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index)); // Redirect to the patient's list after successful creation
            }

            // If the model state is invalid, repopulate necessary data for the view
            waitlist.Doctor = await _context.DoctorProfiles.FindAsync(waitlist.DoctorID);
            waitlist.Clinic = await _context.Clinics.FindAsync(waitlist.ClinicID);
            // Rebuild SelectLists
            ViewData["DoctorID"] = new SelectList(_context.DoctorProfiles, "DoctorID", "FirstName", waitlist.DoctorID);
            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name", waitlist.ClinicID);

            return View(waitlist); // Return the view with validation errors
        }

        // --- PATIENT Edit/Delete Actions Would Go Here ---
        // (Not implemented yet, but this is where they belong)


        // --- DOCTOR ACTIONS ---

        // GET: Waitlists/Manage
        // Shows the doctor a list of PENDING waitlist requests assigned to them
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Manage()
        {
            var userId = _userManager.GetUserId(User);

            // Get pending waitlist entries ONLY for this doctor
            var pendingRequests = await _context.Waitlists
                .Where(w => w.DoctorID == userId && w.Status == WaitlistStatus.Pending)
                .Include(w => w.Patient) // Include patient details
                .Include(w => w.Clinic) // Include clinic details
                .OrderBy(w => w.DesiredDate) // Order by requested date
                .ThenBy(w => w.PreferredStartTime) // Then by preferred time
                .ToListAsync();

            return View(pendingRequests);
        }

        // GET: Waitlists/Assign/5 (Where 5 is the WaitlistID)
        // Shows a form to confirm/create the appointment time for the waitlisted patient
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Assign(int? id)
        {
            if (id == null) return NotFound();

            // Get the waitlist entry including related patient and clinic
            var waitlistEntry = await _context.Waitlists
                .Include(w => w.Patient)
                .Include(w => w.Clinic)
                .FirstOrDefaultAsync(w => w.WaitlistID == id);

            if (waitlistEntry == null) return NotFound();

            // Security Check: Is this the correct doctor and is the request still pending?
            var userId = _userManager.GetUserId(User);
            if (waitlistEntry.DoctorID != userId || waitlistEntry.Status != WaitlistStatus.Pending)
            {
                // Redirecting to Manage page might be better than Forbid()
                TempData["ErrorMessage"] = "This waitlist request is either not assigned to you or has already been processed.";
                return RedirectToAction(nameof(Manage));
            }

            // Create a *new* Appointment model pre-filled with Waitlist data
            var appointment = new Appointment
            {
                PatientID = waitlistEntry.PatientID,
                DoctorID = waitlistEntry.DoctorID,
                ClinicID = waitlistEntry.ClinicID,
                AppointmentDate = waitlistEntry.DesiredDate,
                // Suggest a start time based on preference or default (e.g., 9 AM)
                StartTime = waitlistEntry.PreferredStartTime ?? new TimeSpan(9, 0, 0),
                ReasonForVisit = waitlistEntry.ReasonForVisit, // Copy Reason
                // Pass Patient/Clinic names to the view for display
                Patient = waitlistEntry.Patient,
                Clinic = waitlistEntry.Clinic
            };

            // Store the WaitlistID in ViewBag to link back on POST submission
            ViewBag.WaitlistID = waitlistEntry.WaitlistID;

            return View(appointment);
        }

        // POST: Waitlists/Assign
        // Creates the Appointment based on the form and updates the Waitlist status
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        // Receives the Appointment details from the form AND the original waitlistId
        public async Task<IActionResult> Assign([Bind("PatientID,DoctorID,ClinicID,AppointmentDate,StartTime,ReasonForVisit")] Appointment appointment, int waitlistId)
        {
            // Find the original waitlist entry to update its status
            // *** FIX: Include the Patient data here ***
            var waitlistEntry = await _context.Waitlists
                .Include(w => w.Patient) // Include Patient data
                .FirstOrDefaultAsync(w => w.WaitlistID == waitlistId);

            if (waitlistEntry == null) return NotFound();

            // Security Check: Correct doctor and status?
            var userId = _userManager.GetUserId(User);
            if (waitlistEntry.DoctorID != userId || waitlistEntry.Status != WaitlistStatus.Pending)
            {
                TempData["ErrorMessage"] = "This waitlist request cannot be assigned.";
                return RedirectToAction(nameof(Manage));
            }
            // Optional: Ensure the submitted appointment data matches the waitlist request 
            if (appointment.DoctorID != waitlistEntry.DoctorID || appointment.PatientID != waitlistEntry.PatientID)
            {
                return BadRequest("Data mismatch between appointment and waitlist request.");
            }

            // Set remaining Appointment fields
            appointment.EndTime = appointment.StartTime.Add(TimeSpan.FromMinutes(_slotDurationMinutes)); // Calculate EndTime
            appointment.Status = AppointmentStatus.Confirmed; // Assigned appointments are confirmed
            appointment.CreatedAt = DateTime.UtcNow;
            appointment.UpdatedAt = DateTime.UtcNow;
            appointment.ReasonForVisit = waitlistEntry.ReasonForVisit; // Ensure reason is copied

            // Remove properties from validation that are not on the form or calculated
            ModelState.Remove("Patient");
            ModelState.Remove("Doctor");
            ModelState.Remove("Clinic");
            ModelState.Remove("EndTime");
            ModelState.Remove("ReasonForVisit"); // It's set automatically, not bound

            // --- Important Business Logic: Check for Conflicts ---
            var existingAppointments = await _context.Appointments
                .Where(a => a.DoctorID == appointment.DoctorID &&
                            a.AppointmentDate == appointment.AppointmentDate &&
                            a.Status != AppointmentStatus.Cancelled)
                .ToListAsync();

            bool conflictExists = existingAppointments
                       .Any(a => (appointment.StartTime < a.EndTime && appointment.EndTime > a.StartTime));

            if (conflictExists)
            {
                ModelState.AddModelError("StartTime", "This time slot conflicts with an existing appointment.");
            }
            // --- End Conflict Check ---


            if (ModelState.IsValid)
            {
                // Update Waitlist status
                waitlistEntry.Status = WaitlistStatus.Assigned;
                _context.Update(waitlistEntry);

                // Add the new Appointment
                _context.Add(appointment);

                await _context.SaveChangesAsync();

                // *** Use waitlistEntry.Patient which is now loaded ***
                TempData["SuccessMessage"] = $"Appointment assigned successfully for {waitlistEntry.Patient.FirstName} {waitlistEntry.Patient.LastName}.";
                // Redirect back to the Manage Waitlist page
                return RedirectToAction(nameof(Manage));
            }

            // If invalid (e.g., conflict detected), repopulate needed data and return the Assign view
            ViewBag.WaitlistID = waitlistId;
            appointment.Patient = waitlistEntry.Patient; // Use already fetched patient
            appointment.Clinic = await _context.Clinics.FindAsync(appointment.ClinicID); // Repopulate Clinic for display
            return View(appointment); // Return view with errors
        }


        // POST: Waitlists/Reject/5 (Where 5 is the WaitlistID)
        // Doctor action: Marks the waitlist request as Cancelled
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Reject(int id)
        {
            var waitlistEntry = await _context.Waitlists
                .Include(w => w.Patient) // Include patient for success message
                .FirstOrDefaultAsync(w => w.WaitlistID == id);

            if (waitlistEntry == null) return NotFound();

            // Security Check: Correct doctor and status?
            var userId = _userManager.GetUserId(User);
            if (waitlistEntry.DoctorID != userId || waitlistEntry.Status != WaitlistStatus.Pending)
            {
                TempData["ErrorMessage"] = "This waitlist request cannot be rejected.";
                return RedirectToAction(nameof(Manage));
            }

            waitlistEntry.Status = WaitlistStatus.Cancelled;
            _context.Update(waitlistEntry);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Waitlist request for {waitlistEntry.Patient.FirstName} {waitlistEntry.Patient.LastName} rejected.";
            // TODO: Optionally notify the patient via email/system notification

            return RedirectToAction(nameof(Manage));
        }
    }
}