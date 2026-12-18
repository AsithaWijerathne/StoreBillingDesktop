using System;

namespace StoreBillingDesktop.Models;

public class Employee
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Unique 8-digit numeric ID used by the employee to log in.
    /// </summary>
    public string EmployeeCode { get; set; } = string.Empty;

    public bool IsSuperAdmin { get; set; }

    public bool CanManageInventory { get; set; }

    public bool CanConfigureDiscounts { get; set; }

    public bool CanManageEmployees { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
