using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace GameMateAPI.Domain.Entities;

public class ApplicationRole : IdentityRole<Guid>
{
    public int RoleId { get; set; }

    public bool IsActive { get; set; }
}
