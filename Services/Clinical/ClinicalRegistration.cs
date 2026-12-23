namespace MedyxHMS.Services.Clinical
{
    public static class ClinicalRegistration
    {
        public static IServiceCollection AddClinicalServices(this IServiceCollection services)
        {
            services.AddScoped<ClinicalUser>();
            services.AddScoped<ClinicalStore>();
            services.AddScoped<DecisionSupportService>();
            services.AddScoped<RuleGovernanceService>();
            services.AddScoped<MedicineReferenceService>();
            services.AddScoped<Integration.FhirService>();
            services.AddScoped<Integration.FhirAccess>();
            services.AddScoped<ChartService>();
            services.AddScoped<OrderService>();
            services.AddScoped<MedicationAdministrationService>();
            services.AddScoped<ResultReviewService>();
            services.AddScoped<EmergencyService>();
            services.AddScoped<NursingService>();
            services.AddScoped<OperationsService>();
            services.AddScoped<SupplyService>();
            services.AddScoped<RosterService>();
            services.AddHostedService<ClinicalMonitorHostedService>();
            return services;
        }
    }
}
