namespace MarketSimApi.Application.Simulation;

// A single stop on the speed dial: the human label and how much simulated time one tick
// compresses into. Adding a stop is just adding an entry to the preset table.
public sealed record SpeedPreset(string Label, TimeSpan Span);
