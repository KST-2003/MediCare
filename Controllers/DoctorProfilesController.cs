using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Doctor")]
    public class DoctorProfilesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DoctorProfilesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: MyProfile
        public async Task<IActionResult> MyProfile()
        {
            var userId = _userManager.GetUserId(User);
            var doctorProfile = await _context.DoctorProfiles
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorID == userId);
            if (doctorProfile == null)
            {
                return View("Create");
            }
            return View(doctorProfile);
        }

        // GET: MyProfile/Edit
        public async Task<IActionResult> Edit()
        {
            var userId = _userManager.GetUserId(User);
            var doctorProfile = await _context.DoctorProfiles
                .FirstOrDefaultAsync(d => d.DoctorID == userId);
            if (doctorProfile == null)
            {
                return NotFound();
            }
            return View(doctorProfile);
        }

        // POST: MyProfile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DoctorProfile doctorProfile)
        {
            var userId = _userManager.GetUserId(User);
            if (doctorProfile.DoctorID != userId)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingProfile = await _context.DoctorProfiles
                        .FirstOrDefaultAsync(d => d.DoctorID == userId);
                    if (existingProfile == null)
                    {
                        return NotFound();
                    }

                    existingProfile.FirstName = doctorProfile.FirstName;
                    existingProfile.LastName = doctorProfile.LastName;
                    existingProfile.LicenseNumber = doctorProfile.LicenseNumber;
                    existingProfile.Bio = doctorProfile.Bio;
                    existingProfile.ConsultationFee = doctorProfile.ConsultationFee;
                    existingProfile.UpdatedAt = DateTime.UtcNow;

                    _context.Update(existingProfile);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DoctorProfileExists(userId))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(MyProfile));
            }
            return View(doctorProfile);
        }

        // GET: MyProfile/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: MyProfile/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorProfile doctorProfile)
        {
            var userId = _userManager.GetUserId(User);
            if (ModelState.IsValid)
            {
                doctorProfile.DoctorID = userId;
                doctorProfile.UpdatedAt = DateTime.UtcNow;
                _context.Add(doctorProfile);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(MyProfile));
            }
            return View(doctorProfile);
        }

        private bool DoctorProfileExists(string id)
        {
            return _context.DoctorProfiles.Any(e => e.DoctorID == id);
        }
    }
}