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
            // Linked records, one or a list of them: saved with their parent, they would change records nobody checked, also of
            // another hospital. Forms with lines post them through their own input types or parameters.
            return !IsRecord(type) && !IsRecord(ElementOf(type));
        }

        private static readonly Lazy<HashSet<Type>> Records = new(() => typeof(Data.ApplicationDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(Microsoft.EntityFrameworkCore.DbSet<>))
            .Select(p => p.PropertyType.GetGenericArguments()[0]).ToHashSet());

        private static Type ElementOf(Type type) => type.IsArray ? type.GetElementType()! : type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0] ?? type;

        private static bool IsRecord(Type type) => Records.Value.Contains(type);
    }
}
