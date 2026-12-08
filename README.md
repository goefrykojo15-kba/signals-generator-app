# signals-generator-app

WPF application **SignalGenerator.App** for generating, displaying and processing signals.
The window contains only the user interface; the signal processing logic is in the library
**SignalProcessing.Core** from the repository `signals-core`.

## Contents

- Solution: `SignalGenerator.sln`
- Projects:
  - `SignalGenerator.App` (WPF application) – the window, button handlers, chart, file dialogs
  - `SignalProcessing.Core` (class library) – connected from the neighboring repository `signals-core`

## Features

- Generation of curves: sine (period, phase, amplitude), straight line (k, b), white noise (range)
- Sum and concatenation of curves (frequencies must match)
- Offline and online moving-average filters
- Detection of out-of-range fragments with markers on the chart
- Saving and loading signals and markup in CSV files

## Requirements

- .NET Framework 4.8
- NuGet package ScottPlot.WPF 5.1.59

## Related repositories

The application uses the library from the repository
https://github.com/goefrykojo15-kba/signals-core

Both repositories must be cloned into the same parent folder, next to each other, under their own names:

    <parent folder>\
    ├── signals-core\
    └── signals-generator-app\

The solution `SignalGenerator.sln` references the library project
by the relative path `..\signals-core\SignalProcessing.Core\`,
so the folder names and their location must not be changed.
If only this repository is cloned, the solution will not build.