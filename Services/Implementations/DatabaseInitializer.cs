using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// Purpose: Contains application code for DatabaseInitializer and its related runtime behavior.
namespace MedyxHMS.Services.Implementations
{
    public class DatabaseInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseInitializer> _logger;

        public DatabaseInitializer(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IWebHostEnvironment environment,
            IConfiguration configuration,
            ILogger<DatabaseInitializer> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            // Ensure database is created
            await _context.Database.EnsureCreatedAsync();

            // Ensure newly introduced module tables exist for existing databases
            await EnsureStep42TablesAsync();
            await EnsureNotificationDeliveryLogTableAsync();
            await EnsureLicenseTablesAsync();
            await EnsureChatbotTablesAsync();
            await EnsureModuleTablesAsync();
            await EnsureAccountApprovalTableAsync();
            await EnsureClinicalEnhancementTablesAsync();
            await EnsureNewModuleTablesAsync();
            await EnsureUserThemePreferenceTableAsync();
            await EnsureUserIdentityConstraintsAsync();
            await EnsureAuditLogUserIdNullableAsync();
            await EnsurePatientUserIdNullableAsync();
            await EnsureAppointmentIdColumnHasDefaultAsync();
            await EnsureAppointmentStaffIdNotEnforcedAsync();
            await EnsureMultiHospitalSchemaAsync();
            await EnsurePrintersTableAsync();
            await EnsureSecurityTablesAsync();
            await EnsureQualityTablesAsync();
            await EnsureLabTraceabilityAsync();
            await EnsurePurchasingSchemaAsync();
            await EnsureOperationTheatreSchemaAsync();
            await EnsurePatientRecordsSchemaAsync();
            await EnsureProfileAndDischargeSchemaAsync();
            await EnsureReportStoredProceduresAsync();

            // Clinical upgrade: create missing tables from the EF model and the starting values they need.
            var created = await MedyxHMS.Services.Clinical.ClinicalSchema.EnsureAsync(_context);
            if (created.Count > 0)
                _logger.LogInformation("Clinical tables created: {Tables}", string.Join(", ", created));
            await MedyxHMS.Services.Clinical.ClinicalSchema.SeedAsync(_context);

            // Seed initial public website and booking data for Step 4.2
            await SeedStep42DefaultsAsync();
            await SeedLicenseDefaultsAsync();
            await SeedSystemModulesAsync();

            // Seed roles and features
            await SeedRolesAndFeaturesAsync();
            await EnsureRoleFeaturesSyncedAsync();

            // Seed SuperAdmin user
            await SeedSuperAdminUserAsync();

            // Test accounts with shared, source-controlled passwords are for development/UAT only.
            if (_configuration.GetValue<bool>("Seeding:UatAccounts"))
                await SeedUatRoleUsersAsync();
            await EnsureIdentityRolesMatchStaffRolesForAllUsersAsync();

            // Seed dummy/demo data for all core HMS modules (development/demo databases only)
            if (_configuration.GetValue<bool>("Seeding:DemoData"))
                await SeedDummyDataAsync();
        }

        private async Task EnsureReportStoredProceduresAsync()
        {
            var scriptPath = Path.Combine(_environment.ContentRootPath, "scripts", "StoredProcedures_Reports.sql");
            if (!File.Exists(scriptPath))
            {
                _logger.LogWarning("Stored procedure script not found at {Path}", scriptPath);
                return;
            }

            try
            {
                var script = await File.ReadAllTextAsync(scriptPath);
                var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                    .Where(b => !string.IsNullOrWhiteSpace(b));

                foreach (var batch in batches)
                {
                    await _context.Database.ExecuteSqlRawAsync(batch);
                }

                _logger.LogInformation("Report stored procedures and indexes ensured from {Path}", scriptPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deploy report stored procedures from {Path}", scriptPath);
            }
        }

        private async Task SeedStep42DefaultsAsync()
        {
            var now = DateTime.UtcNow;

            if (!await _context.CmsPages.AnyAsync())
            {
                _context.CmsPages.AddRange(
                    new CmsPage
                    {
                        Title = "About Us",
                        Slug = "about-us",
                        Content = "<h2>About Medyx Hospital</h2><p>Medyx Hospital provides patient-centered care with modern facilities and experienced clinicians.</p>",
                        MetaDescription = "About Medyx Hospital",
                        Status = "Published",
                        ShowInMenu = true,
                        SortOrder = 1,
                        CreatedAt = now,
                        CreatedBy = "System"
                    },
                    new CmsPage
                    {
                        Title = "Services",
                        Slug = "services",
                        Content = "<h2>Our Services</h2><ul><li>Outpatient care</li><li>Inpatient care</li><li>Diagnostics</li><li>Emergency support</li></ul>",
                        MetaDescription = "Hospital services",
                        Status = "Published",
                        ShowInMenu = true,
                        SortOrder = 2,
                        CreatedAt = now,
                        CreatedBy = "System"
                    },
                    new CmsPage
                    {
                        Title = "Contact",
                        Slug = "contact",
                        Content = "<h2>Contact Us</h2><p>Phone: +000-000-0000</p><p>Email: info@medyxhospital.com</p>",
                        MetaDescription = "Contact Medyx Hospital",
                        Status = "Published",
                        ShowInMenu = true,
                        SortOrder = 3,
                        CreatedAt = now,
                        CreatedBy = "System"
                    }
                );
                await _context.SaveChangesAsync();
            }

            if (!await _context.CmsMenuItems.AnyAsync())
            {
                var pages = await _context.CmsPages.Where(p => p.Status == "Published").ToListAsync();
                var about = pages.FirstOrDefault(p => p.Slug == "about-us");
                var services = pages.FirstOrDefault(p => p.Slug == "services");
                var contact = pages.FirstOrDefault(p => p.Slug == "contact");

                _context.CmsMenuItems.AddRange(
                    new CmsMenuItem { Label = "Home", Url = "/Site", SortOrder = 0, IsActive = true },
                    new CmsMenuItem { Label = "About", Url = "/site/page/about-us", CmsPageId = about?.Id, SortOrder = 1, IsActive = true },
                    new CmsMenuItem { Label = "Services", Url = "/site/page/services", CmsPageId = services?.Id, SortOrder = 2, IsActive = true },
                    new CmsMenuItem { Label = "Notices", Url = "/Site/Notices?type=Notice", SortOrder = 3, IsActive = true },
                    new CmsMenuItem { Label = "Doctors", Url = "/Site/Doctors", SortOrder = 4, IsActive = true },
                    new CmsMenuItem { Label = "Book Appointment", Url = "/Site/BookAppointment", SortOrder = 5, IsActive = true },
                    new CmsMenuItem { Label = "Contact", Url = "/site/page/contact", CmsPageId = contact?.Id, SortOrder = 6, IsActive = true }
                );
                await _context.SaveChangesAsync();
            }

            if (!await _context.CmsNotices.AnyAsync())
            {
                _context.CmsNotices.AddRange(
                    new CmsNotice
                    {
                        Title = "Outpatient Registration Hours Updated",
                        Slug = "opd-registration-hours-updated",
                        Summary = "Registration desk now opens earlier on weekdays.",
                        Content = "<p>From next week, OPD registration opens at 7:00 AM Monday through Friday.</p>",
                        Type = "Notice",
                        IsActive = true,
                        PublishedAt = now.AddDays(-2),
                        CreatedAt = now.AddDays(-2),
                        CreatedBy = "System"
                    },
                    new CmsNotice
                    {
                        Title = "New Radiology Suite Now Operational",
                        Slug = "new-radiology-suite-operational",
                        Summary = "Advanced imaging services are now available.",
                        Content = "<p>Our new radiology suite with improved turnaround time is now open for patient services.</p>",
                        Type = "News",
                        IsActive = true,
                        PublishedAt = now.AddDays(-1),
                        CreatedAt = now.AddDays(-1),
                        CreatedBy = "System"
                    }
                );
                await _context.SaveChangesAsync();
            }

            if (!await _context.DoctorShifts.AnyAsync())
            {
                var activeDoctors = await _context.Doctors.Where(d => d.IsActive).OrderBy(d => d.Id).Take(3).ToListAsync();
                if (activeDoctors.Count > 0)
                {
                    foreach (var doctor in activeDoctors)
                    {
                        for (var day = 1; day <= 5; day++)
                        {
                            _context.DoctorShifts.Add(new DoctorShift
                            {
                                DoctorId = doctor.Id,
                                DayOfWeek = day,
                                StartTime = new TimeSpan(9, 0, 0),
                                EndTime = new TimeSpan(13, 0, 0),
                                SlotDurationMinutes = 20,
                                MaxPatientsPerSlot = 1,
                                IsActive = true
                            });
                        }
                    }

                    await _context.SaveChangesAsync();
                }
            }

            await EnsureSystemSettingAsync("PublicSiteAddress", "Medyx Hospital, Main Road, Your City", "string", "PublicSite", "Public website address displayed on contact/location pages.");
            await EnsureSystemSettingAsync("PublicSitePhone", "+000-000-0000", "string", "PublicSite", "Public website contact phone number.");
            await EnsureSystemSettingAsync("PublicSiteEmail", "info@medyxhospital.com", "string", "PublicSite", "Public website contact email address.");
            await EnsureSystemSettingAsync("PublicSiteMapEmbedUrl", "", "string", "PublicSite", "Optional Google map embed URL; when empty, map is generated from address.");
            await EnsureSystemSettingAsync("PublicSiteCareersContent", "We are hiring doctors, nurses, technicians, and support staff. Share your resume using the contact email.", "string", "PublicSite", "Public careers page content.");
            await EnsureSystemSettingAsync("PublicSiteHomeTitle", "Medyx Hospital", "string", "PublicSite", "Home page title text.");
            await EnsureSystemSettingAsync("PublicSiteHomeTagline", "Compassionate Care, Advanced Medicine", "string", "PublicSite", "Home page tagline text.");
            await EnsureSystemSettingAsync("PublicSiteHomeDescription", "", "string", "PublicSite", "Optional home page supporting paragraph.");
            await EnsureSystemSettingAsync("PublicSiteHomeFontFamily", "", "string", "PublicSite", "Optional home page font family style.");
            await EnsureSystemSettingAsync("PublicSiteHomeHeroImage", "", "string", "PublicSite", "Optional home page hero image path.");
            await EnsureSystemSettingAsync("PublicSiteContactDescription", "", "string", "PublicSite", "Optional contact page supporting paragraph.");
            await EnsureSystemSettingAsync("PublicSiteContactFontFamily", "", "string", "PublicSite", "Optional contact page font family style.");
            await EnsureSystemSettingAsync("PublicSiteContactHeroImage", "", "string", "PublicSite", "Optional contact page hero image path.");
            await EnsureSystemSettingAsync("PublicSiteLocationDescription", "", "string", "PublicSite", "Optional location page supporting paragraph.");
            await EnsureSystemSettingAsync("PublicSiteLocationFontFamily", "", "string", "PublicSite", "Optional location page font family style.");
            await EnsureSystemSettingAsync("PublicSiteLocationHeroImage", "", "string", "PublicSite", "Optional location page hero image path.");
            await EnsureSystemSettingAsync("PublicSitePrimaryColor", "#1a5276", "string", "PublicSite", "Primary theme color used on public-site header and buttons.");
            await EnsureSystemSettingAsync("PublicSiteAccentColor", "#2980b9", "string", "PublicSite", "Accent theme color used on public-site highlights.");
            await EnsureSystemSettingAsync("PublicSiteSurfaceColor", "#f4f8fb", "string", "PublicSite", "Background surface color for the public site.");
            await EnsureSystemSettingAsync("PublicSiteThemePreset", "Custom", "string", "PublicSite", "Optional style preset key selected in style studio.");
            await EnsureSystemSettingAsync("PublicSiteHeadingStyle", "Normal", "string", "PublicSite", "Heading text transform style: Normal, Uppercase, Capitalize.");
            await EnsureSystemSettingAsync("PublicSiteButtonStyle", "Rounded", "string", "PublicSite", "Button shape style: Rounded, Pill, Square.");
            await EnsureSystemSettingAsync("MobileAppLogo", "", "string", "PublicSite", "Optional logo path returned to mobile clients for app bootstrap.");
            await EnsureSystemSettingAsync("MobileApiBaseUrl", "", "string", "PublicSite", "Optional override for the public mobile API base URL.");
            await EnsureSystemSettingAsync("MobileAPI", "true", "bool", "Features", "Enable the versioned mobile API compatibility layer.");
            await EnsureSystemSettingAsync("Notification:Sms:Provider", "Twilio", "string", "Notification", "Active SMS provider key (Twilio or AfricaTalking).");
            await EnsureSystemSettingAsync("Notification:Sms:Twilio:EnableLiveSend", "false", "bool", "Notification", "Enable live Twilio API SMS sends.");
            await EnsureSystemSettingAsync("Notification:Sms:AfricaTalking:Username", "", "string", "Notification", "Africa's Talking username for SMS provider.");
            await EnsureSystemSettingAsync("Notification:Sms:AfricaTalking:ApiKey", "", "string", "Notification", "Africa's Talking API key for SMS provider.");
            await EnsureSystemSettingAsync("Notification:Sms:AfricaTalking:SenderId", "", "string", "Notification", "Africa's Talking sender ID for outbound SMS.");
            await EnsureSystemSettingAsync("Notification:Sms:AfricaTalking:EnableLiveSend", "false", "bool", "Notification", "Enable live Africa's Talking API SMS sends.");
            await EnsureSystemSettingAsync("Notification:Smtp:RetryEnabled", "true", "bool", "Notification", "Enable retry attempts for SMTP email delivery.");
            await EnsureSystemSettingAsync("Notification:Smtp:RetryCount", "2", "int", "Notification", "Number of SMTP retries after the first failed attempt.");
            await EnsureSystemSettingAsync("Notification:Smtp:RetryDelayMilliseconds", "800", "int", "Notification", "Base delay in milliseconds between SMTP retry attempts.");
            await EnsureSystemSettingAsync("Notification:OptOut:EnableEmailOptOut", "true", "bool", "Notification", "Enable recipient-level email opt-out enforcement.");
            await EnsureSystemSettingAsync("Notification:OptOut:EnableSmsOptOut", "true", "bool", "Notification", "Enable recipient-level SMS opt-out enforcement.");
            await EnsureSystemSettingAsync("Notification:OptOut:EmailRecipients", "", "string", "Notification", "Comma or newline separated email recipients opted out from outbound notifications.");
            await EnsureSystemSettingAsync("Notification:OptOut:PhoneRecipients", "", "string", "Notification", "Comma or newline separated phone recipients opted out from outbound notifications.");
            await EnsureSystemSettingAsync("Notification:Templates:AppointmentConfirmed:EmailSubject", "Appointment Request Confirmed", "string", "Notification", "Template subject for appointment confirmation emails.");
            await EnsureSystemSettingAsync("Notification:Templates:AppointmentConfirmed:EmailBody", "Hello {{PatientName}},\n\nYour appointment request has been confirmed.\nDoctor: {{DoctorName}}\nDate: {{Date}}\nTime: {{Time}}\n\nPlease arrive 15 minutes before your scheduled time.\nIf you need to reschedule, contact the hospital front desk at {{SupportPhone}}.\n\nRegards,\n{{HospitalName}}", "string", "Notification", "Template body for appointment confirmation emails.");
            await EnsureSystemSettingAsync("Notification:Templates:AppointmentConfirmed:SmsBody", "Medyx: Appointment confirmed for {{PatientName}} with {{DoctorName}} on {{Date}} at {{Time}}.", "string", "Notification", "Template body for appointment confirmation SMS messages.");

            // Payment Gateway Settings
            await EnsureSystemSettingAsync("Payment:ActiveGateway", "none", "string", "Payment", "Currently active payment gateway key (none, paypal, stripe, etc.)");
            await EnsureSystemSettingAsync("Payment:PayPal:ClientId", "", "string", "Payment", "PayPal Client ID for API authentication.");
            await EnsureSystemSettingAsync("Payment:PayPal:ClientSecret", "", "string", "Payment", "PayPal Client Secret for API authentication.");
            await EnsureSystemSettingAsync("Payment:PayPal:TestMode", "true", "bool", "Payment", "PayPal test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Stripe:PublishableKey", "", "string", "Payment", "Stripe Publishable Key for client-side API calls.");
            await EnsureSystemSettingAsync("Payment:Stripe:SecretKey", "", "string", "Payment", "Stripe Secret Key for server-side API calls.");
            await EnsureSystemSettingAsync("Payment:Stripe:TestMode", "true", "bool", "Payment", "Stripe test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:PayU:MerchantKey", "", "string", "Payment", "PayU Merchant Key for API authentication.");
            await EnsureSystemSettingAsync("Payment:PayU:Salt", "", "string", "Payment", "PayU Salt for security hash generation.");
            await EnsureSystemSettingAsync("Payment:CCAvenue:MerchantId", "", "string", "Payment", "CCAvenue Merchant ID.");
            await EnsureSystemSettingAsync("Payment:CCAvenue:AccessCode", "", "string", "Payment", "CCAvenue Access Code for transactions.");
            await EnsureSystemSettingAsync("Payment:CCAvenue:WorkingKey", "", "string", "Payment", "CCAvenue Working Key for encryption.");
            await EnsureSystemSettingAsync("Payment:Instamojo:ApiKey", "", "string", "Payment", "Instamojo API Key for authentication.");
            await EnsureSystemSettingAsync("Payment:Instamojo:AuthToken", "", "string", "Payment", "Instamojo Auth Token for API access.");
            await EnsureSystemSettingAsync("Payment:Instamojo:TestMode", "true", "bool", "Payment", "Instamojo test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Paystack:PublicKey", "", "string", "Payment", "Paystack Public Key for client-side validation.");
            await EnsureSystemSettingAsync("Payment:Paystack:SecretKey", "", "string", "Payment", "Paystack Secret Key for server-side verification.");
            await EnsureSystemSettingAsync("Payment:Razorpay:KeyId", "", "string", "Payment", "Razorpay Key ID for API authentication.");
            await EnsureSystemSettingAsync("Payment:Razorpay:KeySecret", "", "string", "Payment", "Razorpay Key Secret for API authentication.");
            await EnsureSystemSettingAsync("Payment:Razorpay:TestMode", "true", "bool", "Payment", "Razorpay test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Paytm:MerchantId", "", "string", "Payment", "Paytm Merchant ID for transactions.");
            await EnsureSystemSettingAsync("Payment:Paytm:MerchantKey", "", "string", "Payment", "Paytm Merchant Key for security verification.");
            await EnsureSystemSettingAsync("Payment:Paytm:TestMode", "true", "bool", "Payment", "Paytm test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Midtrans:ClientKey", "", "string", "Payment", "Midtrans Client Key for client-side requests.");
            await EnsureSystemSettingAsync("Payment:Midtrans:ServerKey", "", "string", "Payment", "Midtrans Server Key for server-side requests.");
            await EnsureSystemSettingAsync("Payment:Midtrans:TestMode", "true", "bool", "Payment", "Midtrans test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Pesapal:ConsumerKey", "", "string", "Payment", "Pesapal Consumer Key for API authentication.");
            await EnsureSystemSettingAsync("Payment:Pesapal:ConsumerSecret", "", "string", "Payment", "Pesapal Consumer Secret for API authentication.");
            await EnsureSystemSettingAsync("Payment:Pesapal:TestMode", "true", "bool", "Payment", "Pesapal test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Flutterwave:PublicKey", "", "string", "Payment", "Flutterwave Public Key for transactions.");
            await EnsureSystemSettingAsync("Payment:Flutterwave:SecretKey", "", "string", "Payment", "Flutterwave Secret Key for API verification.");
            await EnsureSystemSettingAsync("Payment:Flutterwave:TestMode", "true", "bool", "Payment", "Flutterwave test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:IPayAfrica:MerchantId", "", "string", "Payment", "iPay Africa Merchant ID for transactions.");
            await EnsureSystemSettingAsync("Payment:IPayAfrica:HashKey", "", "string", "Payment", "iPay Africa Hash Key for security verification.");
            await EnsureSystemSettingAsync("Payment:JazzCash:MerchantId", "", "string", "Payment", "JazzCash Merchant ID for transactions.");
            await EnsureSystemSettingAsync("Payment:JazzCash:Password", "", "string", "Payment", "JazzCash Password for authentication.");
            await EnsureSystemSettingAsync("Payment:JazzCash:TestMode", "true", "bool", "Payment", "JazzCash test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Billplz:CollectionId", "", "string", "Payment", "Billplz Collection ID for invoicing.");
            await EnsureSystemSettingAsync("Payment:Billplz:ApiKey", "", "string", "Payment", "Billplz API Key for authentication.");
            await EnsureSystemSettingAsync("Payment:SSLCommerz:StoreId", "", "string", "Payment", "SSLCommerz Store ID for transactions.");
            await EnsureSystemSettingAsync("Payment:SSLCommerz:StorePassword", "", "string", "Payment", "SSLCommerz Store Password for authentication.");
            await EnsureSystemSettingAsync("Payment:SSLCommerz:TestMode", "true", "bool", "Payment", "SSLCommerz test mode enabled flag.");
            await EnsureSystemSettingAsync("Payment:Walkingm:ClientId", "", "string", "Payment", "Walkingm Client ID for API authentication.");
            await EnsureSystemSettingAsync("Payment:Walkingm:ClientSecret", "", "string", "Payment", "Walkingm Client Secret for API authentication.");
            await EnsureSystemSettingAsync("Payment:EasyPaisa:MerchantId", "", "string", "Payment", "EasyPaisa Merchant ID for transactions.");
            await EnsureSystemSettingAsync("Payment:EasyPaisa:HashKey", "", "string", "Payment", "EasyPaisa Hash Key for security verification.");
            await EnsureSystemSettingAsync("Payment:EasyPaisa:TestMode", "true", "bool", "Payment", "EasyPaisa test mode enabled flag.");
        }

        private async Task EnsureStep42TablesAsync()
        {
            // CmsPages
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[CmsPages]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CmsPages] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Title] NVARCHAR(200) NOT NULL,
        [Slug] NVARCHAR(200) NOT NULL,
        [Content] NVARCHAR(MAX) NULL,
        [MetaDescription] NVARCHAR(300) NULL,
        [FeaturedImage] NVARCHAR(300) NULL,
        [FontFamily] NVARCHAR(100) NULL,
        [FontSizePx] INT NULL,
        [Status] NVARCHAR(20) NOT NULL,
        [ShowInMenu] BIT NOT NULL DEFAULT(0),
        [SortOrder] INT NOT NULL DEFAULT(0),
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NULL,
        [CreatedBy] NVARCHAR(100) NULL,
        [UpdatedBy] NVARCHAR(100) NULL
    );
    CREATE UNIQUE INDEX [IX_CmsPages_Slug] ON [dbo].[CmsPages]([Slug]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[CmsPages]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'[dbo].[CmsPages]', N'FeaturedImage') IS NULL
        ALTER TABLE [dbo].[CmsPages] ADD [FeaturedImage] NVARCHAR(300) NULL;

    IF COL_LENGTH(N'[dbo].[CmsPages]', N'FontFamily') IS NULL
        ALTER TABLE [dbo].[CmsPages] ADD [FontFamily] NVARCHAR(100) NULL;

    IF COL_LENGTH(N'[dbo].[CmsPages]', N'FontSizePx') IS NULL
        ALTER TABLE [dbo].[CmsPages] ADD [FontSizePx] INT NULL;
