using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Formats a completed order into printable receipt text.
/// </summary>
public interface IReceiptFormatter
{
    string Format(ReceiptDataDto receiptData);
}
