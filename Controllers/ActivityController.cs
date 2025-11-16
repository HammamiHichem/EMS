using EMS.Data;
using EMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging; 
using System.Linq; // Pour .Any()

namespace EMS.Controllers
{
    public class ActivityController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ActivityController> _logger;

        public ActivityController(AppDbContext context, ILogger<ActivityController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Vérification des accès (Utilisateur ou Admin)
        private IActionResult? CheckAccess()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin" && userRole != "Employee") 
            {
                return RedirectToAction("Index", "Home"); 
            }
            return null;
        }
        
        // Utilitaires
        private bool ActivityExists(int id)
        {
            return _context.Activities.Any(e => e.Id == id);
        }
        // ---------------------------------------------------------------------------------------------------

        // GET: Activity/Index
        public async Task<IActionResult> Index()
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            var appDbContext = _context.Activities
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .OrderByDescending(a => a.Date); // Tri par date récente
                
            return View(await appDbContext.ToListAsync());
        }

        // GET: Activity/Create
        public IActionResult Create()
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name");
            ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name"); 
            return View();
        }

        // POST: Activity/Create
// POST: Activity/Create
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create([Bind("Id,EmployeeId,ProjectId,HoursWorked,Date,HourlyRate")] Activity activity) 
{
    // 1. --- LOGIQUE DU TAUX HORAIRE (PRÉPARATION AVANT VALIDATION) ---
    // Nous récupérons et fixons le HourlyRate à partir du Project sélectionné AVANT 
    // d'appeler ModelState.IsValid. Cela satisfait les contraintes [Range(>0)] et [Required].
    
    if (activity.ProjectId != 0)
    {
        // Récupération du taux horaire à partir du projet (AsNoTracking pour la performance)
        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == activity.ProjectId);
        
        if (project != null)
        {
            // Assignation du taux figé à l'activité
            activity.HourlyRate = project.HourlyRate;
            
            // Validation supplémentaire : si le taux du projet est <= 0, on invalide manuellement.
            if (activity.HourlyRate <= 0)
            {
                ModelState.AddModelError(nameof(activity.HourlyRate), "Le taux horaire du projet doit être supérieur à 0 pour enregistrer une activité.");
            }
        }
        else
        {
                    // Si le projet n'est pas trouvé (ID invalide)
                    ModelState.AddModelError(nameof(activity.ProjectId), "Le projet sélectionné n'est pas valide.");
            ModelState.AddModelError(nameof(activity.HourlyRate), "Le taux horaire doit être supérieur à 0.");
        }
    }
    // Si ProjectId est 0 (car non sélectionné), la validation [Required] standard s'appliquera ici.

    // 2. --- VÉRIFICATION FINALE DE VALIDATION ---
    // Si toutes les contraintes (y compris le HourlyRate qui est maintenant fixé) sont satisfaites.
    if (ModelState.IsValid)
    {
        try
        {
            _context.Update(activity);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "L'activité a été modifiée avec succès.";
            return RedirectToAction(nameof(Index)); // Redirection pour éviter la resoumission du formulaire
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ActivityExists(activity.Id)) return NotFound();
            else throw;
        }
        catch (DbUpdateException ex)
        {
            // Gestion des erreurs de base de données
            var innerException = ex.InnerException?.Message ?? ex.Message; 
            _logger.LogError(ex, "Erreur lors de la modification de l'activité. Erreur: {InnerError}", innerException);
            ModelState.AddModelError("", $"Impossible de modifier l'activité. Erreur de base de données : {innerException}.");
            
            // Recharge des SelectLists
            ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name", activity.EmployeeId);
            ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name", activity.ProjectId);
            return View(activity);
        }
    }
    
    // 3. --- RECHARGEMENT DES SELECTLISTS EN CAS D'ÉCHEC ---
    // Nécessaire pour que les listes déroulantes ne soient pas vides si on retourne à la vue
    ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name", activity.EmployeeId);
    ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name", activity.ProjectId);
    return View(activity);
}

        // ---------------------------------------------------------------------------------------------------
        // NOUVELLES ACTIONS POUR CRUD
        // ---------------------------------------------------------------------------------------------------

        // GET: Activity/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var activity = await _context.Activities
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .FirstOrDefaultAsync(m => m.Id == id);
            
            if (activity == null) return NotFound();

            return View(activity);
        }

        // GET: Activity/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var activity = await _context.Activities.FindAsync(id);
            if (activity == null) return NotFound();
            
            // Recharger les listes pour la vue
            ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name", activity.EmployeeId);
            ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name", activity.ProjectId);
            
            return View(activity);
        }

        // POST: Activity/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        // CORRECTION 3: Ajout de HourlyRate au Bind
        public async Task<IActionResult> Edit(int id, [Bind("Id,EmployeeId,ProjectId,HourlyRate,HoursWorked,Date")] Activity activity)
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            if (id != activity.Id) return NotFound();

            // Supprimer la correction préventive inutile ici aussi (if (activity.ProjectId == 0)...)

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(activity);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "L'activité a été modifiée avec succès.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ActivityExists(activity.Id)) return NotFound();
                    else throw;
                }
                catch (DbUpdateException ex)
                {
                    var innerException = ex.InnerException?.Message ?? ex.Message; 
                    _logger.LogError(ex, "Erreur lors de la modification de l'activité. Erreur: {InnerError}", innerException);
                    ModelState.AddModelError("", $"Impossible de modifier l'activité. Erreur de base de données : {innerException}.");
                    
                    // Recharge des SelectLists
                    ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name", activity.EmployeeId);
                    ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name", activity.ProjectId);
                    return View(activity);
                }
                return RedirectToAction(nameof(Index));
            }
            
            // Recharge des SelectLists en cas d'échec de validation
            ViewData["EmployeeId"] = new SelectList(_context.Employees.OrderBy(e => e.Name), "Id", "Name", activity.EmployeeId);
            ViewData["ProjectId"] = new SelectList(_context.Projects.OrderBy(p => p.Name), "Id", "Name", activity.ProjectId);
            return View(activity);
        }

        // GET: Activity/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var activity = await _context.Activities
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .FirstOrDefaultAsync(m => m.Id == id);
            
            if (activity == null) return NotFound();

            return View(activity);
        }

        // POST: Activity/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var accessCheck = CheckAccess();
            if (accessCheck != null) return accessCheck;
            
            var activity = await _context.Activities.FindAsync(id);
            if (activity != null)
            {
                _context.Activities.Remove(activity);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "L'activité a été supprimée avec succès.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}