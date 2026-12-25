using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Purpose: Contains application code for StaffController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class StaffController : Controller
    {
        private readonly IStaffService _staffService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;
        private readonly MedyxHMS.Services.Interfaces.IAuthorizationService _authorizationService;

        public StaffController(
            IStaffService staffService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IAuditService auditService,
            MedyxHMS.Services.Interfaces.IAuthorizationService authorizationService)
        {
            _staffService = staffService;
            _userManager = userManager;
            _context = context;
            _auditService = auditService;
            _authorizationService = authorizationService;
        }

        // GET: Staff
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Index(string searchTerm, string departmentFilter, string roleFilter, bool? isActiveFilter, int page = 1, int pageSize = 25)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Check permissions
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var viewModel = new StaffIndexViewModel
            {
                SearchTerm = searchTerm,
                DepartmentFilter = departmentFilter,
                RoleFilter = roleFilter,
                IsActiveFilter = isActiveFilter,
                CurrentPage = page,
                PageSize = pageSize
            };

            // Get all staff
            var allStaff = await _staffService.GetAllStaffAsync();

            // Apply filters
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                allStaff = allStaff.Where(s =>
                    s.FirstName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    s.LastName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    s.EmployeeId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    ((s.User?.Email ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(departmentFilter))
            {
                allStaff = allStaff.Where(s => s.Department == departmentFilter);
            }

            if (!string.IsNullOrWhiteSpace(roleFilter))
            {
                allStaff = allStaff.Where(s => s.StaffRoles.Any(sr => sr.Role.Name == roleFilter));
            }

            if (isActiveFilter.HasValue)
            {
                allStaff = allStaff.Where(s => s.IsActive == isActiveFilter.Value);
            }

            // Convert to DTOs
            viewModel.Staff = allStaff.Select(s => new StaffDto
            {
                Id = s.Id,
                EmployeeId = s.EmployeeId,
                FirstName = s.FirstName,
                LastName = s.LastName,
                Email = s.User?.Email ?? string.Empty,
                Phone = s.Phone,
                Department = s.Department,
                Designation = s.Designation,
                DateOfJoining = s.DateOfJoining,
                Salary = s.Salary,
                Address = s.Address,
                IsActive = s.IsActive,
                CreatedDate = s.CreatedDate,
                LastLoginDate = s.User?.LastLoginDate,
                Roles = s.StaffRoles.Select(sr => sr.Role.Name).ToList(),
                Permissions = new List<string>() // Will be populated if needed
            }).ToList();

            // Populate dropdown options
            viewModel.DepartmentOptions = (await _staffService.GetAllStaffAsync())
                .Select(s => s.Department)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            viewModel.RoleOptions = await _context.Roles
                .Select(r => r.Name)
                .OrderBy(r => r)
                .ToListAsync();

            // Statistics
            var stats = await _staffService.GetStaffStatisticsAsync();
            viewModel.TotalStaff = stats["TotalStaff"];
            viewModel.ActiveStaff = stats["ActiveStaff"];
            viewModel.StaffThisMonth = stats["NewStaffThisMonth"];

            // Pagination
            viewModel.TotalRecords = viewModel.Staff.Count;
            viewModel.TotalPages = (int)Math.Ceiling(viewModel.TotalRecords / (double)pageSize);

            // Apply pagination
            viewModel.Staff = viewModel.Staff
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return View(viewModel);
        }

        // GET: Staff/Details/5
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Details(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var staff = await _staffService.GetStaffByIdAsync(id);
            if (staff == null)
            {
                return NotFound();
            }

            var viewModel = new StaffDetailsViewModel
            {
                Staff = new StaffDto
                {
                    Id = staff.Id,
                    EmployeeId = staff.EmployeeId,
                    FirstName = staff.FirstName,
                    LastName = staff.LastName,
                    Email = staff.User?.Email ?? string.Empty,
                    Phone = staff.Phone,
                    Department = staff.Department,
                    Designation = staff.Designation,
                    DateOfJoining = staff.DateOfJoining,
                    Salary = staff.Salary,
                    Address = staff.Address,
                    IsActive = staff.IsActive,
                    CreatedDate = staff.CreatedDate,
                    LastLoginDate = staff.User?.LastLoginDate,
                    Roles = staff.StaffRoles.Select(sr => sr.Role.Name).ToList(),
                    Permissions = (await _staffService.GetStaffPermissionsAsync(id)).ToList()
                },
                Roles = staff.StaffRoles.Select(sr => new StaffRoleDto
                {
                    RoleId = sr.RoleId,
                    RoleName = sr.Role.Name,
                    RoleDescription = sr.Role.Description,
                    AssignedDate = sr.AssignedDate,
                    AssignedBy = sr.AssignedBy,
                    IsAssigned = true
                }).ToList(),
                RecentActivity = await _context.AuditLogs
                    .Where(a => a.UserId == id)
                    .OrderByDescending(a => a.Timestamp)
                    .Take(10)
                    .ToListAsync()
            };

            (viewModel.TotalPatients, viewModel.TotalAppointments, viewModel.TotalBills) = await WorkCountsAsync(staff);

            return View(viewModel);
        }

        // GET: Staff/Create
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Create()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var viewModel = new StaffCreateViewModel();

            // Load available roles
            var roles = await _context.Roles.ToListAsync();
            viewModel.AvailableRoles = roles.Select(r => new RoleSelectionViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                IsSelected = false
            }).ToList();

            return View(viewModel);
        }

        // POST: Staff/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Create(StaffCreateViewModel viewModel)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            if (!await ElevatedRolesChangeAllowedAsync(viewModel.Staff.SelectedRoleIds, null))
            {
                ModelState.AddModelError("Staff.SelectedRoleIds", "Only a SuperAdmin can assign the Admin or SuperAdmin role.");
            }

            // The roles are needed again on every way back to the form, also when a name or e-mail address is taken
            var roles = await _context.Roles.ToListAsync();
            viewModel.AvailableRoles = roles.Select(r => new RoleSelectionViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                IsSelected = viewModel.Staff.SelectedRoleIds?.Contains(r.Id) == true
            }).ToList();

            if (ModelState.IsValid)
            {
                try
                {
                    // Check if employee ID or email already exists
                    var existingStaff = await _staffService.GetStaffByEmployeeIdAsync(viewModel.Staff.EmployeeId);
                    if (existingStaff != null)
                    {
                        ModelState.AddModelError("Staff.EmployeeId", "Employee ID already exists");
                        return View(viewModel);
                    }

                    var existingUser = await _userManager.FindByEmailAsync(viewModel.Staff.Email);
                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Staff.Email", "Email already exists");
                        return View(viewModel);
                    }

                    var normalizedUserName = _userManager.NormalizeName(viewModel.Staff.UserName);
                    if (!string.IsNullOrWhiteSpace(normalizedUserName) &&
                        await _userManager.Users.AnyAsync(u => u.NormalizedUserName == normalizedUserName))
                    {
                        ModelState.AddModelError("Staff.UserName", "User name already exists");
                        return View(viewModel);
                    }

                    // Create staff object
                    var staff = new Staff
                    {
                        EmployeeId = viewModel.Staff.EmployeeId,
                        FirstName = viewModel.Staff.FirstName,
                        LastName = viewModel.Staff.LastName,
                        Department = viewModel.Staff.Department,
                        Designation = viewModel.Staff.Designation,
                        DateOfJoining = viewModel.Staff.DateOfJoining ?? DateTime.Now,
                        Salary = viewModel.Staff.Salary,
                        Phone = viewModel.Staff.Phone,
                        Address = viewModel.Staff.Address,
                        IsActive = true,
                        User = new ApplicationUser
                        {
                            UserName = viewModel.Staff.UserName,
                            Email = viewModel.Staff.Email,
                            PhoneNumber = viewModel.Staff.Phone
                        }
                    };

                    // Create the staff
                    var createdStaff = await _staffService.CreateStaffAsync(staff, viewModel.Staff.Password, viewModel.Staff.SelectedRoleIds);

                    TempData["SuccessMessage"] = "Staff member created successfully";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating staff: {ex.ForUser()}");
                }
            }

            return View(viewModel);
        }

        // GET: Staff/Edit/5
        [PermissionAuthorize("ManageUsers")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Staff))]
        public async Task<IActionResult> Edit(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var staff = await _staffService.GetStaffByIdAsync(id);
            if (staff == null)
            {
                return NotFound();
            }

            var viewModel = new StaffEditViewModel
            {
                Staff = new StaffUpdateDto
                {
                    Id = staff.Id,
                    EmployeeId = staff.EmployeeId,
                    FirstName = staff.FirstName,
                    LastName = staff.LastName,
                    // Login account e-mail, or the e-mail stored on the staff record when there is no account.
                    Email = staff.Email ?? string.Empty,
                    Phone = staff.Phone,
                    Department = staff.Department,
                    Designation = staff.Designation,
                    DateOfJoining = staff.DateOfJoining,
                    Salary = staff.Salary,
                    Address = staff.Address,
                    IsActive = staff.IsActive,
                    SelectedRoleIds = staff.StaffRoles.Select(sr => sr.RoleId).ToList()
                }
            };
            ViewData["HasLoginAccount"] = staff.User != null;

            // Load available roles
            var roles = await _context.Roles.ToListAsync();
            viewModel.AvailableRoles = roles.Select(r => new RoleSelectionViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                IsSelected = staff.StaffRoles.Any(sr => sr.RoleId == r.Id),
                IsAssigned = staff.StaffRoles.Any(sr => sr.RoleId == r.Id)
            }).ToList();

            // Load current roles
            viewModel.CurrentRoles = staff.StaffRoles.Select(sr => new StaffRoleDto
            {
                RoleId = sr.RoleId,
                RoleName = sr.Role.Name,
                RoleDescription = sr.Role.Description,
                AssignedDate = sr.AssignedDate,
                AssignedBy = sr.AssignedBy,
                IsAssigned = true
            }).ToList();

            return View(viewModel);
        }

        // POST: Staff/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Staff))]
        public async Task<IActionResult> Edit(string id, StaffEditViewModel viewModel)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            if (id != viewModel.Staff.Id)
            {
                return NotFound();
            }
            if (id != userId && !await MayManageAccountAsync(id))
            {
                return Forbid();
            }

            // Staff without a login account have nowhere to store an e-mail, so it is optional for them.
            var hasLoginAccount = await _context.Staff.Where(s => s.Id == id).Select(s => s.User != null).FirstOrDefaultAsync();
            ViewData["HasLoginAccount"] = hasLoginAccount;
            if (!hasLoginAccount)
            {
                ModelState.Remove("Staff.Email");
            }

            if (!await ElevatedRolesChangeAllowedAsync(viewModel.Staff.SelectedRoleIds, id))
            {
                ModelState.AddModelError("Staff.SelectedRoleIds", "Only a SuperAdmin can grant or remove the Admin or SuperAdmin role.");
            }

            // The roles are needed again on every way back to the form, also when a name or e-mail address is taken
            var roles = await _context.Roles.ToListAsync();
            viewModel.AvailableRoles = roles.Select(r => new RoleSelectionViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                IsSelected = viewModel.Staff.SelectedRoleIds?.Contains(r.Id) == true,
                IsAssigned = viewModel.Staff.SelectedRoleIds?.Contains(r.Id) == true
            }).ToList();

            if (ModelState.IsValid)
            {
                try
                {
                    // Check if employee ID is unique (excluding current user)
                    var existingStaff = await _staffService.GetStaffByEmployeeIdAsync(viewModel.Staff.EmployeeId);
                    if (existingStaff != null && existingStaff.Id != id)
                    {
                        ModelState.AddModelError("Staff.EmployeeId", "Employee ID already exists");
                        return View(viewModel);
                    }

                    // Check if email is unique (excluding current user)
                    if (hasLoginAccount && !string.IsNullOrWhiteSpace(viewModel.Staff.Email))
                    {
                        var existingUser = await _userManager.FindByEmailAsync(viewModel.Staff.Email);
                        if (existingUser != null && existingUser.Id != id)
                        {
                            ModelState.AddModelError("Staff.Email", "Email already exists");
                            return View(viewModel);
                        }
                    }

                    // Update staff object
                    // Staff.Email reads/writes through the User navigation (get => User?.Email),
                    // so a throwaway object needs its own User set or the getter always returns
                    // null and the service below silently has nothing to copy to the real user.
                    var staff = new Staff
                    {
                        Id = viewModel.Staff.Id,
                        EmployeeId = viewModel.Staff.EmployeeId,
                        FirstName = viewModel.Staff.FirstName,
                        LastName = viewModel.Staff.LastName,
                        Department = viewModel.Staff.Department,
                        Designation = viewModel.Staff.Designation,
                        DateOfJoining = viewModel.Staff.DateOfJoining,
                        Salary = viewModel.Staff.Salary,
                        Phone = viewModel.Staff.Phone,
                        Address = viewModel.Staff.Address,
                        IsActive = viewModel.Staff.IsActive,
                        User = new ApplicationUser { Email = viewModel.Staff.Email }
                    };

                    // Update the staff
                    await _staffService.UpdateStaffAsync(staff, viewModel.Staff.SelectedRoleIds);

                    TempData["SuccessMessage"] = "Staff member updated successfully";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating staff: {ex.ForUser()}");
                }
            }

            return View(viewModel);
        }

        // GET: Staff/Delete/5
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Delete(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var staff = await _staffService.GetStaffByIdAsync(id);
            if (staff == null)
            {
                return NotFound();
            }

            var viewModel = new StaffDeleteViewModel
            {
                Staff = new StaffDto
                {
                    Id = staff.Id,
                    EmployeeId = staff.EmployeeId,
                    FirstName = staff.FirstName,
                    LastName = staff.LastName,
                    Email = staff.User?.Email,
                    Phone = staff.Phone,
                    Department = staff.Department,
                    Designation = staff.Designation,
                    DateOfJoining = staff.DateOfJoining,
                    Salary = staff.Salary,
                    Address = staff.Address,
                    IsActive = staff.IsActive,
                    CreatedDate = staff.CreatedDate,
                    LastLoginDate = staff.User?.LastLoginDate,
                    Roles = staff.StaffRoles.Select(sr => sr.Role.Name).ToList()
                }
            };

            (viewModel.PatientsManaged, viewModel.AppointmentsScheduled, viewModel.BillsCreated) = await WorkCountsAsync(staff);
            viewModel.UpcomingAppointments = await UpcomingAppointments(staff.EmployeeId).CountAsync();
            viewModel.RecentActivities = await _context.AuditLogs.CountAsync(a => a.UserId == id && a.Timestamp > DateTime.Now.AddDays(-30));

            // Get available staff for data transfer
            var allStaff = await _staffService.GetAllStaffAsync();
            viewModel.AvailableStaffForTransfer = allStaff
                .Where(s => s.Id != id && s.IsActive && s.StaffRoles.Any(r => r.Role.Name == "Doctor"))
                .Select(s => new StaffDto
                {
                    Id = s.Id,
                    EmployeeId = s.EmployeeId,
                    FirstName = s.FirstName,
                    LastName = s.LastName,
                    Email = s.User?.Email ?? string.Empty
                })
                .ToList();

            return View(viewModel);
        }

        // POST: Staff/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> DeleteConfirmed(string id, bool transferData, string transferToStaffId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            try
            {
                if (!await MayManageAccountAsync(id))
                {
                    return Forbid();
                }

                // Upcoming appointments go to the chosen doctor. Finished records keep the name of the person who made them.
                var leaving = await _staffService.GetStaffByIdAsync(id);
                if (leaving == null) return NotFound();
                var moved = 0;
                if (transferData)
                {
                    var target = string.IsNullOrEmpty(transferToStaffId) ? null : await _staffService.GetStaffByIdAsync(transferToStaffId);
                    var newDoctor = target == null ? null : await _context.Doctors.FirstOrDefaultAsync(d => d.EmployeeId == target.EmployeeId && d.IsActive);
                    if (newDoctor == null)
                    {
                        TempData["ErrorMessage"] = "Choose a doctor who takes over the upcoming appointments. Nothing was changed.";
                        return RedirectToAction(nameof(Delete), new { id });
                    }
                    var upcoming = await UpcomingAppointments(leaving.EmployeeId).ToListAsync();
                    var clash = await _context.Appointments.IgnoreQueryFilters().Where(a => a.DoctorId == newDoctor.Id && a.AppointmentDate >= DateTime.Today && a.Status != "Cancelled")
                        .Select(a => new { a.AppointmentDate, a.AppointmentTime }).ToListAsync();
                    if (upcoming.Any(a => clash.Any(c => c.AppointmentDate.Date == a.AppointmentDate.Date && c.AppointmentTime == a.AppointmentTime)))
                    {
                        TempData["ErrorMessage"] = "The chosen doctor already has appointments at some of these times. Choose another doctor or move those appointments first. Nothing was changed.";
                        return RedirectToAction(nameof(Delete), new { id });
                    }
                    foreach (var appointment in upcoming) appointment.DoctorId = newDoctor.Id;
                    moved = upcoming.Count;
                    await _context.SaveChangesAsync();
                    await _auditService.LogActivityAsync(userId, "APPOINTMENTS_TRANSFERRED", "Staff", id, null, $"{moved} appointments to {target!.EmployeeId}");
                }

                // Who did what must stay traceable: an account that has been used is switched off, not deleted.
                if (await _context.AuditLogs.AnyAsync(a => a.UserId == id && a.Action.StartsWith("LOGIN_SUCCESS")))
                {
                    await _staffService.DeactivateStaffAsync(id);
                    TempData["SuccessMessage"] = $"This person has used the system, so the records must keep their name. The account was switched off instead of deleted.{(moved > 0 ? $" {moved} appointment(s) moved." : "")}";
                    return RedirectToAction(nameof(Index));
                }

                var result = await _staffService.DeleteStaffAsync(id);

                if (result)
                {
                    TempData["SuccessMessage"] = "Staff member deleted successfully";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to delete staff member";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting staff: {ex.ForUser()}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Staff/Activate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Activate(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            if (!await MayManageAccountAsync(id)) return Forbid();
            try
            {
                var result = await _staffService.ActivateStaffAsync(id);

                if (result)
                {
                    TempData["SuccessMessage"] = "Staff member activated successfully";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to activate staff member";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error activating staff: {ex.ForUser()}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Staff/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Deactivate(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            if (!await MayManageAccountAsync(id))
            {
                TempData["ErrorMessage"] = "You cannot switch off your own account or an account above yours.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                var result = await _staffService.DeactivateStaffAsync(id);

                if (result)
                {
                    TempData["SuccessMessage"] = "Staff member deactivated successfully";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to deactivate staff member";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deactivating staff: {ex.ForUser()}";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Staff/ChangePassword/5
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> ChangePassword(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var staff = await _staffService.GetStaffByIdAsync(id);
            if (staff == null)
            {
                return NotFound();
            }

            if (!await CanManagePasswordForTargetAsync(staff.Id))
            {
                return Forbid();
            }

            var viewModel = new StaffPasswordChangeViewModel
            {
                PasswordChange = new StaffPasswordChangeDto { StaffId = id },
                StaffName = $"{staff.FirstName} {staff.LastName}",
                StaffEmail = staff.User?.Email
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> ChangePassword(StaffPasswordChangeViewModel viewModel)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            if (!await CanManagePasswordForTargetAsync(viewModel.PasswordChange.StaffId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _staffService.ResetStaffPasswordAsync(viewModel.PasswordChange.StaffId, viewModel.PasswordChange.NewPassword);

                    if (result)
                    {
                        TempData["SuccessMessage"] = "Password changed. The staff member chooses their own password at the next sign-in.";
                        return RedirectToAction(nameof(Details), new { id = viewModel.PasswordChange.StaffId });
                    }
                    else
                    {
                        ModelState.AddModelError("", "The password was not accepted. Choose another one that is not in common use.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error changing password: {ex.ForUser()}");
                }
            }

            // Reload staff info if validation failed
            var staff = await _staffService.GetStaffByIdAsync(viewModel.PasswordChange.StaffId);
            if (staff != null)
            {
                viewModel.StaffName = $"{staff.FirstName} {staff.LastName}";
                viewModel.StaffEmail = staff.User?.Email;
            }

            return View(viewModel);
        }

        /// <summary>
        /// Same rule as self-registration: only a SuperAdmin may grant or remove the Admin and
        /// SuperAdmin roles. Other users may change any other role, but the target's Admin /
        /// SuperAdmin roles must stay exactly as they are (none for a new staff member).
        /// </summary>
        private async Task<bool> ElevatedRolesChangeAllowedAsync(IEnumerable<int>? requestedRoleIds, string? targetStaffId)
        {
            if (User.IsInRole("SuperAdmin"))
                return true;

            var elevatedRoleIds = await _context.Roles
                .Where(r => r.Name == "Admin" || r.Name == "SuperAdmin")
                .Select(r => r.Id)
                .ToListAsync();

            var requested = (requestedRoleIds ?? Enumerable.Empty<int>()).Where(elevatedRoleIds.Contains).ToHashSet();
            var current = targetStaffId == null
                ? new HashSet<int>()
                : (await _context.StaffRoles
                    .Where(sr => sr.StaffId == targetStaffId && elevatedRoleIds.Contains(sr.RoleId))
                    .Select(sr => sr.RoleId)
                    .ToListAsync()).ToHashSet();

            return requested.SetEquals(current);
        }

        /// <summary>Nobody switches off or deletes their own account, and only a SuperAdmin touches the account of a SuperAdmin.</summary>
        private async Task<bool> MayManageAccountAsync(string targetId)
        {
            if (targetId == _userManager.GetUserId(User)) return false;
            var target = await _userManager.FindByIdAsync(targetId);
            return target == null || User.IsInRole("SuperAdmin") || !await _userManager.IsInRoleAsync(target, "SuperAdmin");
        }

        private IQueryable<Appointment> UpcomingAppointments(string employeeId) => _context.Appointments.IgnoreQueryFilters()
            .Where(a => a.Doctor.EmployeeId == employeeId && a.AppointmentDate >= DateTime.Today && a.Status != "Cancelled" && a.Status != "Completed");

        /// <summary>Patients and appointments of a doctor, and bills made by this person.</summary>
        private async Task<(int Patients, int Appointments, int Bills)> WorkCountsAsync(Staff staff)
        {
            var appointments = _context.Appointments.IgnoreQueryFilters().Where(a => a.Doctor.EmployeeId == staff.EmployeeId);
            var visits = _context.OPDVisits.IgnoreQueryFilters().Where(v => v.Doctor.EmployeeId == staff.EmployeeId);
            var names = new[] { staff.Id, staff.User?.UserName, staff.User?.Email }.Where(n => !string.IsNullOrEmpty(n)).ToList();
            return (await appointments.Select(a => a.PatientId).Union(visits.Select(v => v.PatientId)).CountAsync(), await appointments.CountAsync(),
                await _context.Bills.IgnoreQueryFilters().CountAsync(b => names.Contains(b.CreatedBy)));
        }

        // GET: Staff/ExportReport – the staff list as an Excel file (no salaries).
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> ExportReport()
        {
            var staff = (await _staffService.GetAllStaffAsync()).OrderBy(s => s.Department).ThenBy(s => s.LastName).ToList();
            var rows = staff.Select(s => (IReadOnlyList<string>)new[]
            {
                s.EmployeeId, $"{s.FirstName} {s.LastName}".Trim(), s.Department, s.Designation, string.Join(", ", s.StaffRoles.Select(r => r.Role.Name)), s.User?.Email ?? "", s.Phone,
                s.DateOfJoining.ToString("yyyy-MM-dd"), s.IsActive ? "Active" : "Inactive", s.User?.LastLoginDate?.ToString("yyyy-MM-dd HH:mm") ?? ""
            }).ToList();
            var file = HttpContext.RequestServices.GetRequiredService<IExportService>().BuildExcel("Staff",
                new[] { "Employee ID", "Name", "Department", "Designation", "Roles", "E-mail", "Phone", "Joined", "Status", "Last sign-in" }, rows);
            await _auditService.LogActivityAsync(_userManager.GetUserId(User), "STAFF_EXPORTED", "Staff", "List", null, $"{rows.Count} people");
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Staff {DateTime.Today:yyyy-MM-dd}.xlsx");
        }

        // GET: Staff/Bulk – one change for several people.
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Bulk() => View((await _staffService.GetAllStaffAsync()).OrderBy(s => s.Department).ThenBy(s => s.LastName).ToList());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Bulk(List<string> ids, string change, string? department)
        {
            department = (department ?? string.Empty).Trim();
            if (ids == null || ids.Count == 0 || change is not ("activate" or "deactivate" or "department") || (change == "department" && department.Length is 0 or > 100))
            {
                TempData["ErrorMessage"] = "Select at least one person and what should change.";
                return RedirectToAction(nameof(Bulk));
            }
            int done = 0, refused = 0;
            foreach (var id in ids.Distinct())
            {
                if (!await MayManageAccountAsync(id)) { refused++; continue; }
                if (change == "activate") done += await _staffService.ActivateStaffAsync(id) ? 1 : 0;
                else if (change == "deactivate") done += await _staffService.DeactivateStaffAsync(id) ? 1 : 0;
                else
                {
                    var staff = await _context.Staff.FirstOrDefaultAsync(s => s.Id == id);
                    if (staff == null) continue;
                    await _auditService.LogActivityAsync(_userManager.GetUserId(User), "STAFF_DEPARTMENT_CHANGED", "Staff", id, staff.Department, department);
                    staff.Department = department;
                    await _context.SaveChangesAsync();
                    done++;
                }
            }
            TempData[refused > 0 ? "WarningMessage" : "SuccessMessage"] = $"{done} changed.{(refused > 0 ? $" {refused} left as they are: your own account, or an account above yours." : "")}";
            return RedirectToAction(nameof(Bulk));
        }

        private async Task<bool> CanManagePasswordForTargetAsync(string targetUserId)
        {
            var actor = await _userManager.GetUserAsync(User);
            if (actor == null)
                return false;

            var targetUser = await _userManager.FindByIdAsync(targetUserId);
            if (targetUser == null)
                return false;

            var actorRoles = await _userManager.GetRolesAsync(actor);
            var targetRoles = await _userManager.GetRolesAsync(targetUser);

            var actorIsSuperAdmin = actorRoles.Contains("SuperAdmin", StringComparer.OrdinalIgnoreCase);
            var actorIsAdmin = actorRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
            var targetIsSuperAdmin = targetRoles.Contains("SuperAdmin", StringComparer.OrdinalIgnoreCase);

            if (actorIsSuperAdmin)
                return true;

            if (actorIsAdmin && !targetIsSuperAdmin)
                return true;

            return false;
        }

        // GET: Staff/Dashboard
        [PermissionAuthorize("ManageUsers")]
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!await _authorizationService.HasPermissionAsync(userId, "ManageUsers"))
            {
                return Forbid();
            }

            var viewModel = new StaffDashboardViewModel();

            // Get statistics
            var stats = await _staffService.GetStaffStatisticsAsync();
            viewModel.TotalStaff = stats["TotalStaff"];
            viewModel.ActiveStaff = stats["ActiveStaff"];
            viewModel.NewStaffThisMonth = stats["NewStaffThisMonth"];

            // Get department breakdown
            var allStaff = await _staffService.GetAllStaffAsync();
            viewModel.StaffByDepartment = allStaff
                .Where(s => !string.IsNullOrWhiteSpace(s.Department))
                .GroupBy(s => s.Department)
                .ToDictionary(g => g.Key, g => g.Count());

            // Get role distribution
            var staffWithRoles = await _context.Staff
                .Include(s => s.StaffRoles)
                .ThenInclude(sr => sr.Role)
                .ToListAsync();

            viewModel.StaffByRole = staffWithRoles
                .SelectMany(s => s.StaffRoles)
                .GroupBy(sr => sr.Role.Name)
                .ToDictionary(g => g.Key, g => g.Count());

            // Get recent staff
            var recentStaff = await _staffService.GetRecentStaffAsync(5);
            viewModel.RecentStaff = recentStaff.Select(s => new StaffDto
            {
                Id = s.Id,
                EmployeeId = s.EmployeeId,
                FirstName = s.FirstName,
                LastName = s.LastName,
                Email = s.User?.Email ?? string.Empty,
                Department = s.Department,
                IsActive = s.IsActive,
                CreatedDate = s.CreatedDate
            }).ToList();

            // The five people with the most recorded actions in the last seven days
            var since = DateTime.Now.AddDays(-7);
            viewModel.TopActiveUsers = (await _context.AuditLogs
                .Where(a => a.Timestamp > since && a.UserId != null && _context.Staff.Any(s => s.Id == a.UserId))
                .GroupBy(a => a.UserId)
                .Select(g => new { g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count).Take(5)
                .Join(_context.Staff, g => g.Key, s => s.Id, (g, s) => new { s.Id, s.FirstName, s.LastName, s.Designation, g.Count })
                .ToListAsync()).OrderByDescending(x => x.Count)
                .Select(x => new ActiveStaffLine(x.Id, $"{x.FirstName} {x.LastName}".Trim(), x.Designation, x.Count)).ToList();

            return View(viewModel);
        }
    }
}
