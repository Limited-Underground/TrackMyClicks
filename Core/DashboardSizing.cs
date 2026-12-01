// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
// TMC-0004: host-testable initial dashboard sizing; no window or monitor access here.
namespace TrackMyClicks.Core;

public readonly record struct DashboardWindowSize(double Width, double Height,
    double MinimumWidth, double MinimumHeight, double MaximumWidth, double MaximumHeight);

public static class DashboardSizing
{
    public static DashboardWindowSize Fit(double availableWidth, double availableHeight,
        double preferredWidth, double preferredHeight, double minimumWidth, double minimumHeight)
    {
        static void Validate(double value, string name)
        {
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name, "Configured dimensions must be finite and positive.");
        }
        Validate(preferredWidth, nameof(preferredWidth)); Validate(preferredHeight, nameof(preferredHeight));
        Validate(minimumWidth, nameof(minimumWidth)); Validate(minimumHeight, nameof(minimumHeight));
        // A background tracker must still start when display metrics are unavailable.
        double maxWidth = double.IsFinite(availableWidth) && availableWidth > 0 ? availableWidth : double.PositiveInfinity;
        double maxHeight = double.IsFinite(availableHeight) && availableHeight > 0 ? availableHeight : double.PositiveInfinity;
        double minWidth = Math.Min(minimumWidth, maxWidth), minHeight = Math.Min(minimumHeight, maxHeight);
        return new(Math.Clamp(preferredWidth, minWidth, maxWidth), Math.Clamp(preferredHeight, minHeight, maxHeight),
            minWidth, minHeight, maxWidth, maxHeight);
    }
}
