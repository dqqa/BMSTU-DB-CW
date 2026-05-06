using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Admin;

public sealed class StaffRoleUpdateViewModel
{
    public long UserId { get; set; }

    public string? Login { get; set; }

    public long? ManagersStoreId { get; set; }

    [Required]
    public StaffTargetRole TargetRole { get; set; }

    public long? StoreId { get; set; }
}
