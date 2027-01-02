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
            services.AddScoped<NationalDataService>();
            services.AddScoped<Integration.FhirAccess>();
            services.AddScoped<Integration.LabDeviceService>();
            services.AddScoped<Integration.PacsService>();
            services.AddScoped<Integration.TelemedicineService>();
            services.AddScoped<Integration.OnlinePaymentService>();
            services.AddScoped<Integration.ClaimExchangeService>();
            services.AddHostedService<Integration.OnlinePaymentWorker>();
            services.AddTransient<Integration.PaymentSimulatorHandler>();
            services.AddHttpClient(Implementations.PaymentGatewayService.HttpName, c => c.Timeout = TimeSpan.FromSeconds(20)).AddHttpMessageHandler<Integration.PaymentSimulatorHandler>();
            services.AddHostedService<Integration.LabDeviceListener>();
            // The PACS answers directly: a redirect could carry the sign-in elsewhere.
            services.AddHttpClient("pacs").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            services.AddScoped<ChartService>();
            services.AddScoped<GrowthService>();
            services.AddScoped<CareDecisionService>();
            services.AddScoped<DoseLimitService>();
            services.AddScoped<DietService>();
            services.AddScoped<BedForecastService>();
            services.AddScoped<LedgerService>();
            services.AddScoped<TestChargeService>();
            services.AddSingleton<DraftQueue>();
            services.AddScoped<DraftService>();
            services.AddHostedService<DraftWorker>();
            services.AddScoped<OrderService>();
            services.AddScoped<OrderSetService>();
            services.AddScoped<PrescriptionSafetyService>();
            services.AddScoped<MicrobiologyService>();
            services.AddScoped<PatientSmsService>();
            services.AddScoped<WaitingListService>();
            services.AddScoped<PortalAccessService>();
            services.AddScoped<PortalPerson>();
            services.AddScoped<PatientMessageService>();
            services.AddHostedService<WaitingListWorker>();
            services.AddScoped<SecondPersonCheck>();
            services.AddScoped<ControlledMedicineService>();
            services.AddScoped<MedicationAdministrationService>();
            services.AddScoped<ResultReviewService>();
            services.AddScoped<EmergencyService>();
            services.AddScoped<TriageScaleService>();
            services.AddScoped<EarlyWarningService>();
            services.AddScoped<MedyxHMS.Services.Localization.LanguageService>();
            services.AddScoped<NursingService>();
            services.AddScoped<OperationsService>();
            services.AddScoped<SupplyService>();
            services.AddScoped<RosterService>();
            services.AddScoped<BloodSafetyService>();
            services.AddScoped<PatientIdentityService>();
            services.AddScoped<MedicineReconciliationService>();
            services.AddHostedService<ClinicalMonitorHostedService>();
            return services;
        }
    }
}
