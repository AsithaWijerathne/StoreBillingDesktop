using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Application.UseCases.Auth;
using StoreBilling.Application.UseCases.Billing;
using StoreBilling.Application.UseCases.Employees;
using StoreBilling.Application.UseCases.Inventory;
using StoreBilling.Infrastructure.Services;

namespace StoreBilling.Tests.Application;

public class UseCasesTests
{
    [Fact]
    public async Task AuthenticatePin_ReturnsExpectedRoles()
    {
        var useCase = new AuthenticatePinUseCase(new PinAuthService());

        var admin = await useCase.ExecuteAsync("12345678");
        var cashier = await useCase.ExecuteAsync("0000");
        var invalid = await useCase.ExecuteAsync("99999999");

        Assert.True(admin.IsSuccess && admin.Value.IsAdmin && admin.Value.IsSuperAdmin);
        Assert.True(cashier.IsSuccess && !cashier.Value.IsAdmin);
        Assert.True(invalid.IsFailure);
    }

    [Fact]
    public async Task CreateEmployee_GeneratesUniqueEightDigitCode()
    {
        var repo = new FakeEmployeeRepository();
        var useCase = new CreateEmployeeUseCase(repo, new FakeClock(new DateTime(2026, 12, 18)));

        var result = await useCase.ExecuteAsync(new CreateEmployeeRequestDto("Nimal Perera", true, false, false));

        Assert.True(result.IsSuccess);
        Assert.Equal(8, result.Value.EmployeeCode.Length);
        Assert.True(int.TryParse(result.Value.EmployeeCode, out _));
        Assert.True(result.Value.CanManageInventory);
        Assert.False(result.Value.CanConfigureDiscounts);
    }

    [Fact]
    public async Task UpdateEmployeePermissions_PreventsDeactivatingSuperAdmin()
    {
        var repo = new FakeEmployeeRepository();
        var useCase = new UpdateEmployeePermissionsUseCase(repo);

        var result = await useCase.ExecuteAsync(new UpdateEmployeePermissionsRequestDto(1, true, true, true, IsActive: false));

        Assert.True(result.IsFailure);
        Assert.Equal("Employee.CannotDeactivateSuperAdmin", result.Error.Code);
    }

    [Fact]
    public async Task CheckoutOrder_CreatesOrderAwardsLoyaltyAndFormatsReceipt()
    {
        var orderRepo = new FakeOrderRepository();
        var customerRepo = new FakeCustomerRepository(new CustomerDto(7, "0771234567", "Alex", 10));
        var useCase = new CheckoutOrderUseCase(
            orderRepo,
            customerRepo,
            new FakeUnitOfWork(),
            new ThermalReceiptFormatter(),
            new FakeClock(new DateTime(2026, 12, 18, 13, 30, 0)));

        var request = new CheckoutRequestDto(
            [new CartLineDto(1, "111", "Rice", 200m, 2m, "Kg", 400m)],
            DiscountPercentage: 0m,
            IsDiscountEnabled: false,
            TaxPercentage: 0m,
            IsTaxEnabled: false,
            IsLoyaltyEnabled: true,
            AmountTendered: 500m,
            CustomerId: 7,
            CashierEmployeeId: 2,
            CashierName: "Nimal Perera");

        var result = await useCase.ExecuteAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(400m, result.Value.GrandTotal);
        Assert.Equal(100m, result.Value.ChangeDue);
        Assert.Equal(4, result.Value.PointsEarned);
        Assert.Equal(14, result.Value.CustomerTotalPoints);
        Assert.Contains("Rice", result.Value.ReceiptText);
        Assert.Contains("Cashier: Nimal Perera", result.Value.ReceiptText);
    }

    [Fact]
    public async Task CheckoutOrder_FailsWhenCashTenderedIsInsufficient()
    {
        var useCase = new CheckoutOrderUseCase(
            new FakeOrderRepository(),
            new FakeCustomerRepository(null),
            new FakeUnitOfWork(),
            new ThermalReceiptFormatter(),
            new FakeClock(DateTime.Now));

        var request = new CheckoutRequestDto(
            [new CartLineDto(1, "111", "Rice", 200m, 2m, "Kg", 400m)],
            0m, false, 0m, false, false,
            AmountTendered: 300m,
            CustomerId: null);

        var result = await useCase.ExecuteAsync(request);

        Assert.True(result.IsFailure);
        Assert.Equal("Checkout.InsufficientPayment", result.Error.Code);
    }

