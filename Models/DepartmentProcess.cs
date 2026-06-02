using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models
{
    public class DepartmentProcess
    {
        [Key]
        public int Id { get; set; }

        public int DepartmentId { get; set; }
        public int TerminalTypeId { get; set; }
        public string ProcessName { get; set; } = null!;

        /// <summary>Order of this step within the department workflow (1-based).</summary>
        public int StepOrder { get; set; }

        public bool IsPassThrough { get; set; } = true;

        /// <summary>1 = Active, 0 = Inactive</summary>
        public string Status { get; set; } = "ACTIVE";

        public bool IsBackOffice { get; set; } = false;

        [ForeignKey("DepartmentId")]
        public virtual Department Department { get; set; } = null!;

        [ForeignKey("TerminalTypeId")]
        public virtual TerminalType TerminalType { get; set; } = null!;

        public virtual ICollection<QueueProcess> QueueProcesses { get; set; } = new List<QueueProcess>();
    }
}
