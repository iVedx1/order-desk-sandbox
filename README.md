# OrderDesk

OrderDesk is a small order-tracking app for Cedar Valley Supply Co., a fictional
industrial supplier. It's a .NET 10 console app backed by a SQLite file. You can
list and add orders, look at one order line by line, and run two sales reports.

## Folder layout

```
OrderDesk.sln
src/
  OrderDesk.Cli/        Console entry point (Program.cs) and the commands
  OrderDesk.Core/       Business logic, no database code
    Orders/             Order, OrderLine, Product, OrderService, OrderTotals
    Customers/          Customer and its repository interface
    Reports/            Daily sales and top customers
  OrderDesk.Data/       SQLite data access with plain SQL (Microsoft.Data.Sqlite)
    sql/schema.sql      Tables and indexes
    sql/seed.sql        Sample customers, products and orders
tests/
  OrderDesk.Tests/      xUnit tests
data/                   orderdesk.db is created here on first run (not in git)
```

## Requirements

The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check with
`dotnet --version`. The commands below work the same on Windows (PowerShell or
cmd) and macOS. Run them from the repository root.

## Build and test

```
dotnet build
dotnet test
```

## Run

```
dotnet run --project src/OrderDesk.Cli -- list-orders
dotnet run --project src/OrderDesk.Cli -- show-order 12
dotnet run --project src/OrderDesk.Cli -- add-order 3 6:2 11:4
dotnet run --project src/OrderDesk.Cli -- report daily-sales
dotnet run --project src/OrderDesk.Cli -- report top-customers
```

`add-order` takes a customer id, then one or more `productId:quantity` pairs.
Customers are numbered 1 to 15 and products 1 to 25.

The first run creates `data/orderdesk.db` from `schema.sql` and `seed.sql`. To
start over with fresh sample data, delete that file.

To look at the data directly, open `data/orderdesk.db` in any SQLite tool, such as
DB Browser for SQLite or the `sqlite3` command line.
