using System;

namespace EMS.Models
{
    // Ce modèle de DTO (Data Transfer Object) est utilisé uniquement pour formater les données.
    public class ActivityReport
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public double HoursWorked { get; set; }
        
        // NOUVEAU : Taux horaire du projet
        public double HourlyRate { get; set; } 
        
        // NOUVEAU : Coût total de cette ligne d'activité (HoursWorked * HourlyRate)
        public double TotalCost { get; set; } 
        
        public DateTime Date { get; set; }
    }
}