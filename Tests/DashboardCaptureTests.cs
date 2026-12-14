// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
using TrackMyClicks.Core;

static class DashboardCaptureTests
{
    public static void Run(string root, Action<bool,string> assert)
    {
        string profile = Directory.CreateDirectory(Path.Combine(root, "profile")).FullName;
        string directory = Directory.CreateDirectory(Path.Combine(root, "profile-output")).FullName;
        string path = Path.Combine(directory, "dashboard.PNG");
        bool NoTemporaryFiles() => !Directory.EnumerateFiles(directory, "*.tmp").Any();
        static void Encode(Stream stream) => stream.Write("complete"u8);

        string saved = DashboardCapture.Save(path, profile, Encode);
        assert(saved == path && File.ReadAllText(path) == "complete", "new capture uses the selected PNG path");
        string next = DashboardCapture.Save(path, profile, stream => stream.WriteByte(1));
        assert(Path.GetDirectoryName(next) == directory && next != path && File.ReadAllBytes(next).SequenceEqual(new byte[] { 1 })
            && File.ReadAllText(path) == "complete", "existing capture gets a fresh sibling by default");

        bool failed = false;
        try
        {
            DashboardCapture.Save(path, profile, stream =>
            {
                stream.Write("partial"u8);
                throw new IOException("Simulated encoder failure");
            }, overwrite: true);
        }
        catch (IOException) { failed = true; }
        assert(failed && File.ReadAllText(path) == "complete" && NoTemporaryFiles(), "failed encoding preserves the original and cleans up");

        failed = false;
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            try { DashboardCapture.Save(path, profile, stream => stream.Write("locked"u8), overwrite: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failed = true; }
        }
        assert(failed && File.ReadAllText(path) == "complete" && NoTemporaryFiles(), "failed replacement leaves no staging file");
        DashboardCapture.Save(path, profile, stream => stream.Write("new"u8), overwrite: true);
        assert(File.ReadAllText(path) == "new" && NoTemporaryFiles(), "explicit overwrite publishes the complete replacement");

        string late = Path.Combine(directory, "late.png");
        failed = false;
        try
        {
            DashboardCapture.Save(late, profile, stream => { Encode(stream); File.WriteAllText(late, "other"); });
        }
        catch (IOException) { failed = true; }
        assert(failed && File.ReadAllText(late) == "other" && NoTemporaryFiles(), "no silent overwrite if a file appears during encoding");

        foreach (string target in new[] { "activity.sqlite3", "activity.sqlite3-wal", "activity.sqlite3-shm",
            "activity.sqlite3-journal", "activity.sqlite3.pre-v03-example.bak", "activity.sqlite3:stream.png", "capture.png" })
        {
            bool rejected = false;
            try
            {
                DashboardCapture.Save(Path.Combine(directory, "..", "PROFILE", target), profile,
                    _ => throw new Exception("Profile capture reached the encoder"), overwrite: true);
            }
            catch (ArgumentException) { rejected = true; }
            assert(rejected && !Directory.EnumerateFiles(profile).Any(), "profile output rejected for " + target);
        }
    }
}
