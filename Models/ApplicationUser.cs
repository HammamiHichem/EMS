using Microsoft.AspNetCore.Identity;

namespace EMS.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Tu peux ajouter des champs supplémentaires si besoin
        public string FullName { get; set; } = string.Empty;
    }
}
