using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

[Table("Queue")]
public partial class Queue
{
    [Key]
    public long Id { get; set; }

    public string QueueNo { get; set; } = null!;

    public string? CalledBy { get; set; }

    [Column(TypeName = "timestamp without time zone")]
    public DateTime? StartTime { get; set; }

    [Column(TypeName = "timestamp without time zone")]
    public DateTime? Endtime { get; set; }

    public DateOnly Date { get; set; }

    public string Status { get; set; } = null!;

    public int? TerminalId { get; set; }

    [Column(TypeName = "timestamp without time zone")]
    public DateTime? CreatedDatetime { get; set; }

    public int? SkippedByTerminalId { get; set; }

    public int? TerminalTypeId { get; set; }

    public int? UserId { get; set; }

    public int? DepartmentId { get; set; }

    [ForeignKey("SkippedByTerminalId")]
    [InverseProperty("QueueSkippedByTerminals")]
    public virtual Terminal? SkippedByTerminal { get; set; }

    [ForeignKey("TerminalId")]
    [InverseProperty("QueueTerminals")]
    public virtual Terminal? Terminal { get; set; }

    [ForeignKey("TerminalTypeId")]
    [InverseProperty("Queues")]
    public virtual TerminalType? TerminalType { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Queues")]
    public virtual User? User { get; set; }

    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }

    public virtual ICollection<QueueProcess> QueueProcesses { get; set; } = new List<QueueProcess>();
}