END");

            // CmsNotices
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[CmsNotices]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CmsNotices] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Title] NVARCHAR(200) NOT NULL,
        [Slug] NVARCHAR(200) NOT NULL,
        [Summary] NVARCHAR(MAX) NULL,
        [Content] NVARCHAR(MAX) NULL,
        [Type] NVARCHAR(20) NOT NULL,
        [FeaturedImage] NVARCHAR(300) NULL,
        [IsActive] BIT NOT NULL DEFAULT(1),
        [PublishedAt] DATETIME2 NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NULL,
        [CreatedBy] NVARCHAR(100) NULL
    );
    CREATE UNIQUE INDEX [IX_CmsNotices_Slug] ON [dbo].[CmsNotices]([Slug]);
END");

            // DoctorShifts
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[DoctorShifts]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DoctorShifts] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [DoctorId] INT NOT NULL,
        [DayOfWeek] INT NOT NULL,
        [StartTime] TIME NOT NULL,
        [EndTime] TIME NOT NULL,
        [SlotDurationMinutes] INT NOT NULL DEFAULT(15),
        [MaxPatientsPerSlot] INT NOT NULL DEFAULT(1),
        [IsActive] BIT NOT NULL DEFAULT(1),
        CONSTRAINT [FK_DoctorShifts_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[Doctors]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_DoctorShifts_DoctorId] ON [dbo].[DoctorShifts]([DoctorId]);
END");

            // PublicAppointmentRequests
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PublicAppointmentRequests]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PublicAppointmentRequests] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PatientName] NVARCHAR(150) NOT NULL,
        [Phone] NVARCHAR(20) NOT NULL,
        [Email] NVARCHAR(200) NULL,
        [Gender] NVARCHAR(10) NULL,
        [Age] NVARCHAR(10) NULL,
        [PatientId] INT NOT NULL,
        [DoctorId] INT NOT NULL,
        [PreferredDate] DATETIME2 NOT NULL,
        [PreferredTime] TIME NOT NULL,
        [Symptoms] NVARCHAR(500) NULL,
        [Notes] NVARCHAR(500) NULL,
        [Status] NVARCHAR(20) NOT NULL,
        [AdminNotes] NVARCHAR(300) NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NULL,
        [IpAddress] NVARCHAR(45) NULL,
        CONSTRAINT [FK_PublicAppointmentRequests_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PublicAppointmentRequests_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[Doctors]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PublicAppointmentRequests_PatientId] ON [dbo].[PublicAppointmentRequests]([PatientId]);
    CREATE INDEX [IX_PublicAppointmentRequests_DoctorId] ON [dbo].[PublicAppointmentRequests]([DoctorId]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PublicAppointmentRequests]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'[dbo].[PublicAppointmentRequests]', N'PatientId') IS NULL
    BEGIN
        ALTER TABLE [dbo].[PublicAppointmentRequests] ADD [PatientId] INT NULL;
    END
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PublicAppointmentRequests]', N'U') IS NOT NULL
   AND COL_LENGTH(N'[dbo].[PublicAppointmentRequests]', N'PatientId') IS NOT NULL
BEGIN
    UPDATE pr
    SET pr.PatientId = p.Id
    FROM [dbo].[PublicAppointmentRequests] pr
    INNER JOIN [dbo].[Patients] p ON p.Phone = pr.Phone
    WHERE pr.PatientId IS NULL;

    UPDATE pr
    SET pr.PatientId = p.Id
    FROM [dbo].[PublicAppointmentRequests] pr
    INNER JOIN [dbo].[Patients] p ON p.Email = pr.Email
    WHERE pr.PatientId IS NULL AND pr.Email IS NOT NULL;

    UPDATE pr
    SET pr.PatientId = fallbackPatient.Id
    FROM [dbo].[PublicAppointmentRequests] pr
    CROSS APPLY (SELECT TOP 1 Id FROM [dbo].[Patients] ORDER BY Id) fallbackPatient
    WHERE pr.PatientId IS NULL;
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PublicAppointmentRequests]', N'U') IS NOT NULL
   AND COL_LENGTH(N'[dbo].[PublicAppointmentRequests]', N'PatientId') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PublicAppointmentRequests_Patients_PatientId'
   )
BEGIN
    ALTER TABLE [dbo].[PublicAppointmentRequests] ALTER COLUMN [PatientId] INT NOT NULL;
    ALTER TABLE [dbo].[PublicAppointmentRequests]
        ADD CONSTRAINT [FK_PublicAppointmentRequests_Patients_PatientId]
        FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE NO ACTION;
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PublicAppointmentRequests]', N'U') IS NOT NULL
   AND COL_LENGTH(N'[dbo].[PublicAppointmentRequests]', N'PatientId') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM sys.indexes
       WHERE name = N'IX_PublicAppointmentRequests_PatientId'
         AND object_id = OBJECT_ID(N'[dbo].[PublicAppointmentRequests]')
   )
BEGIN
    CREATE INDEX [IX_PublicAppointmentRequests_PatientId] ON [dbo].[PublicAppointmentRequests]([PatientId]);
END");

            // CmsMenuItems (depends on CmsPages)
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[CmsMenuItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CmsMenuItems] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Label] NVARCHAR(100) NOT NULL,
        [Url] NVARCHAR(300) NULL,
        [CmsPageId] INT NULL,
        [SortOrder] INT NOT NULL DEFAULT(0),
        [IsActive] BIT NOT NULL DEFAULT(1),
        [OpenInNewTab] BIT NOT NULL DEFAULT(0),
        CONSTRAINT [FK_CmsMenuItems_CmsPages_CmsPageId] FOREIGN KEY ([CmsPageId]) REFERENCES [dbo].[CmsPages]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_CmsMenuItems_CmsPageId] ON [dbo].[CmsMenuItems]([CmsPageId]);
END");
        }

        private async Task EnsureUserThemePreferenceTableAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[UserThemePreferences]', N'U') IS NULL
BEGIN
    DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);
    DECLARE @sql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[UserThemePreferences] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [ThemeId] NVARCHAR(50) NOT NULL,
        [PreferenceSince] DATETIME2 NOT NULL,
        [IsDefault] BIT NOT NULL DEFAULT(0),
        CONSTRAINT [FK_UserThemePreferences_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [UX_UserThemePreferences_UserId] ON [dbo].[UserThemePreferences]([UserId]);';

    EXEC sp_executesql @sql;
END");
        }

        private async Task EnsureLicenseTablesAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[LicenseRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LicenseRecords] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [LicenseReference] NVARCHAR(100) NOT NULL,
        [ProductName] NVARCHAR(100) NOT NULL CONSTRAINT [DF_LicenseRecords_ProductName] DEFAULT('MedyxHMS'),
        [TenantId] NVARCHAR(150) NOT NULL CONSTRAINT [DF_LicenseRecords_TenantId] DEFAULT('UNCONFIGURED'),
        [LicenseGuid] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_LicenseRecords_LicenseGuid] DEFAULT('00000000-0000-0000-0000-000000000000'),
        [IssuedAtUtc] DATETIME2 NOT NULL,
        [ExpiresAtUtc] DATETIME2 NOT NULL,
        [MaxConcurrentUsers] INT NOT NULL CONSTRAINT [DF_LicenseRecords_MaxConcurrentUsers] DEFAULT(0),
        [VerificationKey] NVARCHAR(64) NOT NULL CONSTRAINT [DF_LicenseRecords_VerificationKey] DEFAULT(''),
        [LicensedModulesCsv] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_LicensedModulesCsv] DEFAULT(''),
        [PublicKeyModulusHex] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_PublicKeyModulusHex] DEFAULT(''),
        [PublicKeyExponentHex] NVARCHAR(40) NOT NULL CONSTRAINT [DF_LicenseRecords_PublicKeyExponentHex] DEFAULT(''),
        [Nonce] NVARCHAR(120) NOT NULL CONSTRAINT [DF_LicenseRecords_Nonce] DEFAULT('N/A'),
        [SignatureAlgorithm] NVARCHAR(40) NOT NULL CONSTRAINT [DF_LicenseRecords_SignatureAlgorithm] DEFAULT('RSA-SHA256'),
        [SignatureHex] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_SignatureHex] DEFAULT(''),
        [EncodedLicenseFile] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_EncodedLicenseFile] DEFAULT(''),
        [CanonicalPayloadJson] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_CanonicalPayloadJson] DEFAULT(''),
        [PayloadSha256Hex] NVARCHAR(64) NOT NULL CONSTRAINT [DF_LicenseRecords_PayloadSha256Hex] DEFAULT(''),
        [IsSignatureValid] BIT NOT NULL CONSTRAINT [DF_LicenseRecords_IsSignatureValid] DEFAULT(0),
        [LastValidatedAtUtc] DATETIME2 NULL,
        [Status] NVARCHAR(30) NOT NULL,
        [LastReminderSentAtUtc] DATETIME2 NULL,
        [LastReminderCycleExpiryUtc] DATETIME2 NULL,
        [RenewedByUserId] NVARCHAR(450) NULL,
        [RenewedAtUtc] DATETIME2 NULL,
        [RenewalTermYears] INT NULL,
        [Notes] NVARCHAR(1000) NULL,
        [IsActive] BIT NOT NULL DEFAULT(1),
        [CreatedAtUtc] DATETIME2 NOT NULL,
        [UpdatedAtUtc] DATETIME2 NOT NULL
    );

    CREATE INDEX [IX_LicenseRecords_IsActive_ExpiresAtUtc]
        ON [dbo].[LicenseRecords]([IsActive], [ExpiresAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[LicenseAuditLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LicenseAuditLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [LicenseRecordId] INT NOT NULL,
        [ActionType] NVARCHAR(50) NOT NULL,
        [PerformedByUserId] NVARCHAR(450) NULL,
        [PerformedAtUtc] DATETIME2 NOT NULL,
        [OldExpiresAtUtc] DATETIME2 NULL,
        [NewExpiresAtUtc] DATETIME2 NULL,
        [RenewalTermYears] INT NULL,
        [Details] NVARCHAR(2000) NULL,
        [IpAddress] NVARCHAR(64) NULL,
        CONSTRAINT [FK_LicenseAuditLogs_LicenseRecords_LicenseRecordId]
            FOREIGN KEY ([LicenseRecordId]) REFERENCES [dbo].[LicenseRecords]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_LicenseAuditLogs_LicenseRecordId_PerformedAtUtc]
        ON [dbo].[LicenseAuditLogs]([LicenseRecordId], [PerformedAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[LicenseReminderLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LicenseReminderLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [LicenseRecordId] INT NOT NULL,
        [ReminderType] NVARCHAR(50) NOT NULL,
        [TargetExpiryUtc] DATETIME2 NOT NULL,
        [TriggeredAtUtc] DATETIME2 NOT NULL,
        [SentToCount] INT NOT NULL DEFAULT(0),
        [Status] NVARCHAR(30) NOT NULL,
        [ErrorMessage] NVARCHAR(2000) NULL,
        CONSTRAINT [FK_LicenseReminderLogs_LicenseRecords_LicenseRecordId]
            FOREIGN KEY ([LicenseRecordId]) REFERENCES [dbo].[LicenseRecords]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_LicenseReminderLogs_LicenseRecordId_TargetExpiryUtc_TriggeredAtUtc]
        ON [dbo].[LicenseReminderLogs]([LicenseRecordId], [TargetExpiryUtc], [TriggeredAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[LicenseRecords]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'ProductName') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [ProductName] NVARCHAR(100) NOT NULL CONSTRAINT [DF_LicenseRecords_ProductName_Mig] DEFAULT('MedyxHMS');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'TenantId') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [TenantId] NVARCHAR(150) NOT NULL CONSTRAINT [DF_LicenseRecords_TenantId_Mig] DEFAULT('UNCONFIGURED');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'LicenseGuid') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [LicenseGuid] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_LicenseRecords_LicenseGuid_Mig] DEFAULT('00000000-0000-0000-0000-000000000000');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'MaxConcurrentUsers') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [MaxConcurrentUsers] INT NOT NULL CONSTRAINT [DF_LicenseRecords_MaxConcurrentUsers_Mig] DEFAULT(0);

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'VerificationKey') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [VerificationKey] NVARCHAR(64) NOT NULL CONSTRAINT [DF_LicenseRecords_VerificationKey_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'LicensedModulesCsv') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [LicensedModulesCsv] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_LicensedModulesCsv_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'PublicKeyModulusHex') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [PublicKeyModulusHex] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_PublicKeyModulusHex_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'PublicKeyExponentHex') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [PublicKeyExponentHex] NVARCHAR(40) NOT NULL CONSTRAINT [DF_LicenseRecords_PublicKeyExponentHex_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'Nonce') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [Nonce] NVARCHAR(120) NOT NULL CONSTRAINT [DF_LicenseRecords_Nonce_Mig] DEFAULT('N/A');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'SignatureAlgorithm') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [SignatureAlgorithm] NVARCHAR(40) NOT NULL CONSTRAINT [DF_LicenseRecords_SignatureAlgorithm_Mig] DEFAULT('RSA-SHA256');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'SignatureHex') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [SignatureHex] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_SignatureHex_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'EncodedLicenseFile') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [EncodedLicenseFile] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_EncodedLicenseFile_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'CanonicalPayloadJson') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [CanonicalPayloadJson] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_LicenseRecords_CanonicalPayloadJson_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'PayloadSha256Hex') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [PayloadSha256Hex] NVARCHAR(64) NOT NULL CONSTRAINT [DF_LicenseRecords_PayloadSha256Hex_Mig] DEFAULT('');

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'IsSignatureValid') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [IsSignatureValid] BIT NOT NULL CONSTRAINT [DF_LicenseRecords_IsSignatureValid_Mig] DEFAULT(0);

    IF COL_LENGTH(N'[dbo].[LicenseRecords]', N'LastValidatedAtUtc') IS NULL
        ALTER TABLE [dbo].[LicenseRecords] ADD [LastValidatedAtUtc] DATETIME2 NULL;
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[UserSessions]', N'U') IS NULL
BEGIN
    DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);
    DECLARE @sql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[UserSessions] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [SessionId] NVARCHAR(128) NOT NULL,
        [ActiveRole] NVARCHAR(50) NOT NULL,
        [IpAddress] NVARCHAR(64) NULL,
        [UserAgent] NVARCHAR(512) NULL,
        [LoginAtUtc] DATETIME2 NOT NULL,
        [LastActivityUtc] DATETIME2 NOT NULL,
        [LogoutAtUtc] DATETIME2 NULL,
        [IsActive] BIT NOT NULL DEFAULT(1),
        CONSTRAINT [FK_UserSessions_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX [UX_UserSessions_SessionId] ON [dbo].[UserSessions]([SessionId]);
    CREATE INDEX [IX_UserSessions_IsActive_LastActivityUtc_ActiveRole] ON [dbo].[UserSessions]([IsActive], [LastActivityUtc], [ActiveRole]);
    CREATE INDEX [IX_UserSessions_UserId_IsActive_LastActivityUtc] ON [dbo].[UserSessions]([UserId], [IsActive], [LastActivityUtc]);';

    EXEC sp_executesql @sql;
END");
        }

        private async Task EnsureChatbotTablesAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatSessions]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatSessions] (
        [Id] NVARCHAR(64) NOT NULL PRIMARY KEY,
        [UserId] NVARCHAR(450) NULL,
        [UserRole] NVARCHAR(40) NOT NULL,
        [StartedAtUtc] DATETIME2 NOT NULL,
        [EndedAtUtc] DATETIME2 NULL,
        [Status] NVARCHAR(30) NOT NULL,
        [Channel] NVARCHAR(20) NOT NULL,
        [IsEscalated] BIT NOT NULL DEFAULT(0),
        [IsUnresolved] BIT NOT NULL DEFAULT(0),
        [PreferredLanguage] NVARCHAR(12) NOT NULL DEFAULT('en')
    );

    CREATE INDEX [IX_ChatSessions_UserId_StartedAtUtc]
        ON [dbo].[ChatSessions]([UserId], [StartedAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatMessages]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessages] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SessionId] NVARCHAR(64) NOT NULL,
        [SenderType] NVARCHAR(20) NOT NULL,
        [Content] NVARCHAR(MAX) NOT NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL,
        [ModerationStatus] NVARCHAR(30) NOT NULL,
        [TokenCount] INT NOT NULL DEFAULT(0),
        [Category] NVARCHAR(30) NOT NULL DEFAULT('General'),
        CONSTRAINT [FK_ChatMessages_ChatSessions_SessionId]
            FOREIGN KEY ([SessionId]) REFERENCES [dbo].[ChatSessions]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_ChatMessages_SessionId_CreatedAtUtc]
        ON [dbo].[ChatMessages]([SessionId], [CreatedAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatSessions]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'[dbo].[ChatSessions]', N'IsEscalated') IS NULL
        ALTER TABLE [dbo].[ChatSessions] ADD [IsEscalated] BIT NOT NULL CONSTRAINT [DF_ChatSessions_IsEscalated] DEFAULT(0);

    IF COL_LENGTH(N'[dbo].[ChatSessions]', N'IsUnresolved') IS NULL
        ALTER TABLE [dbo].[ChatSessions] ADD [IsUnresolved] BIT NOT NULL CONSTRAINT [DF_ChatSessions_IsUnresolved] DEFAULT(0);

    IF COL_LENGTH(N'[dbo].[ChatSessions]', N'PreferredLanguage') IS NULL
        ALTER TABLE [dbo].[ChatSessions] ADD [PreferredLanguage] NVARCHAR(12) NOT NULL CONSTRAINT [DF_ChatSessions_PreferredLanguage] DEFAULT('en');
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatMessages]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'[dbo].[ChatMessages]', N'Category') IS NULL
        ALTER TABLE [dbo].[ChatMessages] ADD [Category] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ChatMessages_Category] DEFAULT('General');
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatFeedback]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatFeedback] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SessionId] NVARCHAR(64) NOT NULL,
        [MessageId] BIGINT NULL,
        [FeedbackType] NVARCHAR(20) NOT NULL,
        [Comment] NVARCHAR(1000) NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL,
        CONSTRAINT [FK_ChatFeedback_ChatSessions_SessionId]
            FOREIGN KEY ([SessionId]) REFERENCES [dbo].[ChatSessions]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ChatFeedback_ChatMessages_MessageId]
            FOREIGN KEY ([MessageId]) REFERENCES [dbo].[ChatMessages]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_ChatFeedback_SessionId_CreatedAtUtc]
        ON [dbo].[ChatFeedback]([SessionId], [CreatedAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatEscalations]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatEscalations] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SessionId] NVARCHAR(64) NOT NULL,
        [MessageId] BIGINT NULL,
        [UserId] NVARCHAR(450) NULL,
        [EscalationType] NVARCHAR(30) NOT NULL,
        [Reason] NVARCHAR(1200) NOT NULL,
        [Status] NVARCHAR(30) NOT NULL,
        [TargetContact] NVARCHAR(200) NULL,
        [ResolvedByUserId] NVARCHAR(450) NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL,
        [ResolvedAtUtc] DATETIME2 NULL,
        CONSTRAINT [FK_ChatEscalations_ChatSessions_SessionId]
            FOREIGN KEY ([SessionId]) REFERENCES [dbo].[ChatSessions]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ChatEscalations_ChatMessages_MessageId]
            FOREIGN KEY ([MessageId]) REFERENCES [dbo].[ChatMessages]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_ChatEscalations_Status_CreatedAtUtc]
        ON [dbo].[ChatEscalations]([Status], [CreatedAtUtc]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatbotEventLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatbotEventLogs] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SessionId] NVARCHAR(64) NULL,
        [MessageId] BIGINT NULL,
        [EventType] NVARCHAR(50) NOT NULL,
        [Severity] NVARCHAR(20) NOT NULL,
        [Details] NVARCHAR(2000) NOT NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL
    );

    CREATE INDEX [IX_ChatbotEventLogs_SessionId_CreatedAtUtc]
        ON [dbo].[ChatbotEventLogs]([SessionId], [CreatedAtUtc]);
END");

            // Consent tables were added to the model after many databases were created, and
            // EnsureCreated() never adds tables to an existing database.
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ChatbotConsents]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatbotConsents] (
        [Id] BIGINT NOT NULL IDENTITY(1,1) CONSTRAINT [PK_ChatbotConsents] PRIMARY KEY,
        [UserId] NVARCHAR(450) NULL,
        [ConsentVersion] NVARCHAR(10) NOT NULL,
        [ConsentedToAiProcessing] BIT NOT NULL,
        [ConsentedToDataRetention] BIT NOT NULL,
        [ConsentedToThirdPartyProcessing] BIT NOT NULL,
        [UserIpAddress] NVARCHAR(50) NULL,
        [UserAgent] NVARCHAR(500) NULL,
        [ConsentedAtUtc] DATETIME2 NOT NULL,
        [RevokedAtUtc] DATETIME2 NULL,
        [IsActive] BIT NOT NULL,
        [RevocationReason] NVARCHAR(500) NULL
    );
END

IF OBJECT_ID(N'[dbo].[ChatbotConsentAudits]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatbotConsentAudits] (
        [Id] BIGINT NOT NULL IDENTITY(1,1) CONSTRAINT [PK_ChatbotConsentAudits] PRIMARY KEY,
        [ConsentId] BIGINT NULL,
        [UserId] NVARCHAR(450) NULL,
        [Action] NVARCHAR(30) NOT NULL,
        [ConsentVersion] NVARCHAR(10) NOT NULL,
        [ConsentStateJson] NVARCHAR(MAX) NOT NULL,
        [UserIpAddress] NVARCHAR(500) NULL,
        [UserAgent] NVARCHAR(500) NULL,
        [Notes] NVARCHAR(500) NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL
    );
