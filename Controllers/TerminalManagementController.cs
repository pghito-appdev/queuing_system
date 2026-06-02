using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.Models;
using System.Linq;
using System.Security.Claims;

namespace Queuing.Controllers
{
    [Authorize]
    public class TerminalManagementController : Controller
    {
        private readonly QueuingDbContext _context;

        public TerminalManagementController(QueuingDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            var level = User.FindFirstValue("UserLevel");
            return level == "1";
        }

        // GET: TerminalManagement (SPA page)
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Terminal");
            return View();
        }

        #region Terminal APIs

        // JSON API: GET /TerminalManagement/GetAllApi
        [HttpGet]
        [Route("[controller]/GetAllApi")]
        public async Task<IActionResult> GetAllApi()
        {
            if (!IsAdmin()) return Forbid();
            var terminals = await _context.Terminals
                .Include(t => t.TerminalType)
                .OrderBy(t => t.Id)
                .Select(t => new { 
                    t.Id, 
                    t.Name, 
                    t.Status, 
                    t.TerminalTypeId,
                    TerminalTypeName = t.TerminalType.Name,
                    TerminalTypePrefix = t.TerminalType.Prefix
                })
                .ToListAsync();

            return Ok(terminals);
        }


        // New: DataTables server-side endpoint
        // GET /TerminalManagement/GetPagedApi
        [HttpGet]
        [Route("[controller]/GetPagedApi")]
        public async Task<IActionResult> GetPagedApi(
            [FromQuery] int draw = 0,
            [FromQuery] int start = 0,
            [FromQuery] int length = 10,
            [FromQuery(Name = "search[value]")] string? searchValue = null,
            [FromQuery(Name = "order[0][column]")] int? orderColumn = null,
            [FromQuery(Name = "order[0][dir]")] string? orderDir = "asc")
        {
            if (!IsAdmin()) return Forbid();
            // columns mapping - must match the order/columns defined on the client
            var columns = new[] { "Id", "Name", "TerminalType", "Status" };

            IQueryable<Terminal> query = _context.Terminals
                .Include(t => t.TerminalType)
                .AsQueryable();

            var recordsTotal = await _context.Terminals.CountAsync();

            // Filtering (global search)
            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                var sv = searchValue.Trim();
                query = query.Where(t =>
                    t.Name.ToLower().Contains(sv.ToLower()) ||
                    t.Status.ToLower().Contains(sv.ToLower()) ||
                    t.TerminalType.Name.ToLower().Contains(sv.ToLower()));
            }

            var recordsFiltered = await query.CountAsync();

            // Ordering
            if (orderColumn.HasValue && orderColumn.Value >= 0 && orderColumn.Value < columns.Length)
            {
                var colName = columns[orderColumn.Value];
                var dir = (orderDir ?? "asc").ToLower();

                // apply ordering dynamically
                query = colName switch
                {
                    "Id" => dir == "desc" ? query.OrderByDescending(t => t.Id) : query.OrderBy(t => t.Id),
                    "Name" => dir == "desc" ? query.OrderByDescending(t => t.Name) : query.OrderBy(t => t.Name),
                    "TerminalType" => dir == "desc" ? query.OrderByDescending(t => t.TerminalType.Name) : query.OrderBy(t => t.TerminalType.Name),
                    "Status" => dir == "desc" ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
                    _ => query.OrderBy(t => t.Id)
                };
            }
            else
            {
                query = query.OrderBy(t => t.Id);
            }

            // Paging
            var data = await query
                .Skip(start)
                .Take(length)
                .Select(t => new { 
                    t.Id, 
                    t.Name, 
                    t.Status, 
                    t.TerminalTypeId,
                    TerminalTypeName = t.TerminalType.Name,
                    TerminalTypePrefix = t.TerminalType.Prefix
                })
                .ToListAsync();

