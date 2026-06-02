using Queuing.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Queuing.Interface
{
    public interface ITerminalService
    {
        Task<List<Terminal>> GetAllActiveTerminalsAsync();
        Task<Terminal> GetTerminalByIdAsync(int terminalId);
        Task<List<Terminal>> GetAvailableTerminalsForUserAsync(int userId);
    }
}