using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System.Linq;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Doctor")]
    public class SchedulesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SchedulesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Schedules (My Schedules)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // Get all schedules ONLY for the logged-in doctor
            var schedules = await _context.Schedules
                .Where(s => s.DoctorID == userId)
                .Include(s => s.Clinic) // Show the clinic name
                .OrderBy(s => s.ScheduleDate)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return View(schedules);
        }

        // GET: Schedules/Create
        public IActionResult Create()
        {
            // Pass a list of clinics to the view for a dropdown
            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name");
            return View();
        }

        // POST: Schedules/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ClinicID,ScheduleDate,StartTime,EndTime")] Schedule schedule)
        {
            var userId = _userManager.GetUserId(User);
            schedule.DoctorID = userId; // Set the DoctorID to the logged-in user

            // --- VALIDATION FIXES ---

            // 1. Correctly compare DateOnly with today's date
            if (schedule.ScheduleDate < DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("ScheduleDate", "You cannot schedule availability for a past date.");
            }

            if (schedule.StartTime >= schedule.EndTime)
            {
                ModelState.AddModelError("EndTime", "The end time must be after the start time.");
            }

            // 2. Prevent duplicate schedules (using DateOnly directly)
            var existingSchedule = await _context.Schedules.AnyAsync(s =>
                s.DoctorID == userId &&
                s.ScheduleDate == schedule.ScheduleDate &&
                s.StartTime == schedule.StartTime &&
                s.EndTime == schedule.EndTime);

            if (existingSchedule)
            {
                ModelState.AddModelError("", "This exact time slot is already scheduled.");
            }

            // --- END VALIDATION FIXES ---


            // Remove navigation properties from validation
            ModelState.Remove("Doctor");
            ModelState.Remove("Clinic");

            // FIX: Remove the ModelState error for DoctorID since we set it manually from the user context.
            ModelState.Remove("DoctorID");

            if (ModelState.IsValid)
            {
                schedule.CreatedAt = DateTime.UtcNow;
                schedule.UpdatedAt = DateTime.UtcNow;
                _context.Add(schedule);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // If invalid, rebuild the dropdown and return the view
            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name", schedule.ClinicID);
            return View(schedule);
        }

        // GET: Schedules/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var schedule = await _context.Schedules.FindAsync(id);
            if (schedule == null) return NotFound();

            // Security Check: Is this schedule owned by the logged-in doctor?
            var userId = _userManager.GetUserId(User);
            if (schedule.DoctorID != userId)
            {
                return Forbid();
            }

            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name", schedule.ClinicID);
            return View(schedule);
        }

        // POST: Schedules/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ScheduleID,DoctorID,ClinicID,ScheduleDate,StartTime,EndTime")] Schedule schedule)
        {
            if (id != schedule.ScheduleID) return NotFound();

            // Security Check: Is this schedule owned by the logged-in doctor?
            var userId = _userManager.GetUserId(User);
            if (schedule.DoctorID != userId)
            {
                // Retrieve the original DoctorID from the database if the user attempts to overwrite it
                var existingSchedule = await _context.Schedules.AsNoTracking().FirstOrDefaultAsync(s => s.ScheduleID == id);
                if (existingSchedule == null || existingSchedule.DoctorID != userId)
                {
                    return Forbid();
                }
                // If it passes the check, ensure the original DoctorID is preserved for the update
                schedule.DoctorID = existingSchedule.DoctorID;
            }

            // --- VALIDATION FIXES ---

            // 1. Correctly compare DateOnly with today's date
            if (schedule.ScheduleDate < DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("ScheduleDate", "You cannot schedule availability for a past date.");
            }

            if (schedule.StartTime >= schedule.EndTime)
            {
                ModelState.AddModelError("EndTime", "The end time must be after the start time.");
            }

            // 2. Prevent duplicate schedules (excluding the schedule being edited)
            var existingSchedules = await _context.Schedules.AnyAsync(s =>
                s.DoctorID == userId &&
                s.ScheduleID != id && // Exclude the current schedule being edited
                s.ScheduleDate == schedule.ScheduleDate &&
                s.StartTime == schedule.StartTime &&
                s.EndTime == schedule.EndTime);

            if (existingSchedules)
            {
                ModelState.AddModelError("", "This exact time slot is already scheduled for another record.");
            }

            // --- END VALIDATION FIXES ---

            ModelState.Remove("Doctor");
            ModelState.Remove("Clinic");

            // NOTE: No need to remove DoctorID ModelState error here, 
            // as it should be present in the hidden fields for the Edit POST.

            if (ModelState.IsValid)
            {
                try
                {
                    schedule.UpdatedAt = DateTime.UtcNow;
                    // Ensure CreatedAt is not zeroed out or overwritten
                    _context.Entry(schedule).Property(x => x.CreatedAt).IsModified = false;
                    _context.Update(schedule);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Schedules.Any(e => e.ScheduleID == schedule.ScheduleID))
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

            ViewData["ClinicID"] = new SelectList(_context.Clinics, "ClinicID", "Name", schedule.ClinicID);
            return View(schedule);
        }

        // GET: Schedules/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var schedule = await _context.Schedules
                .Include(s => s.Clinic)
                .FirstOrDefaultAsync(m => m.ScheduleID == id);

            if (schedule == null) return NotFound();

            // Security Check
            var userId = _userManager.GetUserId(User);
            if (schedule.DoctorID != userId)
            {
                return Forbid();
            }

            return View(schedule);
        }

        // POST: Schedules/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var schedule = await _context.Schedules.FindAsync(id);
            if (schedule == null) return NotFound();

            // Security Check
            var userId = _userManager.GetUserId(User);
            if (schedule.DoctorID != userId)
            {
                return Forbid();
            }

            _context.Schedules.Remove(schedule);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
