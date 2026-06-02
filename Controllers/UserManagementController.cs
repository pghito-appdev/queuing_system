using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.Models;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Queuing.DataAccessLayer.ViewModels;

namespace Queuing.Controllers
{
    [Authorize]
    public class UserManagementController : Controller
    {
        private readonly QueuingDbContext _context;

        public UserManagementController(QueuingDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            var level = User.FindFirstValue("UserLevel");
            return level == "1";
        }

        // GET: DepartmentWorkflow
        public IActionResult DepartmentWorkflow()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Terminal");
            return View();
        }

        // GET: UserManagement
        public IActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Terminal");
            return View();
        }

        // GET: UserManagement/GetAllUsersApi
        [HttpGet]
        [Route("[controller]/GetAllUsersApi")]
        public async Task<IActionResult> GetAllUsersApi()
        {
            if (!IsAdmin()) return Forbid();
            var users = await _context.Users
                .Include(u => u.Terminal)
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Firstname,
                    u.Middlename,
                    u.Lastname,
                    FullName = $"{u.Firstname} {u.Middlename} {u.Lastname}".Trim(),
                    u.TerminalId,
                    TerminalName = u.Terminal != null ? u.Terminal.Name : "Not Assigned",
                    DepartmentId = u.DepartmentId,
                    DepartmentName = u.Department != null ? u.Department.DepartmentName : "Not Assigned",
                    u.UserLevel
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: UserManagement/GetUserById/5
        [HttpGet]
        [Route("[controller]/GetUserById/{id}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            if (!IsAdmin()) return Forbid();
            var user = await _context.Users
                .Include(u => u.Terminal)
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Firstname,
                    u.Middlename,
                    u.Lastname,
                    u.TerminalId,
                    TerminalName = u.Terminal != null ? u.Terminal.Name : null,
                    u.DepartmentId,
                    Department = u.Department != null ? u.Department.DepartmentName : null,
                    u.UserLevel
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound(new { message = "User not found" });

            return Ok(user);
        }

        // POST: UserManagement/CreateUser
        [HttpPost]
        [Route("[controller]/CreateUser")]
        public async Task<IActionResult> CreateUser([FromBody] UserManagementViewModel model)
        {
            if (!IsAdmin()) return Forbid();
            // Manual validation for password on create
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest(new { message = "Password is required when creating a new user" });
            }

            if (model.Password.Length < 3)
            {
                return BadRequest(new { message = "Password must be at least 3 characters" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Invalid data", errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            }

            // Check if username already exists
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == model.Username);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Username already exists" });
            }

            var user = new User
            {
                Username = model.Username,
                Password = HashPassword(model.Password!),
                Firstname = model.Firstname,
                Middlename = model.Middlename,
                Lastname = model.Lastname,
                TerminalId = model.TerminalId > 0 ? model.TerminalId : null,
                DepartmentId = model.DepartmentId > 0 ? model.DepartmentId : null,
                UserLevel = model.UserLevel ?? 2
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User created successfully", userId = user.Id });
        }

        // PUT: UserManagement/UpdateUser/5
        [HttpPut]
        [Route("[controller]/UpdateUser/{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UserManagementViewModel model)
        {
            if (!IsAdmin()) return Forbid();
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Invalid data", errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            // Check if username is taken by another user
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == model.Username && u.Id != id);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Username already exists" });
            }

            user.Username = model.Username;
            user.Firstname = model.Firstname;
            user.Middlename = model.Middlename;
            user.Lastname = model.Lastname;
            user.TerminalId = model.TerminalId > 0 ? model.TerminalId : null;
            user.UserLevel = model.UserLevel ?? user.UserLevel;
            user.DepartmentId = model.DepartmentId > 0 ? model.DepartmentId : null;

            // Do NOT update password when editing - use ResetPassword instead
            // Password field should be ignored in edit mode

            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { message = "User updated successfully" });
        }

        // POST: UserManagement/ResetPassword
        [HttpPost]
        [Route("[controller]/ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordViewModel model)
        {
            if (!IsAdmin()) return Forbid();
            if (string.IsNullOrWhiteSpace(model.NewPassword))
            {
                return BadRequest(new { message = "New password is required" });
            }

            if (model.NewPassword.Length < 3)
            {
                return BadRequest(new { message = "Password must be at least 3 characters" });
            }

            var user = await _context.Users.FindAsync(model.UserId);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            user.Password = HashPassword(model.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Password reset successfully" });
        }

        // DELETE: UserManagement/DeleteUser/5
        [HttpDelete]
        [Route("[controller]/DeleteUser/{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (!IsAdmin()) return Forbid();
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            // Check if user has queues associated
            var hasQueues = await _context.Queues.AnyAsync(q => q.UserId == id);
            if (hasQueues)
            {
                return BadRequest(new { message = "Cannot delete user with associated queue records. Please reassign or delete the queues first." });
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully" });
        }

        // GET: UserManagement/GetTerminalsForDropdown
        [HttpGet]
        [Route("[controller]/GetTerminalsForDropdown")]
        public async Task<IActionResult> GetTerminalsForDropdown()
        {
            if (!IsAdmin()) return Forbid();
            var terminals = await _context.Terminals
                .Where(t => t.Status == "ACTIVE")
                .OrderBy(t => t.Name)
                .Select(t => new { t.Id, t.Name })
                .ToListAsync();

            return Ok(terminals);
        }

        [HttpGet]
        [Route("[controller]/GetDepartmentsForDropdown")]
        public async Task<IActionResult> GetDepartmentsForDropdown()
        {
            if (!IsAdmin()) return Forbid();
            var departments = await _context.Departments
                .Where(d => d.Status == "ACTIVE")
                .OrderBy(d => d.DepartmentName)
                .Select(d => new { d.Id, d.DepartmentName })
                .ToListAsync();
            return Ok(departments);
        }

        // Private helper method for password hashing
        private string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[16];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);

            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        [HttpGet]
        [Route("[controller]/GetDepartments")]
        public async Task<IActionResult> GetDepartments()
        {
            if (!IsAdmin()) return Forbid();

            var departments = await _context.Departments
                .OrderBy(d => d.DepartmentName)
                .Select(d => new
                {
                    d.Id,
                    DepartmentName = d.DepartmentName,
                    d.Status
                })
                .ToListAsync();

            return Ok(departments);
        }

        [HttpPost]
        [Route("[controller]/CreateDepartment")]
        public async Task<IActionResult> CreateDepartment([FromBody] Department model)
        {
            if (!IsAdmin()) return Forbid();

            if (string.IsNullOrWhiteSpace(model.DepartmentName))
                return BadRequest(new { message = "Department name is required" });

            _context.Departments.Add(new Department
            {
                DepartmentName = model.DepartmentName,
                Status = "ACTIVE",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(new { message = "Department created successfully" });
        }

        [HttpPut]
        [Route("[controller]/UpdateDepartment/{id}")]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] Department model)
        {
            if (!IsAdmin()) return Forbid();

            if (string.IsNullOrWhiteSpace(model.DepartmentName))
                return BadRequest(new { message = "Department name is required" });

            var department = await _context.Departments.FindAsync(id);
            if (department == null)
            {
                return NotFound(new { message = "Department not found" });
            }

            department.DepartmentName = model.DepartmentName;
            department.UpdatedAt = DateTime.UtcNow;

            _context.Entry(department).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Department updated successfully" });
        }

        [HttpPut]
        [Route("[controller]/ToggleDepartmentStatus/{id}")]
        public async Task<IActionResult> ToggleDepartmentStatus(int id)
        {
            if (!IsAdmin()) return Forbid();

            var department = await _context.Departments.FindAsync(id);
            if (department == null)
            {
                return NotFound(new { message = "Department not found" });
            }

            department.Status = department.Status == "ACTIVE" ? "INACTIVE" : "ACTIVE";
            department.UpdatedAt = DateTime.UtcNow;

            _context.Entry(department).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return Ok(new { message = $"Department status toggled to {department.Status}" });
        }

        [HttpGet]
        [Route("[controller]/GetDepartmentProcesses/{departmentId}")]
        public async Task<IActionResult> GetDepartmentProcesses(int departmentId)
        {
            if (!IsAdmin()) return Forbid();

            var processes = await _context.DepartmentProcesses
                .Where(dp => dp.DepartmentId == departmentId)
                .Include(dp => dp.TerminalType)
                .OrderBy(dp => dp.StepOrder)
                .ToListAsync();

            // Group by StepOrder — return one entry per step with multiple terminal type IDs
            var grouped = processes
                .GroupBy(dp => dp.StepOrder)
                .Select(g => new
                {
                    StepOrder = g.Key,
                    ProcessName = g.First().ProcessName,
                    IsPassThrough = g.First().IsPassThrough,
                    IsBackOffice = g.First().IsBackOffice,
                    Status = g.First().Status,
                    TerminalTypeIds = g.Select(dp => dp.TerminalTypeId).ToList(),
                    TerminalTypeNames = g.Select(dp => dp.TerminalType.Name).ToList()
                })
                .OrderBy(g => g.StepOrder)
                .ToList();

            return Ok(grouped);
        }

        [HttpPost]
        [Route("[controller]/SaveDepartmentProcesses/{departmentId}")]
        public async Task<IActionResult> SaveDepartmentProcesses(int departmentId, [FromBody] List<DepartmentProcessDto> steps)
        {
            if (!IsAdmin()) return Forbid();

            if (steps == null || steps.Count == 0)
                return BadRequest(new { message = "At least one step is required." });

            // Remove existing config
            var existing = _context.DepartmentProcesses
                .Where(dp => dp.DepartmentId == departmentId);
            _context.DepartmentProcesses.RemoveRange(existing);

            // Insert ordered steps. Last step always has IsPassThrough = false
            var ordered = steps.OrderBy(s => s.StepOrder).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                var step = ordered[i];
                bool isLast = i == ordered.Count - 1;

                // Each step can have multiple terminal type IDs
                foreach (var terminalTypeId in step.TerminalTypeIds)
                {
                    _context.DepartmentProcesses.Add(new DepartmentProcess
                    {
                        DepartmentId = departmentId,
                        TerminalTypeId = terminalTypeId,
                        ProcessName = step.ProcessName,
                        StepOrder = i + 1,
                        IsPassThrough = isLast ? false : step.IsPassThrough,
                        IsBackOffice = step.IsBackOffice,
                        Status = "ACTIVE"
                    });
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Workflow saved successfully." });
        }
    }
}