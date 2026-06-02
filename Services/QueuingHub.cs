namespace Queuing.Services
{
    using Microsoft.AspNetCore.SignalR;

    public class QueuingHub : Hub
    {
        public async Task CallQueueNumber(string department, string number)
        {
            await Clients.All.SendAsync("QueueCalled", department, number);
        }
        public async Task SendInQueue(string user, string queuingNumber)
        {
            await Clients.All.SendAsync("SendInQueue", user, queuingNumber);
        }

        public async Task CallNextInQueue(int terminalId, string terminalName, string queueNumber)
        {
            await Clients.All.SendAsync("CallNextInQueue", terminalId, terminalName, queueNumber);
        }

        public async Task CallAgainQueue(int terminalId, string terminalName, string queueNumber)
        {
            await Clients.All.SendAsync("CallAgainQueue", terminalId, terminalName, queueNumber);
        }

        public async Task EndQueue(int terminalId,int userId)
        {
            await Clients.All.SendAsync("EndQueue", terminalId,userId);
        }

        public async Task SkipQueue(int terminalId)
        {
            await Clients.All.SendAsync("SkipQueue", terminalId);
        }

        public async Task UpdateSkipQueueList(int userId)
        {
            await Clients.All.SendAsync("UpdateSkipQueueList", userId);
        }

        public async Task ShowNowCalling(string queuingNumber,int userId)
        {
            await Clients.All.SendAsync("ShowNowCalling", queuingNumber, userId);
        }

        public async Task UpdateTerminalNowCalling(int terminalId, string queuingNumber)
        {
            await Clients.All.SendAsync("UpdateTerminalNowCalling", terminalId, queuingNumber);
        }

    }
}
