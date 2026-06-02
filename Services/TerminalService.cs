using Microsoft.EntityFrameworkCore;
using Queuing.Interface;
using Queuing.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Queuing.Services
{
    public class TerminalService : ITerminalService
    {
        private readonly QueuingDbContext _context;

        public TerminalService(QueuingDbContext context)
        {
            _context = context;
        }

        public async Task<List<Terminal>> GetAllActiveTerminalsAsync()
        {
            return await _context.Terminals.Where(x => x.Status == Services.Helpers.Constants.Status.Active).Include(x => x.TerminalType).ToListAsync();
        }

        public async Task<Terminal> GetTerminalByIdAsync(int terminalId)
        {
            return await _context.Terminals.FirstOrDefaultAsync(x => x.Id == terminalId);
        }

        public async Task<List<Terminal>> GetAvailableTerminalsForUserAsync(int userId)
        {
            // Get all active terminals
            var allActiveTerminals = await GetAllActiveTerminalsAsync();
            
            // Get the current user's terminal ID (if any)
            var currentUser = await _context.Users.FindAsync(userId);
            var userTerminalId = currentUser?.TerminalId;
            
            // Get terminal IDs assigned to OTHER users
            var usedTerminalIds = await _context.Users
                .Where(u => u.TerminalId.HasValue && u.Id != userId)
                .Select(u => u.TerminalId.Value)
                .Distinct()
                .ToListAsync();
            
            // Return terminals that are either:
            // 1. Not assigned to any user, OR
            // 2. Assigned to the current user
            var availableTerminals = allActiveTerminals
                .Where(t => !usedTerminalIds.Contains(t.Id))
                .ToList();
            
            return availableTerminals;
        }
    }
}