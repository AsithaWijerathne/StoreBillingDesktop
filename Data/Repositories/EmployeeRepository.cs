using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBillingDesktop.Models;

namespace StoreBillingDesktop.Data.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IEmployeeRepository"/>.
/// </summary>
public sealed class EmployeeRepository(IDbContextFactory<AppDbContext> dbFactory) : IEmployeeRepository
{
    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Employees
            .AsNoTracking()
            .OrderByDescending(e => e.IsSuperAdmin)
            .ThenBy(e => e.FullName)
            .Select(e => ToDto(e))
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<EmployeeDto?> GetByCodeAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeCode == employeeCode, cancellationToken);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<bool> CodeExistsAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Employees.AnyAsync(e => e.EmployeeCode == employeeCode, cancellationToken);
    }

    public async Task<EmployeeDto> AddAsync(
        string fullName,
        string employeeCode,
        bool canManageInventory,
        bool canConfigureDiscounts,
        bool canManageEmployees,
        DateTime createdAt,
        CancellationToken cancellationToken = default)
    {
        var entity = new Employee
        {
            FullName = fullName,
            EmployeeCode = employeeCode,
            IsSuperAdmin = false,
            CanManageInventory = canManageInventory,
            CanConfigureDiscounts = canConfigureDiscounts,
            CanManageEmployees = canManageEmployees,
            IsActive = true,
            CreatedAt = createdAt
        };

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Employees.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public async Task<EmployeeDto?> UpdatePermissionsAsync(
        UpdateEmployeePermissionsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken);
        if (entity is null) return null;

        entity.CanManageInventory = request.CanManageInventory;
        entity.CanConfigureDiscounts = request.CanConfigureDiscounts;
        entity.CanManageEmployees = request.CanManageEmployees;
        entity.IsActive = request.IsActive;

        await db.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    private static EmployeeDto ToDto(Employee e) => new(
        e.Id,
        e.FullName,
        e.EmployeeCode,
        e.IsSuperAdmin,
        e.CanManageInventory,
        e.CanConfigureDiscounts,
        e.CanManageEmployees,
        e.IsActive,
        e.CreatedAt);
}
