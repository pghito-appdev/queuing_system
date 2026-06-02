using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models
{
    public class QueueProcess
    {
        [Key]
        public long Id { get; set; }

        public long QueueId { get; set; }
        public int DepartmentProcessId { get; set; }
        public int? TerminalId { get; set; }
        public int? UserId { get; set; }
        public string Status { get; set; } = "WAITING";

        [Column(TypeName = "timestamp without time zone")]
        public DateTime? StartTime { get; set; }

        [Column(TypeName = "timestamp without time zone")]
        public DateTime? EndTime { get; set; }

        [Column(TypeName = "timestamp without time zone")]
        public DateTime CreatedDatetime { get; set; } = DateTime.UtcNow;

        [ForeignKey("QueueId")]
        public virtual Queue Queue { get; set; } = null!;

        [ForeignKey(nameof(DepartmentProcessId))]
        public virtual DepartmentProcess DepartmentProcess { get; set; } = null!;

        [ForeignKey("TerminalId")]
        public virtual Terminal? Terminal { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }
}
