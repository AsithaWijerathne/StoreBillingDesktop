using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;
using StoreBilling.Domain.Services;

namespace StoreBilling.Application.UseCases.Billing;

/// <summary>
/// Completes a POS sale atomically: calculates totals, creates the order, awards loyalty points, and formats the receipt.
/// </summary>
public sealed class CheckoutOrderUseCase(
    IOrderRepository orderRepository,
    ICustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    IReceiptFormatter receiptFormatter,
    IClock clock)
{
    public async Task<Result<CheckoutResultDto>> ExecuteAsync(
        CheckoutRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.Lines.Count == 0)
        {
            return Result.Failure<CheckoutResultDto>(
                Error.Validation("Checkout.EmptyCart", "Cannot complete checkout with an empty bill."));
        }

        var domainLines = request.Lines
            .Select(l => new BillingLineInput(l.UnitPrice, l.BaseQuantity))
            .ToList();

        var totals = BillingCalculator.Calculate(
            domainLines,
            request.DiscountPercentage,
            request.IsDiscountEnabled,
            request.TaxPercentage,
            request.IsTaxEnabled);

        if (request.AmountTendered < totals.GrandTotal)
        {
            return Result.Failure<CheckoutResultDto>(
                Error.Validation("Checkout.InsufficientPayment", "Not enough cash tendered."));
        }

        var totalsDto = new BillingTotalsDto(
            totals.SubTotal,
            totals.DiscountAmount,
            totals.TaxAmount,
            totals.GrandTotal);

        var orderDate = clock.LocalNow;
        var pointsEarned = LoyaltyPolicy.CalculateEarnedPoints(totals.GrandTotal, request.IsLoyaltyEnabled);

        var orderId = 0;
        CustomerDto? customer = null;
        int? updatedTotalPoints = null;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            orderId = await orderRepository.CreateOrderAsync(
                orderDate,
                totalsDto,
                request.Lines,
                request.CashierEmployeeId,
                request.CashierName,
                ct);

            if (request.IsLoyaltyEnabled && request.CustomerId is int customerId)
            {
                customer = await customerRepository.GetByIdAsync(customerId, ct);
                if (customer is not null && pointsEarned > 0)
                {
                    updatedTotalPoints = await customerRepository.AddLoyaltyPointsAsync(customerId, pointsEarned, ct);
                }
                else if (customer is not null)
                {
                    updatedTotalPoints = customer.LoyaltyPoints;
                }
            }
        }, cancellationToken);

        var changeDue = request.AmountTendered - totals.GrandTotal;
        var receiptText = receiptFormatter.Format(new ReceiptDataDto(
            orderDate,
            request.Lines,
            totals.SubTotal,
            request.DiscountPercentage,
            totals.DiscountAmount,
            request.TaxPercentage,
            totals.TaxAmount,
            totals.GrandTotal,
            request.AmountTendered,
            changeDue,
            customer?.PhoneNumber,
            pointsEarned,
            updatedTotalPoints ?? 0,
            request.CashierName));

        return Result.Success(new CheckoutResultDto(
            orderId,
            totals.GrandTotal,
            changeDue,
            pointsEarned,
            updatedTotalPoints,
            receiptText));
    }
}
