using Microsoft.AspNetCore.Mvc;

namespace EMS.Controllers
{
    public class AdminController : Controller
    {
        // 🔹 Liste des admins codés en dur
        private readonly List<(string Email, string Password)> Admins = new()
        {
            ("admin@ems.com", "Admin123!"),
            ("superadmin@ems.com", "Super123!") // Ajouter d'autres admins ici si nécessaire
        };

        // 🔹 Page principale : Connexion
        [HttpGet]
        public IActionResult Index()
        {
            // Si l'utilisateur est déjà connecté en tant qu'admin, rediriger vers le tableau de bord
            if (HttpContext.Session.GetString("UserRole") == "Admin")
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // 🔹 Connexion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.LoginError = "Veuillez saisir l'email et le mot de passe.";
                return View("Index");
            }

            // Vérifie si les identifiants correspondent à un admin codé
            var admin = Admins.FirstOrDefault(a => a.Email == email && a.Password == password);

            if (admin != default)
            {
                // Enregistrer le rôle admin dans la session
                HttpContext.Session.SetString("UserRole", "Admin");
                HttpContext.Session.SetString("AdminEmail", admin.Email);

                // Redirection vers le tableau de bord (Home ou Employee)
                return RedirectToAction("Index", "Home");
            }

            ViewBag.LoginError = "Identifiants incorrects.";
            return View("Index");
        }

        // 🔹 Déconnexion
        public IActionResult Logout()
        {
            // Supprimer toutes les informations de session
            HttpContext.Session.Clear();

            // Rediriger vers la page de connexion
            return RedirectToAction("Index");
        }
    }
}
