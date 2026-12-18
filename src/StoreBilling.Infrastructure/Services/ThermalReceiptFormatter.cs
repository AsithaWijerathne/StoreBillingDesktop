using System.Text;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;

namespace StoreBilling.Infrastructure.Services;

/// <summary>
/// Formats POS receipts in 34-column thermal receipt layout.
/// </summary>
public sealed class ThermalReceiptFormatter : IReceiptFormatter
{
    public string Format(ReceiptDataDto data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==================================");
        sb.AppendLine("    ◈  S U B C O U N T E R  ◈     ");
        sb.AppendLine("            Sri Lanka             ");
        sb.AppendLine("==================================");
        sb.AppendLine($"Date: {data.OrderDate:yyyy-MM-dd hh:mm tt}");
        if (!string.IsNullOrWhiteSpace(data.CashierName))
        {
            sb.AppendLine($"Cashier: {data.CashierName}");
        }
        sb.AppendLine("----------------------------------");

        foreach (var line in data.Lines)
        {
            sb.AppendLine(line.ProductName);
            var qtyLabel = $"{line.BaseQuantity:0.###} {line.BaseUnit}";
            sb.AppendLine($"  {qtyLabel} x {line.UnitPrice:N2}".PadRight(22) + $"Rs. {line.LineTotal:N2}");
        }

        sb.AppendLine("----------------------------------");
        sb.AppendLine("SUBTOTAL:".PadRight(22) + $"Rs. {data.SubTotal:N2}");

        if (data.DiscountAmount > 0m)
        {
            sb.AppendLine($"DISCOUNT ({data.DiscountPercentage}%):".PadRight(22) + $"-Rs. {data.DiscountAmount:N2}");
        }

        if (data.TaxAmount > 0m)
        {
            sb.AppendLine($"TAX ({data.TaxPercentage}%):".PadRight(22) + $"+Rs. {data.TaxAmount:N2}");
        }

        sb.AppendLine("----------------------------------");
        sb.AppendLine("GRAND TOTAL:".PadRight(22) + $"Rs. {data.GrandTotal:N2}");
        sb.AppendLine("CASH TENDERED:".PadRight(22) + $"Rs. {data.AmountTendered:N2}");
        sb.AppendLine("CHANGE DUE:".PadRight(22) + $"Rs. {data.ChangeDue:N2}");
        sb.AppendLine("----------------------------------");

        if (!string.IsNullOrWhiteSpace(data.CustomerPhone))
        {
            sb.AppendLine($"Loyalty Member: {data.CustomerPhone}");
            sb.AppendLine($"Points Earned: {data.PointsEarned}");
            sb.AppendLine($"Total Points: {data.CustomerTotalPoints}");
            sb.AppendLine("----------------------------------");
        }

        sb.AppendLine("     Thank you for shopping!      ");
        return sb.ToString();
    }
}
