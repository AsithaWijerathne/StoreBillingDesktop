using System;
using System.Collections.Generic;
using System.Linq;

namespace StoreBillingDesktop.Models;

public class DailySalesGroup
{
    public DateTime Date { get; set; }

    public string DateDisplay => Date.Date == DateTime.Today
        ? "Today"
        : Date.Date == DateTime.Today.AddDays(-1)
            ? "Yesterday"
            : Date.ToString("dddd, MMM dd, yyyy");

    public List<Order> Orders { get; set; } = new();

    public int OrderCount => Orders.Count;
    public decimal DailyTotal => Orders.Sum(o => o.TotalAmount);

}