END");

            await EnsureSystemSettingAsync("ChatbotEnabled", "true", "bool", "Chatbot", "Enable or disable chatbot globally.");
            await EnsureSystemSettingAsync("ChatbotEnabledForPatients", "true", "bool", "Chatbot", "Allow chatbot access for patient users.");
            await EnsureSystemSettingAsync("ChatbotEnabledForStaff", "true", "bool", "Chatbot", "Allow chatbot access for staff users.");
            await EnsureSystemSettingAsync("ChatbotEnabledForAdmins", "true", "bool", "Chatbot", "Allow chatbot access for admin and superadmin users.");
            await EnsureSystemSettingAsync("ChatbotEnableEscalation", "true", "bool", "Chatbot", "Allow escalation handoff workflow.");
            await EnsureSystemSettingAsync("ChatbotEnableAppointmentGuidance", "true", "bool", "Chatbot", "Enable appointment guided assistance.");
            await EnsureSystemSettingAsync("ChatbotEnableBillingGuidance", "true", "bool", "Chatbot", "Enable billing/payment guided assistance.");
            await EnsureSystemSettingAsync("ChatbotEnableMultilingual", "false", "bool", "Chatbot", "Enable multilingual strategy in chatbot responses.");
            await EnsureSystemSettingAsync("ChatbotSupportedLanguages", "en,es,fr,ar", "string", "Chatbot", "Supported language codes for chatbot usage.");
            await EnsureSystemSettingAsync("ChatbotDefaultLanguage", "en", "string", "Chatbot", "Default chatbot language.");
            await EnsureSystemSettingAsync("ChatbotModel", "gpt-4o-mini", "string", "Chatbot", "Configured provider model for chatbot responses.");
            await EnsureSystemSettingAsync("ChatbotTemperature", "0.2", "decimal", "Chatbot", "Configured model temperature for chatbot responses.");
            await EnsureSystemSettingAsync("ChatbotMaxTokens", "350", "int", "Chatbot", "Configured max token target for chatbot responses.");
            await EnsureSystemSettingAsync("ChatbotHourlyUsageLimit", "100", "int", "Chatbot", "Per-user per-hour chatbot request cap.");
            await EnsureSystemSettingAsync("ChatbotUnresolvedThreshold", "0.45", "decimal", "Chatbot", "Confidence threshold under which escalation is suggested.");
            await EnsureSystemSettingAsync("ChatbotSupportContact", "support@hospital.com", "string", "Chatbot", "Support contact for chatbot handoff.");
            await EnsureSystemSettingAsync("ChatbotRetentionDays", "90", "int", "Chatbot", "Retention window for chat sessions and messages.");
            await EnsureSystemSettingAsync("ChatbotEventLogRetentionDays", "30", "int", "Chatbot", "Retention window for chatbot event logs.");
            await EnsureSystemSettingAsync("ChatbotEnablePiiRedaction", "true", "bool", "Chatbot", "Enable PII redaction for chatbot event log details.");
            await EnsureSystemSettingAsync("ChatbotRedactionLevel", "Standard", "string", "Chatbot", "PII redaction level: Minimal, Standard, Strict.");
            await EnsureSystemSettingAsync("ChatbotDeleteUnconsentedData", "true", "bool", "Chatbot", "Delete retained chat data when data-retention consent is revoked.");
            await EnsureSystemSettingAsync("ChatbotAppointmentGuidance.en", "To book: open Appointment module, choose doctor, date, and confirm slot.", "string", "Chatbot", "English appointment guidance template.");
            await EnsureSystemSettingAsync("ChatbotBillingGuidance.en", "To pay bills: open Billing module, review invoice, choose method, and submit payment.", "string", "Chatbot", "English billing guidance template.");
        }

        private async Task SeedLicenseDefaultsAsync()
        {
            await EnsureSystemSettingAsync(
                "LicenseReminderSubject",
                "MedyxHMS license expires in {DaysRemaining} days",
                "string",
                "Licensing",
                "Reminder email subject template for license expiry notifications.");

            await EnsureSystemSettingAsync(
                "LicenseReminderBody",
                "This is a reminder that your MedyxHMS license will expire soon.\n\nExpiry Date: {ExpiryDate}\nDays Remaining: {DaysRemaining}\n\nPlease arrange payment and contact a SuperAdmin user to complete the renewal.\nSuperAdmin Contact: {SuperAdminContact}\nBilling Contact: {BillingContact}\n\nHospital/App: {HospitalName}",
                "string",
                "Licensing",
                "Reminder email body template for license expiry notifications.");

            await EnsureSystemSettingAsync(
                "LicenseSuperAdminContact",
                "superadmin@hospital.com",
                "string",
                "Licensing",
                "Default SuperAdmin contact guidance displayed on license workflows.");

            await EnsureSystemSettingAsync(
                "LicenseBillingContact",
                "superadmin@hospital.com",
                "string",
                "Licensing",
                "Billing contact guidance displayed on license reminders and expired screens.");

            await EnsureSystemSettingAsync(
                "LicenseExpectedProductName",
                "MedyxHMS",
                "string",
                "Licensing",
                "Expected ProductName in signed license payload.");

            await EnsureSystemSettingAsync(
                "LicenseTenantId",
                "UNCONFIGURED",
                "string",
                "Licensing",
                "Expected TenantId in signed license payload.");

            await EnsureSystemSettingAsync(
                "LicensePublicKeyModulusHex",
                string.Empty,
                "string",
                "Licensing",
                "Vendor RSA public modulus (hex) used to verify license signatures.");

            await EnsureSystemSettingAsync(
                "LicensePublicKeyExponentHex",
                string.Empty,
                "string",
                "Licensing",
                "Vendor RSA public exponent (hex) used to verify license signatures.");

            await EnsureSystemSettingAsync(
                "LicenseVerificationKey",
                string.Empty,
                "string",
                "Licensing",
                "Derived verification key fingerprint from configured public key used to bind signed licenses.");
        }

        private async Task EnsureModuleTablesAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[SystemModules]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SystemModules] (
        [Id]                INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Key]               NVARCHAR(50)  NOT NULL,
        [DisplayName]       NVARCHAR(100) NOT NULL,
        [Description]       NVARCHAR(300) NULL,
        [Icon]              NVARCHAR(100) NULL,
        [IsGloballyEnabled] BIT NOT NULL DEFAULT(1),
        [SortOrder]         INT NOT NULL DEFAULT(0),
        [CreatedAtUtc]      DATETIME2 NOT NULL,
        [UpdatedAtUtc]      DATETIME2 NOT NULL,
        [UpdatedByUserId]   NVARCHAR(450) NULL
    );
    CREATE UNIQUE INDEX [UX_SystemModules_Key] ON [dbo].[SystemModules]([Key]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[UserModuleAccesses]', N'U') IS NULL
BEGIN
    DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);
    DECLARE @sql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[UserModuleAccesses] (
        [Id]              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId]          NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [ModuleId]        INT NOT NULL,
        [IsEnabled]       BIT NOT NULL DEFAULT(1),
        [CreatedAtUtc]    DATETIME2 NOT NULL,
        [UpdatedAtUtc]    DATETIME2 NOT NULL,
        [UpdatedByUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NULL,
        CONSTRAINT [FK_UserModuleAccesses_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserModuleAccesses_SystemModules_ModuleId]
            FOREIGN KEY ([ModuleId]) REFERENCES [dbo].[SystemModules]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [UX_UserModuleAccesses_UserId_ModuleId]
        ON [dbo].[UserModuleAccesses]([UserId], [ModuleId]);';

    EXEC sp_executesql @sql;
END");
        }

        private async Task EnsureAccountApprovalTableAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[AccountApprovalRequests]', N'U') IS NULL
BEGIN
    DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);
    DECLARE @sql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[AccountApprovalRequests] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [RequestedUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [RequestedRole] NVARCHAR(100) NOT NULL,
        [Status] NVARCHAR(30) NOT NULL,
        [RequestedAtUtc] DATETIME2 NOT NULL,
        [Notes] NVARCHAR(1000) NULL,
        [ApprovedByUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NULL,
        [ApprovedAtUtc] DATETIME2 NULL,
        CONSTRAINT [FK_AccountApprovalRequests_AspNetUsers_RequestedUserId]
            FOREIGN KEY ([RequestedUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX [UX_AccountApprovalRequests_RequestedUserId]
        ON [dbo].[AccountApprovalRequests]([RequestedUserId]);

    CREATE INDEX [IX_AccountApprovalRequests_Status_RequestedAtUtc]
        ON [dbo].[AccountApprovalRequests]([Status], [RequestedAtUtc]);';

    EXEC sp_executesql @sql;
END");
        }

        private static readonly (string Key, string DisplayName, string? Description, string? Icon, int SortOrder)[] DefaultModules =
        {
            ("Dashboard",          "Dashboard",                  "Main dashboard",                        "fas fa-tachometer-alt",     1),
            ("Patient",            "Patient Management",         "Patient registration and records",      "fas fa-user-injured",       2),
            ("Appointment",        "Appointments",               "Appointment scheduling",                "fas fa-calendar-check",     3),
            ("OPD",                "Outpatient Department",      "OPD visits and consultations",          "fas fa-stethoscope",        4),
            ("IPD",                "Inpatient Department",       "IPD admissions and wards",              "fas fa-bed",               5),
            ("Billing",            "Billing",                    "Invoices and payments",                 "fas fa-file-invoice-dollar", 6),
            ("Prescription",       "Pharmacy & Prescription",    "Pharmacy and prescriptions",            "fas fa-pills",             7),
            ("Lab",                "Laboratory",                 "Lab tests and results",                 "fas fa-flask",             8),
            ("Radiology",          "Radiology",                  "Radiology tests and reports",           "fas fa-x-ray",             9),
            ("BloodBank",          "Blood Bank",                 "Blood inventory and issues",            "fas fa-tint",              10),
            ("OperationTheatre",   "Operation Theatre",          "OT scheduling and records",             "fas fa-hospital",          11),
            ("FrontOffice",        "Front Office",               "Visitor and complaint management",      "fas fa-concierge-bell",    12),
            ("Attendance",         "Attendance",                 "Staff attendance tracking",             "fas fa-clipboard-check",   13),
            ("Leave",              "Leave Management",           "Leave requests and balances",           "fas fa-calendar-minus",    14),
            ("Payroll",            "Payroll",                    "Staff payroll processing",              "fas fa-money-check-alt",   15),
            ("Certificate",        "Certificates & ID Cards",    "Certificate and ID card issuance",      "fas fa-id-card",           16),
            ("Referral",           "Referrals",                  "Patient referral management",           "fas fa-share-alt",         17),
            ("Report",             "Reports",                    "System reports and analytics",          "fas fa-chart-bar",         18),
            ("PatientPortal",      "Patient Portal",             "Patient self-service portal",           "fas fa-user-circle",       19),
            ("Ambulance",          "Ambulance Management",       "Ambulance dispatch and tracking",       "fas fa-ambulance",         20),
            ("Chatbot",            "Chatbot",                    "AI chatbot assistant",                  "fas fa-robot",             21),
            ("CMS",                "CMS / Public Website",       "Public website and CMS management",     "fas fa-globe",             22),
            ("License",            "License Management",         "System license management",             "fas fa-key",               23),
            ("BirthDeath",         "Birth / Death Records",      "Hospital birth and death certificates", "fas fa-baby",              24),
            ("TPA",                "TPA Management",             "Third party administrator claims",      "fas fa-handshake",         25),
            ("Messaging",          "Internal Messaging",         "Staff internal messaging",              "fas fa-comments",          26),
            ("Inventory",          "Inventory Management",       "Hospital supply inventory",             "fas fa-boxes",             27),
            ("DownloadCenter",     "Download Center",            "Staff document downloads",              "fas fa-download",          28),
            ("LiveConsultation",   "Live Consultation",          "Video consultation sessions",           "fas fa-video",             29),
            ("BedManagement",      "Bed Management",             "Hospital bed tracking and assignment",  "fas fa-procedures",        30),
            ("Emergency", "Emergency Department", "Triage, tracking board and disposition", "fas fa-truck-medical", 31),
            ("Nursing", "Nursing", "Ward worklist, care plans, handovers and eMAR", "fas fa-user-nurse", 32),
            ("ClinicalChart", "Electronic Health Record", "Patient chart, orders, results and decision support", "fas fa-notes-medical", 33),
            ("Roster", "Staff Roster", "Shift planning", "fas fa-calendar-days", 34),
            ("Procurement", "Procurement", "Purchase requests, orders and stock transfers", "fas fa-cart-flatbed", 35),
            ("Specialty", "Specialist Services", "Specialist programmes and forms", "fas fa-ribbon", 36),
            ("Quality", "Quality and Safety", "Incidents, audits, infection surveillance and indicators", "fas fa-shield-heart", 37),
        };

        private async Task SeedSystemModulesAsync()
        {
            var now = DateTime.UtcNow;
            foreach (var (key, displayName, description, icon, sortOrder) in DefaultModules)
            {
                if (!await _context.SystemModules.AnyAsync(m => m.Key == key))
                {
                    _context.SystemModules.Add(new MedyxHMS.Models.SystemModule
                    {
                        Key = key,
                        DisplayName = displayName,
                        Description = description,
                        Icon = icon,
                        IsGloballyEnabled = true,
                        SortOrder = sortOrder,
                        CreatedAtUtc = now,
                        UpdatedAtUtc = now
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task EnsureSystemSettingAsync(string key, string value, string type, string category, string description)
        {
            if (await _context.Settings.AnyAsync(setting => setting.Key == key))
                return;

            _context.Settings.Add(new Setting
            {
                Key = key,
                Value = value,
                Type = type,
                Category = category,
                Description = description,
                IsSystem = true,
                CreatedDate = DateTime.Now,
                ModifiedBy = "System"
            });

            await _context.SaveChangesAsync();
        }

        private async Task EnsureNotificationDeliveryLogTableAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[NotificationDeliveryLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[NotificationDeliveryLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Channel] NVARCHAR(20) NOT NULL,
        [Provider] NVARCHAR(50) NOT NULL,
        [Recipient] NVARCHAR(200) NOT NULL,
        [Subject] NVARCHAR(200) NULL,
        [MessageBody] NVARCHAR(MAX) NOT NULL,
        [Status] NVARCHAR(20) NOT NULL,
        [ProviderResponse] NVARCHAR(2000) NULL,
        [RelatedEntityType] NVARCHAR(50) NULL,
        [RelatedEntityId] NVARCHAR(100) NULL,
        [IsTest] BIT NOT NULL DEFAULT(0),
        [CreatedAt] DATETIME2 NOT NULL
    );

    CREATE INDEX [IX_NotificationDeliveryLogs_CreatedAt_Channel_Status]
        ON [dbo].[NotificationDeliveryLogs]([CreatedAt], [Channel], [Status]);
END");
        }

        private async Task EnsureClinicalEnhancementTablesAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PatientInsurances]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PatientInsurances] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PatientId] INT NOT NULL,
        [ProviderName] NVARCHAR(100) NOT NULL DEFAULT(''),
        [PolicyNumber] NVARCHAR(100) NOT NULL DEFAULT(''),
        [InsurancePlan] NVARCHAR(100) NOT NULL DEFAULT(''),
        [HolderName] NVARCHAR(100) NOT NULL DEFAULT(''),
        [ValidFrom] DATETIME2 NULL,
        [ValidTo] DATETIME2 NULL,
        [ContactNumber] NVARCHAR(100) NOT NULL DEFAULT(''),
        [Notes] NVARCHAR(1000) NOT NULL DEFAULT(''),
        [IsActive] BIT NOT NULL DEFAULT(1),
        [CreatedAtUtc] DATETIME2 NOT NULL,
        [UpdatedAtUtc] DATETIME2 NULL,
        CONSTRAINT [FK_PatientInsurances_Patients_PatientId] FOREIGN KEY([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_PatientInsurances_PatientId_IsActive_ValidTo]
        ON [dbo].[PatientInsurances]([PatientId], [IsActive], [ValidTo]);
END

IF OBJECT_ID(N'[dbo].[VisitNoteHistories]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VisitNoteHistories] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [OPDVisitId] INT NOT NULL,
        [Notes] NVARCHAR(4000) NOT NULL DEFAULT(''),
        [UpdatedBy] NVARCHAR(256) NOT NULL DEFAULT(''),
        [UpdatedAtUtc] DATETIME2 NOT NULL,
        CONSTRAINT [FK_VisitNoteHistories_OPDVisits_OPDVisitId] FOREIGN KEY([OPDVisitId]) REFERENCES [dbo].[OPDVisits]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_VisitNoteHistories_OPDVisitId_UpdatedAtUtc]
        ON [dbo].[VisitNoteHistories]([OPDVisitId], [UpdatedAtUtc]);
END

IF OBJECT_ID(N'[dbo].[LabNoteHistories]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LabNoteHistories] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [LabResultId] INT NOT NULL,
        [Notes] NVARCHAR(4000) NOT NULL DEFAULT(''),
        [UpdatedBy] NVARCHAR(256) NOT NULL DEFAULT(''),
        [UpdatedAtUtc] DATETIME2 NOT NULL,
        CONSTRAINT [FK_LabNoteHistories_LabResults_LabResultId] FOREIGN KEY([LabResultId]) REFERENCES [dbo].[LabResults]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_LabNoteHistories_LabResultId_UpdatedAtUtc]
        ON [dbo].[LabNoteHistories]([LabResultId], [UpdatedAtUtc]);
END

IF OBJECT_ID(N'[dbo].[SystemNotifications]', N'U') IS NULL
BEGIN
    DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);
    DECLARE @sql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[SystemNotifications] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [PatientId] INT NULL,
        [Title] NVARCHAR(200) NOT NULL DEFAULT(''''),
        [Message] NVARCHAR(2000) NOT NULL DEFAULT(''''),
        [Type] NVARCHAR(50) NOT NULL DEFAULT(''General''),
        [RelatedEntityType] NVARCHAR(100) NOT NULL DEFAULT(''''),
        [RelatedEntityId] NVARCHAR(100) NOT NULL DEFAULT(''''),
        [IsRead] BIT NOT NULL DEFAULT(0),
        [CreatedAtUtc] DATETIME2 NOT NULL,
        [ReadAtUtc] DATETIME2 NULL,
        CONSTRAINT [FK_SystemNotifications_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SystemNotifications_Patients_PatientId] FOREIGN KEY([PatientId]) REFERENCES [dbo].[Patients]([Id])
    );

    CREATE INDEX [IX_SystemNotifications_UserId_IsRead_CreatedAtUtc]
        ON [dbo].[SystemNotifications]([UserId], [IsRead], [CreatedAtUtc]);';

    EXEC sp_executesql @sql;
END");
        }

        private async Task EnsureNewModuleTablesAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[AmbulanceVehicles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AmbulanceVehicles] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehicleNumber] NVARCHAR(450) NOT NULL,
        [DriverName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DriverContact] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Model] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT('Available'),
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_AmbulanceVehicles_VehicleNumber] ON [dbo].[AmbulanceVehicles]([VehicleNumber]);
END

IF OBJECT_ID(N'[dbo].[AmbulanceDispatches]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AmbulanceDispatches] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [AmbulanceVehicleId] INT NOT NULL,
        [PatientId] INT NULL,
        [PatientName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [PickupAddress] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ContactNumber] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Purpose] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DispatchTime] DATETIME2 NOT NULL,
        [ReturnTime] DATETIME2 NULL,
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT('Dispatched'),
        [DistanceKm] DECIMAL(18,2) NULL,
        [Charges] DECIMAL(18,2) NULL,
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_AmbulanceDispatches_AmbulanceVehicles_AmbulanceVehicleId]
            FOREIGN KEY ([AmbulanceVehicleId]) REFERENCES [dbo].[AmbulanceVehicles]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AmbulanceDispatches_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id])
    );
    CREATE INDEX [IX_AmbulanceDispatches_AmbulanceVehicleId] ON [dbo].[AmbulanceDispatches]([AmbulanceVehicleId]);
    CREATE INDEX [IX_AmbulanceDispatches_PatientId] ON [dbo].[AmbulanceDispatches]([PatientId]);
    CREATE INDEX [IX_AmbulanceDispatches_DispatchTime] ON [dbo].[AmbulanceDispatches]([DispatchTime]);
END

IF OBJECT_ID(N'[dbo].[BirthRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BirthRecords] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [BabyName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Gender] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DateOfBirth] DATETIME2 NOT NULL,
        [TimeOfBirth] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [WeightKg] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [MotherName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [FatherName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [GuardianContact] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DeliveryType] NVARCHAR(MAX) NOT NULL DEFAULT('Normal'),
        [AttendingDoctorName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [PatientId] INT NULL,
        [CertificateNumber] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CertificateIssued] BIT NOT NULL DEFAULT(0),
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_BirthRecords_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id])
    );
    CREATE INDEX [IX_BirthRecords_PatientId] ON [dbo].[BirthRecords]([PatientId]);
END

IF OBJECT_ID(N'[dbo].[DeathRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DeathRecords] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PatientId] INT NULL,
        [PatientName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Gender] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DateOfDeath] DATETIME2 NOT NULL,
        [TimeOfDeath] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CauseOfDeath] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [AttendingDoctorName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [NextOfKinName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [NextOfKinContact] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CertificateNumber] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CertificateIssued] BIT NOT NULL DEFAULT(0),
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_DeathRecords_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id])
    );
    CREATE INDEX [IX_DeathRecords_PatientId] ON [dbo].[DeathRecords]([PatientId]);
END

IF OBJECT_ID(N'[dbo].[TpaProviders]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TpaProviders] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Code] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ContactPerson] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ContactEmail] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ContactPhone] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Address] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [TpaNetwork] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [IsActive] BIT NOT NULL DEFAULT(1),
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL
    );
END

IF OBJECT_ID(N'[dbo].[TpaClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TpaClaims] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TpaProviderId] INT NOT NULL,
        [PatientId] INT NOT NULL,
        [BillId] INT NULL,
        [ClaimNumber] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ClaimedAmount] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [ApprovedAmount] DECIMAL(18,2) NULL,
        [SettledAmount] DECIMAL(18,2) NULL,
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT('Pending'),
        [ClaimDate] DATETIME2 NOT NULL,
        [SettlementDate] DATETIME2 NULL,
        [Remarks] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_TpaClaims_TpaProviders_TpaProviderId]
            FOREIGN KEY ([TpaProviderId]) REFERENCES [dbo].[TpaProviders]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TpaClaims_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TpaClaims_Bills_BillId]
            FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([Id])
    );
    CREATE INDEX [IX_TpaClaims_TpaProviderId] ON [dbo].[TpaClaims]([TpaProviderId]);
    CREATE INDEX [IX_TpaClaims_PatientId] ON [dbo].[TpaClaims]([PatientId]);
    CREATE INDEX [IX_TpaClaims_BillId] ON [dbo].[TpaClaims]([BillId]);
