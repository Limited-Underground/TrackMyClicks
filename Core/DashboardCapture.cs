// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
namespace TrackMyClicks.Core;

public static class DashboardCapture
{
    public static string Save(string path, string profileDirectory, Action<Stream> encode, bool overwrite = false)
    {
        string destination = Path.GetFullPath(path);
        string name = Path.GetFileName(destination);
        if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Choose a PNG file for the dashboard capture.");

        string relative = Path.GetRelativePath(profileDirectory, destination);
        if (!Path.IsPathRooted(relative) && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("Choose a location outside the activity profile.");

        string directory = Path.GetDirectoryName(destination)!;
        if (!overwrite && File.Exists(destination))
            destination = Path.Combine(directory, $"dashboard-{Guid.NewGuid():N}.png");

        string temporary = Path.Combine(directory, $".capture-{Guid.NewGuid():N}.tmp");
        // Only clean up a file we successfully created.
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            {
                encode(stream);
                stream.Flush(flushToDisk: true);
            }
            // A late collision must also respect the caller's overwrite choice.
            File.Move(temporary, destination, overwrite);
            return destination;
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }
}
