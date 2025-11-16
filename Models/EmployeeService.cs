using System.Net.Http.Json;
using EMS.Models;

namespace EMS.Services
{
    public interface IEmployeeService
    {
        // Méthodes de lecture
        Task<List<Employee>> GetEmployeesAsync();
        Task<Employee?> GetEmployeeByIdAsync(int id);

        // Méthodes d'écriture (CRUD)
        Task CreateEmployeeAsync(Employee employee);
        Task UpdateEmployeeAsync(Employee employee);
        Task DeleteEmployeeAsync(int id);
    }

    public class EmployeeService : IEmployeeService
    {
        private readonly HttpClient _httpClient;

        public EmployeeService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // 🔹 Récupérer tous les employés
        public async Task<List<Employee>> GetEmployeesAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<Employee>>("api/employees") 
                   ?? new List<Employee>();
        }

        // 🔹 Récupérer un employé par son ID (utile pour Details et Edit)
        public async Task<Employee?> GetEmployeeByIdAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<Employee>($"api/employees/{id}");
        }

        // 🔹 Créer un nouvel employé
        public async Task CreateEmployeeAsync(Employee employee)
        {
            await _httpClient.PostAsJsonAsync("api/employees", employee);
        }

        // 🔹 Mettre à jour un employé existant
        public async Task UpdateEmployeeAsync(Employee employee)
        {
            await _httpClient.PutAsJsonAsync($"api/employees/{employee.Id}", employee);
        }

        // 🔹 Supprimer un employé
        public async Task DeleteEmployeeAsync(int id)
        {
            await _httpClient.DeleteAsync($"api/employees/{id}");
        }

        // 🔹 URL fictive pour le PDF (à remplacer par ton endpoint réel)
        public string GetPdfReportUrl()
        {
            return "/api/reports/employee-list-pdf";
        }
    }
}
