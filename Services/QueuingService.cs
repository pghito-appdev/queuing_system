using Microsoft.EntityFrameworkCore;
using Queuing.Interface;
using Queuing.Models;
using Queuing.Services.Helpers.Constants;

namespace Queuing.Services
{
    public class QueuingService : IQueuingService
    {
        private readonly QueuingDbContext _context;
        public QueuingService(QueuingDbContext context)
        {
            _context = context;
        }
        public async Task<List<Queue>> GetAllQueuesAsync()
        {
            return await _context.Queues.Include(x => x.Terminal).Include(x => x.User).ToListAsync();
        }

        public async Task<List<Queue>> GetQueuesByDateAsync(DateOnly date)
        {
            return await _context.Queues.Where(x => x.Date == date).ToListAsync();
        }

        public async Task<List<Queue>> GetQueuesTodayByStatusAsync(string status)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Queues.Where(x => x.Status == status && x.Date == today).Include(x => x.SkippedByTerminal).Include(x => x.Terminal).Include(x => x.TerminalType).ToListAsync();
        }

        public async Task<Queue> GetQueuesTodayByQueueNumber(string queueNumber)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Queues.Where(x => x.QueueNo == queueNumber && x.Date == today).FirstOrDefaultAsync();
        }

        public async Task<Queue> GetQueuesTodayByQueueNumberAndTerminalId(string queueNumber, int terminalId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Queues.Where(x => x.QueueNo == queueNumber && x.Date == today && x.TerminalId == terminalId).FirstOrDefaultAsync();
        }

        public async Task<List<Terminal>> GetAllActiveTerminalsAsync()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Terminals.Where(x => x.Status == Status.Active).Include(x => x.TerminalType).Include(x => x.QueueTerminals.Where(x => x.Status == QueuingStatus.NowServing && x.Date == today)).OrderBy(x => x.Id).ToListAsync();
        }

        public async Task<Terminal> GetTerminalById(int terminalId)
        {
            return await _context.Terminals.Where(x => x.Id == terminalId).FirstOrDefaultAsync();
        }

        public void UpdateQueue(Queue queue)
        {
            _context.Queues.Update(queue);
        }

        // New: persist pending changes
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<List<Queue>> GetQueuesTodayByStatusAndTerminalTypeIdAsync(string status, int terminalTypeId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Queues.Where(x => x.Status == status && x.Date == today && x.TerminalTypeId == terminalTypeId).Include(x => x.SkippedByTerminal).Include(x => x.Terminal).ToListAsync();
        }

        public async Task<Queue> GetQueuesTodayByStatusAndTerminalIdAsync(string status, int terminalId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _context.Queues.Where(x => x.Status == status && x.Date == today && x.TerminalId == terminalId).Include(x => x.SkippedByTerminal).Include(x => x.Terminal).FirstOrDefaultAsync();
        }
    }
}
