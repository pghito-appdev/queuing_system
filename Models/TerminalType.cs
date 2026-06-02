using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

public partial class TerminalType
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Prefix { get; set; } = null!;

    public string Description { get; set; } = null!;

    public int? DepartmentId { get; set; }

    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }

    [InverseProperty("TerminalType")]
    public virtual ICollection<Queue> Queues { get; set; } = new List<Queue>();

    [InverseProperty("TerminalType")]
    public virtual ICollection<SeriesCounter> SeriesCounters { get; set; } = new List<SeriesCounter>();

    [InverseProperty("TerminalType")]
    public virtual ICollection<Terminal> Terminals { get; set; } = new List<Terminal>();
}
