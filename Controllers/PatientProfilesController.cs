using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization; // Make sure this is added
using System.Linq; // Needed for AnyAsync

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Patient")] // This controller is for Patients
    public class PatientProfilesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PatientProfilesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: PatientProfiles/MyProfile
        // Checks if profile exists, redirects to Create or Details
        public async Task<IActionResult> MyProfile()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var patientProfile = await _context.PatientProfiles.FindAsync(userId);

            if (patientProfile == null)
            {
                return RedirectToAction(nameof(Create));
            }
            // Pass the loaded profile to the Details view
            return View("Details", patientProfile);
        }

        // GET: PatientProfiles/Details/{id}
        // Shows profile details (only if ID matches logged-in user)
        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            // Security Check: Patient can only view their own profile
            var userId = _userManager.GetUserId(User);
            if (id != userId) return Forbid();

            var patientProfile = await _context.PatientProfiles
                .Include(p => p.User) // Include user details if needed in the view
                .FirstOrDefaultAsync(m => m.PatientID == id);

            if (patientProfile == null) return NotFound();

            return View(patientProfile);
        }

        // GET: PatientProfiles/Create
        // Shows the form to create a new profile
        public IActionResult Create()
        {
            var model = new PatientProfile
            {
                PatientID = _userManager.GetUserId(User)
            };
            return View(model);
        }

        // POST: PatientProfiles/Create
        // Saves the new profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientID,FirstName,LastName,DateOfBirth,Gender,Address,PhoneNumber")] PatientProfile patientProfile)
        {
            var userId = _userManager.GetUserId(User);
            if (patientProfile.PatientID != userId) return Forbid();

            ModelState.Remove("User"); // Exclude navigation property from validation

            if (ModelState.IsValid)
            {
                patientProfile.UpdatedAt = DateTime.UtcNow;
                _context.Add(patientProfile);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(MyProfile)); // Redirect back to show details
            }
            return View(patientProfile); // Return view with errors
        }

        // --- NEW ACTIONS ---

        // GET: PatientProfiles/Edit/{id}
        // Shows the form to edit the profile
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            // Security Check: Patient can only edit their own profile
            var userId = _userManager.GetUserId(User);
            if (id != userId) return Forbid();

            var patientProfile = await _context.PatientProfiles.FindAsync(id);
            if (patientProfile == null) return NotFound();

            return View(patientProfile);
        }

        // POST: PatientProfiles/Edit/{id}
        // Saves the updated profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("PatientID,FirstName,LastName,DateOfBirth,Gender,Address,PhoneNumber")] PatientProfile patientProfile)
        {
            // Security Check 1: Ensure ID from URL matches ID in form data
            if (id != patientProfile.PatientID) return NotFound();

            // Security Check 2: Ensure the ID being edited belongs to the logged-in user
            var userId = _userManager.GetUserId(User);
            if (patientProfile.PatientID != userId) return Forbid();

            ModelState.Remove("User"); // Exclude navigation property

            if (ModelState.IsValid)
            {
                try
                {
                    patientProfile.UpdatedAt = DateTime.UtcNow; // Update timestamp
                    _context.Update(patientProfile);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Basic check if the profile still exists
                    if (!await _context.PatientProfiles.AnyAsync(e => e.PatientID == patientProfile.PatientID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw; // Re-throw the exception if it's unexpected
                    }
                }
                return RedirectToAction(nameof(MyProfile)); // Redirect back to profile details
            }
            return View(patientProfile); // Return view with validation errors
        }
    }
}