            // DataTables server-side response format
            return Ok(new
            {
                draw,
                recordsTotal,
                recordsFiltered,
                data
            });
        }

        // JSON API: POST /TerminalManagement/CreateApi
        [HttpPost]
        [Route("[controller]/CreateApi")]
        public async Task<IActionResult> CreateApi([FromBody] Terminal payload)
        {
            if (!IsAdmin()) return Forbid();
            if (payload == null || string.IsNullOrWhiteSpace(payload.Name))
                return BadRequest(new { message = "Name is required" });

            if (payload.TerminalTypeId <= 0)
                return BadRequest(new { message = "Terminal Type is required" });

            // Verify TerminalType exists
            var terminalTypeExists = await _context.TerminalTypes.AnyAsync(tt => tt.Id == payload.TerminalTypeId);
            if (!terminalTypeExists)
                return BadRequest(new { message = "Invalid Terminal Type" });

            var terminal = new Terminal
            {
                Name = payload.Name.Trim(),
                Status = string.IsNullOrWhiteSpace(payload.Status) ? "ACTIVE" : payload.Status.Trim().ToUpper(),
                TerminalTypeId = payload.TerminalTypeId
            };

            _context.Terminals.Add(terminal);
            await _context.SaveChangesAsync();

            var result = await _context.Terminals
                .Include(t => t.TerminalType)
                .Where(t => t.Id == terminal.Id)
                .Select(t => new {
                    t.Id,
                    t.Name,
                    t.Status,
                    t.TerminalTypeId,
                    TerminalTypeName = t.TerminalType.Name,
                    TerminalTypePrefix = t.TerminalType.Prefix
                })
                .FirstOrDefaultAsync();

            return Ok(result);
        }

        // JSON API: PUT /TerminalManagement/UpdateApi/{id}
        [HttpPut]
        [Route("[controller]/UpdateApi/{id}")]
        public async Task<IActionResult> UpdateApi(int id, [FromBody] Terminal payload)
        {
            if (!IsAdmin()) return Forbid();
            if (payload == null) return BadRequest();

            var terminal = await _context.Terminals.FindAsync(id);
            if (terminal == null) return NotFound();

            terminal.Name = payload.Name?.Trim() ?? terminal.Name;
            terminal.Status = string.IsNullOrWhiteSpace(payload.Status) ? terminal.Status : payload.Status.Trim().ToUpper();
            
            if (payload.TerminalTypeId > 0)
            {
                var terminalTypeExists = await _context.TerminalTypes.AnyAsync(tt => tt.Id == payload.TerminalTypeId);
                if (terminalTypeExists)
                {
                    terminal.TerminalTypeId = payload.TerminalTypeId;
                }
            }

            _context.Terminals.Update(terminal);
            await _context.SaveChangesAsync();

            var result = await _context.Terminals
                .Include(t => t.TerminalType)
                .Where(t => t.Id == terminal.Id)
                .Select(t => new {
                    t.Id,
                    t.Name,
                    t.Status,
                    t.TerminalTypeId,
                    TerminalTypeName = t.TerminalType.Name,
                    TerminalTypePrefix = t.TerminalType.Prefix
                })
                .FirstOrDefaultAsync();

            return Ok(result);
        }

        // JSON API: DELETE /TerminalManagement/DeleteApi/{id}
        [HttpDelete]
        [Route("[controller]/DeleteApi/{id}")]
        public async Task<IActionResult> DeleteApi(int id)
        {
            if (!IsAdmin()) return Forbid();
            var terminal = await _context.Terminals.FindAsync(id);
            if (terminal == null) return NotFound();

            _context.Terminals.Remove(terminal);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Terminal deleted successfully" });
        }

        #endregion

        #region TerminalType APIs

        // GET /TerminalManagement/GetTerminalTypesApi
        [HttpGet]
        [Route("[controller]/GetTerminalTypesApi")]
        public async Task<IActionResult> GetTerminalTypesApi()
        {
            if (!IsAdmin()) return Forbid();
            var terminalTypes = await _context.TerminalTypes
                .OrderBy(tt => tt.Name)
                .Select(tt => new { 
                    tt.Id, 
                    tt.Name, 
                    tt.Prefix, 
                    tt.Description,
                    tt.DepartmentId
                })
                .ToListAsync();

            return Ok(terminalTypes);
        }

        // GET /TerminalManagement/GetTerminalTypesPagedApi
        [HttpGet]
        [Route("[controller]/GetTerminalTypesPagedApi")]
        public async Task<IActionResult> GetTerminalTypesPagedApi(
            [FromQuery] int draw = 0,
            [FromQuery] int start = 0,
            [FromQuery] int length = 10,
            [FromQuery(Name = "search[value]")] string? searchValue = null,
            [FromQuery(Name = "order[0][column]")] int? orderColumn = null,
            [FromQuery(Name = "order[0][dir]")] string? orderDir = "asc")
        {
            if (!IsAdmin()) return Forbid();
            var columns = new[] { "Id", "Name", "Prefix", "Description" };

            IQueryable<TerminalType> query = _context.TerminalTypes.AsQueryable();

            var recordsTotal = await _context.TerminalTypes.CountAsync();

            // Filtering
            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                var sv = searchValue.Trim();
                query = query.Where(tt =>
                    tt.Name.ToLower().Contains(sv.ToLower()) ||
                    tt.Prefix.ToLower().Contains(sv.ToLower()) ||
                    tt.Description.ToLower().Contains(sv.ToLower()));
            }

            var recordsFiltered = await query.CountAsync();

            // Ordering
            if (orderColumn.HasValue && orderColumn.Value >= 0 && orderColumn.Value < columns.Length)
            {
                var colName = columns[orderColumn.Value];
                var dir = (orderDir ?? "asc").ToLower();

                query = colName switch
                {
                    "Id" => dir == "desc" ? query.OrderByDescending(tt => tt.Id) : query.OrderBy(tt => tt.Id),
                    "Name" => dir == "desc" ? query.OrderByDescending(tt => tt.Name) : query.OrderBy(tt => tt.Name),
                    "Prefix" => dir == "desc" ? query.OrderByDescending(tt => tt.Prefix) : query.OrderBy(tt => tt.Prefix),
                    "Description" => dir == "desc" ? query.OrderByDescending(tt => tt.Description) : query.OrderBy(tt => tt.Description),
                    _ => query.OrderBy(tt => tt.Id)
                };
            }
            else
            {
                query = query.OrderBy(tt => tt.Id);
            }

            // Paging
            var data = await query
                .Skip(start)
                .Take(length)
                .Select(tt => new { 
                    tt.Id, 
                    tt.Name, 
                    tt.Prefix,
                    tt.DepartmentId,
                    tt.Description 
                })
                .ToListAsync();

            return Ok(new
            {
                draw,
                recordsTotal,
                recordsFiltered,
                data
            });
        }

        // POST /TerminalManagement/CreateTerminalTypeApi
        [HttpPost]
        [Route("[controller]/CreateTerminalTypeApi")]
        public async Task<IActionResult> CreateTerminalTypeApi([FromBody] TerminalType payload)
        {
            if (!IsAdmin()) return Forbid();
            if (payload == null || string.IsNullOrWhiteSpace(payload.Name))
                return BadRequest(new { message = "Name is required" });

            if (string.IsNullOrWhiteSpace(payload.Prefix))
                return BadRequest(new { message = "Prefix is required" });

            // Check if prefix already exists
            var prefixExists = await _context.TerminalTypes
                .AnyAsync(tt => tt.Prefix.ToLower() == payload.Prefix.Trim().ToLower());
            
            if (prefixExists)
                return BadRequest(new { message = "Prefix already exists" });

            var terminalType = new TerminalType
            {
                Name = payload.Name.Trim(),
                Prefix = payload.Prefix.Trim().ToUpper(),
                Description = payload.Description?.Trim() ?? "",
                DepartmentId = payload.DepartmentId
            };

            _context.TerminalTypes.Add(terminalType);
            await _context.SaveChangesAsync();

            return Ok(new { 
                terminalType.Id, 
                terminalType.Name, 
                terminalType.Prefix,
                terminalType.DepartmentId,
                terminalType.Description 
            });
        }

        // PUT /TerminalManagement/UpdateTerminalTypeApi/{id}
        [HttpPut]
        [Route("[controller]/UpdateTerminalTypeApi/{id}")]
        public async Task<IActionResult> UpdateTerminalTypeApi(int id, [FromBody] TerminalType payload)
        {
            if (!IsAdmin()) return Forbid();
            if (payload == null) return BadRequest();

            var terminalType = await _context.TerminalTypes.FindAsync(id);
            if (terminalType == null) return NotFound();

            // Check if new prefix conflicts with existing
            if (!string.IsNullOrWhiteSpace(payload.Prefix) && 
                payload.Prefix.Trim().ToUpper() != terminalType.Prefix)
            {
                var prefixExists = await _context.TerminalTypes
                    .AnyAsync(tt => tt.Id != id && tt.Prefix.ToLower() == payload.Prefix.Trim().ToLower());
                
                if (prefixExists)
                    return BadRequest(new { message = "Prefix already exists" });

                terminalType.Prefix = payload.Prefix.Trim().ToUpper();
            }

            terminalType.Name = payload.Name?.Trim() ?? terminalType.Name;
            terminalType.Description = payload.Description?.Trim() ?? terminalType.Description;
            terminalType.DepartmentId = payload.DepartmentId ?? terminalType.DepartmentId;

            _context.TerminalTypes.Update(terminalType);
            await _context.SaveChangesAsync();

            return Ok(new { 
                terminalType.Id, 
                terminalType.Name, 
                terminalType.Prefix, 
                terminalType.DepartmentId,
                terminalType.Description 
            });
        }

        // DELETE /TerminalManagement/DeleteTerminalTypeApi/{id}
        [HttpDelete]
        [Route("[controller]/DeleteTerminalTypeApi/{id}")]
        public async Task<IActionResult> DeleteTerminalTypeApi(int id)
        {
            if (!IsAdmin()) return Forbid();
            var terminalType = await _context.TerminalTypes
                .Include(tt => tt.Terminals)
                .FirstOrDefaultAsync(tt => tt.Id == id);

            if (terminalType == null) return NotFound();

            // Check if terminal type is being used by any terminals
            if (terminalType.Terminals.Any())
            {
                return BadRequest(new { 
                    message = $"Cannot delete Terminal Type. {terminalType.Terminals.Count} terminal(s) are using this type." 
                });
            }

            _context.TerminalTypes.Remove(terminalType);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Terminal Type deleted successfully" });
        }

        [HttpGet]
        [Route("[controller]/GetDepartmentsApi")]
        public async Task<IActionResult> GetDepartmentsApi()
        {
            if (!IsAdmin()) return Forbid();
            var departments = await _context.Departments
                .OrderBy(d => d.DepartmentName)
                .Select(d => new
                {
                    d.Id,
                    d.DepartmentName
                })
                .ToListAsync();

            return Ok(departments);
        }

        #endregion
    }
}