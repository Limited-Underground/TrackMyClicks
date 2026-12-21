// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
// Modified for TMC-0002: defer hidden dashboard presentation and refresh immediately on restore.
// Modified for TMC-0004: keep global controls and present secondary information through tabs.
// Modified for TMC-0005: passive startup/error paths and explicit user-only dashboard restore.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using TrackMyClicks.Core;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using Forms = System.Windows.Forms;

namespace TrackMyClicks;

public partial class MainWindow : Window
{
    private Store? store;
    private ActivityEngine engine = null!;
    private InputHooks? hooks;
    private Forms.NotifyIcon? tray;
    private readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromMilliseconds(500) };
    // Observation timestamps stay transient. Hook callbacks do no SQLite or UI work.
    private sealed record ObservedClick(Core.MouseButton Button,DateTime LocalAt,double Seconds);
    private sealed record BufferedInput(DateTime At,List<ObservedClick> Clicks,long Keys,double Distance,int Scroll);
    private List<ObservedClick> observedClicks=new();
    private readonly Queue<BufferedInput> pending=new();
    private long keys;
    private double distance;
    private int scroll;
    private DateTime bufferDay=DateTime.Now,trackingTime=DateTime.Now;
    private int ticks;
    private bool ready,closing,trackingFailed;
    private Mutex? instance;
    private string lastRender="";
    private readonly Dictionary<string,ExpansionCard> badgeViews=new(StringComparer.Ordinal);
    private readonly Dictionary<string,ExpansionCard> challengeViews=new(StringComparer.Ordinal);
    private readonly ObservableCollection<ExpansionCard> dailyChallengeViews=new();
    private readonly ObservableCollection<ExpansionCard> showcaseChallengeViews=new();
    private readonly List<RecordCard> recordViews=new();
    private readonly List<string> notices=new();
    private int factIndex;
    private double lastFactAt=double.NegativeInfinity;
    private static double MonotonicNow()=>(double)Stopwatch.GetTimestamp()/Stopwatch.Frequency;
    internal bool IsTrackingReady=>ready&&!closing;
    internal Exception? StartupFailure { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            // Initial geometry only; this does not show/activate the passive dashboard.
            var area=SystemParameters.WorkArea;
            var size=DashboardSizing.Fit(area.Width,area.Height,Width,Height,MinWidth,MinHeight);
            MinWidth=size.MinimumWidth; MinHeight=size.MinimumHeight;
            MaxWidth=size.MaximumWidth; MaxHeight=size.MaximumHeight;
            Width=size.Width; Height=size.Height;
            instance=new Mutex(true,"Local\\LimitedUnderground.TrackMyClicks.V01",out bool first);
            if(!first) { Close(); return; }
            string path=Path.GetFullPath(Environment.GetEnvironmentVariable("TRACKMYCLICKS_DATA_DIR")
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Limited Underground","TrackMyClicks"));
            Directory.CreateDirectory(path);
            store=new Store(Path.Combine(path,"activity.sqlite3"));
            engine=new ActivityEngine(store,()=>trackingTime);
            DailyChallengeCards.ItemsSource=dailyChallengeViews;
            ChallengeHistoryCards.ItemsSource=showcaseChallengeViews;
            foreach(string id in new[]{"clicks","keys","movement","scroll","cpm","streak"})
            {
                var record=engine.Insights.Records.Single(r=>r.Id==id);
                recordViews.Add(new RecordCard(id,record.Title));
            }
            PersonalRecordCards.ItemsSource=recordViews;
            Notifications.IsChecked=engine.NotificationsEnabled;
            Metric.IsChecked=engine.Metric;
            Calibration.Text=engine.PixelsPerInch.ToString(CultureInfo.CurrentCulture);
            tray=new Forms.NotifyIcon { Icon=System.Drawing.SystemIcons.Application,Text="TrackMyClicks",Visible=true };
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("Open dashboard",null,(_,_)=>Restore());
            menu.Items.Add("Pause / resume",null,(_,_)=>TogglePause());
            menu.Items.Add("Exit",null,(_,_)=>Close());
            tray.ContextMenuStrip=menu;
            tray.DoubleClick+=(_,_)=>Restore();
            // All events below follow a durable aggregate+reward commit. Batch notices per UI tick.
            engine.Insights.RecordEstablished+=r=>QueueNotice("New record: "+r.Title+" · "+RecordValue(r));
            engine.Insights.ExpandedAchievementUnlocked+=a=>QueueNotice(a.Title+" · "+a.Tier);
            engine.Insights.ChallengeCompleted+=c=>QueueNotice(c.Title+" completed · +"+c.Points+" points");
            hooks=new InputHooks();
            hooks.Click+=i=>
            {
                DateTime observedAt=PrepareInput();
                if(!engine.Paused) observedClicks.Add(new((Core.MouseButton)i,observedAt,MonotonicNow()));
            };
            hooks.Key+=()=> { PrepareInput(); if(!engine.Paused) keys++; };
            hooks.Move+=d=> { PrepareInput(); if(!engine.Paused) distance+=d; };
            hooks.Scroll+=d=> { PrepareInput(); if(!engine.Paused) scroll+=Math.Abs(d); };
            ready=true;
            IsVisibleChanged+=(_,_)=> { if(IsVisible)Render(); };
            timer.Tick+=(_,_)=>Tick();
            timer.Start();
            Render();
            ContentRendered+=(_,_)=>ScheduleCapture(path);
            StateChanged+=(_,_)=> { if(WindowState==WindowState.Minimized)Hide(); };
            SaveText.Text="Saved locally every 5 seconds · "+path;
        }
        catch(Exception ex)
        {
            StartupFailure=ex;
            Console.Error.WriteLine("TrackMyClicks could not start safely: "+ex.Message);
            Close();
        }
    }

    private BufferedInput TakeBuffer()
    {
        var batch=new BufferedInput(bufferDay,observedClicks,keys,distance,scroll);
        observedClicks=new(); keys=0; distance=0; scroll=0;
        return batch;
    }
    private DateTime PrepareInput()
    {
        DateTime now=DateTime.Now;
        if(now.Date!=bufferDay.Date)
        {
            pending.Enqueue(TakeBuffer());
            bufferDay=now;
        }
        return now;
    }
    private void Apply(BufferedInput batch)
    {
        foreach(var click in batch.Clicks)
        {
            trackingTime=click.LocalAt;
            engine.Click(click.Button,click.Seconds);
        }
        trackingTime=batch.At;
        engine.RefreshDay();
        for(long n=0;n<batch.Keys;n++) engine.KeyPress();
        engine.Move(batch.Distance);
        engine.Scroll(batch.Scroll);
    }
    private void Drain()
    {
        // Detach before applying so a storage failure cannot replay a partially applied batch.
        while(pending.TryDequeue(out var batch)) Apply(batch);
        Apply(TakeBuffer());
        trackingTime=DateTime.Now;
        bufferDay=trackingTime;
        engine.RefreshInsights();
    }
    private void Tick()
    {
        try
        {
            if(hooks?.CallbackFailure is Exception hookFailure)
                throw new IOException("Input observation failed; tracking stopped.",hookFailure);
            Drain();
            if(++ticks%10==0) engine.Save();
            Render();
            FlushNotices();
        }
        catch(Exception ex)
        {
            StopTracking(ex);
        }
    }
    private void StopTracking(Exception ex)
    {
        trackingFailed=true;engine.Paused=true;timer.Stop();hooks?.Dispose();
        SaveText.Text="Tracking stopped: "+ex.Message;PauseButton.IsEnabled=false;
        Render();
    }

    private string Distance(double pixels)=>Meters(pixels/engine.PixelsPerInch*.0254);
    private string Meters(double meters)=>engine.Metric
        ? (meters>=1000?$"{meters/1000:N2} km":$"{meters:N1} m")
        : (meters>=1609.344?$"{meters/1609.344:N2} mi":$"{meters/.3048:N1} ft");
    private string RecordValue(PersonalRecord record)=>record.Unit switch
    {
        "pixels"=>Distance(record.Value),
        "notches"=>$"{record.Value:N1} notches",
        "clicks/min"=>$"{record.Value:N0} clicks / 60s",
        "days"=>$"{record.Value:N0} "+(record.Value==1?"day":"days"),
        "clicks"=>$"{record.Value:N0} "+(record.Value==1?"click":"clicks"),
        "presses"=>$"{record.Value:N0} "+(record.Value==1?"press":"presses"),
        _=>$"{record.Value:N0} {record.Unit}"
    };
    private string ProgressText(InsightMetric metric,double current,double target,bool completed)
    {
        double value=completed?target:Math.Min(current,target);
        return metric==InsightMetric.MovementMeters?$"{Meters(value)} / {Meters(target)}"
            : metric==InsightMetric.Scroll?$"{value:N1} / {target:N0}"
            : $"{Math.Floor(value):N0} / {target:N0}";
    }
    private string Summary()
    {
        var i=engine.Insights;
        string challenges=i.ChallengeCompletions==1?"daily challenge completed":"daily challenges completed";
        return $"{i.ExpandedAchievements.Count(a=>a.Unlocked):N0} / {ExpansionRules.Achievements.Count:N0} lifetime badges earned  ·  {i.TotalPoints:N0} points  ·  {i.ChallengeCompletions:N0} {challenges}";
    }
    private static void SyncCards(ObservableCollection<ExpansionCard> collection,IReadOnlyList<ExpansionCard> desired)
    {
        if(collection.Count==desired.Count && collection.Select(c=>c.Id).SequenceEqual(desired.Select(c=>c.Id)))return;
        collection.Clear();
        foreach(var item in desired) collection.Add(item);
    }
    private ExpansionCard ChallengeView(DailyChallenge challenge)
    {
        if(!challengeViews.TryGetValue(challenge.Id,out var card))
            challengeViews[challenge.Id]=card=new ExpansionCard(challenge.Id);
        card.Apply(challenge.Title,challenge.Description,"Daily challenges","Daily",
            ProgressText(challenge.Metric,challenge.Current,challenge.Target,challenge.Completed),
            challenge.ProgressPercent,challenge.Completed,challenge.Completed?"Completed":"In progress",
            challenge.Completed
                ?$"+{challenge.Points:N0} points · {challenge.CompletedAt:MMM d, yyyy}"
                :$"{challenge.LocalDay} · {challenge.Points:N0} points · optional",
            "#27E6AF");
        return card;
    }
    private void RenderExpansion()
    {
        var insights=engine.Insights;
        var expanded=insights.ExpandedAchievements;
        var nextTierIds=expanded.Where(a=>!a.Unlocked).GroupBy(a=>a.Category)
            .Select(g=>g.First().Id).ToHashSet(StringComparer.Ordinal);
        foreach(var achievement in expanded)
        {
            if(!badgeViews.TryGetValue(achievement.Id,out var card))
                badgeViews[achievement.Id]=card=new ExpansionCard(achievement.Id);
            var rule=ExpansionRules.Achievements.Single(r=>r.Id==achievement.Id);
            string date=achievement.Unlocked
                ? achievement.UnlockedAt.HasValue?$"Unlocked {achievement.UnlockedAt:MMM d, yyyy}"
                    :"Imported activity · original unlock date unavailable"
                :"Not earned yet";
            card.Apply(achievement.Title,achievement.Description,achievement.Category,achievement.Tier.ToString(),
                ProgressText(rule.Metric,achievement.Current,achievement.Target,achievement.Unlocked),
                achievement.ProgressPercent,achievement.Unlocked,achievement.Unlocked?"Unlocked":nextTierIds.Contains(achievement.Id)?"Next tier":"Locked",
                date,ExpansionPalette.Hex(achievement.Tier.ToString()));
        }
        if(AchievementCategoryGroups.ItemsSource is null)
            AchievementCategoryGroups.ItemsSource=badgeViews.Values.GroupBy(b=>b.Group)
                .Select(g=>new ShowcaseCategory(g.Key,g.ToArray())).ToArray();
        var current=insights.DailyChallenges.Select(ChallengeView).ToArray();
        SyncCards(dailyChallengeViews,current);
        var history=insights.CompletedChallenges.Select(ChallengeView).ToArray();
        SyncCards(showcaseChallengeViews,history);
        ChallengeHistoryEmptyText.Visibility=history.Length==0?Visibility.Visible:Visibility.Collapsed;
        foreach(var view in recordViews)
        {
            var record=insights.Records.Single(r=>r.Id==view.Id);
            view.Apply(RecordValue(record),record.Date.HasValue?$"Set {record.Date:MMM d, yyyy}":"No record yet");
        }
        StreakCurrentText.Text=$"{insights.CurrentStreak:N0} "+(insights.CurrentStreak==1?"day":"days");
        StreakLongestText.Text=$"{insights.LongestStreak:N0} "+(insights.LongestStreak==1?"day":"days");
        ClickRateText.Text=$"{insights.CurrentClicksPerMinute:N0}";
        ClickRateBestText.Text=$"{insights.HighestClicksPerMinute:N0}";
        RewardPointsText.Text=$"{insights.TotalPoints:N0}";
        double now=MonotonicNow();
        if(now-lastFactAt>=30)
        {
            FunnyFactText.Text=insights.GetFunnyFact(factIndex++);
            lastFactAt=now;
        }
        AchievementsSummaryText.Text=Summary();
        var recent=expanded.Where(a=>a.Unlocked).OrderByDescending(a=>a.UnlockedAt).FirstOrDefault();
        RecentAchievementText.Text=recent is null?"Your first milestone is ahead":$"{recent.Title} · {recent.Tier}";
        ChallengeSummaryText.Text=$"{insights.DailyChallenges.Count(c=>c.Completed)} of 3 complete · {insights.TotalPoints:N0} points";
    }
    private void Render()
    {
        if(!ready)return;
        UpdateTrayStatus();
        // Sampling, rate expiry, achievements and saving continue in Drain/Tick while hidden.
        // Only presentation is deferred; keep tray pause state current without rebuilding the view.
        if(!IsVisible || WindowState==WindowState.Minimized)
        {
            return;
        }
        if(!trackingFailed)engine.RefreshInsights();
        RenderExpansion();
        var today=engine.Today; var lifetime=engine.Lifetime;
        string signature=$"{today.LeftClicks}|{today.RightClicks}|{today.MiddleClicks}|{today.KeyPresses}|{Distance(today.DistancePixels)}|{today.ScrollUnits:N1}|{lifetime.LeftClicks}|{lifetime.RightClicks}|{lifetime.MiddleClicks}|{lifetime.KeyPresses}|{Distance(lifetime.DistancePixels)}|{lifetime.ScrollUnits:N1}|{engine.Paused}|{engine.Metric}|{trackingFailed}|{DateTime.Today:O}";
        if(signature==lastRender)return;
        lastRender=signature;
        LeftToday.Text=$"{today.LeftClicks:N0}"; LeftLifetime.Text=$"{lifetime.LeftClicks:N0}";
        RightToday.Text=$"{today.RightClicks:N0}"; RightLifetime.Text=$"{lifetime.RightClicks:N0}";
        MiddleToday.Text=$"{today.MiddleClicks:N0}"; MiddleLifetime.Text=$"{lifetime.MiddleClicks:N0}";
        KeysToday.Text=$"{today.KeyPresses:N0}"; KeysLifetime.Text=$"{lifetime.KeyPresses:N0}";
        DistanceToday.Text=Distance(today.DistancePixels); DistanceLifetime.Text=Distance(lifetime.DistancePixels);
        ScrollToday.Text=$"{today.ScrollUnits:N1}"; ScrollLifetime.Text=$"{lifetime.ScrollUnits:N1}";
        DateText.Text=DateTime.Now.ToString("dddd, MMMM d, yyyy");
        StatusText.Text=trackingFailed?"Tracking stopped":engine.Paused?"Paused":"Tracking locally";
        StatusIndicator.Fill=ExpansionPalette.Brush(trackingFailed?"#FF6F84":engine.Paused?"#FFD15B":"#27E6AF");
        StatusText.Foreground=StatusIndicator.Fill;
        PauseLabel.Text=trackingFailed?"Tracking stopped":engine.Paused?"Resume tracking":"Pause tracking";
        PauseIcon.Data=(Media.Geometry)FindResource(engine.Paused?"PlayGeometry":"PauseGeometry");
        System.Windows.Automation.AutomationProperties.SetName(PauseButton,PauseLabel.Text);
    }
    private void UpdateTrayStatus()
    {
        string text=trackingFailed?"TrackMyClicks · Stopped (open dashboard for details)":engine.Paused?"TrackMyClicks · Paused":"TrackMyClicks · Tracking";
        if(tray is not null && tray.Text!=text)tray.Text=text;
    }
    private void ShowAllClick(object sender,RoutedEventArgs e)
    {
        NavigationTabs.SelectedItem=AchievementsTab;
        AchievementsTab.Focus();
    }
    private void NavigationChanged(object sender,Controls.SelectionChangedEventArgs e)
    {
        if(ready && ReferenceEquals(e.Source,NavigationTabs))Render();
    }
    private void QueueNotice(string message) { if(engine.NotificationsEnabled)notices.Add(message); }
    private void FlushNotices()
    {
        if(notices.Count==0)return;
        var messages=notices.Distinct().ToArray();
        notices.Clear();
        if(engine.NotificationsEnabled && !closing)
            tray?.ShowBalloonTip(4000,"Every Click Counts.",string.Join("\n",messages.Take(3))
                +(messages.Length>3?$"\n+{messages.Length-3} more highlights":""),Forms.ToolTipIcon.Info);
    }
    private void TogglePause()
    {
        if(!ready || trackingFailed)return;
        try { Drain(); engine.Paused=!engine.Paused; engine.Save(); Render(); FlushNotices(); }
        catch(Exception ex) { StopTracking(ex); }
    }
    private void PauseClick(object sender,RoutedEventArgs e)=>TogglePause();
    private void TrayClick(object sender,RoutedEventArgs e) { WindowState=WindowState.Minimized; Hide(); }
    private void Restore() { Show(); WindowState=WindowState.Normal; Render(); Activate(); }
    private void SettingsChanged(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        engine.NotificationsEnabled=Notifications.IsChecked==true;
        engine.Metric=Metric.IsChecked==true;
        Render();
    }
    private void CalibrationChanged(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        if(double.TryParse(Calibration.Text,out double ppi)&&double.IsFinite(ppi)&&ppi>=1&&ppi<=10000)
            engine.PixelsPerInch=ppi;
        Calibration.Text=engine.PixelsPerInch.ToString(CultureInfo.CurrentCulture);
        lastFactAt=double.NegativeInfinity;
        Render();
    }
    private void CalibrationStepClick(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        CalibrationChanged(Calibration,e);
        int step=int.Parse((string)((Controls.Button)sender).Tag,CultureInfo.InvariantCulture);
        Calibration.Text=Math.Clamp(engine.PixelsPerInch+step,1,10000).ToString(CultureInfo.CurrentCulture);
        CalibrationChanged(Calibration,e);
    }
    private void ScheduleCapture(string profileDirectory)
    {
        var args=Environment.GetCommandLineArgs();
        string? capture=args.FirstOrDefault(a=>a.StartsWith("--capture=",StringComparison.Ordinal));
        if(capture==null)return;
        bool overwrite=args.Contains("--overwrite-capture");
        var shot=new DispatcherTimer { Interval=TimeSpan.FromSeconds(2) };
        shot.Tick+=(_,_)=> {
            shot.Stop();
            try
            {
                var surface=(FrameworkElement)Content;
                var dpi=Media.VisualTreeHelper.GetDpi(this);
                var bitmap=new Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(surface.ActualWidth*dpi.DpiScaleX),
                    (int)Math.Ceiling(surface.ActualHeight*dpi.DpiScaleY),dpi.PixelsPerInchX,dpi.PixelsPerInchY,Media.PixelFormats.Pbgra32);
                bitmap.Render(surface);
                var encoder=new Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(Media.Imaging.BitmapFrame.Create(bitmap));
                string saved=DashboardCapture.Save(capture[10..],profileDirectory,encoder.Save,overwrite);
                SaveText.Text="Dashboard capture saved to "+saved;
            }
            catch(Exception ex) { SaveText.Text="Dashboard capture failed: "+ex.Message; }
        };
        shot.Start();
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        if(closing)return;
        closing=true;
        timer.Stop(); hooks?.Dispose();
        try { if(ready) { if(!trackingFailed)Drain(); engine.Save(); } }
        catch(Exception ex) { Console.Error.WriteLine("Final save failed: "+ex.Message); }
        if(tray is not null) { tray.Visible=false; tray.Dispose(); }
        store?.Dispose(); instance?.Dispose();
        base.OnClosing(e);
    }
}
