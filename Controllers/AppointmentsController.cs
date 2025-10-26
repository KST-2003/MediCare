using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic; // Added for List
using System; // Added for TimeSpan

namespace HealthCare.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        // Define your appointment duration (e.g., 30 minutes)
        private readonly int _slotDurationMinutes = 30;


        public AppointmentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Appointments/Index
        // Main dashboard for both patients and doctors
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var isDoctor = await _userManager.IsInRoleAsync(user, "Doctor");
            var isPatient = await _userManager.IsInRoleAsync(user, "Patient");

            IQueryable<Appointment> appointments;

            if (isDoctor)
            {
                // Doctors see their appointments, including related data for tabs
                appointments = _context.Appointments
                    .Where(a => a.DoctorID == user.Id)
                    .Include(a => a.Patient)
                    .Include(a => a.Clinic)
                    .Include(a => a.Consultation); // For "To-Do Notes" tab logic
            }
            else if (isPatient)
            {
                // Patients see their appointments, including related data for tabs/modals
                appointments = _context.Appointments
                    .Where(a => a.PatientID == user.Id)
                    .Include(a => a.Doctor)
                    .Include(a => a.Clinic)
                    .Include(a => a.Payment)
                    .Include(a => a.Consultation); // For "View Notes" modal
            }
            else
            {
                return Forbid();
            }

            return View(await appointments.OrderByDescending(a => a.AppointmentDate).ToListAsync());
        }


        // GET: Appointments/Book
        // Patient-facing form to select a doctor and date
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Book()
        {
            var doctorsList = await _context.DoctorProfiles
                .Select(d => new { d.DoctorID, FullName = d.FirstName + " " + d.LastName })
                .ToListAsync();

            ViewData["DoctorID"] = new SelectList(doctorsList, "DoctorID", "FullName");

            var model = new Appointment
            {
                AppointmentDate = DateOnly.FromDateTime(DateTime.Now)
            };

            return View(model);
        }

        // --- NEW ACTION: The "brain" of the booking system ---
        // This is called by JavaScript (AJAX) to find available slots
        [HttpGet]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> GetAvailableSlots(string doctorId, DateOnly date)
        {
            if (string.IsNullOrEmpty(doctorId) || date == default)
            {
                return BadRequest("Doctor and Date are required.");
            }

            var availableSlots = new List<TimeSpan>();

            // 1. Get the doctor's schedule for that day
            var schedules = await _context.Schedules
                .Where(s => s.DoctorID == doctorId && s.ScheduleDate == date)
                .ToListAsync();

            if (!schedules.Any())
            {
                return Ok(availableSlots); // Return empty list
            }

            // 2. Get all *existing* appointments for that doctor on that day
            var existingAppointments = await _context.Appointments
                .Where(a => a.DoctorID == doctorId &&
                            a.AppointmentDate == date &&
                            a.Status != AppointmentStatus.Cancelled) // Don't count cancelled
                .ToListAsync();

            int clinicId = schedules.First().ClinicID;

            // 3. Loop through each schedule block (e.g., 9-12 and 2-5)
            foreach (var schedule in schedules)
            {
                TimeSpan currentTime = schedule.StartTime;

                // Loop from start time to end time, incrementing by slot duration
                while (currentTime.Add(TimeSpan.FromMinutes(_slotDurationMinutes)) <= schedule.EndTime)
                {
                    TimeSpan slotStart = currentTime;
                    TimeSpan slotEnd = currentTime.Add(TimeSpan.FromMinutes(_slotDurationMinutes));

                    // Check if this slot conflicts with an existing appointment
                    bool isBooked = existingAppointments
                        .Any(a => (slotStart < a.EndTime && slotEnd > a.StartTime));

                    if (!isBooked)
                    {
                        availableSlots.Add(slotStart);
                    }

                    // Move to the next slot
                    currentTime = slotEnd;
                }
            }

            // Return the list of available slots and the clinicID
            return Ok(new { slots = availableSlots, clinicId = clinicId });
        }


        // POST: Appointments/Book
        // This action receives the patient's chosen slot
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Book([Bind("DoctorID,ClinicID,AppointmentDate,StartTime,ReasonForVisit")] Appointment appointment)
        {
            var user = await _userManager.GetUserAsync(User);

            // Set properties not included in the form
            appointment.PatientID = user.Id;
            appointment.EndTime = appointment.StartTime.Add(TimeSpan.FromMinutes(_slotDurationMinutes)); // Auto-calculate EndTime
            appointment.Status = AppointmentStatus.Confirmed; // Booked slots are auto-confirmed
            appointment.CreatedAt = DateTime.UtcNow;
            appointment.UpdatedAt = DateTime.UtcNow;

            // --- FIX ---
            // Remove all [Required] properties that are not on the form
            ModelState.Remove("PatientID");
            ModelState.Remove("EndTime");

            ModelState.Remove("Patient");
            ModelState.Remove("Doctor");
            ModelState.Remove("Clinic");

            if (ModelState.IsValid)
            {
                _context.Add(appointment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index)); // Success!
            }

            // If we fail, rebuild the dropdowns
            var doctorsList = await _context.DoctorProfiles
                .Select(d => new { d.DoctorID, FullName = d.FirstName + " " + d.LastName })
                .ToListAsync();
            ViewData["DoctorID"] = new SelectList(doctorsList, "DoctorID", "FullName", appointment.DoctorID);

            return View(appointment); // Return view with errors
        }


        // --- DOCTOR & PATIENT ACTIONS ---

        // POST: Appointments/Confirm
        // Doctor action: Pending -> Confirmed
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Confirm(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            appointment.Status = AppointmentStatus.Confirmed;
            appointment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/Cancel
        // Doctor OR Patient action: Pending/Confirmed -> Cancelled
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor,Patient")]
        public async Task<IActionResult> Cancel(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId && appointment.PatientID != userId) return Forbid();

            appointment.Status = AppointmentStatus.Cancelled;
            appointment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/Reopen
        // Doctor action: Cancelled -> Pending
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Reopen(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            appointment.Status = AppointmentStatus.Pending;
            appointment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/MarkAsComplete
        // Doctor action: Confirmed -> Completed
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> MarkAsComplete(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            if (appointment.Status == AppointmentStatus.Confirmed)
            {
                appointment.Status = AppointmentStatus.Completed;
                appointment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/RevertToConfirmed
        // Doctor action: Completed -> Confirmed
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> RevertToConfirmed(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            if (appointment.Status == AppointmentStatus.Completed)
            {
                appointment.Status = AppointmentStatus.Confirmed;
                appointment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}