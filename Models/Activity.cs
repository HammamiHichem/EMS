using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EMS.Models
{
    public class Activity
    {
        [Key]
        public int Id { get; set; }

        // --- CLÉS ÉTRANGÈRES ---
        
        [Required(ErrorMessage = "L'employé est obligatoire.")]
        [Display(Name = "Employé")]
        public int EmployeeId { get; set; }
        
        [Required(ErrorMessage = "Le projet est obligatoire.")]
        [Display(Name = "Projet")]
        public int ProjectId { get; set; }

        // --- NOUVEAU CHAMP : TAUX HORAIRE FIGÉ ---
        // Le taux horaire du projet au moment où l'activité est enregistrée.
        // Cela permet de calculer le coût même si le taux du projet est modifié plus tard.
        [Required(ErrorMessage = "Le taux horaire est obligatoire.")]
        [Display(Name = "Taux Horaire (DT/h)")]
        //[Range(0.01, 1000, ErrorMessage = "Le taux doit être supérieur à 0.")]
        [Column(TypeName = "decimal(6, 2)")] // Format monétaire pour la devise
        public decimal HourlyRate { get; set; } // <--- AJOUT CRITIQUE

        // --- CHAMP CORRIGÉ : HEURES TRAVAILLÉES (INT) ---
        
        [Required(ErrorMessage = "Le nombre d'heures est obligatoire.")]
        // Changement de type et de validation pour forcer l'entier
        [Range(1, 1000, ErrorMessage = "Les heures doivent être comprises entre 1 et 1000.")] 
        [Display(Name = "Heures Travaillées")]
        public int HoursWorked { get; set; } // <--- CHANGÉ EN INT

        // --- DATE ---
        
        [Required(ErrorMessage = "La date est obligatoire.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date")]
        public DateTime Date { get; set; } = DateTime.Today;

        // --- PROPRIÉTÉS DE NAVIGATION ---
        
        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }
        
        [ForeignKey("ProjectId")]
        public Project? Project { get; set; }
    }
}