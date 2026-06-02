using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Queuing.Interface;
using Queuing.Models;
using Queuing.Services;
using Queuing.Services.Helpers.Constants;
using System.Security.Claims;

namespace Queuing.Controllers
{
    public class GenerateNumberController : Controller
    {
        private readonly QueuingDbContext _context;
        private readonly IHubContext<QueuingHub> _hubContext;

        public GenerateNumberController(QueuingDbContext context, IHubContext<QueuingHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        private async Task<int?> GetCurrentUserDepartmentId()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId)) return null;

            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.DepartmentId)
                .FirstOrDefaultAsync();
        }

        // GET: GenerateNumberController
        public async Task<ActionResult> Index(int? departmentId = null)
        {
            var step1TerminalTypeIds = await _context.DepartmentProcesses
                .Where(dp => dp.StepOrder == 1 && dp.Status == "ACTIVE")
                .Select(dp => dp.TerminalTypeId)
                .Distinct()
                .ToListAsync();

            var query = _context.TerminalTypes
                .Include(t => t.Department)
                .Where(t => step1TerminalTypeIds.Contains(t.Id))
                .OrderBy(t => t.Id)
                .AsQueryable();

            if (departmentId.HasValue)
            {
                query = query.Where(t => t.DepartmentId == departmentId.Value);
            }

            var terminalTypes = await query.ToListAsync();

            ViewBag.TerminalTypes = terminalTypes;
            ViewBag.DepartmentId = departmentId;
            return View();
        }

        [HttpGet]
        [Route("[controller]/GenerateNumber")]
        public async Task<string> GenerateQueuingNumber(int terminalTypeId)
        {
            var terminalType = await _context.TerminalTypes
                .FirstOrDefaultAsync(t => t.Id == terminalTypeId);

            if (terminalType == null)
                return "ERROR: Invalid terminal type";

            // Get logged-in user's DepartmentId
            var departmentId = terminalType.DepartmentId;

            List<DepartmentProcess> firstSteps = new();
            if (departmentId.HasValue)
            {
                var minStep = await _context.DepartmentProcesses
                    .Where(dp => dp.DepartmentId == departmentId.Value && dp.Status == "ACTIVE")
                    .MinAsync(dp => (int?)dp.StepOrder) ?? 1;

                firstSteps = await _context.DepartmentProcesses
                    .Where(dp => dp.DepartmentId == departmentId.Value
                              && dp.StepOrder == minStep
                              && dp.Status == "ACTIVE")
                    .ToListAsync();
            }

            var today = DateOnly.FromDateTime(DateTime.Today);

            var seriesCounter = await _context.SeriesCounters
                .FirstOrDefaultAsync(x => x.Date == today && x.TerminalTypeId == terminalTypeId);

            long counter = 1;

            if (seriesCounter != null)
            {
                counter = seriesCounter.Counter + 1;

                if (counter > 100) counter = 1;

                seriesCounter.Counter = counter;
                _context.SeriesCounters.Update(seriesCounter);
            }
            else
            {
                seriesCounter = new SeriesCounter
                {
                    Date = today,
                    Counter = counter,
                    TerminalTypeId = terminalTypeId
                };
                await _context.SeriesCounters.AddAsync(seriesCounter);
            }

            string queueNumber = $"{terminalType.Prefix}-{counter.ToString("D2")}";

            var queue = new Queue
            {
                Date = today,
                QueueNo = queueNumber,
                Status = QueuingStatus.Waiting,
                CreatedDatetime = DateTime.Now,
                TerminalTypeId = terminalTypeId,
                DepartmentId = departmentId        // ← from logged-in user
            };

            await _context.Queues.AddAsync(queue);
            await _context.SaveChangesAsync();

            if (firstSteps.Any())
            {
                foreach (var step in firstSteps)
                {
                    await _context.QueueProcesses.AddAsync(new QueueProcess
                    {
                        QueueId = queue.Id,
                        DepartmentProcessId = step.Id,
                        Status = "WAITING",
                        CreatedDatetime = DateTime.Now,
                    });
                }
                await _context.SaveChangesAsync();
            }

            await _hubContext.Clients.All.SendAsync("UpdateQueueCount", departmentId);
            await _hubContext.Clients.All.SendAsync("SendInQueue", "", queueNumber, departmentId);
            return queueNumber;
        }

        [HttpPost]
        [Route("[controller]/GenerateBulk")]
        public async Task<IActionResult> GenerateBulk(int terminalTypeId, int count)
        {
            if (count < 1 || count > 200)
                return BadRequest("Count must be between 1 and 200");

            var terminalType = await _context.TerminalTypes
                .FirstOrDefaultAsync(t => t.Id == terminalTypeId);

            if (terminalType == null)
                return BadRequest("Invalid terminal type");

            var departmentId = terminalType.DepartmentId;

            List<DepartmentProcess> firstSteps = new();
            if (departmentId.HasValue)
            {
                var minStep = await _context.DepartmentProcesses
                    .Where(dp => dp.DepartmentId == departmentId.Value && dp.Status == "ACTIVE")
                    .MinAsync(dp => (int?)dp.StepOrder) ?? 1;

                firstSteps = await _context.DepartmentProcesses
                    .Where(dp => dp.DepartmentId == departmentId.Value
                              && dp.StepOrder == minStep
                              && dp.Status == "ACTIVE")
                    .ToListAsync();
            }

            var today = DateOnly.FromDateTime(DateTime.Today);

            var seriesCounter = await _context.SeriesCounters
                .FirstOrDefaultAsync(x => x.Date == today && x.TerminalTypeId == terminalTypeId);

            long startCounter = 1;
            if (seriesCounter != null)
            {
                startCounter = seriesCounter.Counter + 1;
            }
            else
            {
                seriesCounter = new SeriesCounter
                {
                    Date = today,
                    Counter = 0,
                    TerminalTypeId = terminalTypeId
                };
                await _context.SeriesCounters.AddAsync(seriesCounter);
            }

            var generatedNumbers = new List<string>();

            for (int i = 0; i < count; i++)
            {
                long counter = startCounter + i;
                string queueNumber = $"{terminalType.Prefix}-{counter.ToString("D2")}";

                var queue = new Queue
                {
                    Date = today,
                    QueueNo = queueNumber,
                    Status = QueuingStatus.Waiting,
                    CreatedDatetime = DateTime.Now,
                    TerminalTypeId = terminalTypeId,
                    DepartmentId = departmentId
                };

                await _context.Queues.AddAsync(queue);
                await _context.SaveChangesAsync();

                foreach (var step in firstSteps)
                {
                    await _context.QueueProcesses.AddAsync(new QueueProcess
                    {
                        QueueId = queue.Id,
                        DepartmentProcessId = step.Id,
                        Status = "WAITING",
                        CreatedDatetime = DateTime.Now,
                    });
                }

                generatedNumbers.Add(queueNumber);
            }

            seriesCounter.Counter = startCounter + count - 1;
            _context.SeriesCounters.Update(seriesCounter);
            await _context.SaveChangesAsync();

            foreach (var number in generatedNumbers)
            {
                await _hubContext.Clients.All.SendAsync("SendInQueue", "", number, departmentId);
            }
            await _hubContext.Clients.All.SendAsync("UpdateQueueCount", departmentId);

            return Ok(new { numbers = generatedNumbers, terminalTypeName = terminalType.Name });
        }
    }
}