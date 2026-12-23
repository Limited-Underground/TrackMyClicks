// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
namespace TrackMyClicks;
// Modified for TMC-0005: tray-first lifetime, with explicit shutdown after user Exit/Close.
public partial class App : System.Windows.Application
{
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        var tracker=new MainWindow();
        if(!tracker.IsTrackingReady)
        {
            Shutdown(tracker.StartupFailure is null?0:1);
            return;
        }
        MainWindow=tracker;
        tracker.Closed+=(_,_)=>Shutdown();
        // NotifyIcon is ready. Only its Open dashboard/double-click handlers call Restore.
    }
}
