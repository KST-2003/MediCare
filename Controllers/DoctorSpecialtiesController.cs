using HealthCare.Data;
using HealthCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace HealthCare.Controllers
{
    [Authorize(Roles = "Doctor")]
    public class DoctorSpecialtiesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DoctorSpecialtiesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: DoctorSpecialties
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var specialties = await _context.DoctorSpecialties
                .Include(ds => ds.Specialty)
                .Where(ds => ds.DoctorID == userId)
                .ToListAsync();
            return View(specialties);
        }
    }
}