using HealthCare.Data;
using HealthCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // <-- ADD THIS for SelectListItem
using Microsoft.EntityFrameworkCore;
using System.Linq; // <-- ADD THIS for .Select()
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.PatientCount = await _context.PatientProfiles.CountAsync();
            ViewBag.DoctorCount = await _context.DoctorProfiles.CountAsync();

            // FIX: Calculate Total Revenue from Confirmed Payments
            var totalRevenue = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Completed) // Filter for confirmed payments only
                .SumAsync(p => p.Amount); // Sum the amounts

            ViewBag.TotalRevenue = totalRevenue;

            ViewBag.TotalAppointments = await _context.Appointments.CountAsync();
            ViewBag.PendingPayments = await _context.Payments.CountAsync(p => p.Status == PaymentStatus.Pending);
            return View();
        }

        public async Task<IActionResult> ManagePayments()
        {
            var payments = await _context.Payments
                .Include(p => p.Appointment)
                    .ThenInclude(a => a.Patient)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(payments);
        }

        public async Task<IActionResult> DoctorsList()
        {
            var doctors = await _context.DoctorProfiles
                .Include(d => d.User)
                .OrderBy(d => d.LastName)
                .ToListAsync();
            return View(doctors);
        }

        public async Task<IActionResult> PatientsList()
        {
            var patients = await _context.PatientProfiles
                .Include(p => p.User)
                .OrderBy(p => p.LastName)
                .ToListAsync();
            return View(patients);
        }

        // GET: /Admin/CreateDoctor
        public async Task<IActionResult> CreateDoctor()
        {
            // Load all specialties into a list
            var specialties = await _context.Specialties
                                            .OrderBy(s => s.Name)
                                            .Select(s => new SelectListItem
                                            {
                                                Value = s.SpecialtyID.ToString(),
                                                Text = s.Name
                                            }).ToListAsync();

            // Create the view model and assign the specialty list
            var model = new CreateDoctorViewModel
            {
                SpecialtyList = specialties
            };

            return View(model); // Pass the model to the view
        }

        // POST: /Admin/CreateDoctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDoctor(CreateDoctorViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // If the model is invalid, we MUST reload the specialty list
                // before sending the model back to the view
                model.SpecialtyList = await _context.Specialties
                                             .OrderBy(s => s.Name)
                                             .Select(s => new SelectListItem
                                             {
                                                 Value = s.SpecialtyID.ToString(),
                                                 Text = s.Name
                                             }).ToListAsync();
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Doctor");

                // 1. Create the DoctorProfile
                var doctorProfile = new DoctorProfile
                {
                    DoctorID = user.Id,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    LicenseNumber = model.LicenseNumber,
                    Bio = model.Bio,
                    ConsultationFee = model.ConsultationFee
                };

                // 2. Add the selected specialties (NEW PART)
                if (model.SelectedSpecialtyIds != null)
                {
                    foreach (var specialtyId in model.SelectedSpecialtyIds)
                    {
                        // Add to the navigation property
                        doctorProfile.DoctorSpecialties.Add(new DoctorSpecialty
                        {
                            SpecialtyID = specialtyId
                            // DoctorID will be set by Entity Framework
                        });
                    }
                }

                // 3. Add the profile (with its specialties) to the context
                _context.DoctorProfiles.Add(doctorProfile);

                // 4. Save everything in one transaction
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Doctor account created successfully.";
                return RedirectToAction("DoctorsList");
            }

            // If user creation failed, add errors and reload specialty list
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.SpecialtyList = await _context.Specialties
                                         .OrderBy(s => s.Name)
                                         .Select(s => new SelectListItem
                                         {
                                             Value = s.SpecialtyID.ToString(),
                                             Text = s.Name
                                         }).ToListAsync();
            return View(model);
        }
    }
}
