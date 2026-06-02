namespace Queuing.DataAccessLayer.ViewModels
{
    public class DepartmentProcessDto
    {
        public List<int> TerminalTypeIds { get; set; } = new();
        public string ProcessName { get; set; } = null!;

        public int StepOrder { get; set; }

        public bool IsPassThrough { get; set; } = true;

        public bool IsBackOffice { get; set; } = false;

    }
}
