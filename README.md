# Donation Box Sorting Caps

Sort a synthetic donation manifest into accepted categories under count caps and show deferred items.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

## Input and rules

Use `categories` to supply a list of unique category names and their nonnegative item caps. Entries in `donations` have a unique `id`, a case-sensitive `category`, and a positive integer `quantity`.

The sorter allocates items in input order and splits a box if only part of it fits. Unrecognized categories are deferred with their own reason. The report shows accepted and deferred quantities for every box, plus cap, usage, and remaining space by category. Counts use signed 64-bit integers.

The included manifest is synthetic.


## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.
