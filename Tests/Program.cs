// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
using TrackMyClicks.Core;
var root=Path.Combine(AppContext.BaseDirectory,"test-data",Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var path=Path.Combine(root,"activity.db");
int checks=0;
void Assert(bool value,string name) { if(!value) throw new Exception("FAIL: "+name); checks++; Console.WriteLine("PASS: "+name); }
DashboardCaptureTests.Run(root,Assert);
DateTime now=new(2026,10,29,23,59,58);
using(var store=new Store(path))
{
    var engine=new ActivityEngine(store,()=>now);
    engine.Click(MouseButton.Left); engine.Click(MouseButton.Right); engine.Click(MouseButton.Middle); engine.KeyPress(); engine.Move(123.5); engine.Scroll(120); engine.Scroll(-60);
    Assert(engine.Today.Clicks==3 && engine.Today.LeftClicks==1 && engine.Today.RightClicks==1 && engine.Today.MiddleClicks==1,"mouse button counts");
    Assert(engine.Today.KeyPresses==1 && engine.Today.DistancePixels==123.5 && engine.Today.ScrollUnits==1.5,"keyboard, movement, bidirectional scroll magnitude");
    engine.Move(double.NaN); engine.Move(double.PositiveInfinity); engine.Move(-2);
    Assert(engine.Today.DistancePixels==123.5,"invalid movement ignored");
    engine.Paused=true; engine.Click(MouseButton.Left); engine.KeyPress(); engine.Move(55); engine.Scroll(120);
    Assert(engine.Today.Clicks==3 && engine.Today.KeyPresses==1 && engine.Today.DistancePixels==123.5 && engine.Today.ScrollUnits==1.5,"pause suppresses all inputs");
    engine.Save(); now=now.AddSeconds(5); engine.RefreshDay();
    Assert(engine.Today.Clicks==0 && engine.Lifetime.Clicks==3 && engine.Paused,"daily rollover while paused preserves lifetime");
    engine.Paused=false; int unlocks=0; engine.AchievementUnlocked+=_=>unlocks++;
    for(int i=0;i<98;i++) engine.Click(MouseButton.Left);
    Assert(unlocks==1 && engine.Achievements.Count(a=>a.Unlocked)==1,"click milestone unlocks exactly once across threshold");
    for(int i=0;i<999;i++) engine.KeyPress();
    engine.Move(100 * 96 / .0254);
    Assert(unlocks==3,"keyboard and movement milestones");
    engine.NotificationsEnabled=false; engine.Metric=true; engine.PixelsPerInch=110; engine.Save();
}
using(var store=new Store(path))
{
    var engine=new ActivityEngine(store,()=>now);
    Assert(engine.Today.Clicks==98 && engine.Lifetime.Clicks==101 && engine.Lifetime.KeyPresses==1000,"restart restores daily and lifetime totals");
    Assert(engine.Achievements.Count(a=>a.Unlocked)==3,"restart restores achievement unlocks");
    int unlocks=0; engine.AchievementUnlocked+=_=>unlocks++; engine.Click(MouseButton.Left); engine.KeyPress(); engine.Move(1);
    Assert(unlocks==0,"restart never repeats unlocked milestone");
    Assert(!engine.NotificationsEnabled && engine.Metric && engine.PixelsPerInch==110,"settings persist");
    Assert(store.ReadTotals("2026-10-29").Clicks==3,"prior daily history preserved");
    engine.Paused=true; engine.Save();
}
using(var store=new Store(path)) Assert(new ActivityEngine(store,()=>now).Paused,"restart retains visible pause state");
using(var calibrationStore=new Store(Path.Combine(root,"calibration.db")))
{
    var calibrated=new ActivityEngine(calibrationStore,()=>now) { PixelsPerInch=192 };
    calibrated.Move(100 * 96 / .0254);
    Assert(!calibrated.Achievements.First(a=>a.Id=="move100" ).Unlocked,"movement achievement respects configured PPI below threshold");
    calibrated.Move(100 * 96 / .0254);
    Assert(calibrated.Achievements.First(a=>a.Id=="move100" ).Unlocked,"movement achievement respects configured PPI at threshold");
}

DashboardWindowSize Fit(double w,double h)=>DashboardSizing.Fit(w,h,1180,780,560,420);
var small=Fit(900,700);
Assert(small.Width==900 && small.Height==700 && small.MinimumWidth==560 && small.MinimumHeight==420,"initial dashboard fits 900x700 work area without changing minimum typography bounds");
var hd=Fit(1280,720);Assert(hd.Width==1180 && hd.Height==720,"initial dashboard height respects 720 work area");
var full=Fit(1920,1080);Assert(full.Width==1180 && full.Height==780,"large work area preserves configured initial size");
var tiny=Fit(480,320);Assert(tiny.Width==480 && tiny.Height==320 && tiny.MinimumWidth==480 && tiny.MinimumHeight==320,"small work area never creates contradictory WPF min/max constraints");
var unknown=Fit(double.NaN,0);Assert(unknown.Width==1180 && unknown.Height==780 && double.IsPositiveInfinity(unknown.MaximumWidth) && double.IsPositiveInfinity(unknown.MaximumHeight),"unavailable display metrics preserve passive startup geometry");
var dpi=Fit(720,512);Assert(dpi.Width==720 && dpi.Height==512,"DIP work-area values are bounded without content scaling");
var under=DashboardSizing.Fit(900,700,200,100,560,420);Assert(under.Width==560 && under.Height==420,"configured minimum is respected when room exists");
bool invalidSize=false;try{DashboardSizing.Fit(900,700,double.NaN,780,560,420);}catch(ArgumentOutOfRangeException){invalidSize=true;}Assert(invalidSize,"invalid configured dimensions rejected before WPF assignment");

Console.WriteLine($"{checks} focused checks passed. SQLite evidence: {path}");