    [Fact]
    public async Task SaveProductBatch_MergesWhenMatchingBatchExists()
    {
        var existing = new ProductDto(5, "888", "Sugar", 180m, 10m, null, "Kg");
        var repo = new FakeProductRepository([existing]);
        var useCase = new SaveProductBatchUseCase(repo);

        var result = await useCase.ExecuteAsync(
            new SaveProductRequestDto("888", "White Sugar", 180m, 5m, null, "Kg"));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.MergedIntoExistingBatch);
        Assert.Equal(15m, result.Value.Batch.StockQuantity);
    }

    private sealed class FakeClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now.ToUniversalTime();
        public DateTime LocalNow => now;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
            => action(cancellationToken);
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Task<int> CreateOrderAsync(
            DateTime orderDate,
            BillingTotalsDto totals,
            IReadOnlyList<CartLineDto> lines,
            int? cashierEmployeeId = null,
            string cashierName = "",
            CancellationToken cancellationToken = default)
            => Task.FromResult(101);

        public Task<IReadOnlyList<OrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OrderDto>>([]);
    }

    private sealed class FakeEmployeeRepository : IEmployeeRepository
    {
        private readonly List<EmployeeDto> _employees =
        [
            new(1, "Super Admin", "12345678", true, true, true, true, true, new DateTime(2026, 12, 18))
        ];

        public Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeDto>>(_employees);

        public Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(_employees.FirstOrDefault(e => e.Id == id));

        public Task<EmployeeDto?> GetByCodeAsync(string employeeCode, CancellationToken cancellationToken = default)
            => Task.FromResult(_employees.FirstOrDefault(e => e.EmployeeCode == employeeCode));

        public Task<bool> CodeExistsAsync(string employeeCode, CancellationToken cancellationToken = default)
            => Task.FromResult(_employees.Any(e => e.EmployeeCode == employeeCode));

        public Task<EmployeeDto> AddAsync(
            string fullName,
            string employeeCode,
            bool canManageInventory,
            bool canConfigureDiscounts,
            bool canManageEmployees,
            DateTime createdAt,
            CancellationToken cancellationToken = default)
        {
            var dto = new EmployeeDto(_employees.Count + 1, fullName, employeeCode, false, canManageInventory, canConfigureDiscounts, canManageEmployees, true, createdAt);
            _employees.Add(dto);
            return Task.FromResult(dto);
        }

        public Task<EmployeeDto?> UpdatePermissionsAsync(UpdateEmployeePermissionsRequestDto request, CancellationToken cancellationToken = default)
        {
            var idx = _employees.FindIndex(e => e.Id == request.EmployeeId);
            if (idx < 0) return Task.FromResult<EmployeeDto?>(null);
            _employees[idx] = _employees[idx] with
            {
                CanManageInventory = request.CanManageInventory,
                CanConfigureDiscounts = request.CanConfigureDiscounts,
                CanManageEmployees = request.CanManageEmployees,
                IsActive = request.IsActive
            };
            return Task.FromResult<EmployeeDto?>(_employees[idx]);
        }
    }

    private sealed class FakeCustomerRepository(CustomerDto? customer) : ICustomerRepository
    {
        private CustomerDto? _customer = customer;

        public Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(_customer?.Id == id ? _customer : null);

        public Task<CustomerDto?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
            => Task.FromResult(_customer?.PhoneNumber == phoneNumber ? _customer : null);

        public Task<CustomerDto> CreateAsync(string phoneNumber, CancellationToken cancellationToken = default)
        {
            _customer = new CustomerDto(1, phoneNumber, "Valued Customer", 0);
            return Task.FromResult(_customer);
        }

        public Task<int?> AddLoyaltyPointsAsync(int customerId, int pointsToAdd, CancellationToken cancellationToken = default)
        {
            if (_customer is null || _customer.Id != customerId) return Task.FromResult<int?>(null);
            _customer = _customer with { LoyaltyPoints = _customer.LoyaltyPoints + pointsToAdd };
            return Task.FromResult<int?>(_customer.LoyaltyPoints);
        }
    }

    private sealed class FakeProductRepository(List<ProductDto> items) : IProductRepository
    {
        public Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProductDto>>(items);
        public Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(items.FirstOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<ProductDto>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProductDto>>(items.Where(x => x.Barcode == barcode).ToList());

        public Task<ProductDto?> FindMatchingBatchAsync(string barcode, decimal price, DateTime? expirationDate, CancellationToken cancellationToken = default)
            => Task.FromResult(items.FirstOrDefault(x => x.Barcode == barcode && x.Price == price && x.ExpirationDate == expirationDate));

        public Task<ProductDto> AddBatchAsync(SaveProductRequestDto request, CancellationToken cancellationToken = default)
        {
            var created = new ProductDto(items.Count + 1, request.Barcode, request.Name, request.Price, request.Quantity, request.ExpirationDate, request.BaseUnit);
            items.Add(created);
            return Task.FromResult(created);
        }

        public Task AddStockToBatchAsync(int productId, string updatedName, string baseUnit, decimal quantityToAdd, CancellationToken cancellationToken = default)
        {
            var idx = items.FindIndex(x => x.Id == productId);
            if (idx >= 0)
            {
                items[idx] = items[idx] with { Name = updatedName, BaseUnit = baseUnit, StockQuantity = items[idx].StockQuantity + quantityToAdd };
            }
            return Task.CompletedTask;
        }

        public Task<bool> TryDeductStockAsync(int productId, decimal quantity, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task RestoreStockAsync(int productId, string? fallbackBarcode, decimal quantity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteBatchAsync(int productId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
