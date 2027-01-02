using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Clinical, nursing and operations tables of the application database. New tables are created on existing
// databases from this model by ClinicalSchema, so there is no second copy of the definitions in SQL.
namespace MedyxHMS.Data
{
    public partial class ApplicationDbContext
    {
        // Patient chart (shared by all hospitals of the group)
        public DbSet<PatientAllergy> PatientAllergies { get; set; }
        public DbSet<PatientProblem> PatientProblems { get; set; }
        public DbSet<PatientHistoryEntry> PatientHistoryEntries { get; set; }
        public DbSet<Immunization> Immunizations { get; set; }
        public DbSet<VitalSign> VitalSigns { get; set; }
        public DbSet<ClinicalNote> ClinicalNotes { get; set; }
        public DbSet<ClinicalFormEntry> ClinicalFormEntries { get; set; }
        public DbSet<PatientConsent> PatientConsents { get; set; }
        public DbSet<PatientRestriction> PatientRestrictions { get; set; }
        public DbSet<EmergencyAccessGrant> EmergencyAccessGrants { get; set; }

        // Emergency department
        public DbSet<TriageCategory> TriageCategories { get; set; }
        public DbSet<TriageScaleVersion> TriageScaleVersions { get; set; }
        public DbSet<UserLanguage> UserLanguages { get; set; }
        public DbSet<TranslationApproval> TranslationApprovals { get; set; }
        public DbSet<EmergencyVisit> EmergencyVisits { get; set; }

        // Orders, medication administration, decision support, results
        public DbSet<ClinicalOrder> ClinicalOrders { get; set; }
        public DbSet<ClinicalOrderEvent> ClinicalOrderEvents { get; set; }
        public DbSet<MedicationOrder> MedicationOrders { get; set; }
        public DbSet<MedicationAdministration> MedicationAdministrations { get; set; }
        public DbSet<ClinicalRule> ClinicalRules { get; set; }
        public DbSet<ClinicalAlert> ClinicalAlerts { get; set; }
        public DbSet<ResultReview> ResultReviews { get; set; }

        // Governance of medicine safety
        public DbSet<ClinicalRuleVersion> ClinicalRuleVersions { get; set; }
        public DbSet<ClinicalRuleTest> ClinicalRuleTests { get; set; }
        public DbSet<ClinicalRuleEvent> ClinicalRuleEvents { get; set; }
        public DbSet<MedicineReferenceSet> MedicineReferenceSets { get; set; }
        public DbSet<MedicineReferenceItem> MedicineReferenceItems { get; set; }
        public DbSet<MedicineReferenceFact> MedicineReferenceFacts { get; set; }
        public DbSet<MedicineLink> MedicineLinks { get; set; }
        public DbSet<PatientAllergyReview> PatientAllergyReviews { get; set; }
        public DbSet<PatientAllergyEvent> PatientAllergyEvents { get; set; }

        // Connections to other programs
        public DbSet<FhirClient> FhirClients { get; set; }
        public DbSet<FhirApp> FhirApps { get; set; }
        public DbSet<FhirAppSession> FhirAppSessions { get; set; }
        public DbSet<InternalMessageState> InternalMessageStates { get; set; }
        public DbSet<PatientNationalDetail> PatientNationalDetails { get; set; }
        public DbSet<DoctorNationalNumber> DoctorNationalNumbers { get; set; }
        public DbSet<HospitalNationalNumber> HospitalNationalNumbers { get; set; }
        public DbSet<MobileSession> MobileSessions { get; set; }
        public DbSet<VideoVisit> VideoVisits { get; set; }
        public DbSet<PaymentOrder> PaymentOrders { get; set; }
        public DbSet<TestCharge> TestCharges { get; set; }
        public DbSet<ClaimProfile> ClaimProfiles { get; set; }
        public DbSet<ClaimBatch> ClaimBatches { get; set; }
        public DbSet<ClaimBatchLine> ClaimBatchLines { get; set; }
        public DbSet<ClaimResponse> ClaimResponses { get; set; }
        public DbSet<LabDevice> LabDevices { get; set; }
        public DbSet<LabDeviceTest> LabDeviceTests { get; set; }
        public DbSet<LabDeviceMessage> LabDeviceMessages { get; set; }
        public DbSet<LabDeviceResult> LabDeviceResults { get; set; }

        // Nursing
        public DbSet<NurseAssignment> NurseAssignments { get; set; }
        public DbSet<CareTask> CareTasks { get; set; }
        public DbSet<NursingCarePlan> NursingCarePlans { get; set; }
        public DbSet<FluidRecord> FluidRecords { get; set; }
        public DbSet<ShiftHandover> ShiftHandovers { get; set; }

