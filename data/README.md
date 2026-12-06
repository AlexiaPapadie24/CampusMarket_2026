# Synthetic training data

`synthetic-sales.csv` is **SYNTHETIC**: it was generated for the CampusMarket demo and is not
real market data. The file contains 1,500 rows with the columns expected by
`tools/CampusMarket.ModelTrainer`:

| Column | Meaning |
|--------|---------|
| `Category` | Listing category |
| `Condition` | New, Good or Worn |
| `AgeInMonths` | Product age in months |
| `ListPrice` | Price when the item was new / original listing price |
| `SoldPrice` | Label: price the item actually sold for |

The generator uses a deterministic random seed, category price ranges, condition multipliers,
age depreciation and noise. Because the model sees the same features that generated the data, the
training metrics prove that the pipeline works; they must not be presented as real-world accuracy.
Retrain on exported real sales (see the README section 9.3) before drawing conclusions about the
model's quality.
