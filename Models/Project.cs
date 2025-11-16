using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace EMS.Models
{
    public class Project : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du projet est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Nom du Projet")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le taux horaire est obligatoire.")]
        [Range(0.01, 1000, ErrorMessage = "Le taux doit être supérieur à 0.")]
        [Display(Name = "Taux Horaire (DT/h)")]
        [Column(TypeName = "decimal(8, 2)")]
        public decimal HourlyRate { get; set; }

        [Required(ErrorMessage = "La date de début du projet est obligatoire.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date de Début")]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date de Fin Estimée")]
        public DateTime? EndDate { get; set; }

        // --- VALIDATION PERSONNALISÉE ---
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate.HasValue && EndDate.Value < StartDate)
            {
                yield return new ValidationResult(
                     "La date de fin doit être égale ou supérieure à la date de début.",
                    new[] { nameof(EndDate) }
                );
            }

           
        }

        public virtual ICollection<Activity>? Activities { get; set; }
    }
}