        // Operations
        public DbSet<BedReservation> BedReservations { get; set; }
        public DbSet<BedEvent> BedEvents { get; set; }
        public DbSet<SurgicalTeamMember> SurgicalTeamMembers { get; set; }
        public DbSet<LabQcRun> LabQcRuns { get; set; }
        public DbSet<ImagingStudy> ImagingStudies { get; set; }
        public DbSet<TpaClaimEvent> TpaClaimEvents { get; set; }
        public DbSet<PurchaseRequest> PurchaseRequests { get; set; }
        public DbSet<PurchaseRequestItem> PurchaseRequestItems { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderItem> PurchaseOrderItems { get; set; }
        public DbSet<StockTransfer> StockTransfers { get; set; }
        public DbSet<RosterShift> RosterShifts { get; set; }
        public DbSet<RosterEntry> RosterEntries { get; set; }
        public DbSet<InfectionCase> InfectionCases { get; set; }
        public DbSet<SpecialtyCase> SpecialtyCases { get; set; }

        // Blood bank
        public DbSet<BloodUnit> BloodUnits { get; set; }
        public DbSet<BloodGroupTest> BloodGroupTests { get; set; }
        public DbSet<BloodCrossMatch> BloodCrossMatches { get; set; }
        public DbSet<BloodTransfusion> BloodTransfusions { get; set; }
        public DbSet<TransfusionReaction> TransfusionReactions { get; set; }

        // One person, one record
        public DbSet<PatientMerge> PatientMerges { get; set; }
        public DbSet<NotSamePatient> NotSamePatients { get; set; }
        public DbSet<EarlyWarningScale> EarlyWarningScales { get; set; }
        public DbSet<EarlyWarningScore> EarlyWarningScores { get; set; }
        public DbSet<EarlyWarningChoice> EarlyWarningChoices { get; set; }

        // Register of controlled medicines
        public DbSet<ControlledMedicine> ControlledMedicines { get; set; }
        public DbSet<ControlledPlace> ControlledPlaces { get; set; }
        public DbSet<ControlledRegister> ControlledRegisters { get; set; }
        public DbSet<ControlledEntry> ControlledEntries { get; set; }
        public DbSet<ControlledCount> ControlledCounts { get; set; }
        public DbSet<ControlledCountLine> ControlledCountLines { get; set; }

        // Order sets
        public DbSet<OrderSet> OrderSets { get; set; }
        public DbSet<OrderSetVersion> OrderSetVersions { get; set; }
        public DbSet<OrderSetLine> OrderSetLines { get; set; }
        public DbSet<OrderSetUse> OrderSetUses { get; set; }
        public DbSet<OrderSetUseLine> OrderSetUseLines { get; set; }

        // Waiting list and SMS about appointments
        public DbSet<WaitingListEntry> WaitingListEntries { get; set; }
        public DbSet<WaitingListOffer> WaitingListOffers { get; set; }
        public DbSet<WaitingListEvent> WaitingListEvents { get; set; }
        public DbSet<PatientConversation> PatientConversations { get; set; }
        public DbSet<PatientMessage> PatientMessages { get; set; }
        public DbSet<PortalAccess> PortalAccesses { get; set; }
        public DbSet<GrowthMeasurement> GrowthMeasurements { get; set; }
        public DbSet<ResuscitationDecision> ResuscitationDecisions { get; set; }
        public DbSet<AdvanceCareDocument> AdvanceCareDocuments { get; set; }
        public DbSet<DoseLimit> DoseLimits { get; set; }
        public DbSet<KidneyValue> KidneyValues { get; set; }
        public DbSet<DietOrder> DietOrders { get; set; }
        public DbSet<GestationRecord> GestationRecords { get; set; }
        public DbSet<GrowthReference> GrowthReferences { get; set; }
        public DbSet<DischargeEstimate> DischargeEstimates { get; set; }
        public DbSet<PlannedAdmission> PlannedAdmissions { get; set; }
        public DbSet<NoteDraft> NoteDrafts { get; set; }
        public DbSet<LedgerBook> LedgerBooks { get; set; }
        public DbSet<LedgerAccount> LedgerAccounts { get; set; }
        public DbSet<LedgerEntry> LedgerEntries { get; set; }
        public DbSet<LedgerLine> LedgerLines { get; set; }
        public DbSet<PatientSmsChoice> PatientSmsChoices { get; set; }
        public DbSet<AppointmentSms> AppointmentSms { get; set; }

        // Microbiology
        public DbSet<MicroOrganism> MicroOrganisms { get; set; }
        public DbSet<Antibiotic> Antibiotics { get; set; }
        public DbSet<AntibioticMedicine> AntibioticMedicines { get; set; }
        public DbSet<CultureAlertRule> CultureAlertRules { get; set; }
        public DbSet<CultureReport> CultureReports { get; set; }
        public DbSet<CultureIsolate> CultureIsolates { get; set; }
        public DbSet<CultureSensitivity> CultureSensitivities { get; set; }
        public DbSet<CultureRelease> CultureReleases { get; set; }

        public DbSet<HomeMedicine> HomeMedicines { get; set; }
        public DbSet<MedicineReconciliation> MedicineReconciliations { get; set; }
        public DbSet<MedicineDecision> MedicineDecisions { get; set; }

        // Privacy: the patient's choices, requests about their data and the register of data breaches
        public DbSet<PatientPreference> PatientPreferences { get; set; }
        public DbSet<PrivacyRequest> PrivacyRequests { get; set; }
        public DbSet<DataBreach> DataBreaches { get; set; }

        /// <summary>Entities added by the clinical upgrade; ClinicalSchema creates their tables when missing.</summary>
        public static readonly Type[] ClinicalEntities =
        {
            typeof(PatientAllergy), typeof(PatientProblem), typeof(PatientHistoryEntry), typeof(Immunization), typeof(VitalSign),
            typeof(ClinicalNote), typeof(ClinicalFormEntry), typeof(PatientConsent), typeof(PatientRestriction), typeof(EmergencyAccessGrant),
            typeof(TriageCategory), typeof(TriageScaleVersion), typeof(UserLanguage), typeof(TranslationApproval), typeof(EmergencyVisit), typeof(ClinicalOrder), typeof(ClinicalOrderEvent), typeof(MedicationOrder),
            typeof(MedicationAdministration), typeof(ClinicalRule), typeof(ClinicalAlert), typeof(ResultReview), typeof(NurseAssignment),
            typeof(CareTask), typeof(NursingCarePlan), typeof(FluidRecord), typeof(ShiftHandover), typeof(BedReservation), typeof(BedEvent),
            typeof(SurgicalTeamMember), typeof(LabQcRun), typeof(ImagingStudy), typeof(TpaClaimEvent), typeof(PurchaseRequest),
            typeof(PurchaseRequestItem), typeof(PurchaseOrder), typeof(PurchaseOrderItem), typeof(StockTransfer), typeof(RosterShift),
            typeof(RosterEntry), typeof(InfectionCase), typeof(SpecialtyCase),
            typeof(PatientPreference), typeof(PrivacyRequest), typeof(DataBreach),
            typeof(ClinicalRuleVersion), typeof(ClinicalRuleTest), typeof(ClinicalRuleEvent), typeof(MedicineReferenceSet), typeof(MedicineReferenceItem),
            typeof(MedicineReferenceFact), typeof(MedicineLink), typeof(PatientAllergyReview), typeof(PatientAllergyEvent), typeof(FhirClient), typeof(MobileSession),
            typeof(LabDevice), typeof(LabDeviceTest), typeof(LabDeviceMessage), typeof(LabDeviceResult), typeof(VideoVisit), typeof(PaymentOrder),
            typeof(ClaimProfile), typeof(ClaimBatch), typeof(ClaimBatchLine), typeof(ClaimResponse),
            typeof(PatientNationalDetail), typeof(DoctorNationalNumber), typeof(HospitalNationalNumber),
            typeof(FhirApp), typeof(FhirAppSession), typeof(InternalMessageState),
            typeof(BloodUnit), typeof(BloodGroupTest), typeof(BloodCrossMatch), typeof(BloodTransfusion), typeof(TransfusionReaction),
            typeof(PatientMerge), typeof(NotSamePatient),
            typeof(HomeMedicine), typeof(MedicineReconciliation), typeof(MedicineDecision),
            typeof(EarlyWarningScale), typeof(EarlyWarningScore), typeof(EarlyWarningChoice),
            typeof(ControlledMedicine), typeof(ControlledPlace), typeof(ControlledRegister), typeof(ControlledEntry), typeof(ControlledCount), typeof(ControlledCountLine),
            typeof(OrderSet), typeof(OrderSetVersion), typeof(OrderSetLine), typeof(OrderSetUse), typeof(OrderSetUseLine),
            typeof(MicroOrganism), typeof(Antibiotic), typeof(AntibioticMedicine), typeof(CultureAlertRule), typeof(CultureReport), typeof(CultureIsolate), typeof(CultureSensitivity), typeof(CultureRelease),
            typeof(WaitingListEntry), typeof(WaitingListOffer), typeof(WaitingListEvent), typeof(PatientSmsChoice), typeof(AppointmentSms),
            typeof(PatientConversation), typeof(PatientMessage), typeof(PortalAccess),
            typeof(GrowthMeasurement), typeof(GestationRecord), typeof(GrowthReference), typeof(DischargeEstimate), typeof(PlannedAdmission),
            typeof(LedgerBook), typeof(LedgerAccount), typeof(LedgerEntry), typeof(LedgerLine), typeof(NoteDraft), typeof(TestCharge),
            typeof(ResuscitationDecision), typeof(AdvanceCareDocument), typeof(DoseLimit), typeof(KidneyValue), typeof(DietOrder)
        };

        /// <summary>Name written to the bed history; set once per request by HospitalContextMiddleware.</summary>
        public string ActingUserName { get; set; } = "System";

        // Every change of a bed's status or patient is kept, whichever screen or service made it.
        private void RecordBedEvents()
        {
            var changed = ChangeTracker.Entries<Bed>().Where(e => e.State == EntityState.Modified
                && (e.Property(b => b.Status).IsModified || e.Property(b => b.PatientId).IsModified)).ToList();
            foreach (var entry in changed)
            {
                var before = entry.Property(b => b.Status).OriginalValue;
                var after = entry.Entity.Status;
                var patientBefore = entry.Property(b => b.PatientId).OriginalValue;
                if (before == after && patientBefore == entry.Entity.PatientId) continue;
                BedEvents.Add(new BedEvent
                {
                    BedId = entry.Entity.Id,
                    PatientId = entry.Entity.PatientId ?? patientBefore,
                    EventType = after,
                    Details = before == after ? "Patient changed" : $"{before} to {after}",
                    UserName = ActingUserName
                });
            }
        }

        private void ConfigureClinical(ModelBuilder modelBuilder)
        {
            // Secrets are stored encrypted (see SecretProtector).
            modelBuilder.Entity<ApplicationUser>().Property(u => u.MFASecretKey).HasConversion(MedyxHMS.Services.Security.SecretProtector.Column);
            modelBuilder.Entity<ApplicationUser>().Property(u => u.MFATempSecret).HasConversion(MedyxHMS.Services.Security.SecretProtector.Column);
            modelBuilder.Entity<Setting>().Property(s => s.Value).HasConversion(MedyxHMS.Services.Security.SecretProtector.SettingColumn);

            modelBuilder.Entity<PatientPreference>().HasIndex(p => p.UserId).IsUnique();
            modelBuilder.Entity<PrivacyRequest>().HasIndex(r => new { r.Status, r.DueAt });

            // Numbers shown to people are unique across the group.
            modelBuilder.Entity<EmergencyVisit>().HasIndex(v => v.VisitNumber).IsUnique();
            modelBuilder.Entity<ClinicalOrder>().HasIndex(o => o.OrderNumber).IsUnique();
            modelBuilder.Entity<PurchaseRequest>().HasIndex(r => r.RequestNumber).IsUnique();
            modelBuilder.Entity<PurchaseOrder>().HasIndex(o => o.OrderNumber).IsUnique();
            modelBuilder.Entity<StockTransfer>().HasIndex(t => t.TransferNumber).IsUnique();
            modelBuilder.Entity<SpecialtyCase>().HasIndex(c => c.CaseNumber).IsUnique();

            // Safety rules kept by the database itself, also when two people save at the same moment:
            // a scheduled dose is charted once, a result has one review, an admission one nurse per shift,
            // a person one entry per shift and an imaging order one workflow record.
            modelBuilder.Entity<MedicationAdministration>().HasIndex(a => new { a.MedicationOrderId, a.ScheduledAt }).IsUnique().HasFilter("[ScheduledAt] IS NOT NULL");
            modelBuilder.Entity<ResultReview>().HasIndex(r => r.LabResultId).IsUnique().HasFilter("[LabResultId] IS NOT NULL");
            modelBuilder.Entity<ResultReview>().HasIndex(r => r.RadiologyResultId).IsUnique().HasFilter("[RadiologyResultId] IS NOT NULL");
            modelBuilder.Entity<NurseAssignment>().HasIndex(a => new { a.IPDAdmissionId, a.ShiftDate, a.ShiftName }).IsUnique();
            modelBuilder.Entity<RosterEntry>().HasIndex(e => new { e.StaffId, e.ShiftDate, e.RosterShiftId }).IsUnique();
            modelBuilder.Entity<ImagingStudy>().HasIndex(s => s.RadiologyResultId).IsUnique();
            modelBuilder.Entity<EmergencyVisit>().HasIndex(v => v.PatientId).IsUnique()
                .HasFilter("[DispositionAt] IS NULL").HasDatabaseName("UX_EmergencyVisits_OpenPatient");

            // A record is closed by one merge at a time, and a pair is decided once.
            modelBuilder.Entity<PatientMerge>().HasIndex(m => m.RemovedPatientId).IsUnique().HasFilter("[UndoneAt] IS NULL").HasDatabaseName("UX_PatientMerges_OnePerRecord");
            modelBuilder.Entity<PatientMerge>().HasIndex(m => m.RemovedNumber);
            modelBuilder.Entity<NotSamePatient>().HasIndex(n => new { n.FirstPatientId, n.SecondPatientId }).IsUnique();

            // Two doctors who compare the same step at the same moment: the second one is told.
            modelBuilder.Entity<MedicineReconciliation>().HasIndex(r => new { r.IPDAdmissionId, r.Stage, r.Version }).IsUnique();
            modelBuilder.Entity<EarlyWarningScale>().HasIndex(s => new { s.Name, s.VersionNumber }).IsUnique();
            modelBuilder.Entity<EarlyWarningScore>().HasIndex(s => s.VitalSignId).IsUnique();
            modelBuilder.Entity<EarlyWarningScore>().HasIndex(s => new { s.PatientId, s.TakenAt });
            modelBuilder.Entity<EarlyWarningScore>().HasIndex(s => s.NextDueAt);
            modelBuilder.Entity<ControlledMedicine>().HasIndex(m => m.MedicineId).IsUnique().HasFilter("[EndedAt] IS NULL");
            modelBuilder.Entity<ControlledPlace>().HasIndex(p => new { p.HospitalId, p.Name }).IsUnique();
            modelBuilder.Entity<ControlledRegister>().HasIndex(r => new { r.ControlledMedicineId, r.ControlledPlaceId }).IsUnique();
            modelBuilder.Entity<ControlledEntry>().HasIndex(e => new { e.ControlledRegisterId, e.EntryNumber }).IsUnique();
            modelBuilder.Entity<ControlledCount>().HasIndex(c => new { c.ControlledPlaceId, c.CountedAt });
            modelBuilder.Entity<ControlledCountLine>().HasIndex(l => l.Status);
            modelBuilder.Entity<ControlledCountLine>().Ignore(l => l.Difference);
            // One version is in use, and one is being written, at most.
            modelBuilder.Entity<OrderSetVersion>().HasIndex(v => new { v.OrderSetId, v.VersionNumber }).IsUnique();
            modelBuilder.Entity<OrderSetVersion>().HasIndex(v => v.OrderSetId).IsUnique().HasFilter("[Status] = N'Approved'");
            modelBuilder.Entity<OrderSetLine>().HasIndex(l => new { l.OrderSetVersionId, l.Position });
            modelBuilder.Entity<OrderSetUse>().HasIndex(u => u.FormKey).IsUnique();
            modelBuilder.Entity<OrderSetUse>().HasIndex(u => new { u.PatientId, u.PlacedAt });
            modelBuilder.Entity<MicroOrganism>().HasIndex(o => new { o.HospitalId, o.Name }).IsUnique();
            modelBuilder.Entity<Antibiotic>().HasIndex(a => new { a.HospitalId, a.Name }).IsUnique();
            modelBuilder.Entity<AntibioticMedicine>().HasIndex(l => new { l.AntibioticId, l.MedicineId }).IsUnique();
            // One culture per sample, one line per antibiotic, one number per report given out.
            modelBuilder.Entity<CultureReport>().HasIndex(c => c.LabResultId).IsUnique();
            modelBuilder.Entity<CultureIsolate>().HasIndex(i => new { i.CultureReportId, i.Number }).IsUnique();
            modelBuilder.Entity<CultureSensitivity>().HasIndex(s => new { s.CultureIsolateId, s.AntibioticId }).IsUnique();
            modelBuilder.Entity<CultureRelease>().HasIndex(r => new { r.CultureReportId, r.Number }).IsUnique();
            modelBuilder.Entity<HomeMedicine>().HasIndex(h => new { h.PatientId, h.Status });

            // A bag is in the list once, and it is out for one patient at a time.
            modelBuilder.Entity<BloodUnit>().HasIndex(u => new { u.HospitalId, u.BagNumber, u.Component }).IsUnique();
            modelBuilder.Entity<BloodTransfusion>().HasIndex(t => t.BloodUnitId).IsUnique().HasFilter("[Status] <> N'Returned'").HasDatabaseName("UX_BloodTransfusions_OnePerBag");
            modelBuilder.Entity<BloodUnit>().HasIndex(u => new { u.Status, u.ExpiresOn });
            modelBuilder.Entity<BloodGroupTest>().HasIndex(t => new { t.PatientId, t.Status });
            modelBuilder.Entity<BloodCrossMatch>().HasIndex(m => new { m.PatientId, m.BloodUnitId });
            modelBuilder.Entity<TransfusionReaction>().HasIndex(r => new { r.PatientId, r.Status });

            modelBuilder.Entity<ClinicalRuleVersion>().HasIndex(v => new { v.ClinicalRuleId, v.VersionNumber }).IsUnique();
            modelBuilder.Entity<MedicineReferenceSet>().HasIndex(s => s.Name).IsUnique().HasFilter("[Status] = N'Active'").HasDatabaseName("UX_MedicineReferenceSets_OneActive");
            modelBuilder.Entity<MedicineReferenceItem>().HasIndex(i => new { i.MedicineReferenceSetId, i.CodeSystem, i.Code }).IsUnique();
            modelBuilder.Entity<MedicineReferenceFact>().HasIndex(f => new { f.MedicineReferenceSetId, f.SubjectA });
            modelBuilder.Entity<MedicineReferenceFact>().HasIndex(f => new { f.MedicineReferenceSetId, f.SubjectB });
            modelBuilder.Entity<MedicineLink>().HasIndex(l => l.MedicineId).IsUnique();
            modelBuilder.Entity<PatientAllergyReview>().HasIndex(r => r.PatientAllergyId).IsUnique();
            modelBuilder.Entity<PatientAllergyReview>().HasIndex(r => new { r.PatientId, r.SubstanceKey }).IsUnique().HasFilter("[IsActive] = 1");

            modelBuilder.Entity<InternalMessageState>().ToTable("InternalMessageStates").HasIndex(s => new { s.InternalMessageId, s.UserId }).IsUnique();
            modelBuilder.Entity<FhirClient>().HasIndex(c => c.ClientId).IsUnique();
            modelBuilder.Entity<FhirApp>().HasIndex(a => a.FhirClientId).IsUnique();
            modelBuilder.Entity<FhirAppSession>().HasIndex(s => s.CodeHash).IsUnique();
            modelBuilder.Entity<FhirAppSession>().HasIndex(s => s.UserId);
            modelBuilder.Entity<PatientNationalDetail>().HasIndex(d => d.PatientId).IsUnique();
            modelBuilder.Entity<PatientNationalDetail>().HasIndex(d => d.Ihi).IsUnique().HasFilter("[Ihi] <> N''");
            modelBuilder.Entity<DoctorNationalNumber>().HasIndex(d => d.DoctorId).IsUnique();
            modelBuilder.Entity<DoctorNationalNumber>().HasIndex(d => d.HpiI).IsUnique().HasFilter("[HpiI] <> N''");
            modelBuilder.Entity<HospitalNationalNumber>().HasIndex(h => h.HospitalId).IsUnique();
            modelBuilder.Entity<UserLanguage>().HasIndex(u => u.UserId).IsUnique();
            modelBuilder.Entity<TriageScaleVersion>().HasIndex(v => v.VersionNumber).IsUnique();
            modelBuilder.Entity<MobileSession>().HasIndex(s => s.RefreshHash).IsUnique();
            modelBuilder.Entity<MobileSession>().HasIndex(s => s.PreviousHash);
            modelBuilder.Entity<MobileSession>().HasIndex(s => s.UserId);
            modelBuilder.Entity<ClaimProfile>().HasIndex(p => p.TpaProviderId).IsUnique();
            modelBuilder.Entity<ClaimBatch>().HasIndex(b => b.BatchNumber);
            modelBuilder.Entity<ClaimResponse>().HasIndex(r => new { r.TpaProviderId, r.HospitalId, r.ContentHash }).IsUnique();
            modelBuilder.Entity<PaymentOrder>().HasIndex(o => o.Reference).IsUnique();
            modelBuilder.Entity<PaymentOrder>().HasIndex(o => new { o.Gateway, o.TransactionId }).IsUnique().HasFilter("[TransactionId] <> ''");
            modelBuilder.Entity<PaymentOrder>().HasIndex(o => new { o.Status, o.NextCheckAt });
            modelBuilder.Entity<VideoVisit>().HasIndex(v => v.LiveConsultationSessionId).IsUnique();
            modelBuilder.Entity<LabDeviceTest>().HasIndex(t => new { t.LabDeviceId, t.DeviceCode }).IsUnique();
            modelBuilder.Entity<LabDeviceMessage>().HasIndex(m => new { m.LabDeviceId, m.ContentHash }).IsUnique();
            modelBuilder.Entity<LabDeviceMessage>().HasIndex(m => new { m.Status, m.NextAttemptAt });

            // Work lists
            modelBuilder.Entity<VitalSign>().HasIndex(v => new { v.PatientId, v.RecordedAt });
            modelBuilder.Entity<ClinicalNote>().HasIndex(n => new { n.PatientId, n.IsCurrent, n.WrittenAt });
            modelBuilder.Entity<ClinicalFormEntry>().HasIndex(f => new { f.PatientId, f.FormKey, f.IsCurrent });
            modelBuilder.Entity<ClinicalOrder>().HasIndex(o => new { o.Status, o.OrderedAt });
            modelBuilder.Entity<MedicationOrder>().HasIndex(o => new { o.Status, o.PatientId });
            modelBuilder.Entity<ClinicalAlert>().HasIndex(a => new { a.Status, a.PatientId });
            modelBuilder.Entity<ResultReview>().HasIndex(r => new { r.Status, r.IsCritical });
            modelBuilder.Entity<CareTask>().HasIndex(t => new { t.Status, t.DueAt });
            modelBuilder.Entity<EmergencyAccessGrant>().HasIndex(g => new { g.UserId, g.PatientId, g.ExpiresAt });

            modelBuilder.Entity<Immunization>().ToTable("Immunizations");

            // Records of one hospital. The patient's chart and the decision-support rules are shared by the group.
            ApplyHospitalFilter<EmergencyVisit>(modelBuilder);
            ApplyHospitalFilter<ClinicalOrder>(modelBuilder);
            ApplyHospitalFilter<MedicationOrder>(modelBuilder);
            ApplyHospitalFilter<ClinicalAlert>(modelBuilder);
            ApplyHospitalFilter<ResultReview>(modelBuilder);
            ApplyHospitalFilter<CareTask>(modelBuilder);
            ApplyHospitalFilter<LabQcRun>(modelBuilder);
            ApplyHospitalFilter<LabDevice>(modelBuilder);
            ApplyHospitalFilter<PaymentOrder>(modelBuilder);
            ApplyHospitalFilter<TestCharge>(modelBuilder);
            modelBuilder.Entity<TestCharge>().HasIndex(c => new { c.Source, c.ResultId }).IsUnique();
            modelBuilder.Entity<TestCharge>().HasIndex(c => new { c.Status, c.CreatedAt });
            ApplyHospitalFilter<ClaimBatch>(modelBuilder);
            ApplyHospitalFilter<ClaimResponse>(modelBuilder);
            modelBuilder.Entity<MedicineLink>().HasQueryFilter(l => !HospitalFilterEnabled || l.Medicine.HospitalId == HospitalFilterId);
            modelBuilder.Entity<ClaimBatchLine>().HasQueryFilter(l => !HospitalFilterEnabled || l.ClaimBatch.HospitalId == HospitalFilterId);
            modelBuilder.Entity<VideoVisit>().HasQueryFilter(v => !HospitalFilterEnabled || v.Session.HospitalId == HospitalFilterId);
            ApplyHospitalFilter<LabDeviceMessage>(modelBuilder);
            modelBuilder.Entity<LabDeviceTest>().HasQueryFilter(t => !HospitalFilterEnabled || t.LabDevice.HospitalId == HospitalFilterId);
            modelBuilder.Entity<LabDeviceResult>().HasQueryFilter(r => !HospitalFilterEnabled || r.LabDeviceMessage.HospitalId == HospitalFilterId);
            ApplyHospitalFilter<ImagingStudy>(modelBuilder);
            ApplyHospitalFilter<PurchaseRequest>(modelBuilder);
            ApplyHospitalFilter<PurchaseOrder>(modelBuilder);
            ApplyHospitalFilter<RosterEntry>(modelBuilder);
            ApplyHospitalFilter<InfectionCase>(modelBuilder);
            ApplyHospitalFilter<SpecialtyCase>(modelBuilder);
            // The blood group belongs to the patient and is shared by the group; bags and transfusions belong to one hospital.
            ApplyHospitalFilter<BloodUnit>(modelBuilder);
            ApplyHospitalFilter<BloodCrossMatch>(modelBuilder);
            ApplyHospitalFilter<BloodTransfusion>(modelBuilder);
            ApplyHospitalFilter<TransfusionReaction>(modelBuilder);
            // The list of the medicines at home belongs to the patient and is shared; the comparisons belong to the stay.
            ApplyHospitalFilter<MedicineReconciliation>(modelBuilder);
            ApplyHospitalFilter<EarlyWarningScore>(modelBuilder);
            ApplyHospitalFilter<ControlledMedicine>(modelBuilder);
            ApplyHospitalFilter<ControlledPlace>(modelBuilder);
            ApplyHospitalFilter<ControlledRegister>(modelBuilder);
            ApplyHospitalFilter<ControlledEntry>(modelBuilder);
            ApplyHospitalFilter<ControlledCount>(modelBuilder);
            modelBuilder.Entity<ControlledCountLine>().HasQueryFilter(l => !HospitalFilterEnabled || l.ControlledCount.HospitalId == HospitalFilterId);
            ApplyHospitalFilter<OrderSet>(modelBuilder);
            ApplyHospitalFilter<OrderSetUse>(modelBuilder);
            modelBuilder.Entity<OrderSetVersion>().HasQueryFilter(v => !HospitalFilterEnabled || v.OrderSet.HospitalId == HospitalFilterId);
            modelBuilder.Entity<OrderSetLine>().HasQueryFilter(l => !HospitalFilterEnabled || l.OrderSetVersion.OrderSet.HospitalId == HospitalFilterId);
            modelBuilder.Entity<OrderSetUseLine>().HasQueryFilter(l => !HospitalFilterEnabled || l.OrderSetUse.HospitalId == HospitalFilterId);
            modelBuilder.Entity<WaitingListEntry>().HasIndex(e => new { e.DepartmentId, e.Status });
            modelBuilder.Entity<WaitingListOffer>().HasIndex(o => new { o.DoctorId, o.StartsAt });
            modelBuilder.Entity<WaitingListOffer>().HasIndex(o => new { o.Status, o.AnswerBy });
            modelBuilder.Entity<PatientSmsChoice>().HasIndex(c => new { c.PatientId, c.RecordedAt });
            modelBuilder.Entity<AppointmentSms>().HasIndex(m => m.MessageKey).IsUnique();
            ApplyHospitalFilter<WaitingListEntry>(modelBuilder);
            ApplyHospitalFilter<AppointmentSms>(modelBuilder);
            modelBuilder.Entity<WaitingListOffer>().HasQueryFilter(o => !HospitalFilterEnabled || o.WaitingListEntry.HospitalId == HospitalFilterId);
            modelBuilder.Entity<WaitingListEvent>().HasQueryFilter(e => !HospitalFilterEnabled || e.WaitingListEntry.HospitalId == HospitalFilterId);
            modelBuilder.Entity<PatientConversation>().HasIndex(c => new { c.Status, c.WaitingSince });
            modelBuilder.Entity<PatientConversation>().HasIndex(c => new { c.WithUserId, c.PatientId });
            modelBuilder.Entity<PatientMessage>().HasIndex(m => m.PatientId);
            modelBuilder.Entity<PatientMessage>().HasIndex(m => new { m.SenderUserId, m.SentAt });
            // The access belongs to the patient and counts in the whole group, as the portal shows the records of all hospitals.
            modelBuilder.Entity<PortalAccess>().HasIndex(a => new { a.CarerUserId, a.EndedAt });
            ApplyHospitalFilter<PatientConversation>(modelBuilder);
            modelBuilder.Entity<PatientMessage>().HasQueryFilter(m => !HospitalFilterEnabled || m.PatientConversation.HospitalId == HospitalFilterId);
            // Decisions about care, dose limits and kidney values count in the whole group; a diet belongs to a stay.
            modelBuilder.Entity<ResuscitationDecision>().HasIndex(d => new { d.PatientId, d.EndedAt });
            modelBuilder.Entity<AdvanceCareDocument>().HasIndex(d => d.PatientId);
            modelBuilder.Entity<DoseLimit>().HasIndex(l => l.Status);
            modelBuilder.Entity<KidneyValue>().HasIndex(k => new { k.PatientId, k.MeasuredOn });
            ApplyHospitalFilter<DietOrder>(modelBuilder);
            modelBuilder.Entity<DietOrder>().HasIndex(o => new { o.IPDAdmissionId, o.StartAt });
            // Growth belongs to the chart of the patient and is seen in the whole group.
            modelBuilder.Entity<GrowthMeasurement>().HasIndex(m => new { m.PatientId, m.MeasuredOn });
            // One estimate counts for an admission, also when two people enter one at the same moment.
            modelBuilder.Entity<DischargeEstimate>().HasIndex(e => e.IPDAdmissionId).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_DischargeEstimates_Current");
            modelBuilder.Entity<DischargeEstimate>().HasQueryFilter(e => !HospitalFilterEnabled || e.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<PlannedAdmission>().HasIndex(a => new { a.Status, a.PlannedFor });
            ApplyHospitalFilter<PlannedAdmission>(modelBuilder);
            ApplyHospitalFilter<NoteDraft>(modelBuilder);
            modelBuilder.Entity<NoteDraft>().HasIndex(d => new { d.PatientId, d.SavedAs });
            modelBuilder.Entity<NoteDraft>().HasIndex(d => new { d.ClearedAt, d.RequestedAt });
            // The books: one per hospital, every number once.
            ApplyHospitalFilter<LedgerBook>(modelBuilder);
            ApplyHospitalFilter<LedgerAccount>(modelBuilder);
            ApplyHospitalFilter<LedgerEntry>(modelBuilder);
            modelBuilder.Entity<LedgerBook>().HasIndex(b => b.HospitalId).IsUnique();
            modelBuilder.Entity<LedgerAccount>().HasIndex(a => new { a.HospitalId, a.Code }).IsUnique();
            modelBuilder.Entity<LedgerEntry>().HasIndex(e => new { e.HospitalId, e.Number }).IsUnique();
            modelBuilder.Entity<LedgerEntry>().HasIndex(e => new { e.Source, e.SourceId });
            modelBuilder.Entity<LedgerEntry>().HasIndex(e => new { e.HospitalId, e.EntryDate });
            modelBuilder.Entity<LedgerLine>().HasQueryFilter(l => !HospitalFilterEnabled || l.LedgerEntry.HospitalId == HospitalFilterId);
            ApplyHospitalFilter<MicroOrganism>(modelBuilder);
            ApplyHospitalFilter<Antibiotic>(modelBuilder);
            ApplyHospitalFilter<CultureAlertRule>(modelBuilder);
            ApplyHospitalFilter<CultureReport>(modelBuilder);
            modelBuilder.Entity<AntibioticMedicine>().HasQueryFilter(l => !HospitalFilterEnabled || l.Antibiotic.HospitalId == HospitalFilterId);
            modelBuilder.Entity<CultureIsolate>().HasQueryFilter(i => !HospitalFilterEnabled || i.CultureReport.HospitalId == HospitalFilterId);
            modelBuilder.Entity<CultureSensitivity>().HasQueryFilter(s => !HospitalFilterEnabled || s.CultureIsolate.CultureReport.HospitalId == HospitalFilterId);
            modelBuilder.Entity<CultureRelease>().HasQueryFilter(r => !HospitalFilterEnabled || r.CultureReport.HospitalId == HospitalFilterId);
            modelBuilder.Entity<EarlyWarningChoice>().HasQueryFilter(c => !HospitalFilterEnabled || c.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<ClinicalOrderEvent>().HasQueryFilter(e => !HospitalFilterEnabled || e.ClinicalOrder.HospitalId == HospitalFilterId);
            modelBuilder.Entity<MedicationAdministration>().HasQueryFilter(a => !HospitalFilterEnabled || a.MedicationOrder.HospitalId == HospitalFilterId);
            modelBuilder.Entity<MedicineDecision>().HasQueryFilter(d => !HospitalFilterEnabled || d.MedicineReconciliation.HospitalId == HospitalFilterId);
            modelBuilder.Entity<NurseAssignment>().HasQueryFilter(a => !HospitalFilterEnabled || a.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<NursingCarePlan>().HasQueryFilter(p => !HospitalFilterEnabled || p.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<FluidRecord>().HasQueryFilter(f => !HospitalFilterEnabled || f.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<ShiftHandover>().HasQueryFilter(h => !HospitalFilterEnabled || h.IPDAdmission.HospitalId == HospitalFilterId);
            modelBuilder.Entity<BedReservation>().HasQueryFilter(r => !HospitalFilterEnabled || r.Bed.Ward.HospitalId == HospitalFilterId);
            modelBuilder.Entity<BedEvent>().HasQueryFilter(e => !HospitalFilterEnabled || e.Bed.Ward.HospitalId == HospitalFilterId);
            modelBuilder.Entity<SurgicalTeamMember>().HasQueryFilter(m => !HospitalFilterEnabled || m.OTSchedule.HospitalId == HospitalFilterId);
            modelBuilder.Entity<TpaClaimEvent>().HasQueryFilter(e => !HospitalFilterEnabled || e.TpaClaim.HospitalId == HospitalFilterId);
            modelBuilder.Entity<PurchaseRequestItem>().HasQueryFilter(i => !HospitalFilterEnabled || i.PurchaseRequest.HospitalId == HospitalFilterId);
            modelBuilder.Entity<PurchaseOrderItem>().HasQueryFilter(i => !HospitalFilterEnabled || i.PurchaseOrder.HospitalId == HospitalFilterId);

            // Clinical records are never removed by deleting something else; only lines of one document go with it.
            var ownedLines = new HashSet<Type>
            {
                typeof(ClinicalOrderEvent), typeof(SurgicalTeamMember), typeof(TpaClaimEvent), typeof(PurchaseRequestItem), typeof(PurchaseOrderItem)
            };
            var parents = new HashSet<Type> { typeof(ClinicalOrder), typeof(OTSchedule), typeof(TpaClaim), typeof(PurchaseRequest), typeof(PurchaseOrder) };
            foreach (var type in ClinicalEntities)
            {
                var entity = modelBuilder.Entity(type).Metadata;
                foreach (var key in entity.GetForeignKeys())
                {
                    key.DeleteBehavior = ownedLines.Contains(type) && parents.Contains(key.PrincipalEntityType.ClrType)
                        ? DeleteBehavior.Cascade
                        : DeleteBehavior.Restrict;
                }
                foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
                {
                    property.SetPrecision(18);
                    property.SetScale(type == typeof(LabQcRun) || type == typeof(ClinicalRule) || type == typeof(ClinicalRuleVersion) || type == typeof(ClinicalRuleTest) || type == typeof(DoseLimit) ? 4 : 2);
                }
            }
        }
    }
}
