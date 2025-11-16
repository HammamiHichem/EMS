using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EMS.Models
{
    public class Employee
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom est requis.")]
        [StringLength(200, ErrorMessage = "Le nom ne peut excéder 200 caractères.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est requis.")]
        [EmailAddress(ErrorMessage = "Format d'email invalide.")]
        [StringLength(100, ErrorMessage = "L'email ne peut excéder 100 caractères.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le poste est requis.")]
        [StringLength(100, ErrorMessage = "Le poste ne peut excéder 100 caractères.")]
        public string Position { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le salaire est requis.")]
        [Range(0.01, 1000000.00, ErrorMessage = "Le salaire doit être positif et ne peut dépasser 1,000,000.")]
        [DataType(DataType.Currency)] // Ajouté pour un meilleur rendu côté vue
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Salary { get; set; }

        [Required(ErrorMessage = "La date d'embauche est requise.")]
        [DataType(DataType.Date)]
        public DateTime HireDate { get; set; }

        public string? PhotoPath { get; set; }
        public string? CvPath { get; set; }
    }
}