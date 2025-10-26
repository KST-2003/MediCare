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
    [Authorize]
    public class ConsultationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ConsultationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Consultations
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var isDoctor = User.IsInRole("Doctor");
            var isPatient = User.IsInRole("Patient");

            IQueryable<Consultation> consultations;

            var baseQuery = _context.Consultations
                .Include(c => c.Appointment)
                    .ThenInclude(a => a.Doctor)
                .Include(c => c.Appointment)
                    .ThenInclude(a => a.Patient);

            if (isDoctor)
            {
                consultations = baseQuery.Where(c => c.Appointment.DoctorID == user.Id);
            }
            else if (isPatient)
            {
                consultations = baseQuery.Where(c => c.Appointment.PatientID == user.Id);
            }
            else
            {
                return Forbid();
            }

            return View(await consultations.OrderByDescending(c => c.CreatedAt).ToListAsync());
        }

        // GET: Consultations/Create/5
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Create(int? id)
        {
            if (id == null) return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.AppointmentID == id);

            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            var existingConsultation = await _context.Consultations
                .FirstOrDefaultAsync(c => c.AppointmentID == id);

            if (existingConsultation != null)
            {
                return RedirectToAction(nameof(Edit), new { id = existingConsultation.Id });
            }

            var consultation = new Consultation
            {
                AppointmentID = appointment.AppointmentID,
                Appointment = appointment
            };

            return View(consultation);
        }

        // POST: Consultations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Create([Bind("AppointmentID,Notes,Prescription")] Consultation consultation)
        {
            var appointment = await _context.Appointments.FindAsync(consultation.AppointmentID);
            if (appointment == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (appointment.DoctorID != userId) return Forbid();

            var existingConsultation = await _context.Consultations
                .FirstOrDefaultAsync(c => c.AppointmentID == consultation.AppointmentID);

            if (existingConsultation != null)
            {
                ModelState.AddModelError("", "A consultation for this appointment already exists.");
            }

            ModelState.Remove("Appointment");

            if (ModelState.IsValid)
            {
                consultation.CreatedAt = DateTime.UtcNow;
                consultation.UpdatedAt = DateTime.UtcNow;
                _context.Add(consultation);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), "Consultations");
            }

            consultation.Appointment = appointment;
            return View(consultation);
        }

        // GET: Consultations/Edit/5
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var consultation = await _context.Consultations
                .Include(c => c.Appointment.Patient)
                .Include(c => c.Appointment.Doctor)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (consultation == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (consultation.Appointment.DoctorID != userId) return Forbid();

            return View(consultation);
        }

        // POST: Consultations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Notes,Prescription")] Consultation consultation)
        {
            if (id != consultation.Id)
            {
                return NotFound();
            }

            var originalConsultation = await _context.Consultations
                .Include(c => c.Appointment)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (originalConsultation == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (originalConsultation.Appointment.DoctorID != userId)
            {
                return Forbid();
            }

            ModelState.Remove("AppointmentID");
            ModelState.Remove("Appointment");

            if (ModelState.IsValid)
            {
                try
                {
                    originalConsultation.Notes = consultation.Notes;
                    originalConsultation.Prescription = consultation.Prescription;
                    originalConsultation.UpdatedAt = DateTime.UtcNow;

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Consultations.Any(e => e.Id == consultation.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            consultation.Appointment = originalConsultation.Appointment;
            return View(consultation);
        }

        // --- NEW ACTION FOR THE MODAL ---
        // GET: Consultations/GetConsultationDetailsAsJson
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> GetConsultationDetailsAsJson(int id)
        {
            var userId = _userManager.GetUserId(User);

            var consultation = await _context.Consultations
                .Include(c => c.Appointment.Doctor)
                .Where(c => c.AppointmentID == id)
                .FirstOrDefaultAsync();

            if (consultation == null)
            {
                return NotFound(new { message = "No consultation notes found for this appointment." });
            }

            // Security check: Is this the correct patient?
            if (consultation.Appointment.PatientID != userId)
            {
                return Forbid();
            }

            // Return a simple object with only the data we need
            return Ok(new
            {
                doctorName = $"Dr. {consultation.Appointment.Doctor.FirstName} {consultation.Appointment.Doctor.LastName}",
                appointmentDate = consultation.Appointment.AppointmentDate.ToString("yyyy-MM-dd"),
                notes = consultation.Notes,
                prescription = consultation.Prescription
            });
        }
    }
}