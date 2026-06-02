using Microsoft.EntityFrameworkCore;
using Queuing.Models;

namespace Queuing.Interface
{
    public interface IQueuingService
    {
        public Task<List<Queue>> GetAllQueuesAsync();
        public Task<List<Queue>> GetQueuesByDateAsync(DateOnly date);
        public Task<List<Queue>> GetQueuesTodayByStatusAsync(string status);
        public Task<List<Queue>> GetQueuesTodayByStatusAndTerminalTypeIdAsync(string status, int terminalTypeId);
        public Task<Queue> GetQueuesTodayByQueueNumber(string queueNumber);
        public Task<Queue> GetQueuesTodayByQueueNumberAndTerminalId(string queueNumber, int terminalId);
        public Task<Queue> GetQueuesTodayByStatusAndTerminalIdAsync(string status, int terminalId);
        public Task<List<Terminal>> GetAllActiveTerminalsAsync();
        public Task<Terminal> GetTerminalById(int terminalId);
        public void UpdateQueue(Queue queue);
        public Task SaveChangesAsync();
    }
}
