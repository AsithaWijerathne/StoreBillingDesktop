using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBillingDesktop.Models;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Reports;

/// <summary>
/// Feature ViewModel for sales history, filtering, daily grouping, and CSV export.
/// </summary>
public sealed partial class ReportsViewModel(IOrderRepository orderRepository) : ViewModelBase
{
    private IReadOnlyList<OrderDto> _allOrders = [];

    public ObservableCollection<DailySalesGroup> GroupedSalesHistory { get; } = new();

    [ObservableProperty]
    private decimal _totalRevenue;

    [ObservableProperty]
    private int _totalOrders;

    [ObservableProperty]
    private string _reportSearchOrderId = string.Empty;

    [ObservableProperty]
    private DateTime? _reportFilterDate;

    partial void OnReportSearchOrderIdChanged(string value) => ApplyFilters();
    partial void OnReportFilterDateChanged(DateTime? value) => ApplyFilters();

    [RelayCommand]
    public async Task RefreshAsync()
    {
        _allOrders = await orderRepository.GetOrdersAsync();
        ApplyFilters();
    }

    [RelayCommand]
    public void ClearReportFilters()
    {
        ReportSearchOrderId = string.Empty;
        ReportFilterDate = null;
    }

    [RelayCommand]
    public void ExportSalesToCSV()
    {
        var exportDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "POS_Reports");
        Directory.CreateDirectory(exportDir);

        var filePath = Path.Combine(exportDir, $"sales_report_{DateTime.Now:yyyy-MM-dd_HHmmss}.csv");
        var sb = new StringBuilder();
        sb.AppendLine("OrderId,OrderDate,SubTotal,DiscountAmount,TaxAmount,TotalAmount,ItemsCount");

        foreach (var order in _allOrders)
        {
            sb.AppendLine($"{order.Id},{order.OrderDate:yyyy-MM-dd HH:mm:ss},{order.SubTotal},{order.DiscountAmount},{order.TaxAmount},{order.TotalAmount},{order.Items.Count}");
        }

        File.WriteAllText(filePath, sb.ToString());
    }

    private void ApplyFilters()
    {
        IEnumerable<OrderDto> filtered = _allOrders;

        if (!string.IsNullOrWhiteSpace(ReportSearchOrderId))
        {
            var clean = ReportSearchOrderId.Trim().TrimStart('#');
            filtered = filtered.Where(o => o.Id.ToString().Contains(clean, StringComparison.OrdinalIgnoreCase));
        }

        if (ReportFilterDate.HasValue)
        {
            var targetDate = ReportFilterDate.Value.Date;
            filtered = filtered.Where(o => o.OrderDate.Date == targetDate);
        }

        var filteredList = filtered.ToList();
        TotalOrders = filteredList.Count;
        TotalRevenue = filteredList.Sum(o => o.TotalAmount);

        GroupedSalesHistory.Clear();
        var groups = filteredList
            .GroupBy(o => o.OrderDate.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new DailySalesGroup
            {
                Date = g.Key,
                Orders = g.Select(o => new Order
                {
                    Id = o.Id,
                    OrderDate = o.OrderDate,
                    SubTotal = o.SubTotal,
                    DiscountAmount = o.DiscountAmount,
                    TaxAmount = o.TaxAmount,
                    TotalAmount = o.TotalAmount,
                    CashierEmployeeId = o.CashierEmployeeId,
                    CashierName = o.CashierName,
                    OrderItems = o.Items.Select(i => new OrderItem
                    {
                        Id = i.Id,
                        OrderId = i.OrderId,
                        ProductBarcode = i.ProductBarcode,
                        ProductName = i.ProductName,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        TotalPrice = i.TotalPrice,
                        Unit = i.Unit
                    }).ToList()
                }).ToList()
            });

        foreach (var group in groups)
        {
            GroupedSalesHistory.Add(group);
        }
    }
}
