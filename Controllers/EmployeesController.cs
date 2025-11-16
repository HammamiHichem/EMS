using EMS.Data;
using EMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using System.Collections.Generic;
using System;

namespace EMS.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<EmployeeController> _logger; 

        public EmployeeController(AppDbContext context, IWebHostEnvironment env, ILogger<EmployeeController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // --- DÉBUT UTILITAIRES PRIVÉS ---

        private IActionResult? CheckAdminRole()
        {
            if (HttpContext.Session.GetString("UserRole") != "Admin")
            {
                return RedirectToAction("Index", "Admin"); 
            }
            return null;
        }

        private void DeleteFile(string? filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            var fullPath = Path.Combine(_env.WebRootPath, filePath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
            
            if (System.IO.File.Exists(fullPath))
            {
                try 
                { 
                    System.IO.File.Delete(fullPath); 
                } 
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la suppression du fichier: {Path}", fullPath);
                }
            }
        }

        private async Task<string?> HandleFileUpload(IFormFile file, string folderName, string[] allowedExtensions)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("", $"Type de fichier '{extension}' non autorisé. Autorisé : {string.Join(", ", allowedExtensions)}");
                return null;
            }

            const int maxFileSize = 5 * 1024 * 1024;
            if (file.Length > maxFileSize)
            {
                ModelState.AddModelError("", "La taille du fichier ne doit pas dépasser 5 Mo.");
                return null;
            }

            var uploadFolder = Path.Combine(_env.WebRootPath, "uploads", folderName);
            Directory.CreateDirectory(uploadFolder);

            var safeFileName = Path.GetFileName(file.FileName); 
            var uniqueFileName = Guid.NewGuid().ToString() + "_" + safeFileName;
            var filePath = Path.Combine(uploadFolder, uniqueFileName);

            try
            {
                using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'upload du fichier {FileName}.", file.FileName);
                ModelState.AddModelError("", "Erreur lors de l'enregistrement du fichier sur le serveur.");
                return null;
            }

            return $"/uploads/{folderName}/{uniqueFileName}";
        }

        private bool EmployeeExists(int id) => _context.Employees.Any(e => e.Id == id);
        // --- FIN UTILITAIRES PRIVÉS ---


        // --- DÉBUT ACTIONS CRUD (Laissé en l'état) ---

        public async Task<IActionResult> Index()
        {
            return View(await _context.Employees.ToListAsync());
        }

        public IActionResult Create()
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            return View();
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee, IFormFile? PhotoFile, IFormFile? CvFile)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;
            
            if (!TryValidateModel(employee)) return View(employee);
            
            if (await _context.Employees.AnyAsync(e => e.Email == employee.Email))
            {
                ModelState.AddModelError("Email", "Cet email existe déjà.");
                return View(employee);
            }
            
            string? photoPath = null;
            string? cvPath = null;
            bool uploadFailed = false;

            if (PhotoFile != null)
            {
                photoPath = await HandleFileUpload(PhotoFile, "photos", new[] { ".jpg", ".jpeg", ".png" });
                if (photoPath == null) uploadFailed = true;
            }

            if (!uploadFailed && CvFile != null)
            {
                cvPath = await HandleFileUpload(CvFile, "cvs", new[] { ".pdf" });
                if (cvPath == null) uploadFailed = true;
            }
            
            if (uploadFailed)
            {
                DeleteFile(photoPath);
                DeleteFile(cvPath);
                return View(employee);
            }
            
            employee.PhotoPath = photoPath;
            employee.CvPath = cvPath;

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(employee);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException dbEx) 
                {
                    _logger.LogError(dbEx, "DbUpdateException lors de la création de l'employé: {Email}", employee.Email);
                    DeleteFile(employee.PhotoPath);
                    DeleteFile(employee.CvPath);
                    ModelState.AddModelError("", "Erreur d'enregistrement en base de données. Vérifiez que toutes les données obligatoires sont au bon format.");
                    return View(employee);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur inattendue lors de la création de l'employé: {Email}", employee.Email);
                    DeleteFile(employee.PhotoPath);
                    DeleteFile(employee.CvPath);
                    ModelState.AddModelError("", "Erreur interne. Veuillez réessayer.");
                    return View(employee);
                }
            }
            DeleteFile(employee.PhotoPath);
            DeleteFile(employee.CvPath);
            return View(employee);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Employee employee, IFormFile? PhotoFile, IFormFile? CvFile)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id != employee.Id) return NotFound();

            var existingEmployee = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (existingEmployee == null) return NotFound();

            if (await _context.Employees.AnyAsync(e => e.Email == employee.Email && e.Id != employee.Id))
            {
                ModelState.AddModelError("Email", "Cet email est déjà utilisé par un autre employé.");
                return View(employee);
            }

            employee.PhotoPath = existingEmployee.PhotoPath;
            employee.CvPath = existingEmployee.CvPath;
            
            bool uploadFailed = false;

            if (PhotoFile != null)
            {
                var newPhotoPath = await HandleFileUpload(PhotoFile, "photos", new[] { ".jpg", ".jpeg", ".png" });
                if (newPhotoPath == null) uploadFailed = true; 
                else
                {
                    DeleteFile(existingEmployee.PhotoPath);
                    employee.PhotoPath = newPhotoPath; 
                }
            }

            if (!uploadFailed && CvFile != null)
            {
                var newCvPath = await HandleFileUpload(CvFile, "cvs", new[] { ".pdf" });
                if (newCvPath == null) uploadFailed = true; 
                else
                {
                    DeleteFile(existingEmployee.CvPath);
                    employee.CvPath = newCvPath; 
                }
            }
            
            if (uploadFailed)
            {
                return View(employee);
            }

            _context.Entry(employee).State = EntityState.Modified;

            if (ModelState.IsValid)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id)) return NotFound();
                    throw;
                }
                catch (DbUpdateException dbEx)
                {
                    _logger.LogError(dbEx, "DbUpdateException lors de la modification de l'employé ID {Id}: {Email}", employee.Id, employee.Email);
                    ModelState.AddModelError("", "Erreur d'enregistrement en base de données lors de la modification. Vérifiez les contraintes.");
                    return View(employee);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur inattendue lors de la modification de l'employé ID {Id}: {Email}", employee.Id, employee.Email);
                    ModelState.AddModelError("", "Erreur interne. Veuillez réessayer.");
                    return View(employee);
                }
            }
            
            return View(employee);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            if (id == null) return NotFound();

            var employee = await _context.Employees.FirstOrDefaultAsync(m => m.Id == id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            var employee = await _context.Employees.FindAsync(id);
            if (employee != null)
            {
                DeleteFile(employee.PhotoPath);
                DeleteFile(employee.CvPath);

                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult ViewPdf(int id)
        {
            var employee = _context.Employees.Find(id);
            if (employee == null || string.IsNullOrEmpty(employee.CvPath)) return NotFound();

            var filePath = Path.Combine(_env.WebRootPath, employee.CvPath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
            
            var normalizedPath = Path.GetFullPath(filePath);
            var webRootPath = Path.GetFullPath(_env.WebRootPath);

            if (!normalizedPath.StartsWith(webRootPath) || !System.IO.File.Exists(filePath)) 
                return NotFound();

            return PhysicalFile(filePath, "application/pdf");
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (employee == null) return NotFound();

            return View(employee);
        }
        
        // --- FIN ACTIONS CRUD ---


        // -----------------------------------------------------------------------
        // NOUVELLE ACTION POUR LA GÉNÉRATION DE RAPPORT EXCEL (CORRIGÉE)
        // -----------------------------------------------------------------------

        public async Task<IActionResult> GenerateReport()
        {
            var accessCheck = CheckAdminRole();
            if (accessCheck != null) return accessCheck;

            _logger.LogInformation("Génération du rapport d'activité Excel demandée.");

            try
            {
                // 1. Récupération des données du modèle d'activité (maintenant avec Taux et Coût calculés)
                var activities = await GetEmployeeActivityDataAsync();

                if (activities == null || !activities.Any())
                {
                    TempData["ErrorMessage"] = "Aucune donnée d'activité trouvée pour générer le rapport.";
                    return RedirectToAction(nameof(Index)); 
                }

                // 2. Création du classeur Excel avec ClosedXML
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Rapport d'Activité");

                    // Entêtes (Ligne 1) - MISE À JOUR pour inclure Taux et Coût
                    worksheet.Cell(1, 1).Value = "ID Act.";
                    worksheet.Cell(1, 2).Value = "Nom de l'Employé";
                    worksheet.Cell(1, 3).Value = "Nom du Projet"; // Nom corrigé
                    worksheet.Cell(1, 4).Value = "Heures Trav.";
                    worksheet.Cell(1, 5).Value = "Taux Horaire (DT)"; // NOUVEAU
                    worksheet.Cell(1, 6).Value = "Coût Total (DT)"; // NOUVEAU
                    worksheet.Cell(1, 7).Value = "Date"; // Décalé
                    worksheet.Row(1).Style.Font.SetBold();

                    // Remplissage des données
                    int row = 2;
                    foreach (var activity in activities)
                    {
                        worksheet.Cell(row, 1).Value = activity.Id;
                        worksheet.Cell(row, 2).Value = activity.EmployeeName;
                        worksheet.Cell(row, 3).Value = activity.ProjectName;
                        worksheet.Cell(row, 4).Value = activity.HoursWorked;
                        
                        // Taux horaire formaté
                        worksheet.Cell(row, 5).Value = activity.HourlyRate; 
                        worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00"; 
                        
                        // Coût total formaté
                        worksheet.Cell(row, 6).Value = activity.TotalCost;
                        worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";

                        worksheet.Cell(row, 7).Value = activity.Date.ToString("yyyy-MM-dd");
                        row++;
                    }
                    
                    // Mise en forme
                    worksheet.ColumnsUsed().AdjustToContents();
                    worksheet.SheetView.FreezeRows(1);

                    // 3. Renvoi du fichier via un MemoryStream
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            $"Rapport_Activite_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération du rapport Excel.");
                TempData["ErrorMessage"] = "Erreur interne lors de la création du rapport. Veuillez contacter l'administrateur.";
                return RedirectToAction(nameof(Index)); 
            }
        }

        // -----------------------------------------------------------------------
        // MÉTHODE MISE À JOUR : RÉCUPÉRATION DES DONNÉES D'ACTIVITÉ RÉELLES (CORRIGÉE)
        // -----------------------------------------------------------------------
        
        /// <summary>
        /// Interroge la base de données pour récupérer les données d'activité réelles
        /// en joignant les tables Activity, Employees et Projects.
        /// </summary>
        private async Task<List<ActivityReport>> GetEmployeeActivityDataAsync()
        {
            try
            {
                var activities = await _context.Activities
                    // Inclure les entités Employee et Project pour pouvoir y accéder
                    .Include(a => a.Employee)
                    .Include(a => a.Project)
                    // Assurez-vous que l'employé et le projet sont liés (non nuls)
                    .Where(a => a.Employee != null && a.Project != null) 
                    .Select(a => new ActivityReport 
                    {
                        Id = a.Id,
                        EmployeeName = a.Employee!.Name, 
                        ProjectName = a.Project!.Name,   // CORRECTION : Accède au nom via l'objet Project
                        HoursWorked = (double)a.HoursWorked,
                        HourlyRate = (double)a.Project!.HourlyRate, // Récupération du taux horaire
                        TotalCost = (double)a.HoursWorked * (double)a.Project!.HourlyRate, // Calcul du coût
                        Date = a.Date
                    })
                    .ToListAsync();

                return activities;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur CRITIQUE lors de la récupération des données d'activité depuis la DB.");
                return new List<ActivityReport>(); 
            }
        }
    }
}