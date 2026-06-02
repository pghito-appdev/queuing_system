using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

[Table("Terminal")]
public partial class Terminal
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Status { get; set; } = null!;

    public int TerminalTypeId { get; set; }

    [InverseProperty("SkippedByTerminal")]
    public virtual ICollection<Queue> QueueSkippedByTerminals { get; set; } = new List<Queue>();

    [InverseProperty("Terminal")]
    public virtual ICollection<Queue> QueueTerminals { get; set; } = new List<Queue>();

    [ForeignKey("TerminalTypeId")]
    [InverseProperty("Terminals")]
    public virtual TerminalType TerminalType { get; set; } = null!;

    [InverseProperty("Terminal")]
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
