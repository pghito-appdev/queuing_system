using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Queuing.DataAccessLayer.ViewModels;
using Queuing.Interface;
using Queuing.Models;
using Queuing.Services.Helpers.Constants;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using Queuing.Services;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Controllers
{
    [Authorize]  // Add this attribute
    public class TerminalController : Controller
    {
        private readonly IHubContext<QueuingHub> _hubContext;
        private readonly IQueuingService _queuingService;
        private readonly ITerminalService _terminalService;
        private readonly QueuingDbContext _context;

        private async Task CompleteQueueProcessInternal(QueueProcess qp)
        {
            qp.Status = "Done";
            qp.EndTime = DateTime.Now;

            if (qp.DepartmentProcess.IsPassThrough)
            {
                var nextStep = await _context.DepartmentProcesses
                    .Where(dp => dp.DepartmentId == qp.DepartmentProcess.DepartmentId
                              && dp.StepOrder > qp.DepartmentProcess.StepOrder
                              && dp.Status == "ACTIVE")
                    .OrderBy(dp => dp.StepOrder)
                    .FirstOrDefaultAsync();

                if (nextStep != null)
                {
                    var nextStepAll = await _context.DepartmentProcesses
                        .Where(dp => dp.DepartmentId == qp.DepartmentProcess.DepartmentId
                                  && dp.StepOrder == nextStep.StepOrder
                                  && dp.Status == "ACTIVE")
                        .ToListAsync();

                    foreach (var ns in nextStepAll)
                    {
                        _context.QueueProcesses.Add(new QueueProcess
                        {
                            QueueId = qp.QueueId,
                            DepartmentProcessId = ns.Id,
                            Status = "WAITING",
                            CreatedDatetime = DateTime.Now
                        });
                    }

                    qp.Queue.TerminalTypeId = nextStep.TerminalTypeId;
                    qp.Queue.Status = QueuingStatus.Waiting;
                }
            }
            else
            {
                qp.Queue.Status = QueuingStatus.Done;
                qp.Queue.Endtime = DateTime.Now;
            }
        }
        public TerminalController(IHubContext<QueuingHub> hubContext, IQueuingService queuingService, ITerminalService terminalService, QueuingDbContext context)
        {
            _hubContext = hubContext;
            _queuingService = queuingService;
            _terminalService = terminalService;
            _context = context;
        }

        // GET: Terminal
        public async Task<IActionResult> Index()
        {
            // Get current user's ID
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int currentUserId = 0;
            int userTerminalId = 0;

            if (userId != null && int.TryParse(userId, out int userIdInt))
            {
                currentUserId = userIdInt;
                var currentUser = await _context.Users
                    .Include(u => u.Terminal)
                        .ThenInclude(t => t.TerminalType)
                    .FirstOrDefaultAsync(u => u.Id == userIdInt);
                userTerminalId = currentUser?.TerminalId ?? 0;

                var allActiveTerminals = await _terminalService.GetAllActiveTerminalsAsync();

                if (userTerminalId > 0)
                {
                    allActiveTerminals = allActiveTerminals
                        .Where(t => t.Id == userTerminalId)
                        .ToList();
                }

                // Get terminal IDs that are already assigned to OTHER users (exclude current user)
                var usedTerminalIds = await _context.Users
                    .Where(u => u.TerminalId.HasValue && u.Id != currentUserId)
                    .Select(u => u.TerminalId.Value)
                    .Distinct()
                    .ToListAsync();

                ViewBag.UserTerminalId = userTerminalId;
                ViewBag.UsedTerminalIds = usedTerminalIds;
                ViewBag.CurrentUserId = currentUserId;  // Add this line

                return View(allActiveTerminals);
            }

            ViewBag.UserTerminalId = 0;
            ViewBag.UsedTerminalIds = new List<int>();
            ViewBag.CurrentUserId = 0;
            return View(new List<Terminal>());
        }


        [HttpGet]
        [Route("[controller]/GetAll")]
        public async Task<List<Terminal>> GetAll()
        {
            return await _terminalService.GetAllActiveTerminalsAsync();
        }

        [HttpGet]
        [Route("[controller]/GetUserTerminalId")]
        public async Task<IActionResult> GetUserTerminalId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null && int.TryParse(userId, out int userIdInt))
            {
                var user = await _context.Users.FindAsync(userIdInt);
                return Ok(new { terminalId = user?.TerminalId ?? 0 });
            }
            return Ok(new { terminalId = 0 });
        }

        [HttpPost]
        [Route("[controller]/CallNextInQueue")]
        public async Task<IActionResult> CallNextInQueue(int terminalId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userId == null || !int.TryParse(userId, out int userIdInt))
                    return BadRequest("User not found");

                var terminal = await _context.Terminals
                    .Include(t => t.TerminalType)
                    .FirstOrDefaultAsync(t => t.Id == terminalId);
                if (terminal == null)
                    return BadRequest("Terminal not found");

                var currentQueueProcess = await _context.QueueProcesses
                    .Include(qp => qp.DepartmentProcess)
                    .Include(qp => qp.Queue)
                    .Where(qp => qp.TerminalId == terminalId
                              && (qp.Status == "IN_PROGRESS" || qp.Status == QueuingStatus.NowServing))
                    .FirstOrDefaultAsync();

                if (currentQueueProcess != null)
                {
                    await CompleteQueueProcessInternal(currentQueueProcess);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    var legacyCurrentQueue = await _queuingService
                        .GetQueuesTodayByStatusAndTerminalIdAsync(QueuingStatus.NowServing, terminalId);
                    if (legacyCurrentQueue != null)
                    {
                        legacyCurrentQueue.Endtime = DateTime.Now;
                        legacyCurrentQueue.Status = QueuingStatus.Done;
                        _queuingService.UpdateQueue(legacyCurrentQueue);
                        await _queuingService.SaveChangesAsync();
                    }
                }

                var nextQueueProcess = await _context.QueueProcesses
                    .Include(qp => qp.Queue)
                    .Include(qp => qp.DepartmentProcess)
                    .Where(qp => qp.DepartmentProcess.TerminalTypeId == terminal.TerminalTypeId
                                && qp.DepartmentProcess.DepartmentId == terminal.TerminalType.DepartmentId
                                && qp.DepartmentProcess.Status == "ACTIVE"
                                && qp.Status == "WAITING"
                                && qp.Queue.DepartmentId == terminal.TerminalType.DepartmentId
                                && qp.Queue.TerminalTypeId == terminal.TerminalTypeId)
                    .OrderBy(qp => qp.CreatedDatetime)
                    .FirstOrDefaultAsync();

                if (nextQueueProcess != null)
                {
                    var claimed = await _context.QueueProcesses
                        .Where(qp => qp.Id == nextQueueProcess.Id && qp.Status == "WAITING")
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(qp => qp.Status, QueuingStatus.NowServing)
                            .SetProperty(qp => qp.StartTime, DateTime.Now)
                            .SetProperty(qp => qp.TerminalId, terminalId)
                            .SetProperty(qp => qp.UserId, userIdInt));

                    if (claimed == 0)
                    {
                        await transaction.RollbackAsync();
                        return await CallNextInQueue(terminalId);
                    }

                    await _context.Queues
                        .Where(q => q.Id == nextQueueProcess.QueueId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(q => q.Status, QueuingStatus.NowServing)
                            .SetProperty(q => q.StartTime, DateTime.Now)
                            .SetProperty(q => q.CalledBy, terminal.Name)
                            .SetProperty(q => q.TerminalId, terminalId)
                            .SetProperty(q => q.UserId, userIdInt));

                    var siblings = await _context.QueueProcesses
                        .Where(qp => qp.QueueId == nextQueueProcess.QueueId
                                  && qp.Id != nextQueueProcess.Id
                                  && qp.Status == "WAITING"
                                  && qp.DepartmentProcess.StepOrder == nextQueueProcess.DepartmentProcess.StepOrder)
                        .Include(qp => qp.DepartmentProcess)
                        .ToListAsync();

                    foreach (var sibling in siblings)
                    {
                        sibling.Status = "CANCELLED";
                        sibling.EndTime = DateTime.Now;
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    var departmentProcess = nextQueueProcess.DepartmentProcess;
                    var totalSteps = await _context.DepartmentProcesses
                        .Where(dp => dp.DepartmentId == departmentProcess.DepartmentId
                                  && dp.Status == "ACTIVE")
                        .Select(dp => dp.StepOrder)
                        .Distinct()
                        .CountAsync();

                    var queueNo = await _context.Queues
                        .Where(q => q.Id == nextQueueProcess.QueueId)
                        .Select(q => q.QueueNo)
                        .FirstOrDefaultAsync();

                    await _hubContext.Clients.All.SendAsync("CallNextInQueue", terminalId, terminal.Name, queueNo);
                    await _hubContext.Clients.All.SendAsync("ShowNowCalling", queueNo, userIdInt);
                    await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userIdInt);

                    return Ok(new
                    {
                        success = true,
                        queueNumber = queueNo,
                        queueProcessId = nextQueueProcess.Id,
                        stepName = departmentProcess.ProcessName,
                        stepOrder = departmentProcess.StepOrder,
                        isLastStep = !departmentProcess.IsPassThrough,
                        totalSteps
                    });
                }

                var waitingQueues = await _queuingService
                    .GetQueuesTodayByStatusAndTerminalTypeIdAsync(QueuingStatus.Waiting, terminal.TerminalTypeId);
                var nextQueue = waitingQueues.OrderBy(q => q.Id).FirstOrDefault();

                if (nextQueue != null)
                {
                    var fallbackClaimed = await _context.Queues
                        .Where(q => q.Id == nextQueue.Id && q.Status == QueuingStatus.Waiting)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(q => q.Status, QueuingStatus.NowServing)
                            .SetProperty(q => q.StartTime, DateTime.Now)
                            .SetProperty(q => q.CalledBy, terminal.Name)
                            .SetProperty(q => q.TerminalId, terminalId)
                            .SetProperty(q => q.UserId, userIdInt));

                    if (fallbackClaimed == 0)
                    {
                        await transaction.RollbackAsync();
                        return await CallNextInQueue(terminalId);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    await _hubContext.Clients.All.SendAsync("CallNextInQueue", terminalId, terminal.Name, nextQueue.QueueNo);
                    await _hubContext.Clients.All.SendAsync("ShowNowCalling", nextQueue.QueueNo, userIdInt);
                    await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userIdInt);

                    return Ok(new
                    {
                        success = true,
                        queueNumber = nextQueue.QueueNo,
                        queueProcessId = (long?)null,
                        stepName = (string?)null,
                        isLastStep = true,
                        stepOrder = 0,
                        totalSteps = 1
                    });
                }

                await transaction.CommitAsync();
                await _hubContext.Clients.All.SendAsync("ShowNowCalling", "No Customer In Queue", userIdInt);
                return Ok(new { success = true, queueNumber = "", message = "No customers in queue" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"[ERROR] CallNextInQueue: {ex.Message}");
                return StatusCode(500, "Error calling next queue");
            }
        }

        [HttpPost]
        [Route("[controller]/CallAgainQueue")]
        public async Task CallAgainQueue(int terminalId, string queueNumber)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null || !int.TryParse(userId, out int userIdInt)) return;

            var terminal = await _terminalService.GetTerminalByIdAsync(terminalId);
            var queue = await _queuingService.GetQueuesTodayByQueueNumber(queueNumber);

            if (queue != null)
            {
                queue.Status = QueuingStatus.NowServing;
                queue.TerminalId = terminalId;
                queue.UserId = userIdInt;
                _queuingService.UpdateQueue(queue);

                // Reactivate the skipped QueueProcess
                var skippedQP = await _context.QueueProcesses
                    .Include(qp => qp.DepartmentProcess)
                    .Where(qp => qp.QueueId == queue.Id
                              && qp.Status == QueuingStatus.Skipped)
                    .OrderByDescending(qp => qp.Id)
                    .FirstOrDefaultAsync();

                if (skippedQP != null)
                {
                    skippedQP.Status = QueuingStatus.NowServing;
                    skippedQP.StartTime = DateTime.Now;
                    skippedQP.TerminalId = terminalId;
                    skippedQP.UserId = userIdInt;
                }

                await _queuingService.SaveChangesAsync();
            }

            if (terminal == null) return;

            await _hubContext.Clients.All.SendAsync("CallAgainQueue", terminalId, terminal.Name, queueNumber);
            await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userId);
            await _hubContext.Clients.All.SendAsync("UpdateTerminalNowCalling", userId, queueNumber);
        }

        [HttpPost]
        [Route("[controller]/UpdateNowCalling")]
        public async Task<IActionResult> UpdateQueue(string currentQueueNumber, string nextQueueNumber, int terminalId)
        {
            // Get current user's ID
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var current = await _queuingService.GetQueuesTodayByQueueNumberAndTerminalId(currentQueueNumber, terminalId);
            var next = await _queuingService.GetQueuesTodayByQueueNumber(nextQueueNumber);
            var terminal = await _queuingService.GetTerminalById(terminalId);

            if (current != null)
            {
                current.Endtime = DateTime.Now;
                current.Status = QueuingStatus.Done;
                _queuingService.UpdateQueue(current);
                await _queuingService.SaveChangesAsync();
            }

            if (next != null)
            {
                next.StartTime = DateTime.Now;
                next.Status = QueuingStatus.NowServing;
                next.CalledBy = terminal.Name;
                next.TerminalId = terminalId;

                // Update user ID if available
                if (userId != null && int.TryParse(userId, out int userIdInt))
                {
                    next.UserId = userIdInt;
                }

                _queuingService.UpdateQueue(next);
                await _queuingService.SaveChangesAsync();
                await _hubContext.Clients.All.SendAsync("ShowNowCalling", nextQueueNumber, userId);
            }
            else
            {
                await _hubContext.Clients.All.SendAsync("ShowNowCalling", "No Customer In Queue", userId);
            }

            return Ok();
        }

        [HttpPost]
        [Route("[controller]/EndQueue")]
        public async Task<IActionResult> EndQueue(string queueNumber, int terminalId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var queue = await _queuingService.GetQueuesTodayByQueueNumber(queueNumber);

            if (queue != null)
            {
                queue.Endtime = DateTime.Now;
                queue.Status = QueuingStatus.Done;
                _queuingService.UpdateQueue(queue);

                var activeQP = await _context.QueueProcesses
                    .Where(qp => qp.QueueId == queue.Id
                              && (qp.Status == "IN_PROGRESS" || qp.Status == QueuingStatus.NowServing))
                    .FirstOrDefaultAsync();

                if (activeQP != null)
                {
                    activeQP.Status = "DONE";
                    activeQP.EndTime = DateTime.Now;
                }

                await _queuingService.SaveChangesAsync();
                await _hubContext.Clients.All.SendAsync("EndQueue",terminalId, userId);
                await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userId);
            }

            return Ok();
        }

        [HttpPost]
        [Route("[controller]/EndSkippedQueue")]
        public async Task<IActionResult> EndSkippedQueue(string queueNumber, int terminalId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var queue = await _queuingService.GetQueuesTodayByQueueNumber(queueNumber);

            if (queue != null)
            {
                queue.Endtime = DateTime.Now;
                queue.Status = QueuingStatus.NoShow;
                _queuingService.UpdateQueue(queue);

                var activeQP = await _context.QueueProcesses
                    .Where(qp => qp.QueueId == queue.Id
                              && (qp.Status == "WAITING" || qp.Status == "IN_PROGRESS"
                                  || qp.Status == QueuingStatus.NowServing))
                    .FirstOrDefaultAsync();

                if (activeQP != null)
                {
                    activeQP.Status = "SKIPPED";
                    activeQP.EndTime = DateTime.Now;
                }

                await _queuingService.SaveChangesAsync();
                await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userId);
            }

            return Ok();
        }

        [HttpPost]
        [Route("[controller]/SkipQueue")]
        public async Task<IActionResult> SkipQueue(string queueNumber, int terminalId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var queue = await _queuingService.GetQueuesTodayByQueueNumber(queueNumber);

            if (queue != null)
            {
                queue.Status = QueuingStatus.Skipped;
                queue.SkippedByTerminalId = terminalId;

                if (userId != null && int.TryParse(userId, out int userIdInt))
                {
                    queue.UserId = userIdInt;
                }

                // ✅ Actually mark the QueueProcess as skipped
                var activeQP = await _context.QueueProcesses
                    .Where(qp => qp.QueueId == queue.Id
                              && (qp.Status == QueuingStatus.NowServing || qp.Status == "IN_PROGRESS"))
                    .FirstOrDefaultAsync();

                if (activeQP != null)
                {
                    activeQP.Status = QueuingStatus.Skipped;
                    // No EndTime — it's not finished, just skipped
                }

                _queuingService.UpdateQueue(queue);
                await _queuingService.SaveChangesAsync();
                await _hubContext.Clients.All.SendAsync("SkipQueue", terminalId, queueNumber);
                await _hubContext.Clients.All.SendAsync("UpdateSkipQueueList", userId);
                await _hubContext.Clients.All.SendAsync("UpdateTerminalNowCalling", userId, "---");
            }

            return Ok();
        }

        [HttpGet]
        [Route("[controller]/GetAllSkippedQueueToday")]
        public async Task<List<SkippedQueueDto>> GetAllSkippedQueueToday(int userId)
        {
            var skippedQueues = await _queuingService.GetQueuesTodayByStatusAsync(QueuingStatus.Skipped);

            var result = skippedQueues.Where(x => x.UserId == userId).OrderBy(x => x.Id).Select(q => new SkippedQueueDto
            {
                QueueNo = q.QueueNo,
                TerminalName = q.SkippedByTerminal?.Name ?? "N/A"
            }).ToList();

            return (result);
        }

        [HttpGet]
        [Route("[controller]/GetNowServing/{userId}")]
        public async Task<IActionResult> GetNowServing(int userId)
        {
            var nowList = await _queuingService.GetQueuesTodayByStatusAsync(QueuingStatus.NowServing);
            if (nowList == null) return Ok(new { queueNumber = "" });

            var current = nowList.FirstOrDefault(x => x.UserId == userId);
            return Ok(new { queueNumber = current?.QueueNo ?? "" });
        }

        [HttpPost]
        [Route("[controller]/UpdateUserTerminal")]
        public async Task<IActionResult> UpdateUserTerminal(int terminalId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null || !int.TryParse(userId, out int userIdInt))
            {
                return BadRequest(new { success = false, message = "User not found" });
            }

            var user = await _context.Users.FindAsync(userIdInt);
            if (user == null)
            {
                return BadRequest(new { success = false, message = "User not found" });
            }

            // Get the old terminal ID before updating
            var oldTerminalId = user.TerminalId;

            // Update user's terminal ID (0 means unassigned)
            user.TerminalId = terminalId == 0 ? null : terminalId;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Terminal assigned successfully" });
        }

        [HttpGet]
        [Route("[controller]/GetDepartmentStepsForTerminal")]
        public async Task<IActionResult> GetDepartmentStepsForTerminal(int terminalId)
        {
            var terminal = await _context.Terminals
                .Include(t => t.TerminalType)
                .FirstOrDefaultAsync(t => t.Id == terminalId);

            if (terminal == null) return Ok(new List<object>());

            var departmentId = terminal.TerminalType.DepartmentId
                ?? await _context.DepartmentProcesses
                    .Where(dp => dp.TerminalTypeId == terminal.TerminalTypeId && dp.Status == "ACTIVE")
                    .Select(dp => (int?)dp.DepartmentId)
                    .FirstOrDefaultAsync();

            if (departmentId == null) return Ok(new List<object>());

            var steps = await _context.DepartmentProcesses
                .Where(dp => dp.DepartmentId == departmentId && dp.Status == "ACTIVE")
                .OrderBy(dp => dp.StepOrder)
                .GroupBy(dp => dp.StepOrder)
                .Select(g => new
                {
                    StepOrder = g.Key,
                    ProcessName = g.First().ProcessName,
                    IsPassThrough = g.First().IsPassThrough
                })
                .ToListAsync();

            return Ok(steps);
        }

        [HttpGet]
        [Route("[controller]/GetActiveQueueProcess")]
        public async Task<IActionResult> GetActiveQueueProcess(int terminalId)
        {
            var activeQP = await _context.QueueProcesses
                .Include(qp => qp.DepartmentProcess)
                .Include(qp => qp.Queue)
                .Where(qp => qp.TerminalId == terminalId
                          && (qp.Status == QueuingStatus.NowServing || qp.Status == "IN_PROGRESS"))
                .FirstOrDefaultAsync();

            if (activeQP == null)
                return Ok(null);

            var totalSteps = await _context.DepartmentProcesses
                .Where(dp => dp.DepartmentId == activeQP.DepartmentProcess.DepartmentId
                          && dp.Status == "ACTIVE")
                .Select(dp => dp.StepOrder)
                .Distinct()
                .CountAsync();

            var allSteps = await _context.DepartmentProcesses
                .Where(dp => dp.DepartmentId == activeQP.DepartmentProcess.DepartmentId
                          && dp.Status == "ACTIVE")
                .OrderBy(dp => dp.StepOrder)
                .GroupBy(dp => dp.StepOrder)
                .Select(g => new
                {
                    StepOrder = g.Key,
                    ProcessName = g.First().ProcessName,
                    IsPassThrough = g.First().IsPassThrough
                })
                .ToListAsync();

            return Ok(new
            {
                queueProcessId = activeQP.Id,
                queueNumber = activeQP.Queue.QueueNo,
                stepName = activeQP.DepartmentProcess.ProcessName,
                stepOrder = activeQP.DepartmentProcess.StepOrder,
                isLastStep = !activeQP.DepartmentProcess.IsPassThrough,
                totalSteps,
                allSteps
            });
        }

        [HttpPost]
        [Route("[controller]/CompleteStep")]
        public async Task<IActionResult> CompleteStep(long queueProcessId)
        {
            var qp = await _context.QueueProcesses
                .Include(x => x.DepartmentProcess)
                .Include(x => x.Queue)
                .FirstOrDefaultAsync(x => x.Id == queueProcessId);

            if (qp == null) return NotFound();

            await CompleteQueueProcessInternal(qp);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.All.SendAsync(
                "QueueForwarded", qp.Queue.QueueNo, qp.Queue.DepartmentId);

            return Ok(new { message = "Step completed.", queueStatus = qp.Queue.Status });
        }

        [HttpGet]
        [Route("[controller]/GetReadyForProcessing")]
        public async Task<IActionResult> GetReadyForProcessing(int terminalTypeId, int? departmentId = null)
        {
            var waiting = await _context.QueueProcesses
                .Include(qp => qp.Queue)
                .Include(qp => qp.DepartmentProcess)
                .Where(qp => qp.DepartmentProcess.TerminalTypeId == terminalTypeId
                          && qp.DepartmentProcess.Status == "ACTIVE"
                          && qp.Status == "WAITING"
                          && (departmentId == null || qp.DepartmentProcess.DepartmentId == departmentId)
                          && (departmentId == null || qp.Queue.DepartmentId == departmentId))
                .OrderBy(qp => qp.CreatedDatetime)
                .Select(qp => new
                {
                    queueProcessId = qp.Id,
                    queueNumber = qp.Queue.QueueNo,
                    arrivedAt = qp.CreatedDatetime,
                    stepName = qp.DepartmentProcess.ProcessName,
                    stepOrder = qp.DepartmentProcess.StepOrder,
                    isLastStep = !qp.DepartmentProcess.IsPassThrough
                })
                .ToListAsync();

            return Ok(waiting);
        }

        [HttpPost]
        [Route("[controller]/PickQueueProcess")]
        public async Task<IActionResult> PickQueueProcess(long queueProcessId, int terminalId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out int userIdInt)) return BadRequest("User not found");

            var qp = await _context.QueueProcesses
                .Include(qp => qp.Queue)
                .Include(qp => qp.DepartmentProcess)
                .FirstOrDefaultAsync(x => x.Id == queueProcessId);

            if (qp == null) return NotFound();
            if (qp.Status != "WAITING") return BadRequest("Queue already picked.");

            var terminal = await _context.Terminals.FindAsync(terminalId);

            qp.Status = QueuingStatus.NowServing;
            qp.StartTime = DateTime.Now;
            qp.TerminalId = terminalId;
            qp.UserId = userIdInt;

            qp.Queue.Status = QueuingStatus.NowServing;
            qp.Queue.StartTime = DateTime.Now;
            qp.Queue.CalledBy = terminal?.Name;
            qp.Queue.TerminalId = terminalId;
            qp.Queue.UserId = userIdInt;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                queueNumber = qp.Queue.QueueNo,
                queueProcessId = qp.Id,
                stepName = qp.DepartmentProcess.ProcessName,
                stepOrder = qp.DepartmentProcess.StepOrder,
                isLastStep = !qp.DepartmentProcess.IsPassThrough
            });
        }

        [HttpGet]
        [Route("[controller]/GetTerminalMode")]
        public async Task<IActionResult> GetTerminalMode(int terminalId)
        {
            var terminal = await _context.Terminals
                .Include(t => t.TerminalType)
                .FirstOrDefaultAsync(t => t.Id == terminalId);

            if (terminal == null) return NotFound();

            var isBackOffice = await _context.DepartmentProcesses
                .AnyAsync(dp => dp.TerminalTypeId == terminal.TerminalTypeId
                             && dp.IsBackOffice == true
                             && dp.Status == "ACTIVE");

            return Ok(new
            {
                terminalTypeId = terminal.TerminalTypeId,
                terminalTypeName = terminal.TerminalType.Name,
                departmentId = terminal.TerminalType.DepartmentId,
                isBackOffice
            });
        }
        [HttpGet]
        [Route("[controller]/GetWaitingCountForTerminal")]
        public async Task<IActionResult> GetWaitingCountForTerminal(int terminalId)
        {
            var terminal = await _context.Terminals
                .Include(t => t.TerminalType)
                .FirstOrDefaultAsync(t => t.Id == terminalId);

            if (terminal == null) return Ok(new { count = 0 });

            var terminalTypeId = terminal.TerminalTypeId;
            var departmentId = terminal.TerminalType?.DepartmentId;

            if (departmentId == null) return Ok(new { count = 0 });

            var count = await _context.QueueProcesses
                .Include(qp => qp.DepartmentProcess)
                .Include(qp => qp.Queue)
                .Where(qp => qp.DepartmentProcess.TerminalTypeId == terminalTypeId
                        && qp.DepartmentProcess.Status == "ACTIVE"
                        && qp.Status == "WAITING"
                        && qp.Queue.TerminalTypeId == terminalTypeId
                        && qp.Queue.DepartmentId == departmentId)
                .CountAsync();

            return Ok(new { count });
        }
    }
}