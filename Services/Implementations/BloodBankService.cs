using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Contains application code for BloodBankService and its related runtime behavior.
namespace MedyxHMS.Services.Implementations
{
    public class BloodBankService : IBloodBankService
    {
        private readonly ApplicationDbContext _context;

        public BloodBankService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<BloodInventory>> GetBloodInventoryAsync()
        {
            return await _context.BloodInventories
                .OrderBy(x => x.BloodGroup)
                .ToListAsync();
        }

        public async Task<BloodInventory> UpsertInventoryAsync(string bloodGroup, int unitsAvailable, int minimumLevel, int? inventoryId = null)
        {
            if (string.IsNullOrWhiteSpace(bloodGroup))
                throw new ArgumentException("Blood group is required.", nameof(bloodGroup));
            if (unitsAvailable < 0 || minimumLevel < 0)
                throw new ArgumentException("Units and minimum level cannot be negative.");

            // Each hospital has its own stock: update the row shown on the page, or the group's row of the hospital
            // new records are saved to.
            var hospitalId = await _context.HospitalForNewRecordsAsync();
            var existing = inventoryId.HasValue
                ? await _context.BloodInventories.FirstOrDefaultAsync(x => x.Id == inventoryId.Value)
                : await _context.BloodInventories.FirstOrDefaultAsync(x => x.BloodGroup == bloodGroup && x.HospitalId == hospitalId);
            // The count cannot be lower than the bags that are in the list by number.
            var (atHospital, atGroup) = (existing?.HospitalId ?? hospitalId, existing?.BloodGroup ?? bloodGroup);
            var bags = await _context.BloodUnits.IgnoreQueryFilters().CountAsync(u => u.HospitalId == atHospital && u.BloodGroup == atGroup && (u.Status == BloodUnit.Available || u.Status == BloodUnit.Reserved));
            if (unitsAvailable < bags)
                throw new ArgumentException($"{bags} bag(s) of this group are in the list. Issue or discard bags instead of lowering the count below that.");
            if (existing == null)
            {
                existing = new BloodInventory
                {
                    HospitalId = hospitalId,
                    BloodGroup = bloodGroup,
                    UnitsAvailable = unitsAvailable,
                    MinimumLevel = minimumLevel,
                    LastUpdatedDate = DateTime.Now
                };
                _context.BloodInventories.Add(existing);
            }
            else
            {
                existing.UnitsAvailable = unitsAvailable;
                existing.MinimumLevel = minimumLevel;
                existing.LastUpdatedDate = DateTime.Now;
                _context.BloodInventories.Update(existing);
            }

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<IEnumerable<BloodIssue>> GetBloodIssuesAsync()
        {
            return await _context.BloodIssues
                .Include(x => x.Patient)
                .OrderByDescending(x => x.IssueDate)
                .ToListAsync();
        }
    }
}
