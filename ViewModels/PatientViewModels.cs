using MedyxHMS.DTOs;
using MedyxHMS.Models;
using System.ComponentModel.DataAnnotations;

// Purpose: Contains application code for PatientViewModels and its related runtime behavior.
namespace MedyxHMS.ViewModels
{
    /// <summary>Countries offered on the patient forms (Pakistan first: the hospitals are in Pakistan).</summary>
    public static class PatientCountries
    {
        public static List<string> All => new List<string>
        {
            "Pakistan", "Afghanistan", "Bangladesh", "China", "India", "Iran", "Saudi Arabia", "United Arab Emirates",
            "United Kingdom", "United States", "Canada", "Australia", "Other"
        };
    }

    public class PatientIndexViewModel
    {
        public IEnumerable<MedyxHMS.DTOs.PatientDto> Patients { get; set; }
        public string SearchTerm { get; set; }
        public int TotalPatients { get; set; }
        public int ActivePatients { get; set; }
        public int InactivePatients { get; set; }
    }

    public class PatientCreateViewModel
    {
        public PatientCreateDto Patient { get; set; }

        /// <summary>The user has looked at the similar records: this is somebody else.</summary>
        public bool AnotherPerson { get; set; }

        // Dropdown options
        public List<string> GenderOptions => new List<string> { "Male", "Female", "Other" };
        public List<string> BloodGroupOptions => new List<string>
        {
            "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
        };
        public List<string> CountryOptions => PatientCountries.All;
    }

    public class PatientEditViewModel
    {
        public MedyxHMS.DTOs.PatientDto CurrentPatient { get; set; }
        public PatientUpdateDto Patient { get; set; }

        // Dropdown options
        public List<string> GenderOptions => new List<string> { "Male", "Female", "Other" };
        public List<string> BloodGroupOptions => new List<string>
        {
            "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
        };
        public List<string> CountryOptions => PatientCountries.All;
    }

    public class PatientDetailsViewModel
    {
        public MedyxHMS.DTOs.PatientDto Patient { get; set; }
        public IEnumerable<AppointmentSummaryDto> RecentAppointments { get; set; }
        public IEnumerable<BillSummaryDto> RecentBills { get; set; }
        public int TotalAppointments { get; set; }
        public int TotalBills { get; set; }
        public decimal TotalAmountPaid { get; set; }
    }

    public class PatientDeleteViewModel
    {
        public MedyxHMS.DTOs.PatientDto Patient { get; set; }
        public bool HasActiveAppointments { get; set; }
        public bool HasUnpaidBills { get; set; }
        public string WarningMessage { get; set; }
    }

    // Supporting DTOs for related data
    public class AppointmentSummaryDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public string Status { get; set; }
        public string AppointmentType { get; set; }
        public string PatientName { get; set; }
        public string DoctorName { get; set; }
    }

    public class BillSummaryDto
    {
        public int Id { get; set; }
        public DateTime BillDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string Description { get; set; }
    }

    public class PatientDashboardViewModel
    {
        public MedyxHMS.DTOs.PatientDto Patient { get; set; }
        public IEnumerable<AppointmentSummaryDto> UpcomingAppointments { get; set; }
        public IEnumerable<BillSummaryDto> PendingBills { get; set; }
        public IEnumerable<MedicalRecord> RecentMedicalRecords { get; set; }
        public IEnumerable<TestResult> RecentTestResults { get; set; }
        public int TotalAppointments { get; set; }
        public int TotalBills { get; set; }
        public decimal TotalAmountDue { get; set; }
        public string WelcomeMessage { get; set; }
        public DateTime CurrentDate { get; set; } = DateTime.Now;
    }
}
