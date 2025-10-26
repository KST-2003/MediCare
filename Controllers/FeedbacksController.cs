using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace HealthCare.Controllers
{
    [Authorize]
    public class FeedbacksController : Controller // Ensure name is FeedbacksController
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FeedbacksController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // --- PATIENT ACTION ---
        // GET: Feedbacks/Create
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            var myDoctorIds = await _context.Appointments
                .Where(a => a.PatientID == userId && (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Completed)) // Allow feedback for completed too
                .Select(a => a.DoctorID)
                .Distinct()
                .ToListAsync();
            var myDoctors = await _context.DoctorProfiles
                .Where(dp => myDoctorIds.Contains(dp.DoctorID))
                .ToListAsync();
            var doctorsList = myDoctors.Select(d => new {
                d.DoctorID,
                FullName = d.FirstName + " " + d.LastName
            });
            ViewBag.DoctorID = new SelectList(doctorsList, "DoctorID", "FullName");
            var model = new Feedback { PatientID = userId };
            return View(model);
        }

        // POST: Feedbacks/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create([Bind("DoctorID,Rating,Message")] Feedback feedback)
        {
            var userId = _userManager.GetUserId(User);
            feedback.PatientID = userId;
            feedback.CreatedAt = DateTime.UtcNow;

            ModelState.Remove("Patient");
            ModelState.Remove("Doctor");
            ModelState.Remove("Appointment");
            ModelState.Remove("PatientID");

            if (ModelState.IsValid)
            {
                _context.Add(feedback);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Thank you for your feedback!"; // Add success message
                return RedirectToAction("Index", "Home");
            }

            // Rebuild ViewBag if invalid
            var myDoctorIds = await _context.Appointments
               .Where(a => a.PatientID == userId && (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Completed))
               .Select(a => a.DoctorID)
               .Distinct().ToListAsync();
            var myDoctors = await _context.DoctorProfiles
                .Where(dp => myDoctorIds.Contains(dp.DoctorID))
                .ToListAsync();
            var doctorsList = myDoctors.Select(d => new {
                d.DoctorID,
                FullName = d.FirstName + " " + d.LastName
            });
            ViewBag.DoctorID = new SelectList(doctorsList, "DoctorID", "FullName", feedback.DoctorID);

            return View(feedback);
        }

        // --- DOCTOR ACTION ---
        // GET: Feedbacks/MyFeedback
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> MyFeedback()
        {
            var userId = _userManager.GetUserId(User);

            var feedbackList = await _context.Feedbacks
                .Where(f => f.DoctorID == userId) // Filter by logged-in doctor
                .Include(f => f.Patient) // Include patient details
                .OrderByDescending(f => f.CreatedAt) // Show newest first
                .ToListAsync();

            return View(feedbackList);
        }
    }
}