END");

            await _context.Database.ExecuteSqlRawAsync(@"
DECLARE @UserIdLen INT = COALESCE(COL_LENGTH(N'[dbo].[AspNetUsers]', N'Id') / 2, 450);

IF OBJECT_ID(N'[dbo].[InternalMessages]', N'U') IS NULL
BEGIN
    DECLARE @internalMessagesSql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[InternalMessages] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SenderId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL,
        [RecipientId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL DEFAULT(''''),
        [Subject] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [Body] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [IsRead] BIT NOT NULL DEFAULT(0),
        [IsBroadcast] BIT NOT NULL DEFAULT(0),
        [ParentMessageId] INT NULL,
        [SentAt] DATETIME2 NOT NULL,
        [ReadAt] DATETIME2 NULL,
        [IsDeletedBySender] BIT NOT NULL DEFAULT(0),
        [IsDeletedByRecipient] BIT NOT NULL DEFAULT(0),
        CONSTRAINT [FK_InternalMessages_AspNetUsers_SenderId]
            FOREIGN KEY ([SenderId]) REFERENCES [dbo].[AspNetUsers]([Id]),
        CONSTRAINT [FK_InternalMessages_InternalMessages_ParentMessageId]
            FOREIGN KEY ([ParentMessageId]) REFERENCES [dbo].[InternalMessages]([Id])
    );
    CREATE INDEX [IX_InternalMessages_SenderId] ON [dbo].[InternalMessages]([SenderId]);
    CREATE INDEX [IX_InternalMessages_ParentMessageId] ON [dbo].[InternalMessages]([ParentMessageId]);';

    EXEC sp_executesql @internalMessagesSql;
END

IF OBJECT_ID(N'[dbo].[InventoryItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InventoryItems] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ItemCode] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Name] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Category] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Unit] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CurrentStock] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [MinimumStock] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [ReorderLevel] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [UnitCost] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [Supplier] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [StorageLocation] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [IsActive] BIT NOT NULL DEFAULT(1),
        [CreatedDate] DATETIME2 NOT NULL
    );
END

IF OBJECT_ID(N'[dbo].[InventoryTransactions]', N'U') IS NULL
BEGIN
    DECLARE @inventoryTransactionsSql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[InventoryTransactions] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [InventoryItemId] INT NOT NULL,
        [TransactionType] NVARCHAR(MAX) NOT NULL DEFAULT(''IN''),
        [Quantity] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [UnitCost] DECIMAL(18,2) NOT NULL DEFAULT(0),
        [ReferenceNumber] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [Remarks] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [PerformedByUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL DEFAULT(''''),
        [TransactionDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_InventoryTransactions_InventoryItems_InventoryItemId]
            FOREIGN KEY ([InventoryItemId]) REFERENCES [dbo].[InventoryItems]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_InventoryTransactions_InventoryItemId] ON [dbo].[InventoryTransactions]([InventoryItemId]);';

    EXEC sp_executesql @inventoryTransactionsSql;
END

IF OBJECT_ID(N'[dbo].[DownloadFiles]', N'U') IS NULL
BEGIN
    DECLARE @downloadFilesSql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[DownloadFiles] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Title] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [Description] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [Category] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [FileName] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [FilePath] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [FileType] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [FileSizeBytes] BIGINT NOT NULL DEFAULT(0),
        [DownloadCount] INT NOT NULL DEFAULT(0),
        [UploadedByUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL DEFAULT(''''),
        [IsPublic] BIT NOT NULL DEFAULT(0),
        [IsActive] BIT NOT NULL DEFAULT(1),
        [UploadedAt] DATETIME2 NOT NULL
    );';

    EXEC sp_executesql @downloadFilesSql;
END

IF OBJECT_ID(N'[dbo].[LiveConsultationSessions]', N'U') IS NULL
BEGIN
    DECLARE @liveSessionsSql NVARCHAR(MAX) = N'
    CREATE TABLE [dbo].[LiveConsultationSessions] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PatientId] INT NULL,
        [DoctorUserId] NVARCHAR(' + CAST(@UserIdLen AS NVARCHAR(10)) + N') NOT NULL DEFAULT(''''),
        [DoctorName] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [PatientName] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [ScheduledAt] DATETIME2 NOT NULL,
        [DurationMinutes] INT NOT NULL DEFAULT(30),
        [Platform] NVARCHAR(MAX) NOT NULL DEFAULT(''Zoom''),
        [MeetingLink] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [MeetingId] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [MeetingPassword] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT(''Scheduled''),
        [Notes] NVARCHAR(MAX) NOT NULL DEFAULT(''''),
        [BillId] INT NULL,
        [CreatedDate] DATETIME2 NOT NULL,
        CONSTRAINT [FK_LiveConsultationSessions_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]),
        CONSTRAINT [FK_LiveConsultationSessions_Bills_BillId]
            FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([Id])
    );
    CREATE INDEX [IX_LiveConsultationSessions_PatientId] ON [dbo].[LiveConsultationSessions]([PatientId]);
    CREATE INDEX [IX_LiveConsultationSessions_BillId] ON [dbo].[LiveConsultationSessions]([BillId]);
    CREATE INDEX [IX_LiveConsultationSessions_ScheduledAt] ON [dbo].[LiveConsultationSessions]([ScheduledAt]);';

    EXEC sp_executesql @liveSessionsSql;
END");

        // ── Bed Management: backfill new columns added to Beds table ──
        await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH(N'[dbo].[Beds]', N'PatientId') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [PatientId] INT NULL;

IF COL_LENGTH(N'[dbo].[Beds]', N'IsIsolation') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [IsIsolation] BIT NOT NULL CONSTRAINT [DF_Beds_IsIsolation] DEFAULT(0);

IF COL_LENGTH(N'[dbo].[Beds]', N'RequiresAdminApproval') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [RequiresAdminApproval] BIT NOT NULL CONSTRAINT [DF_Beds_RequiresAdminApproval] DEFAULT(0);

IF COL_LENGTH(N'[dbo].[Beds]', N'LastUpdated') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [LastUpdated] DATETIME2 NULL;

IF COL_LENGTH(N'[dbo].[Beds]', N'Block') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [Block] NVARCHAR(100) NOT NULL CONSTRAINT [DF_Beds_Block] DEFAULT('');

IF COL_LENGTH(N'[dbo].[Beds]', N'Floor') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [Floor] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Beds_Floor] DEFAULT('');

IF COL_LENGTH(N'[dbo].[Beds]', N'RoomNumber') IS NULL
    ALTER TABLE [dbo].[Beds] ADD [RoomNumber] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Beds_RoomNumber] DEFAULT('');

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Beds_Patients_PatientId')
AND OBJECT_ID(N'[dbo].[Patients]', N'U') IS NOT NULL
    ALTER TABLE [dbo].[Beds] ADD CONSTRAINT [FK_Beds_Patients_PatientId]
        FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE SET NULL;");

        // ── Patient schema backfill for legacy databases ─────────────────────
        await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[Patients]', N'U') IS NOT NULL
AND COL_LENGTH(N'[dbo].[Patients]', N'HasInsurance') IS NULL
    ALTER TABLE [dbo].[Patients]
    ADD [HasInsurance] BIT NOT NULL CONSTRAINT [DF_Patients_HasInsurance] DEFAULT(0);");

        // ── Report builder schema backfill for legacy databases ─────────────
        await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[ReportTemplates]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportTemplates] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [Description] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ReportType] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedBy] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(MAX) NULL,
        [IsActive] BIT NOT NULL DEFAULT(1),
        [IsDefault] BIT NOT NULL DEFAULT(0)
    );
END

IF OBJECT_ID(N'[dbo].[ReportFields]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportFields] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TemplateId] INT NOT NULL,
        [FieldName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ColumnName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [DataType] NVARCHAR(MAX) NOT NULL DEFAULT('string'),
        [DisplayFormat] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [IsVisible] BIT NOT NULL DEFAULT(1),
        [IsSortable] BIT NOT NULL DEFAULT(1),
        [IsFilterable] BIT NOT NULL DEFAULT(1),
        [SortOrder] INT NOT NULL DEFAULT(0),
        [Width] INT NULL,
        [Alignment] NVARCHAR(MAX) NULL,
        CONSTRAINT [FK_ReportFields_ReportTemplates_TemplateId]
            FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[ReportTemplates]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_ReportFields_TemplateId] ON [dbo].[ReportFields]([TemplateId]);
END

IF OBJECT_ID(N'[dbo].[ReportFilters]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportFilters] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TemplateId] INT NOT NULL,
        [FilterName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ColumnName] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [OperatorType] NVARCHAR(MAX) NOT NULL DEFAULT('equals'),
        [DefaultValue] NVARCHAR(MAX) NULL,
        [IsRequired] BIT NOT NULL DEFAULT(0),
        [SortOrder] INT NOT NULL DEFAULT(0),
        CONSTRAINT [FK_ReportFilters_ReportTemplates_TemplateId]
            FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[ReportTemplates]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_ReportFilters_TemplateId] ON [dbo].[ReportFilters]([TemplateId]);
END

IF OBJECT_ID(N'[dbo].[ReportDesigns]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportDesigns] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TemplateId] INT NOT NULL,
        [HeaderText] NVARCHAR(MAX) NULL,
        [FooterText] NVARCHAR(MAX) NULL,
        [ColorScheme] NVARCHAR(MAX) NULL,
        [ShowGridLines] BIT NOT NULL DEFAULT(1),
        [ShowAlternatingRows] BIT NOT NULL DEFAULT(1),
        [ShowTotals] BIT NOT NULL DEFAULT(0),
        [ShowGrouping] BIT NOT NULL DEFAULT(0),
        [PageOrientation] NVARCHAR(MAX) NULL,
        [IncludeTimestamp] BIT NOT NULL DEFAULT(1),
        [CompanyLogo] NVARCHAR(MAX) NULL,
        [CustomCss] NVARCHAR(MAX) NULL,
        CONSTRAINT [FK_ReportDesigns_ReportTemplates_TemplateId]
            FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[ReportTemplates]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_ReportDesigns_TemplateId] ON [dbo].[ReportDesigns]([TemplateId]);
END

IF OBJECT_ID(N'[dbo].[ReportCharts]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportCharts] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TemplateId] INT NOT NULL,
        [Title] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ChartType] NVARCHAR(MAX) NOT NULL DEFAULT('bar'),
        [XAxisField] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [YAxisField] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [ShowLegend] BIT NOT NULL DEFAULT(1),
        [ShowTooltip] BIT NOT NULL DEFAULT(1),
        [ColorScheme] NVARCHAR(MAX) NULL,
        [SortOrder] INT NOT NULL DEFAULT(0),
        CONSTRAINT [FK_ReportCharts_ReportTemplates_TemplateId]
            FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[ReportTemplates]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_ReportCharts_TemplateId] ON [dbo].[ReportCharts]([TemplateId]);
END

IF OBJECT_ID(N'[dbo].[SavedReports]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SavedReports] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TemplateId] INT NOT NULL,
        [Title] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedBy] NVARCHAR(MAX) NOT NULL DEFAULT(''),
        [CreatedDate] DATETIME2 NOT NULL,
        [Description] NVARCHAR(MAX) NULL,
        [FilterParams] NVARCHAR(MAX) NULL,
        [ReportData] NVARCHAR(MAX) NULL,
        [RecordCount] INT NOT NULL DEFAULT(0),
        [ExecutionTimeMs] DECIMAL(18,2) NULL,
        [ExportFormats] NVARCHAR(MAX) NULL,
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT('Generated'),
        [ExpiresAt] DATETIME2 NULL,
        [IsPublic] BIT NOT NULL DEFAULT(0),
        [ScheduleId] INT NULL,
        CONSTRAINT [FK_SavedReports_ReportTemplates_TemplateId]
            FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[ReportTemplates]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_SavedReports_TemplateId] ON [dbo].[SavedReports]([TemplateId]);
END");
        }

        private async Task SeedRolesAndFeaturesAsync()
        {
            // Define roles
            var roles = new[]
            {
                "SuperAdmin",
                "Admin",
                "Doctor",
                "Nurse",
                "Staff",
                "Accountant",
                "Receptionist",
                "Pharmacist",
                "LabTechnician",
                "Radiologist",
                // Authorises (electronically signs off) lab results; usually given in addition to Doctor or LabTechnician.
                "Pathologist",
                "Patient"
            };

            // Define features/permissions
            var features = new[]
            {
                // Patient Management
                new { Name = "ViewPatients", Module = "Patient", Description = "View patient records" },
                new { Name = "AddPatients", Module = "Patient", Description = "Add new patients" },
                new { Name = "EditPatients", Module = "Patient", Description = "Edit patient information" },
                new { Name = "DeletePatients", Module = "Patient", Description = "Delete patient records" },

                // Appointments
                new { Name = "ViewAppointments", Module = "Appointment", Description = "View appointments" },
                new { Name = "AddAppointments", Module = "Appointment", Description = "Schedule appointments" },
                new { Name = "EditAppointments", Module = "Appointment", Description = "Edit appointments" },
                new { Name = "DeleteAppointments", Module = "Appointment", Description = "Cancel appointments" },

                // Billing
                new { Name = "ViewBills", Module = "Billing", Description = "View bills and invoices" },
                new { Name = "AddBills", Module = "Billing", Description = "Create bills" },
                new { Name = "EditBills", Module = "Billing", Description = "Edit bills" },
                new { Name = "DeleteBills", Module = "Billing", Description = "Delete bills" },
                new { Name = "ProcessPayments", Module = "Billing", Description = "Process payments" },

                // OPD/IPD
                new { Name = "ViewOPDVisits", Module = "OPD", Description = "View OPD visits" },
                new { Name = "AddOPDVisits", Module = "OPD", Description = "Add OPD visits" },
                new { Name = "ViewIPDAdmissions", Module = "IPD", Description = "View IPD admissions" },
                new { Name = "AddIPDAdmissions", Module = "IPD", Description = "Add IPD admissions" },

                // Pharmacy
                new { Name = "ViewMedicines", Module = "Pharmacy", Description = "View medicines" },
                new { Name = "AddMedicines", Module = "Pharmacy", Description = "Add medicines" },
                new { Name = "DispenseMedicines", Module = "Pharmacy", Description = "Dispense medicines" },

                // Lab & Radiology
                new { Name = "ViewLabTests", Module = "Lab", Description = "View lab tests" },
                new { Name = "AddLabTests", Module = "Lab", Description = "Order lab tests" },
                new { Name = "ViewRadiologyTests", Module = "Radiology", Description = "View radiology tests" },
                new { Name = "AddRadiologyTests", Module = "Radiology", Description = "Order radiology tests" },

                // Administration
                new { Name = "ManageUsers", Module = "Admin", Description = "Manage user accounts" },
                new { Name = "ManageRoles", Module = "Admin", Description = "Manage roles and permissions" },
                new { Name = "ViewReports", Module = "Reports", Description = "View reports" },
                new { Name = "ManageSettings", Module = "Admin", Description = "Manage system settings" }
            };

            // Seed features
            foreach (var featureData in features)
            {
                if (!await _context.Features.AnyAsync(f => f.Name == featureData.Name))
                {
                    var feature = new Feature
                    {
                        Name = featureData.Name,
                        Module = featureData.Module,
                        Description = featureData.Description,
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    };
                    _context.Features.Add(feature);
                }
            }

            // Seed roles
            foreach (var roleName in roles)
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    await _roleManager.CreateAsync(new IdentityRole(roleName));
                }

                // Create corresponding Role entity for RBAC
                if (!await _context.Roles.AnyAsync(r => r.Name == roleName))
                {
                    var role = new Role
                    {
                        Name = roleName,
                        Description = $"{roleName} role",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    };
                    _context.Roles.Add(role);
                    await _context.SaveChangesAsync();

                    // Assign permissions based on role
                    await AssignRolePermissionsAsync(role.Id, roleName);
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task AssignRolePermissionsAsync(int roleId, string roleName)
        {
            var permissions = roleName switch
            {
                "SuperAdmin" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients", "DeletePatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments", "DeleteAppointments",
                    "ViewBills", "AddBills", "EditBills", "DeleteBills", "ProcessPayments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests",
                    "ManageUsers", "ManageRoles", "ViewReports", "ManageSettings"
                },
                "Admin" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills", "EditBills", "ProcessPayments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests",
                    "ManageUsers", "ViewReports", "ManageSettings"
                },
                "Doctor" => new[] {
                    "ViewPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests"
                },
                "Nurse" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "DispenseMedicines"
                },
                "Staff" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills"
                },
                "Accountant" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewBills", "AddBills", "EditBills", "ProcessPayments",
                    "ViewReports"
                },
                "Receptionist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills"
                },
                "Pharmacist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines"
                },
                "LabTechnician" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewLabTests", "AddLabTests"
                },
                "Pathologist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewLabTests", "AddLabTests"
                },
                "Radiologist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewRadiologyTests", "AddRadiologyTests"
                },
                "Patient" => Array.Empty<string>(),
                _ => Array.Empty<string>()
            };

            foreach (var permission in permissions)
            {
                var feature = await _context.Features.FirstOrDefaultAsync(f => f.Name == permission);
                if (feature != null)
                {
                    var roleFeature = new RoleFeature
                    {
                        RoleId = roleId,
                        FeatureId = feature.Id,
                        CanView = true,
                        CanAdd = permission.Contains("Add"),
                        CanEdit = permission.Contains("Edit"),
                        CanDelete = permission.Contains("Delete"),
                        CreatedDate = DateTime.Now
                    };
                    _context.RoleFeatures.Add(roleFeature);
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task EnsureRoleFeaturesSyncedAsync()
        {
            var roles = await _context.Roles
                .Include(role => role.RoleFeatures)
                .ToListAsync();

            var featuresByName = await _context.Features
                .ToDictionaryAsync(feature => feature.Name, StringComparer.OrdinalIgnoreCase);

            foreach (var role in roles)
            {
                var desiredPermissions = GetRolePermissions(role.Name);
                var existingFeatureNames = role.RoleFeatures
                    .Select(roleFeature => roleFeature.FeatureId)
                    .ToHashSet();

                foreach (var permission in desiredPermissions)
                {
                    if (!featuresByName.TryGetValue(permission, out var feature))
                    {
                        continue;
                    }

                    if (existingFeatureNames.Contains(feature.Id))
                    {
                        continue;
                    }

                    _context.RoleFeatures.Add(new RoleFeature
                    {
                        RoleId = role.Id,
                        FeatureId = feature.Id,
                        CanView = true,
                        CanAdd = permission.Contains("Add"),
                        CanEdit = permission.Contains("Edit"),
                        CanDelete = permission.Contains("Delete"),
                        CreatedDate = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        private static string[] GetRolePermissions(string roleName)
        {
            return roleName switch
            {
                "SuperAdmin" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients", "DeletePatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments", "DeleteAppointments",
                    "ViewBills", "AddBills", "EditBills", "DeleteBills", "ProcessPayments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests",
                    "ManageUsers", "ManageRoles", "ViewReports", "ManageSettings"
                },
                "Admin" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills", "EditBills", "ProcessPayments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests",
                    "ManageUsers", "ViewReports", "ManageSettings"
                },
                "Doctor" => new[] {
                    "ViewPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "AddMedicines",
                    "ViewLabTests", "AddLabTests", "ViewRadiologyTests", "AddRadiologyTests"
                },
                "Nurse" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments",
                    "ViewOPDVisits", "AddOPDVisits", "ViewIPDAdmissions", "AddIPDAdmissions",
                    "ViewMedicines", "DispenseMedicines"
                },
                "Staff" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills"
                },
                "Accountant" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewBills", "AddBills", "EditBills", "ProcessPayments",
                    "ViewReports"
                },
                "Receptionist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewAppointments", "AddAppointments", "EditAppointments",
                    "ViewBills", "AddBills"
                },
                "Pharmacist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewMedicines", "AddMedicines", "DispenseMedicines"
                },
                "LabTechnician" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewLabTests", "AddLabTests"
                },
                "Pathologist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewLabTests", "AddLabTests"
                },
                "Radiologist" => new[] {
                    "ViewPatients", "AddPatients", "EditPatients",
                    "ViewRadiologyTests", "AddRadiologyTests"
                },
                "Patient" => Array.Empty<string>(),
                _ => Array.Empty<string>()
            };
        }

        private async Task SeedSuperAdminUserAsync()
        {
            const string superAdminEmail = "superadmin@hospital.com";
            const string superAdminUserName = "superadmin";
            const string superAdminEmployeeId = "SUPER001";

            var superAdminUser = await _userManager.FindByEmailAsync(superAdminEmail)
                ?? await _userManager.FindByNameAsync(superAdminUserName);
            if (superAdminUser == null)
            {
                superAdminUser = new ApplicationUser
                {
                    UserName = superAdminUserName,
                    Email = superAdminEmail,
                    EmailConfirmed = true,
                    EmployeeId = superAdminEmployeeId,
                    FirstName = "Super",
                    LastName = "Admin",
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                // The initial password comes from configuration (Seeding:SuperAdminInitialPassword).
                // If none is configured, a random one is generated and written to the log once.
                var initialPassword = _configuration["Seeding:SuperAdminInitialPassword"];
                var generated = string.IsNullOrWhiteSpace(initialPassword);
                if (generated)
                    initialPassword = "Sa9" + Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12));

                var result = await _userManager.CreateAsync(superAdminUser, initialPassword);
                if (!result.Succeeded)
                {
                    _logger.LogError("Failed to create SuperAdmin user: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
                    return;
                }
                _logger.LogInformation("SuperAdmin user created successfully.");
                if (generated)
                    _logger.LogWarning("SuperAdmin initial password (change it after first login): {Password}", initialPassword);
            }
            else
            {
                // User exists — ensure email, EmployeeId and IsActive are correct.
                // The existing password is never changed here.
                var needsUpdate = false;
                if (superAdminUser.Email != superAdminEmail) { superAdminUser.Email = superAdminEmail; superAdminUser.EmailConfirmed = true; needsUpdate = true; }
                if (string.IsNullOrWhiteSpace(superAdminUser.EmployeeId)) { superAdminUser.EmployeeId = superAdminEmployeeId; needsUpdate = true; }
                if (!superAdminUser.IsActive) { superAdminUser.IsActive = true; needsUpdate = true; }
                if (needsUpdate) await _userManager.UpdateAsync(superAdminUser);

                // A new database gets the SuperAdmin row from the model's seed data (HasData), which has no
                // password: give it the initial password so someone can sign in (an existing password is kept).
                if (!await _userManager.HasPasswordAsync(superAdminUser))
                {
                    var initialPassword = _configuration["Seeding:SuperAdminInitialPassword"];
                    var generated = string.IsNullOrWhiteSpace(initialPassword);
                    if (generated)
                        initialPassword = "Sa9" + Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12));

                    var result = await _userManager.AddPasswordAsync(superAdminUser, initialPassword!);
                    if (!result.Succeeded)
                        _logger.LogError("Failed to set the SuperAdmin initial password: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
                    else if (generated)
                        _logger.LogWarning("SuperAdmin initial password (change it after first login): {Password}", initialPassword);
                    else
                        _logger.LogInformation("SuperAdmin initial password set from configuration.");
                }
            }

            await EnsureStaffAndSuperAdminRoleAsync(superAdminUser, superAdminEmployeeId);
            await EnsureIdentityRolesMatchStaffRolesAsync(superAdminUser);
        }

        /// <summary>
        /// Older databases have AuditLogs.UserId as NOT NULL, but the model (and anonymous events
        /// such as a failed login for an unknown user) need it nullable. The column keeps the same
        /// length as AspNetUsers.Id (required by the foreign key), and the existing index and
        /// ON DELETE CASCADE foreign key are recreated unchanged.
        /// </summary>
        // Hospital-scoped tables (multi-hospital: branches of one group). Each gets a nullable HospitalId.
        private static readonly string[] HospitalScopedTables =
            { "Appointments", "OPDVisits", "IPDAdmissions", "Wards", "Bills", "PharmacyBills", "InventoryItems", "OTSchedules",
              "QualityIncidents", "CapaActions", "InternalAudits", "Equipment", "PurchaseBills", "OperationTheatres",
              "LabResults", "RadiologyResults", "BloodInventories", "BloodIssues", "AmbulanceVehicles", "AmbulanceDispatches",
              "VisitorLogs", "ComplaintRecords", "DispatchReceiveRecords", "BirthRecords", "DeathRecords", "Referrals",
              "TpaClaims", "LiveConsultationSessions", "Medicines" };

        /// <summary>
        /// Records without a hospital that can be traced to one: the hospital of their bill or ambulance, or of the
        /// patient's visit / admission at that time (latest one on or before the record's date). Runs before the
        /// default-hospital backfill, so only what cannot be traced goes to the default hospital.
        /// </summary>
        private static readonly string[] DeriveHospitalSql =
        {
            // Bill-linked records
            "UPDATE r SET r.[HospitalId] = b.[HospitalId] FROM [dbo].[BloodIssues] r JOIN [dbo].[Bills] b ON b.[Id] = r.[BillId] WHERE r.[HospitalId] IS NULL AND b.[HospitalId] IS NOT NULL",
            "UPDATE r SET r.[HospitalId] = b.[HospitalId] FROM [dbo].[Referrals] r JOIN [dbo].[Bills] b ON b.[Id] = r.[BillId] WHERE r.[HospitalId] IS NULL AND b.[HospitalId] IS NOT NULL",
            "UPDATE r SET r.[HospitalId] = b.[HospitalId] FROM [dbo].[TpaClaims] r JOIN [dbo].[Bills] b ON b.[Id] = r.[BillId] WHERE r.[HospitalId] IS NULL AND b.[HospitalId] IS NOT NULL",
            "UPDATE r SET r.[HospitalId] = b.[HospitalId] FROM [dbo].[LiveConsultationSessions] r JOIN [dbo].[Bills] b ON b.[Id] = r.[BillId] WHERE r.[HospitalId] IS NULL AND b.[HospitalId] IS NOT NULL",
            // Ambulance trips follow their vehicle
            "UPDATE d SET d.[HospitalId] = v.[HospitalId] FROM [dbo].[AmbulanceDispatches] d JOIN [dbo].[AmbulanceVehicles] v ON v.[Id] = d.[AmbulanceVehicleId] WHERE d.[HospitalId] IS NULL AND v.[HospitalId] IS NOT NULL",
            // Patient records: the patient's latest visit or admission on or before the record's date
            PatientEncounterSql("LabResults", "OrderDate"),
            PatientEncounterSql("RadiologyResults", "OrderDate"),
            PatientEncounterSql("BloodIssues", "IssueDate"),
            PatientEncounterSql("BirthRecords", "DateOfBirth"),
            PatientEncounterSql("DeathRecords", "DateOfDeath"),
            PatientEncounterSql("Referrals", "ReferralDate"),
        };

        private static string PatientEncounterSql(string table, string dateColumn) => $@"
UPDATE r SET r.[HospitalId] = e.[HospitalId]
FROM [dbo].[{table}] r
CROSS APPLY (
    SELECT TOP (1) x.[HospitalId] FROM (
        SELECT a.[HospitalId], a.[AdmissionDate] AS [At] FROM [dbo].[IPDAdmissions] a WHERE a.[PatientId] = r.[PatientId]
        UNION ALL SELECT o.[HospitalId], o.[VisitDate] FROM [dbo].[OPDVisits] o WHERE o.[PatientId] = r.[PatientId]
        UNION ALL SELECT p.[HospitalId], p.[AppointmentDate] FROM [dbo].[Appointments] p WHERE p.[PatientId] = r.[PatientId]
    ) x
    WHERE x.[HospitalId] IS NOT NULL AND CAST(x.[At] AS date) <= CAST(r.[{dateColumn}] AS date)
    ORDER BY x.[At] DESC
) e
WHERE r.[HospitalId] IS NULL AND r.[PatientId] IS NOT NULL;";

        /// <summary>
        /// Multi-hospital schema for existing databases: Hospitals and UserHospitalAccesses tables, a default
        /// hospital, and a HospitalId column (index + foreign key) on every hospital-scoped table. Idempotent.
        /// </summary>
        private async Task EnsureMultiHospitalSchemaAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[Hospitals]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Hospitals] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Hospitals] PRIMARY KEY,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Address] nvarchar(500) NOT NULL CONSTRAINT [DF_Hospitals_Address] DEFAULT(N''),
        [City] nvarchar(100) NOT NULL CONSTRAINT [DF_Hospitals_City] DEFAULT(N''),
        [Phone] nvarchar(50) NOT NULL CONSTRAINT [DF_Hospitals_Phone] DEFAULT(N''),
        [Email] nvarchar(200) NOT NULL CONSTRAINT [DF_Hospitals_Email] DEFAULT(N''),
        [LicenseNumber] nvarchar(100) NOT NULL CONSTRAINT [DF_Hospitals_LicenseNumber] DEFAULT(N''),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Hospitals_IsActive] DEFAULT(1),
        [IsDefault] bit NOT NULL CONSTRAINT [DF_Hospitals_IsDefault] DEFAULT(0),
        [CreatedDate] datetime2 NOT NULL CONSTRAINT [DF_Hospitals_CreatedDate] DEFAULT(SYSDATETIME()),
        [UpdatedDate] datetime2 NULL
    );
    CREATE UNIQUE INDEX [IX_Hospitals_Code] ON [dbo].[Hospitals] ([Code]);
END;

-- All columns are given: on a new database EF creates this table without the column defaults above.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Hospitals])
    INSERT INTO [dbo].[Hospitals] ([Code], [Name], [Address], [City], [Phone], [Email], [LicenseNumber], [IsActive], [IsDefault], [CreatedDate])
    VALUES (N'MAIN', N'Main Hospital', N'', N'', N'', N'', N'', 1, 1, SYSDATETIME());

IF NOT EXISTS (SELECT 1 FROM [dbo].[Hospitals] WHERE [IsDefault] = 1 AND [IsActive] = 1)
    UPDATE [dbo].[Hospitals] SET [IsDefault] = 1
    WHERE [Id] = (SELECT TOP (1) [Id] FROM [dbo].[Hospitals] ORDER BY [IsActive] DESC, [Id]);

IF OBJECT_ID(N'[dbo].[UserHospitalAccesses]', N'U') IS NULL
BEGIN
    -- UserId must match AspNetUsers.Id exactly (nvarchar(128) in older databases, nvarchar(450) in new ones).
    DECLARE @idLength int = (SELECT max_length FROM sys.columns
                             WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = N'Id');
    DECLARE @create nvarchar(max) = N'CREATE TABLE [dbo].[UserHospitalAccesses] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserHospitalAccesses] PRIMARY KEY,
        [UserId] nvarchar(' + CASE WHEN @idLength = -1 THEN N'max' ELSE CAST(@idLength / 2 AS nvarchar(10)) END + N') NOT NULL,
        [HospitalId] int NOT NULL,
        [IsDefault] bit NOT NULL CONSTRAINT [DF_UserHospitalAccesses_IsDefault] DEFAULT(0),
        [CreatedDate] datetime2 NOT NULL CONSTRAINT [DF_UserHospitalAccesses_CreatedDate] DEFAULT(SYSDATETIME()),
        CONSTRAINT [FK_UserHospitalAccesses_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserHospitalAccesses_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_UserHospitalAccesses_UserId_HospitalId] ON [dbo].[UserHospitalAccesses] ([UserId], [HospitalId]);
    CREATE INDEX [IX_UserHospitalAccesses_HospitalId] ON [dbo].[UserHospitalAccesses] ([HospitalId]);';
    EXEC (@create);
END;");

                foreach (var table in HospitalScopedTables)
                {
                    // Column first (separate batch), then index and foreign key.
                    var addColumn = $@"
IF OBJECT_ID(N'[dbo].[{table}]', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.{table}', N'HospitalId') IS NULL
    ALTER TABLE [dbo].[{table}] ADD [HospitalId] int NULL;";
                    await _context.Database.ExecuteSqlRawAsync(addColumn);

                    var addIndexAndKey = $@"
IF OBJECT_ID(N'[dbo].[{table}]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_{table}_HospitalId' AND object_id = OBJECT_ID(N'[dbo].[{table}]'))
        CREATE INDEX [IX_{table}_HospitalId] ON [dbo].[{table}] ([HospitalId]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_{table}_Hospitals_HospitalId')
        ALTER TABLE [dbo].[{table}] ADD CONSTRAINT [FK_{table}_Hospitals_HospitalId]
            FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]);
END;";
                    await _context.Database.ExecuteSqlRawAsync(addIndexAndKey);
                }

                await BackfillHospitalAssignmentsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure multi-hospital schema");
            }
        }

        /// <summary>
        /// Gives every hospital-scoped record without a hospital to the default hospital (existing data, and rows
        /// written by scripts). Runs at start-up, also after demo seeding.
        /// </summary>
        public async Task BackfillHospitalAssignmentsAsync()
        {
            try
            {
                foreach (var sql in DeriveHospitalSql)
                {
                    try
                    {
                        await _context.Database.ExecuteSqlRawAsync(sql);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not trace the hospital of existing records");
                    }
                }

                foreach (var table in HospitalScopedTables)
                {
                    var sql = $@"
IF COL_LENGTH(N'dbo.{table}', N'HospitalId') IS NOT NULL
    UPDATE [dbo].[{table}]
    SET [HospitalId] = (SELECT TOP (1) [Id] FROM [dbo].[Hospitals] ORDER BY [IsDefault] DESC, [IsActive] DESC, [Id])
    WHERE [HospitalId] IS NULL;";
                    var updated = await _context.Database.ExecuteSqlRawAsync(sql);
                    if (updated > 0)
                    {
                        _logger.LogInformation("Assigned {Count} {Table} rows to the default hospital", updated, table);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to assign existing records to the default hospital");
            }

            // Every hospital has its own blood stock (one row per blood group).
            try
            {
                await HospitalSetup.EnsureBloodStockAsync(_context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create the blood stock of each hospital");
            }

            // Every hospital has its own pharmacy stock; prescriptions use the medicines of their bill's hospital.
            try
            {
                var changed = await HospitalSetup.EnsureMedicinesAsync(_context);
                if (changed > 0)
                {
                    _logger.LogInformation("Pharmacy stock per hospital: {Count} medicine records added or prescriptions moved to their hospital's medicines", changed);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set up the pharmacy stock of each hospital");
            }
        }

        /// <summary>Security hardening: DatabaseBackups history table (idempotent).</summary>
        /// <summary>Network printers (Settings → Printers): IP printers and Windows-shared LAN printers. Idempotent.</summary>
        private async Task EnsurePrintersTableAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[Printers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Printers] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Printers] PRIMARY KEY,
        [Name] nvarchar(100) NOT NULL,
        [PrinterType] nvarchar(20) NOT NULL,
        [ConnectionType] nvarchar(10) NOT NULL,
        [IpAddress] nvarchar(255) NOT NULL,
        [Port] int NOT NULL,
        [SharePath] nvarchar(255) NOT NULL,
        [PaperSize] nvarchar(20) NOT NULL,
        [PrintLanguage] nvarchar(20) NOT NULL,
        [Copies] int NOT NULL,
        [CutPaper] bit NOT NULL,
        [OpenCashDrawer] bit NOT NULL,
        [HospitalId] int NULL,
        [IsDefault] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(500) NOT NULL,
        [CreatedDate] datetime2 NOT NULL,
        [UpdatedDate] datetime2 NULL,
        [CreatedBy] nvarchar(256) NOT NULL,
        [LastTestedDate] datetime2 NULL,
        [LastTestResult] nvarchar(500) NOT NULL,
        CONSTRAINT [FK_Printers_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id])
    );
    CREATE INDEX [IX_Printers_HospitalId] ON [dbo].[Printers] ([HospitalId]);
END;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure the Printers table");
            }
        }

        private async Task EnsureSecurityTablesAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[DatabaseBackups]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DatabaseBackups] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_DatabaseBackups] PRIMARY KEY,
        [DatabaseName] nvarchar(max) NOT NULL,
        [FileName] nvarchar(max) NOT NULL,
        [FilePath] nvarchar(max) NOT NULL,
        [SizeBytes] bigint NULL,
        [StartedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [Status] nvarchar(max) NOT NULL,
        [Verified] bit NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL
    );
END;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure security tables");
            }
        }

        /// <summary>Quality management tables (incidents, CAPA, controlled documents, internal audits, training). Idempotent.</summary>
        private async Task EnsureQualityTablesAsync()
        {
            var tables = new (string Name, string Ddl)[]
            {
                ("ControlledDocuments", @"
    CREATE TABLE [dbo].[ControlledDocuments] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ControlledDocuments] PRIMARY KEY,
        [DocumentNumber] nvarchar(30) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Department] nvarchar(100) NOT NULL,
        [ReviewIntervalMonths] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [NextReviewDate] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL
    );
    CREATE UNIQUE INDEX [IX_ControlledDocuments_DocumentNumber] ON [dbo].[ControlledDocuments] ([DocumentNumber]);"),
                ("DocumentVersions", @"
    CREATE TABLE [dbo].[DocumentVersions] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_DocumentVersions] PRIMARY KEY,
        [DocumentId] int NOT NULL,
        [VersionNumber] int NOT NULL,
        [ChangeSummary] nvarchar(max) NOT NULL,
        [StoredFileName] nvarchar(max) NOT NULL,
        [OriginalFileName] nvarchar(max) NOT NULL,
        [FileSize] bigint NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedByUserId] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [SubmittedAt] datetime2 NULL,
        [ApprovedByUserId] nvarchar(max) NOT NULL,
        [ApprovedBy] nvarchar(max) NOT NULL,
        [ApprovedAt] datetime2 NULL,
        [ApprovalComments] nvarchar(max) NOT NULL,
        [EffectiveDate] datetime2 NULL,
        CONSTRAINT [FK_DocumentVersions_ControlledDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[ControlledDocuments] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_DocumentVersions_DocumentId_VersionNumber] ON [dbo].[DocumentVersions] ([DocumentId], [VersionNumber]);"),
                ("QualityIncidents", @"
    CREATE TABLE [dbo].[QualityIncidents] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_QualityIncidents] PRIMARY KEY,
        [HospitalId] int NULL,
        [IncidentNumber] nvarchar(30) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Severity] nvarchar(20) NOT NULL,
        [OccurredAt] datetime2 NOT NULL,
        [ReportedAt] datetime2 NOT NULL,
        [Location] nvarchar(150) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [ImmediateAction] nvarchar(max) NOT NULL,
        [PatientId] int NULL,
        [ReportedByUserId] nvarchar(max) NOT NULL,
        [ReportedByName] nvarchar(max) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [RootCause] nvarchar(max) NOT NULL,
        [ClosedAt] datetime2 NULL,
        [ClosedBy] nvarchar(max) NOT NULL,
        [ClosureNotes] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_QualityIncidents_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]),
        CONSTRAINT [FK_QualityIncidents_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients] ([Id])
    );
    CREATE UNIQUE INDEX [IX_QualityIncidents_IncidentNumber] ON [dbo].[QualityIncidents] ([IncidentNumber]);
    CREATE INDEX [IX_QualityIncidents_HospitalId] ON [dbo].[QualityIncidents] ([HospitalId]);
    CREATE INDEX [IX_QualityIncidents_PatientId] ON [dbo].[QualityIncidents] ([PatientId]);"),
                ("InternalAudits", @"
    CREATE TABLE [dbo].[InternalAudits] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_InternalAudits] PRIMARY KEY,
        [HospitalId] int NULL,
        [AuditNumber] nvarchar(30) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Scope] nvarchar(200) NOT NULL,
        [Standard] nvarchar(50) NOT NULL,
        [PlannedDate] datetime2 NOT NULL,
        [LeadAuditor] nvarchar(100) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CompletedDate] datetime2 NULL,
        [Summary] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_InternalAudits_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id])
    );
    CREATE UNIQUE INDEX [IX_InternalAudits_AuditNumber] ON [dbo].[InternalAudits] ([AuditNumber]);
    CREATE INDEX [IX_InternalAudits_HospitalId] ON [dbo].[InternalAudits] ([HospitalId]);"),
                ("AuditFindings", @"
    CREATE TABLE [dbo].[AuditFindings] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AuditFindings] PRIMARY KEY,
        [AuditId] int NOT NULL,
        [FindingType] nvarchar(40) NOT NULL,
        [Clause] nvarchar(50) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [FK_AuditFindings_InternalAudits_AuditId] FOREIGN KEY ([AuditId]) REFERENCES [dbo].[InternalAudits] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AuditFindings_AuditId] ON [dbo].[AuditFindings] ([AuditId]);"),
                ("CapaActions", @"
    CREATE TABLE [dbo].[CapaActions] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CapaActions] PRIMARY KEY,
        [HospitalId] int NULL,
        [IncidentId] int NULL,
        [AuditFindingId] int NULL,
        [ActionType] nvarchar(20) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [OwnerUserId] nvarchar(max) NOT NULL,
        [OwnerName] nvarchar(max) NOT NULL,
        [DueDate] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CompletionNotes] nvarchar(max) NOT NULL,
        [CompletedAt] datetime2 NULL,
        [VerifiedBy] nvarchar(max) NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [EffectivenessNotes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_CapaActions_AuditFindings_AuditFindingId] FOREIGN KEY ([AuditFindingId]) REFERENCES [dbo].[AuditFindings] ([Id]),
        CONSTRAINT [FK_CapaActions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]),
        CONSTRAINT [FK_CapaActions_QualityIncidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [dbo].[QualityIncidents] ([Id])
    );
    CREATE INDEX [IX_CapaActions_AuditFindingId] ON [dbo].[CapaActions] ([AuditFindingId]);
    CREATE INDEX [IX_CapaActions_HospitalId] ON [dbo].[CapaActions] ([HospitalId]);
    CREATE INDEX [IX_CapaActions_IncidentId] ON [dbo].[CapaActions] ([IncidentId]);"),
                ("TrainingRecords", @"
    CREATE TABLE [dbo].[TrainingRecords] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_TrainingRecords] PRIMARY KEY,
        [StaffId] nvarchar(450) NOT NULL,
        [StaffName] nvarchar(max) NOT NULL,
        [StaffDepartment] nvarchar(max) NOT NULL,
        [CourseTitle] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Provider] nvarchar(150) NOT NULL,
        [CompletedDate] datetime2 NOT NULL,
        [ExpiryDate] datetime2 NULL,
        [CertificateNumber] nvarchar(100) NOT NULL,
        [Result] nvarchar(50) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL
    );
    CREATE INDEX [IX_TrainingRecords_StaffId] ON [dbo].[TrainingRecords] ([StaffId]);"),
                ("Equipment", @"
    CREATE TABLE [dbo].[Equipment] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Equipment] PRIMARY KEY,
        [HospitalId] int NULL,
        [AssetTag] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Manufacturer] nvarchar(100) NOT NULL,
        [Model] nvarchar(100) NOT NULL,
        [SerialNumber] nvarchar(100) NOT NULL,
        [Location] nvarchar(150) NOT NULL,
        [Supplier] nvarchar(150) NOT NULL,
        [PurchaseDate] datetime2 NULL,
        [WarrantyExpiry] datetime2 NULL,
        [RiskClass] nvarchar(10) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [MaintenanceIntervalDays] int NOT NULL,
        [CalibrationIntervalDays] int NOT NULL,
        [LastMaintenanceDate] datetime2 NULL,
        [NextMaintenanceDue] datetime2 NULL,
        [LastCalibrationDate] datetime2 NULL,
        [NextCalibrationDue] datetime2 NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_Equipment_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id])
    );
    CREATE UNIQUE INDEX [IX_Equipment_AssetTag] ON [dbo].[Equipment] ([AssetTag]);
    CREATE INDEX [IX_Equipment_HospitalId] ON [dbo].[Equipment] ([HospitalId]);"),
                ("EquipmentServiceRecords", @"
    CREATE TABLE [dbo].[EquipmentServiceRecords] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EquipmentServiceRecords] PRIMARY KEY,
        [EquipmentId] int NOT NULL,
        [ServiceType] nvarchar(30) NOT NULL,
        [ServiceDate] datetime2 NOT NULL,
        [PerformedBy] nvarchar(150) NOT NULL,
        [Result] nvarchar(20) NOT NULL,
        [Cost] decimal(18,2) NOT NULL,
        [CertificateNumber] nvarchar(100) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_EquipmentServiceRecords_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [dbo].[Equipment] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_EquipmentServiceRecords_EquipmentId] ON [dbo].[EquipmentServiceRecords] ([EquipmentId]);"),
            };

            foreach (var (name, ddl) in tables)
            {
                try
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        $"IF OBJECT_ID(N'[dbo].[{name}]', N'U') IS NULL" + Environment.NewLine + "BEGIN" + ddl + Environment.NewLine + "END;");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to ensure quality table {Table}", name);
                }
            }
        }

        /// <summary>
        /// Lab traceability (ISO 15189): specimen columns on LabResults, the LabSampleEvents chain-of-custody table,
        /// and accession numbers / sample status for orders created before this feature. Idempotent.
        /// </summary>
        private async Task EnsureLabTraceabilityAsync()
        {
            try
            {
                var columns = new (string Name, string Definition)[]
                {
                    ("AccessionNumber", "nvarchar(30) NULL"),
                    ("SampleType", "nvarchar(50) NOT NULL CONSTRAINT [DF_LabResults_SampleType] DEFAULT(N'')"),
                    ("SampleStatus", "nvarchar(30) NOT NULL CONSTRAINT [DF_LabResults_SampleStatus] DEFAULT(N'')"),
                    ("CollectedAt", "datetime2 NULL"),
                    ("CollectedBy", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_CollectedBy] DEFAULT(N'')"),
                    ("ReceivedAt", "datetime2 NULL"),
                    ("ReceivedBy", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_ReceivedBy] DEFAULT(N'')"),
                    ("RejectionReason", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_RejectionReason] DEFAULT(N'')"),
                    ("ResultEnteredAt", "datetime2 NULL"),
                    ("ResultEnteredBy", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_ResultEnteredBy] DEFAULT(N'')"),
                    ("SignedOffAt", "datetime2 NULL"),
                    ("SignedOffBy", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_SignedOffBy] DEFAULT(N'')"),
                    ("SignedOffByUserId", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_SignedOffByUserId] DEFAULT(N'')"),
                    ("SignatureHash", "nvarchar(max) NOT NULL CONSTRAINT [DF_LabResults_SignatureHash] DEFAULT(N'')"),
                };
                foreach (var (name, definition) in columns)
                {
                    // Column names and definitions are constants above (no user input).
                    var addColumn = $"IF COL_LENGTH(N'dbo.LabResults', N'{name}') IS NULL ALTER TABLE [dbo].[LabResults] ADD [{name}] {definition};";
                    await _context.Database.ExecuteSqlRawAsync(addColumn);
                }

                await _context.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LabResults_AccessionNumber' AND object_id = OBJECT_ID(N'[dbo].[LabResults]'))
    CREATE UNIQUE INDEX [IX_LabResults_AccessionNumber] ON [dbo].[LabResults] ([AccessionNumber]) WHERE [AccessionNumber] IS NOT NULL;

IF OBJECT_ID(N'[dbo].[LabSampleEvents]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LabSampleEvents] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_LabSampleEvents] PRIMARY KEY,
        [LabResultId] int NOT NULL,
        [EventType] nvarchar(40) NOT NULL,
        [OccurredAt] datetime2 NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [UserName] nvarchar(max) NOT NULL,
        [Details] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_LabSampleEvents_LabResults_LabResultId] FOREIGN KEY ([LabResultId]) REFERENCES [dbo].[LabResults] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_LabSampleEvents_LabResultId] ON [dbo].[LabSampleEvents] ([LabResultId]);
END;

-- Orders created before traceability: the sample status follows the order status.
UPDATE [dbo].[LabResults] SET [SampleStatus] = CASE WHEN [Status] = N'Cancelled' THEN N'Cancelled'
    WHEN [Status] IN (N'Completed', N'In Progress', N'Pending') OR ([ResultValue] IS NOT NULL AND [ResultValue] <> N'') THEN N'Received'
    ELSE N'Awaiting collection' END
WHERE [SampleStatus] = N'';");

                // Accession numbers (L + yyMMdd of the order date + daily sequence) for older orders.
                var pending = await _context.LabResults.Include(r => r.LabTest).Where(r => r.AccessionNumber == null)
                    .OrderBy(r => r.OrderDate).ThenBy(r => r.Id).ToListAsync();
                if (pending.Count > 0)
                {
                    var existing = await _context.LabResults.Where(r => r.AccessionNumber != null).Select(r => r.AccessionNumber!).ToListAsync();
                    var lastByPrefix = existing.Where(a => a.Length == 11)
                        .GroupBy(a => a[..7])
                        .ToDictionary(g => g.Key, g => g.Max(a => int.TryParse(a[7..], out var n) ? n : 0));
                    foreach (var r in pending)
                    {
                        var prefix = "L" + r.OrderDate.ToString("yyMMdd", System.Globalization.CultureInfo.InvariantCulture);
                        var next = lastByPrefix.GetValueOrDefault(prefix) + 1;
                        lastByPrefix[prefix] = next;
                        r.AccessionNumber = $"{prefix}{next:D4}";
                        if (string.IsNullOrWhiteSpace(r.SampleType)) r.SampleType = LabTraceabilityService.DefaultSampleType(r.LabTest?.Category);
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Assigned accession numbers to {Count} existing lab orders", pending.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure lab traceability schema");
            }
        }

        /// <summary>
        /// Patient records and documents: MedicalRecords.DoctorId becomes optional (OPD/IPD doctors usually have no login;
        /// deleting a login no longer deletes medical records), records get a link to their source visit/admission, and the
        /// PatientDocuments table is created. Records themselves are created after seeding (MedicalRecordService).
        /// </summary>
        // My Profile personal details (AspNetUsers), discharge reports (DischargeSummaries); the receipt paper width is
        // no longer a setting (it is chosen on the receipt when printing).
        private async Task EnsureProfileAndDischargeSchemaAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH(N'dbo.AspNetUsers', N'Gender') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [Gender] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'DateOfBirth') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [DateOfBirth] datetime2 NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'Address') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [Address] nvarchar(300) NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'City') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [City] nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'EmergencyContactName') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [EmergencyContactName] nvarchar(150) NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'EmergencyContactPhone') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [EmergencyContactPhone] nvarchar(30) NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'About') IS NULL ALTER TABLE [dbo].[AspNetUsers] ADD [About] nvarchar(1000) NULL;
DELETE FROM [dbo].[Settings] WHERE [Key] = N'Printing:ReceiptPaperWidth';");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add the profile columns to AspNetUsers");
            }

            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[DischargeSummaries]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DischargeSummaries] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_DischargeSummaries] PRIMARY KEY,
        [HospitalId] int NULL,
        [IPDAdmissionId] int NOT NULL,
        [PatientId] int NOT NULL,
        [AdmissionDate] datetime2 NOT NULL,
        [DischargeDate] datetime2 NOT NULL,
        [ConditionAtDischarge] nvarchar(60) NOT NULL,
        [ReasonForAdmission] nvarchar(1000) NOT NULL,
        [FinalDiagnosis] nvarchar(1000) NOT NULL,
        [HospitalCourse] nvarchar(4000) NOT NULL,
        [ProceduresPerformed] nvarchar(2000) NOT NULL,
        [InvestigationsSummary] nvarchar(2000) NOT NULL,
        [DischargeMedications] nvarchar(2000) NOT NULL,
        [AdviceOnDischarge] nvarchar(2000) NOT NULL,
        [FollowUpInstructions] nvarchar(1000) NOT NULL,
        [FollowUpDate] datetime2 NULL,
        [AttendingDoctor] nvarchar(150) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedByUserId] nvarchar(450) NULL,
        [CreatedByName] nvarchar(150) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [CompletedByName] nvarchar(150) NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [FK_DischargeSummaries_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]),
        CONSTRAINT [FK_DischargeSummaries_IPDAdmissions_IPDAdmissionId] FOREIGN KEY ([IPDAdmissionId]) REFERENCES [dbo].[IPDAdmissions] ([Id]),
        CONSTRAINT [FK_DischargeSummaries_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients] ([Id])
    );
    CREATE UNIQUE INDEX [IX_DischargeSummaries_IPDAdmissionId] ON [dbo].[DischargeSummaries] ([IPDAdmissionId]);
    CREATE INDEX [IX_DischargeSummaries_PatientId_DischargeDate] ON [dbo].[DischargeSummaries] ([PatientId], [DischargeDate]);
    CREATE INDEX [IX_DischargeSummaries_HospitalId] ON [dbo].[DischargeSummaries] ([HospitalId]);
END");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create the DischargeSummaries table");
            }
        }

        private async Task EnsurePatientRecordsSchemaAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[MedicalRecords]') AND name = N'DoctorId' AND is_nullable = 0)
   OR EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MedicalRecords_AspNetUsers_DoctorId' AND delete_referential_action <> 0)
BEGIN
    -- The key column must match AspNetUsers.Id exactly (nvarchar(128) in older databases, 450 in new ones).
    DECLARE @idLength int = (SELECT max_length FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = N'Id');
    DECLARE @alter nvarchar(400) = N'ALTER TABLE [dbo].[MedicalRecords] ALTER COLUMN [DoctorId] nvarchar('
        + CASE WHEN @idLength = -1 THEN N'max' ELSE CAST(@idLength / 2 AS nvarchar(10)) END + N') NULL;';
    BEGIN TRY
        BEGIN TRANSACTION;
        IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MedicalRecords_AspNetUsers_DoctorId')
            ALTER TABLE [dbo].[MedicalRecords] DROP CONSTRAINT [FK_MedicalRecords_AspNetUsers_DoctorId];
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MedicalRecords_DoctorId' AND object_id = OBJECT_ID(N'[dbo].[MedicalRecords]'))
            DROP INDEX [IX_MedicalRecords_DoctorId] ON [dbo].[MedicalRecords];
        EXEC (@alter);
        CREATE INDEX [IX_MedicalRecords_DoctorId] ON [dbo].[MedicalRecords] ([DoctorId]);
        ALTER TABLE [dbo].[MedicalRecords] ADD CONSTRAINT [FK_MedicalRecords_AspNetUsers_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to make MedicalRecords.DoctorId optional");
            }

            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH(N'dbo.MedicalRecords', N'SourceType') IS NULL
    ALTER TABLE [dbo].[MedicalRecords] ADD [SourceType] nvarchar(30) NOT NULL CONSTRAINT [DF_MedicalRecords_SourceType] DEFAULT(N'');
IF COL_LENGTH(N'dbo.MedicalRecords', N'SourceId') IS NULL
    ALTER TABLE [dbo].[MedicalRecords] ADD [SourceId] int NULL;");

                await _context.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MedicalRecords_SourceType_SourceId' AND object_id = OBJECT_ID(N'[dbo].[MedicalRecords]'))
    CREATE UNIQUE INDEX [IX_MedicalRecords_SourceType_SourceId] ON [dbo].[MedicalRecords] ([SourceType], [SourceId]) WHERE [SourceId] IS NOT NULL;

IF OBJECT_ID(N'[dbo].[PatientDocuments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PatientDocuments] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PatientDocuments] PRIMARY KEY,
        [PatientId] int NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [DocumentDate] datetime2 NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [StoredFileName] nvarchar(100) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [UploadedByPatient] bit NOT NULL,
        [SharedWithPatient] bit NOT NULL,
        [UploadedByUserId] nvarchar(max) NOT NULL,
        [UploadedBy] nvarchar(max) NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedBy] nvarchar(max) NOT NULL,
        [DeletedAt] datetime2 NULL,
        [DeleteReason] nvarchar(300) NOT NULL,
        CONSTRAINT [FK_PatientDocuments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients] ([Id])
    );
    CREATE INDEX [IX_PatientDocuments_PatientId_IsDeleted] ON [dbo].[PatientDocuments] ([PatientId], [IsDeleted]);
END;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure patient records schema");
            }
        }

        /// <summary>
        /// Operation theatre master and availability: OperationTheatres and OTBlocks tables, new OTSchedules columns
        /// (theatre and surgeon links, emergency flag, cancel reason, start/completion times). On first upgrade the
        /// theatres are created from the theatre numbers already used in bookings, and bookings are linked to their
        /// theatre and (where the name matches exactly one doctor) to their surgeon.
        /// </summary>
        private async Task EnsureOperationTheatreSchemaAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[OperationTheatres]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OperationTheatres] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OperationTheatres] PRIMARY KEY,
        [HospitalId] int NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Location] nvarchar(100) NOT NULL,
        [TheatreType] nvarchar(50) NOT NULL,
        [Features] nvarchar(500) NOT NULL,
        [OpensAt] time NOT NULL,
        [ClosesAt] time NOT NULL,
        [Is24Hours] bit NOT NULL,
        [TurnoverMinutes] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedDate] datetime2 NOT NULL,
        CONSTRAINT [FK_OperationTheatres_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id])
    );
    CREATE INDEX [IX_OperationTheatres_HospitalId] ON [dbo].[OperationTheatres] ([HospitalId]);
    CREATE UNIQUE INDEX [IX_OperationTheatres_HospitalId_Code] ON [dbo].[OperationTheatres] ([HospitalId], [Code]) WHERE [HospitalId] IS NOT NULL;
END;

IF OBJECT_ID(N'[dbo].[OTBlocks]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OTBlocks] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OTBlocks] PRIMARY KEY,
        [OperationTheatreId] int NOT NULL,
        [StartsAt] datetime2 NOT NULL,
        [EndsAt] datetime2 NOT NULL,
        [Reason] nvarchar(200) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [FK_OTBlocks_OperationTheatres_OperationTheatreId] FOREIGN KEY ([OperationTheatreId]) REFERENCES [dbo].[OperationTheatres] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_OTBlocks_OperationTheatreId_StartsAt] ON [dbo].[OTBlocks] ([OperationTheatreId], [StartsAt]);
END;");

                var scheduleColumns = new (string Name, string Definition)[]
                {
                    ("OperationTheatreId", "int NULL"),
                    ("SurgeonDoctorId", "int NULL"),
                    ("IsEmergency", "bit NOT NULL CONSTRAINT [DF_OTSchedules_IsEmergency] DEFAULT(0)"),
                    ("CancelReason", "nvarchar(max) NOT NULL CONSTRAINT [DF_OTSchedules_CancelReason] DEFAULT(N'')"),
                    ("StartedAt", "datetime2 NULL"),
                    ("CompletedAt", "datetime2 NULL"),
                };
                foreach (var (name, definition) in scheduleColumns)
                {
                    // Constant column names and definitions (no user input).
                    var addColumn = $"IF COL_LENGTH(N'dbo.OTSchedules', N'{name}') IS NULL ALTER TABLE [dbo].[OTSchedules] ADD [{name}] {definition};";
                    await _context.Database.ExecuteSqlRawAsync(addColumn);
                }

                await _context.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OTSchedules_OperationTheatres_OperationTheatreId')
    ALTER TABLE [dbo].[OTSchedules] ADD CONSTRAINT [FK_OTSchedules_OperationTheatres_OperationTheatreId] FOREIGN KEY ([OperationTheatreId]) REFERENCES [dbo].[OperationTheatres] ([Id]);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OTSchedules_Doctors_SurgeonDoctorId')
    ALTER TABLE [dbo].[OTSchedules] ADD CONSTRAINT [FK_OTSchedules_Doctors_SurgeonDoctorId] FOREIGN KEY ([SurgeonDoctorId]) REFERENCES [dbo].[Doctors] ([Id]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OTSchedules_OperationTheatreId_ScheduledDate' AND object_id = OBJECT_ID(N'[dbo].[OTSchedules]'))
    CREATE INDEX [IX_OTSchedules_OperationTheatreId_ScheduledDate] ON [dbo].[OTSchedules] ([OperationTheatreId], [ScheduledDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OTSchedules_SurgeonDoctorId' AND object_id = OBJECT_ID(N'[dbo].[OTSchedules]'))
    CREATE INDEX [IX_OTSchedules_SurgeonDoctorId] ON [dbo].[OTSchedules] ([SurgeonDoctorId]);

-- First upgrade: create the theatres already used in bookings (general theatres, 08:00-20:00, 30 min turnover).
IF NOT EXISTS (SELECT 1 FROM [dbo].[OperationTheatres])
    INSERT INTO [dbo].[OperationTheatres] ([HospitalId], [Code], [Name], [Location], [TheatreType], [Features], [OpensAt], [ClosesAt], [Is24Hours], [TurnoverMinutes], [IsActive], [CreatedDate])
    SELECT DISTINCT o.[HospitalId], UPPER(LTRIM(RTRIM(o.[OperationTheatreNumber]))), UPPER(LTRIM(RTRIM(o.[OperationTheatreNumber]))), N'', N'General', N'', '08:00', '20:00', 0, 30, 1, SYSDATETIME()
    FROM [dbo].[OTSchedules] o
    WHERE o.[HospitalId] IS NOT NULL AND LEN(LTRIM(RTRIM(o.[OperationTheatreNumber]))) BETWEEN 1 AND 20;

UPDATE o SET o.[OperationTheatreId] = t.[Id]
FROM [dbo].[OTSchedules] o
JOIN [dbo].[OperationTheatres] t ON t.[HospitalId] = o.[HospitalId] AND t.[Code] = UPPER(LTRIM(RTRIM(o.[OperationTheatreNumber])))
WHERE o.[OperationTheatreId] IS NULL;

UPDATE o SET o.[SurgeonDoctorId] = m.[DoctorId]
FROM [dbo].[OTSchedules] o
CROSS APPLY (SELECT MIN(d.[Id]) AS [DoctorId], COUNT(*) AS [Matches] FROM [dbo].[Doctors] d
             WHERE LTRIM(RTRIM(o.[SurgeonName])) IN (N'Dr. ' + d.[FirstName] + N' ' + d.[LastName], d.[FirstName] + N' ' + d.[LastName])) m
WHERE o.[SurgeonDoctorId] IS NULL AND m.[Matches] = 1;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure operation theatre schema");
            }
        }

        /// <summary>Vendors master (and, for purchasing, the links from inventory items). Idempotent.</summary>
        private async Task EnsurePurchasingSchemaAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[Vendors]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Vendors] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Vendors] PRIMARY KEY,
        [VendorCode] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [ContactPerson] nvarchar(100) NOT NULL,
        [Phone] nvarchar(50) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [City] nvarchar(100) NOT NULL,
        [TaxNumber] nvarchar(50) NOT NULL,
        [LicenseNumber] nvarchar(100) NOT NULL,
        [PaymentTermsDays] int NOT NULL,
        [BankName] nvarchar(100) NOT NULL,
        [BankAccountName] nvarchar(100) NOT NULL,
        [BankAccountNumber] nvarchar(50) NOT NULL,
        [BankRoutingCode] nvarchar(30) NOT NULL,
        [Rating] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedAt] datetime2 NULL
    );
    CREATE UNIQUE INDEX [IX_Vendors_VendorCode] ON [dbo].[Vendors] ([VendorCode]);
END;");

                await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH(N'dbo.InventoryItems', N'VendorId') IS NULL
    ALTER TABLE [dbo].[InventoryItems] ADD [VendorId] int NULL;");
                await _context.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryItems_VendorId' AND object_id = OBJECT_ID(N'[dbo].[InventoryItems]'))
    CREATE INDEX [IX_InventoryItems_VendorId] ON [dbo].[InventoryItems] ([VendorId]);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InventoryItems_Vendors_VendorId')
    ALTER TABLE [dbo].[InventoryItems] ADD CONSTRAINT [FK_InventoryItems_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendors] ([Id]);");

                // Consumption fields on stock transactions.
                var transactionColumns = new (string Name, string Definition)[]
                {
                    ("Department", "nvarchar(100) NOT NULL CONSTRAINT [DF_InventoryTransactions_Department] DEFAULT(N'')"),
                    ("PatientId", "int NULL"),
                    ("BillId", "int NULL"),
                    ("PurchaseBillId", "int NULL"),
                };
                foreach (var (name, definition) in transactionColumns)
                {
                    // Constant column names and definitions (no user input).
                    var addColumn = $"IF COL_LENGTH(N'dbo.InventoryTransactions', N'{name}') IS NULL ALTER TABLE [dbo].[InventoryTransactions] ADD [{name}] {definition};";
                    await _context.Database.ExecuteSqlRawAsync(addColumn);
                }

                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[PurchaseBills]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PurchaseBills] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PurchaseBills] PRIMARY KEY,
        [HospitalId] int NULL,
        [BillNumber] nvarchar(30) NOT NULL,
        [VendorId] int NOT NULL,
        [VendorInvoiceNumber] nvarchar(50) NOT NULL,
        [InvoiceDate] datetime2 NOT NULL,
        [DueDate] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [PaymentStatus] nvarchar(20) NOT NULL,
        [SubTotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedByUserId] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [SubmittedAt] datetime2 NULL,
        [ApprovedBy] nvarchar(max) NOT NULL,
        [ApprovedAt] datetime2 NULL,
        [ApprovalComments] nvarchar(max) NOT NULL,
        [ReceivedBy] nvarchar(max) NOT NULL,
        [ReceivedAt] datetime2 NULL,
        [CancelReason] nvarchar(max) NOT NULL,
        CONSTRAINT [FK_PurchaseBills_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [dbo].[Hospitals] ([Id]),
        CONSTRAINT [FK_PurchaseBills_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendors] ([Id])
    );
    CREATE UNIQUE INDEX [IX_PurchaseBills_BillNumber] ON [dbo].[PurchaseBills] ([BillNumber]);
    CREATE INDEX [IX_PurchaseBills_HospitalId] ON [dbo].[PurchaseBills] ([HospitalId]);
    CREATE INDEX [IX_PurchaseBills_VendorId_VendorInvoiceNumber] ON [dbo].[PurchaseBills] ([VendorId], [VendorInvoiceNumber]);
END;

IF OBJECT_ID(N'[dbo].[PurchaseBillItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PurchaseBillItems] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PurchaseBillItems] PRIMARY KEY,
        [PurchaseBillId] int NOT NULL,
        [InventoryItemId] int NULL,
        [Description] nvarchar(200) NOT NULL,
        [Quantity] decimal(18,2) NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [TaxPercent] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [BatchNumber] nvarchar(50) NOT NULL,
        [ExpiryDate] datetime2 NULL,
        CONSTRAINT [FK_PurchaseBillItems_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [dbo].[InventoryItems] ([Id]),
        CONSTRAINT [FK_PurchaseBillItems_PurchaseBills_PurchaseBillId] FOREIGN KEY ([PurchaseBillId]) REFERENCES [dbo].[PurchaseBills] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_PurchaseBillItems_InventoryItemId] ON [dbo].[PurchaseBillItems] ([InventoryItemId]);
    CREATE INDEX [IX_PurchaseBillItems_PurchaseBillId] ON [dbo].[PurchaseBillItems] ([PurchaseBillId]);
END;

IF OBJECT_ID(N'[dbo].[VendorPayments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VendorPayments] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_VendorPayments] PRIMARY KEY,
        [PurchaseBillId] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [Method] nvarchar(30) NOT NULL,
        [Reference] nvarchar(100) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [FK_VendorPayments_PurchaseBills_PurchaseBillId] FOREIGN KEY ([PurchaseBillId]) REFERENCES [dbo].[PurchaseBills] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_VendorPayments_PurchaseBillId] ON [dbo].[VendorPayments] ([PurchaseBillId]);
END;");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure purchasing schema");
            }
        }

        private async Task EnsureAuditLogUserIdNullableAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'[dbo].[AuditLogs]') AND name = N'UserId' AND is_nullable = 0)
BEGIN
    DECLARE @idLength int = (SELECT max_length FROM sys.columns
                             WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = N'Id');
    DECLARE @alter nvarchar(400) = N'ALTER TABLE [dbo].[AuditLogs] ALTER COLUMN [UserId] nvarchar('
        + CASE WHEN @idLength = -1 THEN N'max' ELSE CAST(@idLength / 2 AS nvarchar(10)) END + N') NULL;';
    BEGIN TRY
        BEGIN TRANSACTION;
        IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AuditLogs_AspNetUsers_UserId' AND parent_object_id = OBJECT_ID(N'[dbo].[AuditLogs]'))
            ALTER TABLE [dbo].[AuditLogs] DROP CONSTRAINT [FK_AuditLogs_AspNetUsers_UserId];
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_UserId' AND object_id = OBJECT_ID(N'[dbo].[AuditLogs]'))
            DROP INDEX [IX_AuditLogs_UserId] ON [dbo].[AuditLogs];
        EXEC (@alter);
        CREATE INDEX [IX_AuditLogs_UserId] ON [dbo].[AuditLogs] ([UserId]);
        ALTER TABLE [dbo].[AuditLogs] ADD CONSTRAINT [FK_AuditLogs_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to make AuditLogs.UserId nullable");
            }
        }

        private async Task EnsureUserIdentityConstraintsAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NOT NULL
BEGIN
    UPDATE [dbo].[AspNetUsers]
    SET [UserName] = LOWER([Email])
    WHERE [UserName] IS NULL AND [Email] IS NOT NULL;

    UPDATE [dbo].[AspNetUsers]
    SET [UserName] = CONCAT(N'user', [Id])
    WHERE [UserName] IS NULL;

    UPDATE [dbo].[AspNetUsers]
    SET [NormalizedUserName] = UPPER([UserName])
    WHERE [NormalizedUserName] IS NULL OR [NormalizedUserName] <> UPPER([UserName]);

    ;WITH Dupes AS
    (
        SELECT [Id], [UserName],
               ROW_NUMBER() OVER (PARTITION BY [NormalizedUserName] ORDER BY [Id]) AS rn
        FROM [dbo].[AspNetUsers]
    )
    UPDATE u
    SET [UserName] = CONCAT(u.[UserName], N'_', u.[Id]),
        [NormalizedUserName] = UPPER(CONCAT(u.[UserName], N'_', u.[Id]))
    FROM [dbo].[AspNetUsers] u
    INNER JOIN Dupes d ON d.[Id] = u.[Id]
    WHERE d.rn > 1;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE [name] = N'UX_AspNetUsers_UserName'
          AND [object_id] = OBJECT_ID(N'[dbo].[AspNetUsers]')
    )
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_AspNetUsers_UserName')
            CREATE UNIQUE INDEX [UX_AspNetUsers_UserName] ON [dbo].[AspNetUsers]([UserName]);
    END

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE [name] = N'UX_AspNetUsers_Id_UserName'
          AND [object_id] = OBJECT_ID(N'[dbo].[AspNetUsers]')
    )
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_AspNetUsers_Id_UserName')
            CREATE UNIQUE INDEX [UX_AspNetUsers_Id_UserName] ON [dbo].[AspNetUsers]([Id], [UserName]);
    END

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE [name] = N'UserNameIndex'
          AND [object_id] = OBJECT_ID(N'[dbo].[AspNetUsers]')
    )
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UserNameIndex')
            CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers]([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
    END
END");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Non-critical error during user identity constraint setup. This is expected on fresh databases.");
            }
        }

        private async Task EnsurePatientUserIdNullableAsync()
        {
            try
            {
                // Patient.UserId is intentionally nullable in the model (staff can register a
                // patient without a linked login account), but the original schema created the
                // column NOT NULL, which blocks every Patient/Create submission. Relax it once.
                await _context.Database.ExecuteSqlRawAsync(@"
IF EXISTS (
    SELECT 1 FROM sys.columns c
    JOIN sys.tables t ON t.object_id = c.object_id
    WHERE t.name = N'Patients' AND c.name = N'UserId' AND c.is_nullable = 0
)
BEGIN
    ALTER TABLE [dbo].[Patients] ALTER COLUMN [UserId] nvarchar(128) NULL;
END");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Non-critical error while relaxing Patients.UserId nullability.");
            }
        }

        private async Task EnsureAppointmentIdColumnHasDefaultAsync()
        {
            try
            {
                // Appointment.AppointmentId is now [NotMapped] (see Models/Patient.cs) since its
                // getter/setter just aliased Id and EF Core was clobbering the real Id with this
                // column's stored value on materialization. EF no longer supplies a value for it
                // on INSERT, so the column needs a default to keep satisfying its NOT NULL
                // constraint for any code path that still round-trips through EF's SQL layer.
                await _context.Database.ExecuteSqlRawAsync(@"
-- Only older databases still have this column (new databases are created without it).
IF COL_LENGTH(N'dbo.Appointments', N'AppointmentId') IS NOT NULL
   AND COLUMNPROPERTY(OBJECT_ID(N'dbo.Appointments'), N'AppointmentId', 'IsIdentity') = 0
   AND COLUMNPROPERTY(OBJECT_ID(N'dbo.Appointments'), N'AppointmentId', 'IsComputed') = 0
   AND NOT EXISTS (
    SELECT 1 FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[Appointments]') AND c.name = N'AppointmentId'
)
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [DF_Appointments_AppointmentId] DEFAULT (0) FOR [AppointmentId];
END");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Non-critical error while adding default for Appointments.AppointmentId.");
            }
        }

        private async Task EnsureAppointmentStaffIdNotEnforcedAsync()
        {
            try
            {
                // Appointment.StaffId is a legacy column whose C# property getter just stringifies
                // DoctorId (see Models/Patient.cs). It only satisfies its FK to Staff.Id by
                // coincidence when a Doctor's numeric Id happens to equal an existing Staff.Id
                // string - for every other doctor, appointment creation fails with a FK violation.
                // DoctorId (FK to Doctors) is the real, correctly-enforced relationship, so this
                // vestigial constraint is dropped and the column relaxed to nullable.
                await _context.Database.ExecuteSqlRawAsync(@"
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Appointments_Staff_StaffId'
)
BEGIN
    ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT [FK_Appointments_Staff_StaffId];
END

IF EXISTS (
    SELECT 1 FROM sys.columns c
    JOIN sys.tables t ON t.object_id = c.object_id
    WHERE t.name = N'Appointments' AND c.name = N'StaffId' AND c.is_nullable = 0
)
BEGIN
    ALTER TABLE [dbo].[Appointments] ALTER COLUMN [StaffId] nvarchar(128) NULL;
END");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Non-critical error while relaxing Appointments.StaffId constraint.");
            }
        }

        private async Task EnsureStaffAndSuperAdminRoleAsync(ApplicationUser superAdminUser, string superAdminEmployeeId)
        {
            var staff = await _context.Staff.FirstOrDefaultAsync(s => s.Id == superAdminUser.Id);
            if (staff == null)
            {
                staff = new Staff
                {
                    Id = superAdminUser.Id,
                    EmployeeId = superAdminEmployeeId,
                    FirstName = superAdminUser.FirstName ?? "Super",
                    LastName = superAdminUser.LastName ?? "Admin",
                    Department = "Administration",
                    Designation = "SuperAdmin",
                    DateOfJoining = DateTime.Now,
                    Salary = 0,
                    Email = superAdminUser.Email ?? "superadmin@hospital.com",
                    Phone = string.Empty,
                    Address = string.Empty,
                    About = "System generated SuperAdmin staff profile",
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    User = superAdminUser
                };
                _context.Staff.Add(staff);
                await _context.SaveChangesAsync();
            }

            var superAdminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "SuperAdmin");
            if (superAdminRole == null)
            {
                return;
            }

            var hasStaffRole = await _context.StaffRoles.AnyAsync(sr => sr.StaffId == superAdminUser.Id && sr.RoleId == superAdminRole.Id);
            if (hasStaffRole)
            {
                return;
            }

            var staffRole = new StaffRole
            {
                StaffId = superAdminUser.Id,
                RoleId = superAdminRole.Id,
                AssignedDate = DateTime.Now,
                AssignedBy = "System"
            };
            _context.StaffRoles.Add(staffRole);
            await _context.SaveChangesAsync();
        }

        private async Task EnsureIdentityRolesMatchStaffRolesAsync(ApplicationUser user)
        {
            var desiredRoleNames = await _context.StaffRoles
                .Where(sr => sr.StaffId == user.Id)
                .Select(sr => sr.Role.Name)
                .Distinct()
                .ToListAsync();

            var currentIdentityRoles = await _userManager.GetRolesAsync(user);

            var rolesToRemove = currentIdentityRoles
                .Except(desiredRoleNames, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (rolesToRemove.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                if (!removeResult.Succeeded)
                {
                    _logger.LogWarning("Failed removing stale Identity roles from SuperAdmin seed user {UserId}: {Errors}",
                        user.Id,
                        string.Join(", ", removeResult.Errors.Select(e => e.Description)));
                }
            }

            var rolesToAdd = desiredRoleNames
                .Except(currentIdentityRoles, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (rolesToAdd.Count > 0)
            {
                var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
                if (!addResult.Succeeded)
                {
                    _logger.LogWarning("Failed adding Identity roles to SuperAdmin seed user {UserId}: {Errors}",
                        user.Id,
                        string.Join(", ", addResult.Errors.Select(e => e.Description)));
                }
            }
        }

        private async Task EnsureIdentityRolesMatchStaffRolesForAllUsersAsync()
        {
            var staffUserIds = await _context.StaffRoles
                .Select(sr => sr.StaffId)
                .Distinct()
                .ToListAsync();

            if (staffUserIds.Count == 0)
            {
                return;
            }

            var users = await _userManager.Users
                .Where(user => staffUserIds.Contains(user.Id))
                .ToListAsync();

            foreach (var user in users)
            {
                await EnsureIdentityRolesMatchStaffRolesAsync(user);
            }
        }

        private async Task SeedUatRoleUsersAsync()
        {
            var roleUsers = new[]
            {
                new { Email = "admin.uat@hospital.com", UserName = "admin.uat", EmployeeId = "UAT-ADM-001", FirstName = "Uat", LastName = "Admin", Role = "Admin", Designation = "Administrator", Department = "Administration" },
                new { Email = "doctor.uat@hospital.com", UserName = "doctor.uat", EmployeeId = "UAT-DOC-001", FirstName = "Uat", LastName = "Doctor", Role = "Doctor", Designation = "Doctor", Department = "General Medicine" },
                new { Email = "nurse.uat@hospital.com", UserName = "nurse.uat", EmployeeId = "UAT-NUR-001", FirstName = "Uat", LastName = "Nurse", Role = "Nurse", Designation = "Nurse", Department = "General Medicine" },
                new { Email = "accountant.uat@hospital.com", UserName = "accountant.uat", EmployeeId = "UAT-ACC-001", FirstName = "Uat", LastName = "Accountant", Role = "Accountant", Designation = "Accountant", Department = "Finance" },
                new { Email = "receptionist.uat@hospital.com", UserName = "receptionist.uat", EmployeeId = "UAT-REC-001", FirstName = "Uat", LastName = "Receptionist", Role = "Receptionist", Designation = "Receptionist", Department = "Front Office" },
                new { Email = "pharmacist.uat@hospital.com", UserName = "pharmacist.uat", EmployeeId = "UAT-PHA-001", FirstName = "Uat", LastName = "Pharmacist", Role = "Pharmacist", Designation = "Pharmacist", Department = "Diagnostics" },
                new { Email = "lab.uat@hospital.com", UserName = "lab.uat", EmployeeId = "UAT-LAB-001", FirstName = "Uat", LastName = "Laboratory", Role = "LabTechnician", Designation = "Laboratory", Department = "Diagnostics" },
                new { Email = "pathologist.uat@hospital.com", UserName = "pathologist.uat", EmployeeId = "UAT-PTH-001", FirstName = "Uat", LastName = "Pathologist", Role = "Pathologist", Designation = "Pathologist", Department = "Diagnostics" },
                new { Email = "radiologist.uat@hospital.com", UserName = "radiologist.uat", EmployeeId = "UAT-RAD-001", FirstName = "Uat", LastName = "Radiologist", Role = "Radiologist", Designation = "Radiologist", Department = "Diagnostics" },
                new { Email = "doctor2.uat@hospital.com", UserName = "doctor2.uat", EmployeeId = "UAT-DOC2-001", FirstName = "Uat", LastName = "Doctor Two", Role = "Doctor", Designation = "Doctor Two", Department = "Diagnostics" },
                new { Email = "nurse2.uat@hospital.com", UserName = "nurse2.uat", EmployeeId = "UAT-NUR2-001", FirstName = "Uat", LastName = "Nurse Two", Role = "Nurse", Designation = "Nurse Two", Department = "Diagnostics" }
            };

            foreach (var seed in roleUsers)
            {
                await EnsureUatStaffUserAsync(seed.Email, seed.UserName, seed.EmployeeId, seed.FirstName, seed.LastName, seed.Role, seed.Designation, seed.Department);
            }

            // Multi-role account for dynamic role-selection validation.
            await EnsureUatStaffUserAsync(
                "multirole.uat@hospital.com",
                "multirole.uat",
                "UAT-MULTI-001",
                "Uat",
                "MultiRole",
                "Doctor",
                "Doctor",
                "General Medicine");
            await EnsureUatStaffRoleLinkAsync("multirole.uat@hospital.com", "Nurse");

            // Portal-only patient account for patient-role UAT.
            await EnsureUatPatientUserAsync(
                "patient.uat@hospital.com",
                "patient.uat",
                "UAT-PAT-001",
                "Uat",
                "Patient");
        }

        private async Task EnsureUatStaffUserAsync(
            string email,
            string userName,
            string employeeId,
            string firstName,
            string lastName,
            string roleName,
            string designation,
            string department)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = userName,
                    Email = email,
                    EmailConfirmed = true,
                    EmployeeId = employeeId,
                    FirstName = firstName,
                    LastName = lastName,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                var createResult = await _userManager.CreateAsync(user, "UatRole@123!");
                if (!createResult.Succeeded)
                {
                    _logger.LogWarning("Failed creating UAT user {Email}: {Errors}", email, string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    return;
                }
            }

            await EnsureUatStaffRecordAsync(user, employeeId, designation, department);
            await EnsureUatStaffRoleLinkAsync(email, roleName);
        }

        private async Task EnsureUatPatientUserAsync(
            string email,
            string userName,
            string employeeId,
            string firstName,
            string lastName)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = userName,
                    Email = email,
                    EmailConfirmed = true,
                    EmployeeId = employeeId,
                    FirstName = firstName,
                    LastName = lastName,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                var createResult = await _userManager.CreateAsync(user, "UatRole@123!");
                if (!createResult.Succeeded)
                {
                    _logger.LogWarning("Failed creating UAT patient user {Email}: {Errors}", email, string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    return;
                }
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains("Patient", StringComparer.OrdinalIgnoreCase))
            {
                var addRoleResult = await _userManager.AddToRoleAsync(user, "Patient");
                if (!addRoleResult.Succeeded)
                {
                    _logger.LogWarning("Failed assigning Patient role to UAT user {Email}: {Errors}", email, string.Join(", ", addRoleResult.Errors.Select(e => e.Description)));
                }
            }

            await EnsureUatPatientRecordAsync(user, email, firstName, lastName);
        }

        private async Task EnsureUatPatientRecordAsync(ApplicationUser user, string email, string firstName, string lastName)
        {
            var linkedPatient = await _context.Patients
                .FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (linkedPatient != null)
            {
                return;
            }

            var existingByEmail = await _context.Patients
                .FirstOrDefaultAsync(p => p.Email == email);
            if (existingByEmail != null)
            {
                existingByEmail.UserId = user.Id;
                existingByEmail.IsActive = true;
                await _context.SaveChangesAsync();
                return;
            }

            var nextIdSeed = await _context.Patients.CountAsync() + 1;
            var patientCode = $"UATP{nextIdSeed:D5}";
            while (await _context.Patients.AnyAsync(p => p.PatientId == patientCode))
            {
                nextIdSeed++;
                patientCode = $"UATP{nextIdSeed:D5}";
            }

            _context.Patients.Add(new Patient
            {
                PatientId = patientCode,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = "9000000000",
                DateOfBirth = DateTime.Now.Date.AddYears(-30),
                Gender = "Other",
                Address = "UAT Address",
                City = "UAT City",
                State = "UAT State",
                Country = "India",
                PostalCode = "000000",
                BloodGroup = "O+",
                EmergencyContactName = "UAT Contact",
                EmergencyContactPhone = "9000000001",
                EmergencyContactRelation = "Self",
                MedicalHistory = string.Empty,
                Allergies = string.Empty,
                GuardianName = string.Empty,
                GuardianPhone = string.Empty,
                MaritalStatus = string.Empty,
                Occupation = "UAT",
                UserId = user.Id,
                ProfileImagePath = string.Empty,
                IsActive = true,
                CreatedDate = DateTime.Now,
                LastVisitDate = DateTime.Now
            });

            await _context.SaveChangesAsync();
        }

        private async Task EnsureUatStaffRecordAsync(ApplicationUser user, string employeeId, string designation, string department)
        {
            var staff = await _context.Staff.FirstOrDefaultAsync(s => s.Id == user.Id);
            if (staff != null)
            {
                return;
            }

            _context.Staff.Add(new Staff
            {
                Id = user.Id,
                EmployeeId = employeeId,
                FirstName = user.FirstName ?? "Uat",
                LastName = user.LastName ?? "User",
                Department = department,
                Designation = designation,
                DateOfJoining = DateTime.Now,
                Salary = 0,
                Email = user.Email ?? string.Empty,
                Phone = string.Empty,
                Address = string.Empty,
                About = "System generated UAT staff profile",
                IsActive = true,
                CreatedDate = DateTime.Now,
                User = user
            });

            await _context.SaveChangesAsync();
        }

        private async Task EnsureUatStaffRoleLinkAsync(string email, string roleName)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return;
            }

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role == null)
            {
                return;
            }

            var hasStaffRole = await _context.StaffRoles.AnyAsync(sr => sr.StaffId == user.Id && sr.RoleId == role.Id);
            if (!hasStaffRole)
            {
                _context.StaffRoles.Add(new StaffRole
                {
                    StaffId = user.Id,
                    RoleId = role.Id,
                    AssignedDate = DateTime.Now,
                    AssignedBy = "System"
                });

                await _context.SaveChangesAsync();
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Phase 4 – Dummy / Demo Data
        // All sections are idempotent: each block checks AnyAsync before adding.
        // ─────────────────────────────────────────────────────────────────────
        private async Task SeedDummyDataAsync()
        {
            var now = DateTime.UtcNow;

            // ── Departments ──────────────────────────────────────────────────
            if (!await _context.Departments.AnyAsync())
            {
                _context.Departments.AddRange(
                    new Department { Name = "General Medicine",    Description = "General outpatient and inpatient medicine",         HeadOfDepartment = "Dr. Arjun Sharma",   IsActive = true, CreatedDate = now },
                    new Department { Name = "Cardiology",          Description = "Heart and cardiovascular diseases",                  HeadOfDepartment = "Dr. Priya Nair",     IsActive = true, CreatedDate = now },
                    new Department { Name = "Orthopedics",         Description = "Bone, joint and musculoskeletal conditions",        HeadOfDepartment = "Dr. Rajesh Verma",   IsActive = true, CreatedDate = now },
                    new Department { Name = "Pediatrics",          Description = "Medical care for infants, children and adolescents", HeadOfDepartment = "Dr. Sunita Patel",   IsActive = true, CreatedDate = now },
                    new Department { Name = "Gynecology",          Description = "Women's reproductive health",                        HeadOfDepartment = "Dr. Meena Reddy",    IsActive = true, CreatedDate = now },
                    new Department { Name = "Emergency Medicine",  Description = "Acute and emergency care",                          HeadOfDepartment = "Dr. Vikas Mehta",    IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            var departments = await _context.Departments.ToListAsync();
            var deptMap = departments.ToDictionary(d => d.Name);

            // ── Doctors ──────────────────────────────────────────────────────
            if (!await _context.Doctors.AnyAsync())
            {
                _context.Doctors.AddRange(
                    new Doctor { EmployeeId = "DOC001", FirstName = "Arjun",   LastName = "Sharma",  Specialization = "Internal Medicine",    LicenseNumber = "LIC-0001", Phone = "9810001001", Email = "arjun.sharma@medyx.local",   DepartmentId = deptMap["General Medicine"].Id,   IsActive = true, CreatedDate = now },
                    new Doctor { EmployeeId = "DOC002", FirstName = "Priya",   LastName = "Nair",    Specialization = "Cardiology",           LicenseNumber = "LIC-0002", Phone = "9810001002", Email = "priya.nair@medyx.local",     DepartmentId = deptMap["Cardiology"].Id,         IsActive = true, CreatedDate = now },
                    new Doctor { EmployeeId = "DOC003", FirstName = "Rajesh",  LastName = "Verma",   Specialization = "Orthopedics",          LicenseNumber = "LIC-0003", Phone = "9810001003", Email = "rajesh.verma@medyx.local",   DepartmentId = deptMap["Orthopedics"].Id,        IsActive = true, CreatedDate = now },
                    new Doctor { EmployeeId = "DOC004", FirstName = "Sunita",  LastName = "Patel",   Specialization = "Pediatrics",           LicenseNumber = "LIC-0004", Phone = "9810001004", Email = "sunita.patel@medyx.local",   DepartmentId = deptMap["Pediatrics"].Id,         IsActive = true, CreatedDate = now },
                    new Doctor { EmployeeId = "DOC005", FirstName = "Meena",   LastName = "Reddy",   Specialization = "Gynecology",           LicenseNumber = "LIC-0005", Phone = "9810001005", Email = "meena.reddy@medyx.local",    DepartmentId = deptMap["Gynecology"].Id,         IsActive = true, CreatedDate = now },
                    new Doctor { EmployeeId = "DOC006", FirstName = "Vikas",   LastName = "Mehta",   Specialization = "Emergency Medicine",   LicenseNumber = "LIC-0006", Phone = "9810001006", Email = "vikas.mehta@medyx.local",    DepartmentId = deptMap["Emergency Medicine"].Id, IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            var doctors = await _context.Doctors.ToListAsync();

            // ── Wards & Beds ─────────────────────────────────────────────────
            if (!await _context.Wards.AnyAsync())
            {
                _context.Wards.AddRange(
                    new Ward { Name = "General Ward",  Description = "Standard shared ward",      TotalBeds = 10, OccupiedBeds = 0, IsActive = true, CreatedDate = now },
                    new Ward { Name = "ICU",            Description = "Intensive Care Unit",       TotalBeds = 6,  OccupiedBeds = 0, IsActive = true, CreatedDate = now },
                    new Ward { Name = "Maternity Ward", Description = "Ante/postnatal ward",      TotalBeds = 8,  OccupiedBeds = 0, IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            var wards = await _context.Wards.ToListAsync();

            if (!await _context.Beds.AnyAsync())
            {
                var beds = new List<Bed>();
                foreach (var ward in wards)
                {
                    var bedType = ward.Name == "ICU" ? "ICU" : ward.Name == "Maternity Ward" ? "Semi-Private" : "General";
                    for (var i = 1; i <= ward.TotalBeds; i++)
                    {
                        beds.Add(new Bed
                        {
                            WardId      = ward.Id,
                            BedNumber   = $"{ward.Name[0]}{i:D2}",
                            Block       = "A",
                            Floor       = i <= 5 ? "Ground" : "First",
                            RoomNumber  = $"R{i:D2}",
                            BedType     = bedType,
                            DailyCharges = bedType == "ICU" ? 5000m : bedType == "Semi-Private" ? 2000m : 800m,
                            Status      = "Available",
                            IsActive    = true,
                            CreatedDate = now
                        });
                    }
                }
                _context.Beds.AddRange(beds);
                await _context.SaveChangesAsync();
            }

            // ── Patients ─────────────────────────────────────────────────────
            if (!await _context.Patients.AnyAsync(p => p.PatientId.StartsWith("P")))
            {
                var patientData = new[]
                {
                    ("P00001", "Rahul",    "Gupta",     "rahul.gupta@mail.com",     "9900000001", "1985-03-12", "Male",   "O+",  "Hypertension"),
                    ("P00002", "Anjali",   "Singh",     "anjali.singh@mail.com",    "9900000002", "1992-07-24", "Female", "A+",  ""),
                    ("P00003", "Mohan",    "Kumar",     "mohan.kumar@mail.com",     "9900000003", "1970-11-05", "Male",   "B+",  "Diabetes"),
                    ("P00004", "Lata",     "Mishra",    "lata.mishra@mail.com",     "9900000004", "1988-01-30", "Female", "AB+", ""),
                    ("P00005", "Deepak",   "Sharma",    "deepak.sharma@mail.com",   "9900000005", "1995-06-15", "Male",   "O-",  "Asthma"),
                    ("P00006", "Nisha",    "Yadav",     "nisha.yadav@mail.com",     "9900000006", "1999-09-20", "Female", "A-",  ""),
                    ("P00007", "Suresh",   "Patel",     "suresh.patel@mail.com",    "9900000007", "1960-04-08", "Male",   "B-",  "Arthritis"),
                    ("P00008", "Kavita",   "Mehta",     "kavita.mehta@mail.com",    "9900000008", "1975-12-17", "Female", "AB-", ""),
                    ("P00009", "Arun",     "Nair",      "arun.nair@mail.com",       "9900000009", "2000-02-28", "Male",   "O+",  ""),
                    ("P00010", "Preethi",  "Reddy",     "preethi.reddy@mail.com",   "9900000010", "1983-08-11", "Female", "A+",  "Migraine"),
                    ("P00011", "Sanjay",   "Joshi",     "sanjay.joshi@mail.com",    "9900000011", "1968-05-22", "Male",   "B+",  "COPD"),
                    ("P00012", "Rekha",    "Verma",     "rekha.verma@mail.com",     "9900000012", "1991-10-03", "Female", "O+",  ""),
                    ("P00013", "Vijay",    "Desai",     "vijay.desai@mail.com",     "9900000013", "2005-07-14", "Male",   "A+",  ""),
                    ("P00014", "Savitha",  "Krishnan",  "savitha.k@mail.com",       "9900000014", "1955-03-25", "Female", "B+",  "Hypertension, Diabetes"),
                    ("P00015", "Ramesh",   "Iyer",      "ramesh.iyer@mail.com",     "9900000015", "1977-11-30", "Male",   "AB+", "")
                };

                foreach (var (pid, fn, ln, email, phone, dob, gender, bg, history) in patientData)
                {
                    _context.Patients.Add(new Patient
                    {
                        PatientId                = pid,
                        FirstName                = fn,
                        LastName                 = ln,
                        Email                    = email,
                        Phone                    = phone,
                        DateOfBirth              = DateTime.Parse(dob),
                        Gender                   = gender,
                        BloodGroup               = bg,
                        MedicalHistory           = history,
                        Address                  = "123 Sample Street",
                        City                     = "Mumbai",
                        State                    = "Maharashtra",
                        Country                  = "India",
                        PostalCode               = "400001",
                        EmergencyContactName     = "Family Member",
                        EmergencyContactPhone    = "9911111111",
                        EmergencyContactRelation = "Spouse",
                        Allergies                = string.Empty,
                        GuardianName             = string.Empty,
                        GuardianPhone            = string.Empty,
                        MaritalStatus            = "Married",
                        Occupation               = "Service",
                        ProfileImagePath         = string.Empty,
                        IsActive                 = true,
                        CreatedDate              = now.AddDays(-180),
                        LastVisitDate            = now.AddDays(-7)
                    });
                }
                await _context.SaveChangesAsync();
            }

            var patients = await _context.Patients
                .Where(p => p.PatientId.StartsWith("P"))
                .ToListAsync();

            if (patients.Count == 0)
            {
                return; // safety guard – dependents below need patients
            }

            // ── Appointments ─────────────────────────────────────────────────
            if (!await _context.Appointments.AnyAsync())
            {
                var apptStatuses = new[] { "Scheduled", "Confirmed", "Completed", "Cancelled" };
                var apptTypes    = new[] { "OPD", "Consultation", "Follow-up" };

                for (var i = 0; i < patients.Count; i++)
                {
                    var doctor = doctors[i % doctors.Count];
                    _context.Appointments.Add(new Appointment
                    {
                        PatientId       = patients[i].Id,
                        DoctorId        = doctor.Id,
                        AppointmentDate = now.AddDays(-30 + i * 2).Date,
                        AppointmentTime = new TimeSpan(9 + (i % 6), 0, 0),
                        Status          = apptStatuses[i % apptStatuses.Length],
                        AppointmentType = apptTypes[i % apptTypes.Length],
                        Priority        = i % 4 == 0 ? "High" : "Normal",
                        Symptoms        = "General check-up",
                        Notes           = "Routine visit",
                        CreatedDate     = now.AddDays(-31 + i * 2),
                        CreatedBy       = "System"
                    });
                }
                await _context.SaveChangesAsync();
            }

            // ── OPD Visits ───────────────────────────────────────────────────
            if (!await _context.OPDVisits.AnyAsync())
            {
                for (var i = 0; i < Math.Min(10, patients.Count); i++)
                {
                    var doctor = doctors[i % doctors.Count];
                    _context.OPDVisits.Add(new OPDVisit
                    {
                        PatientId       = patients[i].Id,
                        DoctorId        = doctor.Id,
                        VisitDate       = now.AddDays(-20 + i),
                        Symptoms        = i % 3 == 0 ? "Fever and headache" : i % 3 == 1 ? "Chest pain" : "Back pain",
                        Diagnosis       = i % 3 == 0 ? "Viral fever" : i % 3 == 1 ? "Angina pectoris" : "Lumbar strain",
                        Treatment       = "Medication prescribed",
                        Prescription    = "Tab Paracetamol 500mg TID × 5 days",
                        Notes           = "Follow up in 1 week if not improving",
                        ConsultationFee = 500m,
                        PaymentStatus   = i % 4 == 3 ? "Pending" : "Paid",
                        CreatedDate     = now.AddDays(-20 + i),
                        CreatedBy       = "System"
                    });
                }
                await _context.SaveChangesAsync();
            }

            // ── IPD Admissions ───────────────────────────────────────────────
            var availableBeds = await _context.Beds
                .Where(b => b.Status == "Available" && b.IsActive)
                .OrderBy(b => b.Id)
                .Take(5)
                .ToListAsync();

            if (!await _context.IPDAdmissions.AnyAsync() && availableBeds.Count > 0)
            {
                for (var i = 0; i < Math.Min(5, patients.Count); i++)
                {
                    var bed    = i < availableBeds.Count ? availableBeds[i] : null;
                    var doctor = doctors[i % doctors.Count];
                    var admitted = now.AddDays(-10 + i);
                    var discharged = i % 3 == 0 ? (DateTime?)null : admitted.AddDays(3);

                    _context.IPDAdmissions.Add(new IPDAdmission
                    {
                        PatientId     = patients[i + 5].Id,
                        DoctorId      = doctor.Id,
                        BedId         = bed?.Id,
                        AdmissionDate = admitted,
                        DischargeDate = discharged,
                        AdmissionType = i % 2 == 0 ? "Emergency" : "Planned",
                        Diagnosis     = i % 2 == 0 ? "Acute myocardial infarction" : "Elective surgery",
                        Treatment     = "IV medications and monitoring",
                        Notes         = "Patient stable",
                        Status        = discharged.HasValue ? "Discharged" : "Admitted",
                        DailyCharges  = bed?.DailyCharges ?? 800m,
                        CreatedDate   = admitted,
                        CreatedBy     = "System"
                    });

                    if (bed != null)
                    {
                        bed.Status    = discharged.HasValue ? "Available" : "Occupied";
                        bed.PatientId = discharged.HasValue ? null : patients[i + 5].Id;
                    }
                }
                await _context.SaveChangesAsync();
            }

            // ── Bills, BillItems & Payments ──────────────────────────────────
            if (!await _context.Bills.AnyAsync())
            {
                var billTypes = new[] { "OPD", "IPD", "Pharmacy", "Lab" };
                for (var i = 0; i < Math.Min(12, patients.Count); i++)
                {
                    var total  = 500m + i * 200m;
                    var paid   = i % 3 == 2 ? 0m : total;
                    var status = paid == 0m ? "Unpaid" : paid < total ? "Partially Paid" : "Paid";

                    var bill = new Bill
                    {
                        BillNumber    = $"BILL{(i + 1):D5}",
                        PatientId     = patients[i].Id,
                        BillDate      = now.AddDays(-15 + i),
                        DueDate       = now.AddDays(-15 + i + 30),
                        TotalAmount   = total,
                        PaidAmount    = paid,
                        PendingAmount = total - paid,
                        Status        = status,
                        BillType      = billTypes[i % billTypes.Length],
                        Notes         = string.Empty,
                        CreatedDate   = now.AddDays(-15 + i),
                        CreatedBy     = "System"
                    };
                    _context.Bills.Add(bill);
                    await _context.SaveChangesAsync();

                    _context.BillItems.Add(new BillItem
                    {
                        BillId      = bill.Id,
                        ItemName    = "Consultation Fee",
                        ItemType    = "Service",
                        Quantity    = 1,
                        UnitPrice   = total * 0.6m,
                        TotalPrice  = total * 0.6m,
                        Description = "Doctor consultation",
                        CreatedDate = bill.BillDate
                    });
                    _context.BillItems.Add(new BillItem
                    {
                        BillId      = bill.Id,
                        ItemName    = "Medicines",
                        ItemType    = "Medicine",
                        Quantity    = 1,
                        UnitPrice   = total * 0.4m,
                        TotalPrice  = total * 0.4m,
                        Description = "Prescribed drugs",
                        CreatedDate = bill.BillDate
                    });

                    if (paid > 0m)
                    {
                        _context.Payments.Add(new Payment
                        {
                            BillId        = bill.Id,
                            PaymentMethod = i % 2 == 0 ? "Cash" : "Card",
                            Amount        = paid,
                            TransactionId = $"TXN{(i + 1):D6}",
                            PaymentGateway = string.Empty,
                            Status        = "Completed",
                            Notes         = string.Empty,
                            PaymentDate   = bill.BillDate,
                            ProcessedBy   = "Receptionist"
                        });
                    }
                    await _context.SaveChangesAsync();
                }
            }

            // ── Transactions ─────────────────────────────────────────────────
            if (!await _context.Transactions.AnyAsync())
            {
                for (var i = 1; i <= 10; i++)
                {
                    _context.Transactions.Add(new Transaction
                    {
                        TransactionId   = $"TRX{i:D6}",
                        TransactionType = i % 3 == 0 ? "Refund" : "Payment",
                        Amount          = 500m * i,
                        Description     = i % 3 == 0 ? "Partial refund" : "Bill payment received",
                        ReferenceNumber = $"BILL{i:D5}",
                        TransactionDate = now.AddDays(-i),
                        ProcessedBy     = "Admin",
                        Status          = "Completed"
                    });
                }
                await _context.SaveChangesAsync();
            }

            // ── Medicines ────────────────────────────────────────────────────
            if (!await _context.Medicines.AnyAsync())
            {
                _context.Medicines.AddRange(
                    new Medicine { Name = "Paracetamol 500mg",   GenericName = "Acetaminophen",   Category = "Analgesic",      DosageForm = "Tablet",    Strength = "500mg",  Manufacturer = "Sun Pharma",   UnitPrice = 2.50m,   StockQuantity = 500, MinStockLevel = 50, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT001", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Amoxicillin 250mg",   GenericName = "Amoxicillin",     Category = "Antibiotic",     DosageForm = "Capsule",   Strength = "250mg",  Manufacturer = "Cipla",        UnitPrice = 5.00m,   StockQuantity = 300, MinStockLevel = 30, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT002", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Metformin 500mg",     GenericName = "Metformin HCl",   Category = "Antidiabetic",   DosageForm = "Tablet",    Strength = "500mg",  Manufacturer = "Dr. Reddy",    UnitPrice = 3.50m,   StockQuantity = 400, MinStockLevel = 40, ExpiryDate = now.AddYears(3),  BatchNumber = "BAT003", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Atorvastatin 10mg",   GenericName = "Atorvastatin",    Category = "Statin",         DosageForm = "Tablet",    Strength = "10mg",   Manufacturer = "Lupin",        UnitPrice = 8.00m,   StockQuantity = 200, MinStockLevel = 20, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT004", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Omeprazole 20mg",     GenericName = "Omeprazole",      Category = "PPI",            DosageForm = "Capsule",   Strength = "20mg",   Manufacturer = "Torrent",      UnitPrice = 4.00m,   StockQuantity = 350, MinStockLevel = 35, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT005", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Salbutamol 100mcg",   GenericName = "Salbutamol",      Category = "Bronchodilator", DosageForm = "Inhaler",   Strength = "100mcg", Manufacturer = "GSK",          UnitPrice = 120.00m, StockQuantity = 100, MinStockLevel = 10, ExpiryDate = now.AddYears(1),  BatchNumber = "BAT006", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Ibuprofen 400mg",     GenericName = "Ibuprofen",       Category = "NSAID",          DosageForm = "Tablet",    Strength = "400mg",  Manufacturer = "Abbott",       UnitPrice = 3.00m,   StockQuantity = 450, MinStockLevel = 50, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT007", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Ceftriaxone 1g",      GenericName = "Ceftriaxone",     Category = "Antibiotic",     DosageForm = "Injection", Strength = "1g",     Manufacturer = "Pfizer",       UnitPrice = 80.00m,  StockQuantity = 150, MinStockLevel = 15, ExpiryDate = now.AddMonths(18), BatchNumber = "BAT008", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Ondansetron 4mg",     GenericName = "Ondansetron",     Category = "Antiemetic",     DosageForm = "Tablet",    Strength = "4mg",    Manufacturer = "Zydus",        UnitPrice = 6.50m,   StockQuantity = 250, MinStockLevel = 25, ExpiryDate = now.AddYears(2),  BatchNumber = "BAT009", IsActive = true, CreatedDate = now },
                    new Medicine { Name = "Amlodipine 5mg",      GenericName = "Amlodipine",      Category = "Antihypertensive", DosageForm = "Tablet",  Strength = "5mg",    Manufacturer = "Cipla",        UnitPrice = 4.50m,   StockQuantity = 380, MinStockLevel = 40, ExpiryDate = now.AddYears(3),  BatchNumber = "BAT010", IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            // ── Lab Tests ────────────────────────────────────────────────────
            if (!await _context.LabTests.AnyAsync())
            {
                _context.LabTests.AddRange(
                    new LabTest { TestName = "Complete Blood Count",       TestCode = "CBC",    Category = "Hematology",    Description = "Full blood panel",           Price = 350m,  NormalRange = "RBC: 4.5-5.5 M/uL",   Unit = "M/uL",    PreparationTimeHours = 2, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Blood Glucose Fasting",      TestCode = "FBS",    Category = "Biochemistry",  Description = "Fasting blood sugar",        Price = 150m,  NormalRange = "70-110 mg/dL",         Unit = "mg/dL",   PreparationTimeHours = 1, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Lipid Profile",              TestCode = "LIPID",  Category = "Biochemistry",  Description = "Cholesterol & triglycerides", Price = 500m, NormalRange = "Total < 200 mg/dL",    Unit = "mg/dL",   PreparationTimeHours = 4, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Liver Function Test",        TestCode = "LFT",    Category = "Biochemistry",  Description = "Liver enzyme panel",         Price = 600m,  NormalRange = "ALT: 7-56 U/L",        Unit = "U/L",     PreparationTimeHours = 4, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Kidney Function Test",       TestCode = "KFT",    Category = "Biochemistry",  Description = "Renal panel",                Price = 600m,  NormalRange = "Creatinine: 0.7-1.3",  Unit = "mg/dL",   PreparationTimeHours = 4, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Thyroid Stimulating Hormone",TestCode = "TSH",    Category = "Endocrinology", Description = "Thyroid function",           Price = 400m,  NormalRange = "0.4-4.0 mIU/L",       Unit = "mIU/L",   PreparationTimeHours = 6, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "Urine Routine",              TestCode = "URINE",  Category = "Urology",       Description = "Routine urinalysis",         Price = 120m,  NormalRange = "pH 4.5-8.0",           Unit = "pH",      PreparationTimeHours = 1, IsActive = true, CreatedDate = now },
                    new LabTest { TestName = "HbA1c",                      TestCode = "HBA1C",  Category = "Endocrinology", Description = "3-month glucose average",    Price = 450m,  NormalRange = "< 5.7%",               Unit = "%",       PreparationTimeHours = 4, IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            // ── Lab Results ──────────────────────────────────────────────────
            if (!await _context.LabResults.AnyAsync())
            {
                var labTests = await _context.LabTests.ToListAsync();
                var resultPatients = patients.Take(6).ToList();

                foreach (var patient in resultPatients)
                {
                    var test = labTests[resultPatients.IndexOf(patient) % labTests.Count];
                    _context.LabResults.Add(new LabResult
                    {
                        PatientId       = patient.Id,
                        LabTestId       = test.Id,
                        OrderNumber     = $"LAB{patient.Id:D5}",
                        OrderDate       = now.AddDays(-5),
                        ResultDate      = now.AddDays(-4),
                        ResultValue     = "Within normal range",
                        NormalRange     = test.NormalRange,
                        Unit            = test.Unit,
                        Interpretation  = "Normal",
                        Status          = "Completed",
                        PerformedBy     = "Lab Technician",
                        VerifiedBy      = "Dr. Arjun Sharma",
                        Notes           = string.Empty,
                        CreatedDate     = now.AddDays(-5)
                    });
                }
                await _context.SaveChangesAsync();
            }

            // ── Radiology Tests ──────────────────────────────────────────────
            if (!await _context.RadiologyTests.AnyAsync())
            {
                _context.RadiologyTests.AddRange(
                    new RadiologyTest { TestName = "Chest X-Ray",         TestCode = "CXR",   Category = "X-Ray",     Description = "Posteroanterior chest view",  Price = 300m,  PreparationTimeHours = 0, SpecialInstructions = string.Empty,         RequiresContrast = false, IsActive = true, CreatedDate = now },
                    new RadiologyTest { TestName = "Abdominal Ultrasound", TestCode = "USG-A", Category = "Ultrasound", Description = "Upper abdomen sonography",   Price = 600m,  PreparationTimeHours = 6, SpecialInstructions = "Fasting required",   RequiresContrast = false, IsActive = true, CreatedDate = now },
                    new RadiologyTest { TestName = "CT Scan Brain",        TestCode = "CT-B",  Category = "CT Scan",   Description = "Non-contrast CT head",        Price = 3500m, PreparationTimeHours = 0, SpecialInstructions = string.Empty,         RequiresContrast = false, IsActive = true, CreatedDate = now },
                    new RadiologyTest { TestName = "MRI Spine",            TestCode = "MRI-S", Category = "MRI",       Description = "Lumbar spine MRI",            Price = 6000m, PreparationTimeHours = 0, SpecialInstructions = "Remove metal objects", RequiresContrast = false, IsActive = true, CreatedDate = now },
                    new RadiologyTest { TestName = "Echocardiography",     TestCode = "ECHO",  Category = "Ultrasound", Description = "Cardiac ultrasound",         Price = 1500m, PreparationTimeHours = 0, SpecialInstructions = string.Empty,         RequiresContrast = false, IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            // ── Blood Inventory ──────────────────────────────────────────────
            if (!await _context.BloodInventories.AnyAsync())
            {
                foreach (var bg in new[] { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" })
                {
                    _context.BloodInventories.Add(new BloodInventory
                    {
                        BloodGroup       = bg,
                        UnitsAvailable   = 10,
                        UnitsReserved    = 2,
                        MinimumLevel     = 5,
                        LastUpdatedDate  = now,
                        CreatedDate      = now
                    });
                }
                await _context.SaveChangesAsync();
            }

            // ── Leave Types ──────────────────────────────────────────────────
            if (!await _context.LeaveTypes.AnyAsync())
            {
                _context.LeaveTypes.AddRange(
                    new LeaveType { Name = "Annual Leave",     Description = "Earned paid leave",                   DefaultDaysPerYear = 21, IsActive = true, CreatedDate = now },
                    new LeaveType { Name = "Sick Leave",       Description = "Leave for illness",                   DefaultDaysPerYear = 10, IsActive = true, CreatedDate = now },
                    new LeaveType { Name = "Casual Leave",     Description = "Short-notice personal leave",         DefaultDaysPerYear = 7,  IsActive = true, CreatedDate = now },
                    new LeaveType { Name = "Maternity Leave",  Description = "Maternity/paternity leave",           DefaultDaysPerYear = 84, IsActive = true, CreatedDate = now },
                    new LeaveType { Name = "Emergency Leave",  Description = "Unplanned emergency absence",         DefaultDaysPerYear = 3,  IsActive = true, CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            // ── Ambulance Vehicles ───────────────────────────────────────────
            if (!await _context.AmbulanceVehicles.AnyAsync())
            {
                _context.AmbulanceVehicles.AddRange(
                    new AmbulanceVehicle { VehicleNumber = "MH-01-AB-1001", DriverName = "Ramesh Yadav",  DriverContact = "9800001001", Model = "Tata Winger", Status = "Available", Notes = "Basic life support unit", CreatedDate = now },
                    new AmbulanceVehicle { VehicleNumber = "MH-01-AB-1002", DriverName = "Suresh Kadam",  DriverContact = "9800001002", Model = "Force Traveller", Status = "Available", Notes = "Advanced life support unit", CreatedDate = now }
                );
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("SeedDummyDataAsync completed successfully.");
        }
    }
}
