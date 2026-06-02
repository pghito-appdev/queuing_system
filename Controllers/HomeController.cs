using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.DataAccessLayer.ViewModels;
using Queuing.Interface;
using Queuing.Models;
using Queuing.Services.Helpers.Constants;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Queuing.Controllers
{
    public class HomeController : Controller
    {
        private readonly IQueuingService _queuingService;
        private readonly QueuingDbContext _context;
        public HomeController(IQueuingService queuingService, QueuingDbContext context)
        {
            _queuingService = queuingService;
            _context = context;
        }
        public async Task<IActionResult> Index(int? departmentId = null)
        {
            var waitingListToday = await _queuingService.GetQueuesTodayByStatusAsync(QueuingStatus.Waiting);
            var skippedListToday = await _queuingService.GetQueuesTodayByStatusAsync(QueuingStatus.Skipped);
            var nowServingListToday = await _queuingService.GetQueuesTodayByStatusAsync(QueuingStatus.NowServing);
            var terminals = await _queuingService.GetAllActiveTerminalsAsync();

            var backOfficeTypeIds = await _context.DepartmentProcesses
                .Where(dp => dp.IsBackOffice && dp.Status == "ACTIVE")
                .Select(dp => dp.TerminalTypeId)
                .Distinct()
                .ToListAsync();

            terminals = terminals
                .Where(t => !backOfficeTypeIds.Contains(t.TerminalTypeId))
                .ToList();

            if (departmentId.HasValue)
            {
                terminals = terminals
                    .Where(t => t.TerminalType?.DepartmentId == departmentId.Value)
                    .ToList();

                waitingListToday = waitingListToday
                    .Where(q => q.DepartmentId == departmentId.Value)
                    .ToList();

                skippedListToday = skippedListToday
                    .Where(q => q.DepartmentId == departmentId.Value)
                    .ToList();

                nowServingListToday = nowServingListToday
                    .Where(q => q.DepartmentId == departmentId.Value)
                    .ToList();
            }

            var allQueuesForReleasing = waitingListToday.Concat(nowServingListToday).ToList();

            if (departmentId == 2)
            {
                var backOfficeWaitingQueueIds = await _context.QueueProcesses
                    .Include(qp => qp.DepartmentProcess)
                    .Where(qp => qp.DepartmentProcess.IsBackOffice
                              && qp.DepartmentProcess.Status == "ACTIVE"
                              && (qp.Status == "WAITING" || qp.Status == QueuingStatus.NowServing))
                    .Select(qp => qp.QueueId)
                    .Distinct()
                    .ToListAsync();

                var releasingWaiting = await _context.QueueProcesses
                    .Include(qp => qp.DepartmentProcess)
                    .Include(qp => qp.Queue)
                    .Where(qp => !qp.DepartmentProcess.IsBackOffice
                              && qp.DepartmentProcess.StepOrder > 1
                              && qp.DepartmentProcess.DepartmentId == departmentId
                              && qp.DepartmentProcess.Status == "ACTIVE"
                              && (qp.Status == "WAITING" || qp.Status == QueuingStatus.NowServing
                                  || qp.Status == "IN_PROGRESS"))
                    .OrderBy(qp => qp.CreatedDatetime)
                    .Select(qp => qp.Queue)
                    .Distinct()
                    .ToListAsync();

                var step1Waiting = waitingListToday
                    .Where(q => q.Status == QueuingStatus.Waiting
                             && !backOfficeWaitingQueueIds.Contains(q.Id)
                             && !releasingWaiting.Select(r => r.Id).Contains(q.Id))
                    .OrderBy(q => q.Id)
                    .ToList();

                var skippedQueues = skippedListToday
                    .OrderBy(q => q.Id)
                    .ToList();

                return View(new MonitorViewModel
                {
                    Terminals = terminals,
                    WaitingList = step1Waiting,
                    ReleasingList = releasingWaiting,
                    SkippedList = skippedQueues,
                    DepartmentId = departmentId
                });
            }

            var standardWaiting = waitingListToday
                .Where(q => q.Status == QueuingStatus.Waiting)
                .OrderBy(q => q.Id)
                .ToList();

            var filteredWaitingList = standardWaiting
                .Concat(skippedListToday)
                .ToList();

            return View(new MonitorViewModel
            {
                Terminals = terminals,
                WaitingList = filteredWaitingList,
                ReleasingList = new List<Queue>(),
                SkippedList = new List<Queue>(),
                DepartmentId = departmentId
            });
        }
    }
}