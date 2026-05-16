# quicksheet-cronck

[QuickSheet](https://github.com/cemheren/QuickSheet) extension that converts cron expressions to human-readable descriptions.

## Usage

Type in any QuickSheet cell:

```
cronck */5 * * * *       → "Every 5 minutes"
cronck 30 2 * * 1-5      → "At 02:30, on Monday through Friday"
cronck 0 9 1,15 * *      → "At 09:00, on day 1, 15"
cronck 0 0 * * 0         → "Weekly on Sunday at midnight"
cronck 0 */4 * * *       → "At :00 every 4 hours"
cronck 0 8 * * MON,WED   → "At 08:00, on Monday, Wednesday"
```

The result appears in the cell to the right.

## Features

- Standard 5-field cron: `minute hour day-of-month month day-of-week`
- Named days (`MON`, `TUE`, …) and months (`JAN`, `FEB`, …)
- Ranges (`1-5`), lists (`1,3,5`), steps (`*/5`, `10-30/5`)
- Common presets detected: `* * * * *`, `0 0 * * *`, etc.
- Zero network, zero NuGet — pure .NET 9

## Install

```
ext: github:cemheren/quicksheet-cronck
```

## Requirements

- [QuickSheet](https://github.com/cemheren/QuickSheet)
- .NET 9 SDK

## License

MIT
