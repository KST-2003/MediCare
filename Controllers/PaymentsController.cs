using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Threading.Tasks;
using System;
using System.Linq; // Added for Where

namespace HealthCare.Controllers
{
    [Authorize] // Applied authorize to the whole controller
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PaymentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // --- PATIENT ACTIONS ---
        // GET: Payments or Payments/Index
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var payments = await _context.Payments
                .Where(p => p.Appointment.PatientID == userId)
                .Include(p => p.Appointment.Doctor)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(payments);
        }

        // GET: Payments/Pay/5
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Pay(int appointmentId)
        {
            var appointment = await _context.Appointments
               .Include(a => a.Doctor)
               .Include(a => a.Patient)
               .FirstOrDefaultAsync(a => a.AppointmentID == appointmentId);
            if (appointment == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (appointment.PatientID != userId) return Forbid();
            var existingPayment = await _context.Payments
                .FirstOrDefaultAsync(p => p.AppointmentID == appointmentId);
            if (existingPayment != null && existingPayment.Status == PaymentStatus.Completed)
            {
                return RedirectToAction(nameof(Details), new { id = existingPayment.Id });
            }
            var payment = new Payment
            {
                AppointmentID = appointment.AppointmentID,
                Amount = appointment.Doctor.ConsultationFee,
                Appointment = appointment
            };
            return View(payment);
        }

        // POST: Payments/Pay
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Pay([Bind("AppointmentID,Amount,PaymentMethod")] Payment payment)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.AppointmentID == payment.AppointmentID);
            if (appointment == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (appointment.PatientID != userId) return Forbid();
            payment.Amount = appointment.Doctor.ConsultationFee;
            payment.Status = PaymentStatus.Pending; // Status starts as Pending
            payment.TransactionId = $"TEMP-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
            payment.CreatedAt = DateTime.UtcNow;
            payment.UpdatedAt = DateTime.UtcNow;
            ModelState.Remove("Appointment");
            if (ModelState.IsValid)
            {
                var existingPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.AppointmentID == payment.AppointmentID);
                if (existingPayment != null)
                {
                    existingPayment.PaymentMethod = payment.PaymentMethod;
                    existingPayment.Status = PaymentStatus.Pending;
                    existingPayment.TransactionId = payment.TransactionId;
                    existingPayment.UpdatedAt = DateTime.UtcNow;
                    _context.Update(existingPayment);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Details), new { id = existingPayment.Id });
                }
                else
                {
                    _context.Add(payment);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Details), new { id = payment.Id });
                }
            }
            payment.Appointment = appointment;
            return View(payment);
        }

        // GET: Payments/Details/5
        [Authorize(Roles = "Patient,Doctor,Admin")] // Allow multiple roles to view
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var payment = await _context.Payments
                .Include(p => p.Appointment.Doctor)
                .Include(p => p.Appointment.Patient)
                .Include(p => p.Appointment.Clinic)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (payment == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var isDoctorOrAdmin = User.IsInRole("Doctor") || User.IsInRole("Admin");
            if (payment.Appointment.PatientID != userId && !isDoctorOrAdmin)
            {
                if (User.IsInRole("Doctor") && payment.Appointment.DoctorID != userId) return Forbid();
                else if (!User.IsInRole("Admin")) return Forbid();
            }
            return View(payment);
        }


        // --- DOCTOR/ADMIN ACTIONS ---

        // GET: Payments/Manage (List for Doctor/Admin)
        [Authorize(Roles = "Doctor,Admin")] // Authorized for Admin
        public async Task<IActionResult> Manage()
        {
            IQueryable<Payment> paymentsQuery = _context.Payments
               .Include(p => p.Appointment.Patient)
               .Include(p => p.Appointment.Doctor)
               .OrderByDescending(p => p.UpdatedAt);

            // Doctors only see payments related to their appointments
            if (User.IsInRole("Doctor"))
            {
                var userId = _userManager.GetUserId(User);
                paymentsQuery = paymentsQuery.Where(p => p.Appointment.DoctorID == userId);
            }
            // Admins see all payments (no extra filter needed)

            var payments = await paymentsQuery.ToListAsync();
            return View(payments); // Uses Views/Payments/Manage.cshtml
        }


        // POST: Payments/ConfirmPayment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor,Admin")] // Authorized for Admin
        public async Task<IActionResult> ConfirmPayment(int id)
        {
            var payment = await _context.Payments
                .Include(p => p.Appointment) // Needed for security check
                .FirstOrDefaultAsync(p => p.Id == id);
            if (payment == null) return NotFound();

            // Security check for Doctors (Admins bypass this)
            if (User.IsInRole("Doctor"))
            {
                var userId = _userManager.GetUserId(User);
                if (payment.Appointment.DoctorID != userId) return Forbid();
            }

            // Only confirm if it's currently Pending
            if (payment.Status == PaymentStatus.Pending)
            {
                payment.Status = PaymentStatus.Completed;
                payment.TransactionId = payment.TransactionId?.Replace("TEMP-", "CONF-"); // Update temp ID
                payment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Payment {id} confirmed successfully."; // Add feedback
            }
            else
            {
                TempData["WarningMessage"] = $"Payment {id} was already {payment.Status}."; // Add feedback
            }

            return RedirectToAction(nameof(Manage));
        }

        // POST: Payments/MarkAsFailed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor,Admin")] // Authorized for Admin
        public async Task<IActionResult> MarkAsFailed(int id)
        {
            var payment = await _context.Payments
                 .Include(p => p.Appointment) // Needed for security check
                 .FirstOrDefaultAsync(p => p.Id == id);
            if (payment == null) return NotFound();

            // Security check for Doctors (Admins bypass this)
            if (User.IsInRole("Doctor"))
            {
                var userId = _userManager.GetUserId(User);
                if (payment.Appointment.DoctorID != userId) return Forbid();
            }

            // Only mark as failed if it's currently Pending
            if (payment.Status == PaymentStatus.Pending)
            {
                payment.Status = PaymentStatus.Failed;
                payment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Payment {id} marked as Failed."; // Add feedback
            }
            else
            {
                TempData["WarningMessage"] = $"Payment {id} was already {payment.Status}."; // Add feedback
            }

            return RedirectToAction(nameof(Manage));
        }
    }
}