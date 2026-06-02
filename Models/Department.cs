using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models
{
    public class Department
    {
        [Key]
        public int Id { get; set; }

        public string DepartmentName { get; set; } = null!;

        public string Status { get; set; } = "ACTIVE";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public virtual ICollection<Queue> Queues { get; set; } = new List<Queue>();

        public virtual ICollection<User> Users { get; set; } = new List<User>();

        public virtual ICollection<TerminalType> TerminalTypes { get; set; } = new List<TerminalType>();
    }
}
