using System.Collections;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

// Purpose: What a form can never fill in when an action takes a whole database record: linked records, the hospital, and
// everything the program itself writes down (who signed, when a sample was received). Services set these after their checks.
namespace MedyxHMS.Extensions
{
    public sealed class PostedRecordRules : IBindingMetadataProvider
    {
        private static readonly Dictionary<Type, string[]> WrittenByTheProgram = new()
        {
            [typeof(LabResult)] = new[] { "AccessionNumber", "SampleStatus", "CollectedAt", "CollectedBy", "ReceivedAt", "ReceivedBy", "RejectionReason", "ResultEnteredAt", "ResultEnteredBy", "SignedOffAt", "SignedOffBy", "SignedOffByUserId", "SignatureHash", "CreatedDate" },
            [typeof(RadiologyResult)] = new[] { "ImagePath", "CreatedDate" },
            [typeof(InternalMessage)] = new[] { "SenderId", "SentAt", "IsRead", "IsBroadcast", "IsDeletedByRecipient" },
            [typeof(DownloadFile)] = new[] { "FileName", "FilePath", "FileType", "FileSizeBytes", "UploadedByUserId", "UploadedAt" },
            [typeof(InventoryTransaction)] = new[] { "PerformedByUserId", "TransactionDate" },
            [typeof(ReportSchedule)] = new[] { "CreatedBy", "CreatedDate" },
            [typeof(TpaClaim)] = new[] { "Status", "ApprovedAmount", "SettledAmount", "SettlementDate", "CreatedDate" }
        };

        public void CreateBindingMetadata(BindingMetadataProviderContext context)
        {
            if (context.Key.MetadataKind != ModelMetadataKind.Property || context.Key.ContainerType is not { } record || context.Key.Name is not { } name) return;
            if (!IsBindable(record, name, context.Key.ModelType)) context.BindingMetadata.IsBindingAllowed = false;
        }

        public static bool IsBindable(Type record, string name, Type type)
        {
            if (!IsRecord(record)) return true;
            if (WrittenByTheProgram.TryGetValue(record, out var names) && names.Contains(name)) return false;
            if (name == nameof(IHospitalScoped.HospitalId) && typeof(IHospitalScoped).IsAssignableFrom(record)) return false;
            // One linked record. Lists stay: some forms post their lines, and the services take over only known values.
            return !IsRecord(type);
        }

        private static readonly Lazy<HashSet<Type>> Records = new(() => typeof(Data.ApplicationDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(Microsoft.EntityFrameworkCore.DbSet<>))
            .Select(p => p.PropertyType.GetGenericArguments()[0]).ToHashSet());

        private static bool IsRecord(Type type) => !typeof(IEnumerable).IsAssignableFrom(type) && Records.Value.Contains(type);
    }
}
