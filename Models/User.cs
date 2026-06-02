using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

public partial class User
{
    [Key]
    public int Id { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string? Firstname { get; set; }

    public string? Middlename { get; set; }

    public string? Lastname { get; set; }

    public int? TerminalId { get; set; }

    public int? UserLevel { get; set; }

    public int? DepartmentId { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<Queue> Queues { get; set; } = new List<Queue>();

    [ForeignKey("TerminalId")]
    [InverseProperty("Users")]
    public virtual Terminal? Terminal { get; set; }

    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }
}
