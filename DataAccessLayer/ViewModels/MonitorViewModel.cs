

using Queuing.Models;

namespace Queuing.DataAccessLayer.ViewModels
{
    public class MonitorViewModel
    {
        public List<Queue> WaitingList { get; set; } = new List<Queue>();
        //public string NowCalling { get; set; } = "---";

        public List<Terminal> Terminals { get; set; } = new List<Terminal>();
        public List<Queue> ReleasingList { get; set; } = new();
        public List<Queue> SkippedList { get; set; } = new();
        public int? DepartmentId { get; set; }

    }
}
