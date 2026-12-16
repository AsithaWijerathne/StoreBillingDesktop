# subcounter

**subcounter** (`StoreBillingDesktop`) is an offline-first desktop Point-of-Sale (POS) and inventory management system built with **Avalonia UI**, **.NET 10**, **CommunityToolkit.Mvvm**, and **Entity Framework Core + SQLite**.

---

## Features

- **Role-Based PIN Lock Screen**: Separate **Admin** (`1234`) and **Cashier** (`0000`) access levels.
- **Checkout & Billing Register**:
  - Barcode scanner and manual product entry with live inventory search.
  - **Multi-Batch (MRP / Expiry) Selection**: Automatically prompts to choose between active batches sharing a barcode using arrow keys (`↑`/`↓` + `Enter`) or mouse click.
  - **Unit-Aware Quantities**: Supports `Unit`, `Kg` / `g`, and `L` / `ml` with automatic base-unit conversion, live line-total preview, and instant unit switching.
  - **Discounts, Tax & Loyalty**: Configurable percentage discounts, VAT/tax, cash tendered & change due calculation, and phone-based customer loyalty points.
  - **Parked Bills**: Suspend active bills to `parked_bills.json` and resume or cancel them later (automatically returning reserved stock).
  - **Receipt Preview**: Monospaced receipt summary after sale completion.
- **Inventory & Batch Management**:
  - Dedicated Inventory tab and quick-add modal with barcode auto-fill for existing products.
  - Merges stock when `Barcode` + `Price` + `ExpirationDate` match, or creates a new batch automatically.
  - Persistent unit and expiration date selection across entries, with a one-click **Not Set** option (`✕`) when no expiry is needed.
  - **System Alerts**: Highlights low-stock items (`<= 5`), expired batches, and items expiring within 30 days.
- **Sales Reports & Exports**:
  - Orders grouped by calendar day with expandable line-item details, Order ID / date filtering, and CSV export to `Desktop/POS_Reports`.
- **Appearance & Database Management**:
  - **Themes**: Switch between **System Default**, **Light**, and **Dark** themes in Settings.
  - **SQLite Backup & Restore**: One-click `VACUUM INTO` backups to `Desktop/POS_Backups`, native file-picker restore, and factory reset.

---

## Keyboard Shortcuts

### Checkout Register
| Shortcut | Action |
|---|---|
| `F1` | Focus barcode scanner |
| `F2` / `Ctrl+U` | Switch unit (`Kg` ↔ `g`, `L` ↔ `ml`) on active cart item |
| `Alt+1` / `Alt+2` | Select primary unit or sub-unit on active cart item |
| `F4` | Park / suspend current bill |
| `F5` | Open parked bills |
| `F8` | Open system alerts |
| `F9` | Open payment / checkout modal |
| `Ctrl+F` | Focus live inventory search |
| `Ctrl+N` | Open new product modal (Admin) |
| `Esc` | Close active modal |

### Modals & Inventory
| Context | Shortcut | Action |
|---|---|---|
| **Quantity Prompt** | `F2` / `Ctrl+U`, `Alt+1/2`, `Enter`, `Esc` | Switch unit, confirm, or cancel |
| **Batch Selector** | `↑` / `↓`, `Enter`, `Esc` | Navigate batches, confirm, or cancel |
| **Payment Modal** | `Enter` (Phone / Cash), `Esc` | Lookup customer / finalize sale, or cancel |
| **Inventory Form / Tab** | `F1`, `F2` / `Ctrl+U`, `Alt+1/2/3`, `Enter`, `Ctrl+S` | Focus barcode, switch `Unit`/`Kg`/`L`, advance/save |

---

## Tech Stack

- **Runtime**: .NET 10 (`net10.0`)
- **UI**: Avalonia UI `11.1.3` (FluentTheme, compiled bindings)
- **MVVM**: CommunityToolkit.Mvvm `8.4.2`
- **Database**: SQLite via `Microsoft.EntityFrameworkCore.Sqlite` `10.0.11`

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)

### Run Locally
```bash
dotnet restore StoreBillingDesktop.sln
dotnet build StoreBillingDesktop.sln
dotnet run --project StoreBillingDesktop.csproj
```

> **Note**: Run from the repository root so `store_billing.db`, `settings.json`, and `parked_bills.json` resolve in the working directory.

### Publish a Release Build (Windows x64)
```bash
dotnet publish StoreBillingDesktop.csproj -c Release -r win-x64 --self-contained true -o ./publish/win-x64
```
