using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

[Table("SeriesCounter")]
public partial class SeriesCounter
{
    [Key]
    public long Id { get; set; }

    public DateOnly Date { get; set; }

    public long Counter { get; set; }

    public int TerminalTypeId { get; set; }

    [ForeignKey("TerminalTypeId")]
    [InverseProperty("SeriesCounters")]
    public virtual TerminalType TerminalType { get; set; } = null!;
}
