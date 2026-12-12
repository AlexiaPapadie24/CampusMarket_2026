# Price-model training data

## `synthetic-sales.csv`

**SYNTHETIC.** It was generated for the CampusMarket cold start and is not real market data. It contains
1,500 rows with the columns expected by the trainer:

| Column | Meaning |
|--------|---------|
| `Category` | Listing category |
| `Condition` | New, Good or Worn |
| `AgeInMonths` | Product age in months |
| `ListPrice` | Price when the item was new / original listing price |
| `SoldPrice` | Label: price the item actually sold for |

It is only used as a bootstrap when a database does not have enough real sold rows yet:

```bash
dotnet run --project tools/CampusMarket.ModelTrainer -- \
  --db src/CampusMarket.Api/campusmarket.db \
  --data data/synthetic-sales.csv
```

## `demo-sales.csv`

A readable export of the 1,200 demo sales shipped inside
`src/CampusMarket.Api/campusmarket-demo.db`. The rows have `Status = Sold` and a non-null `SoldPrice`;
they were generated to exercise the real-sales pipeline because the live database has no sold
listings. **They are demo values, not market research.**

The trainer reads the SQLite database directly, so the canonical source is the demo database, not
this CSV. The CSV exists only to make the demo data easy to inspect in a diff or a spreadsheet.

## Real sales

A real sale is a `Listings` row with `Status = Sold`, a non-null `SoldPrice`, a positive
`OriginalPrice` and a valid age. The trainer reads those rows directly:

```bash
dotnet run --project tools/CampusMarket.ModelTrainer -- \
  --db src/CampusMarket.Api/campusmarket.db \
  --min-real-sales 50
```

`data/real-sales.csv` is git-ignored because a production export may contain private sales data.
