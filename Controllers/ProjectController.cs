using EMS.Data;
using EMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Threading.Tasks;

namespace EMS.Controllers
{
    public class ProjectController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ProjectController> _logger;

        public ProjectController(AppDbContext context, ILogger<ProjectController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // --- Utilitaires ---

        private IActionResult? CheckAdminRole()
        {
            // Vérifie si l'utilisateur est Admin. Sinon, le redirige.
            if (HttpContext.Session.GetString("UserRole") != "Admin")
            {
                // Redirige vers la page d'accueil Admin (ou Employee Index)
                return RedirectToAction("Index", "Admin"); 
            }
            return null;
        }

        private bool ProjectExists(int id)
        {
            return _context.Projects.Any(e => e.Id == id);
        }

        // --- 1. Index (Liste des Projets) ---
        
        public async Task<IActionResult> Index()
        {
            // L'affichage de la liste est souvent accessible à tous les connectés, 
            // mais vous pouvez ajouter CheckAdminRole() si vous souhaitez la restreindre.
            
            var projects = await _context.Projects.ToListAsync();
            return View(projects);
        }

        // --- 2. Details ---

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var project = await _context.Projects.FirstOrDefaultAsync(m => m.Id == id);
            
            if (project == null) return NotFound();

            return View(project);
        }

        // --- 3. Create (GET) ---

        public IActionResult Create()
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            return View();
        }

        // --- 3. Create (POST) ---

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,HourlyRate,StartDate,EndDate")] Project project)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (ModelState.IsValid)
            {
                _context.Add(project);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(project);
        }

        // --- 4. Edit (GET) ---

        public async Task<IActionResult> Edit(int? id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var project = await _context.Projects.FindAsync(id);
            if (project == null) return NotFound();
            
            return View(project);
        }

        // --- 4. Edit (POST) ---

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,HourlyRate,StartDate,EndDate")] Project project)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id != project.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(project);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjectExists(project.Id))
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
            return View(project);
        }

        // --- 5. Delete (GET) ---

        public async Task<IActionResult> Delete(int? id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var project = await _context.Projects.FirstOrDefaultAsync(m => m.Id == id);
            if (project == null) return NotFound();

            return View(project);
        }

        // --- 5. Delete (POST) ---

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            var project = await _context.Projects.FindAsync(id);
            
            if (project != null)
            {
                _context.Projects.Remove(project);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}