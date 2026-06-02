using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.Interface;
using Queuing.Models;
using System;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Queuing.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly IQueuingService _queuingService;
        private readonly QueuingDbContext _context;

        private bool IsAdmin()
        {
            var level = User.FindFirstValue("UserLevel");
            return level == "1";
        }

        public AdminController(IQueuingService queuingService, QueuingDbContext context)
        {
            _queuingService = queuingService;
            _context = context;
        }

        // GET: /Admin
        public IActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Terminal");
            ViewBag.UserLevel = int.Parse(User.FindFirstValue("UserLevel") ?? "2");
            return View();
        }

        // GET: /Admin/GetTerminals - NEW METHOD
        [HttpGet]
        [Route("[controller]/GetTerminals")]
        public async Task<IActionResult> GetTerminals()
        {
            var terminals = await _context.Terminals
                .Where(t => t.Status == "ACTIVE")
                .OrderBy(t => t.Name)
                .Select(t => new { 
                    id = t.Id, 
                    name = t.Name 
                })
                .ToListAsync();

            return Ok(terminals);
        }

        // GET: /Admin/GetQueueList
        // Supports pagination and filtering:
        //   page (1-based), pageSize, startDate (yyyy-MM-dd), endDate (yyyy-MM-dd), terminalId
        [HttpGet]
        public async Task<IActionResult> GetQueueList(int page = 1, int pageSize = 50, string? startDate = null, string? endDate = null, int? terminalId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;

            var queues = await _queuingService.GetAllQueuesAsync();

            // apply terminal filter
            if (terminalId.HasValue && terminalId.Value > 0)
            {
                queues = queues.Where(q => q.TerminalId.HasValue && q.TerminalId.Value == terminalId.Value).ToList();
            }

            // apply date range filter (DateOnly stored in model)
            DateOnly? start = null, end = null;
            if (!string.IsNullOrWhiteSpace(startDate))
            {
                if (DateOnly.TryParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStart))
                {
                    start = parsedStart;
                }
            }
            if (!string.IsNullOrWhiteSpace(endDate))
            {
                if (DateOnly.TryParseExact(endDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEnd))
                {
                    end = parsedEnd;
                }
            }

            if (start.HasValue)
            {
                queues = queues.Where(q => q.Date >= start.Value).ToList();
            }
            if (end.HasValue)
            {
                queues = queues.Where(q => q.Date <= end.Value).ToList();
            }

            var total = queues.Count;

            // pagination
            var items = queues
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(q => new
                {
                    queueNumber = q.QueueNo,
                    status = q.Status,
                    terminalName = q.Terminal?.Name ?? "N/A",
                    startTime = q.StartTime,
                    endTime = q.Endtime,
                    date = q.Date,
                    createdAt = q.CreatedDatetime
                })
                .ToList();

            return Ok(new
            {
                items,
                total,
                page,
                pageSize
            });
        }

        // GET: /Admin/ExportQueueReport (CSV)
        [HttpGet]
        public async Task<IActionResult> ExportQueueReport(string? startDate = null, string? endDate = null, int? terminalId = null)
        {
            var queues = await _queuingService.GetAllQueuesAsync();

            // apply filters
            if (terminalId.HasValue && terminalId.Value > 0)
            {
                queues = queues.Where(q => q.TerminalId.HasValue && q.TerminalId.Value == terminalId.Value).ToList();
            }

            DateOnly? start = null, end = null;
            if (!string.IsNullOrWhiteSpace(startDate))
            {
                if (DateOnly.TryParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStart))
                {
                    start = parsedStart;
                }
            }
            if (!string.IsNullOrWhiteSpace(endDate))
            {
                if (DateOnly.TryParseExact(endDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEnd))
                {
                    end = parsedEnd;
                }
            }

            if (start.HasValue)
            {
                queues = queues.Where(q => q.Date >= start.Value).ToList();
            }
            if (end.HasValue)
            {
                queues = queues.Where(q => q.Date <= end.Value).ToList();
            }

            // build CSV
            var csv = new StringBuilder();
            csv.AppendLine("Queue Number,Status,Terminal,Start Time,End Time,Date,Created At");

            foreach (var q in queues)
            {
                csv.AppendLine($"\"{q.QueueNo}\",\"{q.Status}\",\"{q.Terminal?.Name ?? "N/A"}\",\"{q.StartTime}\",\"{q.Endtime}\",\"{q.Date}\",\"{q.CreatedDatetime}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"QueueReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }
    }
}