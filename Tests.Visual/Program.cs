// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
// Modified for TMC-0004: fixed-shell navigation, physical viewport/DPI replay, hidden restore and reward regression.
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TrackMyClicks;
using TrackMyClicks.Core;
using IO=System.IO;

internal static class Program
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    private static int checks;
    private static readonly List<string> results=new();
    private static string output="";
    private static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,Flags)!.GetValue(target)!;
    private static T Control<T>(Window window,string name) where T:FrameworkElement=>(T)window.FindName(name);
    private static void Invoke(object target,string name)=>target.GetType().GetMethod(name,Flags,null,Type.EmptyTypes,null)!.Invoke(target,null);
    private static void Assert(bool condition,string name)
    {if(!condition)throw new InvalidOperationException("FAIL: "+name);checks++;results.Add("PASS: "+name);Console.WriteLine(results[^1]);}
    private static void Pump()
    {
        var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for(int n=0;n<VisualTreeHelper.GetChildrenCount(root);n++){var child=VisualTreeHelper.GetChild(root,n);yield return child;foreach(var nested in Descendants(child))yield return nested;}
    }
    private static object Viewport(MainWindow window,int width,int height,int dpi)
    {
        nint hwnd=new WindowInteropHelper(window).Handle;
        var rect=new NativeRect{Left=0,Top=0,Right=width,Bottom=height};
        nint pointer=Marshal.AllocHGlobal(Marshal.SizeOf<NativeRect>());
        try{Marshal.StructureToPtr(rect,pointer,false);SendMessage(hwnd,0x02E0,(nint)((dpi<<16)|dpi),pointer);}
        finally{Marshal.FreeHGlobal(pointer);}
        SetWindowPos(hwnd,0,0,0,width,height,0x14);window.UpdateLayout();Pump();window.UpdateLayout();Pump();
        GetWindowRect(hwnd,out var physical);
        var scale=VisualTreeHelper.GetDpi(window);
        return new{width=physical.Right-physical.Left,height=physical.Bottom-physical.Top,requestedDpi=dpi,wpfDpi=scale.PixelsPerInchX,
            osWindowDpi=GetDpiForWindow(hwnd),logicalWidth=window.ActualWidth,logicalHeight=window.ActualHeight,
            method="Native WM_DPICHANGED replay in a disposable per-monitor-aware process; monitor settings unchanged."};
    }
    private static void Capture(Window window,string filename)
    {
        var element=(FrameworkElement)window.Content;var dpi=VisualTreeHelper.GetDpi(window);
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth*dpi.DpiScaleX),(int)Math.Ceiling(element.ActualHeight*dpi.DpiScaleY),dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);
        bitmap.Render(element);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=IO.File.Create(IO.Path.Combine(output,filename));encoder.Save(file);
    }
    private static string[] DashboardNames=["GlobalToolbar","PauseButton","MinimizeButton","NavigationTabs","DashboardInsights","ActivityPanel","DashboardSummaries","DateText","LeftToday","LeftLifetime","RightToday","RightLifetime","MiddleToday","MiddleLifetime","KeysToday","KeysLifetime","DistanceToday","DistanceLifetime","ScrollToday","ScrollLifetime"];
    private static object Bounds(MainWindow window)
    {
        var root=Control<Grid>(window,"ShellRoot");
        return DashboardNames.Select(name=>
        {
            var element=Control<FrameworkElement>(window,name);var rect=element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));
            return new{name,rect.X,rect.Y,rect.Width,rect.Height,fits=rect.Left>=-.6&&rect.Top>=-.6&&rect.Right<=root.ActualWidth+.6&&rect.Bottom<=root.ActualHeight+.6};
        }).ToArray();
    }
    private static void CheckFit(MainWindow window,string label)
    {
        var root=Control<Grid>(window,"ShellRoot");
        foreach(string name in DashboardNames)
        {
            var element=Control<FrameworkElement>(window,name);var rect=element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));
            Assert(element.IsVisible&&rect.Width>0&&rect.Height>0&&rect.Left>=-.6&&rect.Top>=-.6&&rect.Right<=root.ActualWidth+.6&&rect.Bottom<=root.ActualHeight+.6,label+": "+name+" fits");
        }
        Assert(!Descendants(Control<Grid>(window,"DashboardView")).OfType<ScrollViewer>().Any(),label+": Dashboard has no ScrollViewer");
        Assert(Control<System.Windows.Controls.Primitives.UniformGrid>(window,"ActivityRows").ActualHeight/6>=25.9,label+": activity rows retain readable height");
        foreach(string name in DashboardNames.Where(n=>n.EndsWith("Today")||n.EndsWith("Lifetime")))
        {
            var block=Control<TextBlock>(window,name);
            var text=new FormattedText(block.Text,CultureInfo.CurrentCulture,block.FlowDirection,new Typeface(block.FontFamily,block.FontStyle,block.FontWeight,block.FontStretch),block.FontSize,block.Foreground,VisualTreeHelper.GetDpi(block).PixelsPerDip);
            Assert(text.WidthIncludingTrailingWhitespace<=block.ActualWidth+.7,label+": "+name+" text uncut");
        }
    }
    private static void Seed(string path)
    {
        DateTime clock=DateTime.Today.AddDays(-3);using var store=new Store(IO.Path.Combine(path,"activity.sqlite3"));var engine=new ActivityEngine(store,()=>clock);
        engine.NotificationsEnabled=false;
        for(int i=0;i<3;i++){engine.KeyPress();clock=clock.AddDays(1);}
        for(int i=0;i<1240;i++)engine.Click(TrackMyClicks.Core.MouseButton.Left);
        for(int i=0;i<88;i++)engine.Click(TrackMyClicks.Core.MouseButton.Right);
        for(int i=0;i<12;i++)engine.Click(TrackMyClicks.Core.MouseButton.Middle);
        for(int i=0;i<5000;i++)engine.KeyPress();engine.Move(900*96/.0254);engine.Scroll(60000);engine.Paused=true;engine.Save();
    }
    [STAThread] private static int Main(string[] args)
    {
        if(!args.Contains("--interactive-layout")&&!args.Contains("--desktop"))
        {Console.Error.WriteLine("Layout tests show/resize their own window. Explicitly pass --interactive-layout or --desktop.");return 2;}
        output=IO.Path.GetFullPath(args.FirstOrDefault(a=>!a.StartsWith("--"))??IO.Path.Combine("evidence","compact-tabs","run-"+Guid.NewGuid().ToString("N")));
        IO.Directory.CreateDirectory(output);
        string profile=IO.Path.Combine(output,"profile-"+Guid.NewGuid().ToString("N"));
        if(args.Contains("--desktop"))Seed(profile);
        Environment.SetEnvironmentVariable("TRACKMYCLICKS_DATA_DIR",profile);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};MainWindow? window=null;
        try
        {
            window=new MainWindow();var engine=Field<ActivityEngine>(window,"engine");
            Field<DispatcherTimer>(window,"timer").Stop();((IDisposable)Field<object>(window,"hooks")).Dispose();
            window.Show();Pump();
            if(args.Contains("--desktop"))return Desktop(app,window,profile);
            var nav=Control<TabControl>(window,"NavigationTabs");
            Assert(window.Content is Grid,"application shell is a fixed Grid");
            Assert(nav.Items.Count==5,"five primary navigation tabs exist");
            Assert(nav.SelectedItem==Control<TabItem>(window,"DashboardTab"),"Dashboard is the default view");
            foreach(string tab in new[]{"Dashboard","Achievements","Challenges","Records","Settings"})
            {
                nav.SelectedItem=Control<TabItem>(window,tab+"Tab");Pump();
                Assert(Control<Button>(window,"PauseButton").IsVisible&&Control<Button>(window,"MinimizeButton").IsVisible,tab+": global controls visible");
                bool paused=engine.Paused;Control<Button>(window,"PauseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert(engine.Paused!=paused,tab+": pause/resume responds");Control<Button>(window,"PauseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert(engine.Paused==paused,tab+": tracking state restores");
            }
            nav.SelectedItem=Control<TabItem>(window,"DashboardTab");Control<Button>(window,"ShowAllButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();
            Assert(nav.SelectedItem==Control<TabItem>(window,"AchievementsTab"),"View achievements navigates in the existing window");
            Assert(app.Windows.Count==1,"navigation creates no extra window");
            Assert(Control<ItemsControl>(window,"AchievementCategoryGroups").Items.Count==10,"all ten achievement categories remain available");
            Assert(Field<Dictionary<string,ExpansionCard>>(window,"badgeViews").Count==51,"all 51 tiered achievement cards remain available");
            Assert(Control<ItemsControl>(window,"DailyChallengeCards").Items.Count==3,"three daily challenges remain available");
            Assert(Control<ItemsControl>(window,"PersonalRecordCards").Items.Count==6,"all six dated personal records remain available");
            engine.Paused=false;engine.Click(TrackMyClicks.Core.MouseButton.Left);engine.Click(TrackMyClicks.Core.MouseButton.Right);engine.Click(TrackMyClicks.Core.MouseButton.Middle);engine.KeyPress();engine.Move(96*12);engine.Scroll(120);Invoke(window,"Render");
            long expectedClicks=3,expectedKeys=1;double expectedScroll=1;
            nav.SelectedItem=Control<TabItem>(window,"DashboardTab");Pump();
            Assert(Control<TextBlock>(window,"LeftToday").Text=="1"&&Control<TextBlock>(window,"RightToday").Text=="1"&&Control<TextBlock>(window,"MiddleToday").Text=="1"&&Control<TextBlock>(window,"KeysToday").Text=="1","dashboard retains original activity counters");
            Assert(Control<TextBlock>(window,"ClickRateText").Text=="3","observed rolling rate is retained");
            nav.SelectedItem=Control<TabItem>(window,"SettingsTab");Pump();
            Control<CheckBox>(window,"Metric").IsChecked=true;Assert(engine.Metric,"metric preference still routes to engine");
            Control<CheckBox>(window,"Notifications").IsChecked=false;Assert(!engine.NotificationsEnabled,"notification preference still routes to engine");
            var calibration=Control<TextBox>(window,"Calibration");calibration.Text="192";calibration.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));Assert(engine.PixelsPerInch==192,"calibration updates");
            Control<Button>(window,"CalibrationIncrease").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Assert(engine.PixelsPerInch==193,"calibration increase works");
            Control<Button>(window,"CalibrationDecrease").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Assert(engine.PixelsPerInch==192,"calibration decrease works");
            calibration.Text="invalid";calibration.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));Assert(engine.PixelsPerInch==192&&calibration.Text=="192","invalid calibration is rejected");
            calibration.Text="96";calibration.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));Control<CheckBox>(window,"Metric").IsChecked=false;
            var goal=engine.Insights.DailyChallenges.First(c=>c.Metric!=InsightMetric.ClickRate);double remain=Math.Max(0,goal.Target-goal.Current);
            switch(goal.Metric)
            {
                case InsightMetric.Clicks:long nc=(long)Math.Ceiling(remain);for(long n=0;n<nc;n++)engine.Click(TrackMyClicks.Core.MouseButton.Left);expectedClicks+=nc;break;
                case InsightMetric.Keyboard:long nk=(long)Math.Ceiling(remain);for(long n=0;n<nk;n++)engine.KeyPress();expectedKeys+=nk;break;
                case InsightMetric.MovementMeters:engine.Move(remain*engine.PixelsPerInch/.0254+1);break;
                case InsightMetric.Scroll:int ds=(int)Math.Ceiling(remain*120);engine.Scroll(ds);expectedScroll+=ds/120d;break;
                default:throw new InvalidOperationException("Unknown goal metric");
            }
            Invoke(window,"Render");Assert(engine.Insights.TotalPoints==25,"one completed challenge awards 25 points");
            Assert(Control<ItemsControl>(window,"ChallengeHistoryCards").Items.Cast<ExpansionCard>().Any(c=>c.Id==goal.Id&&c.IsUnlocked),"completed reward appears in challenge history");
            nav.SelectedItem=Control<TabItem>(window,"DashboardTab");Pump();
            Assert(Control<TextBlock>(window,"ChallengeSummaryText").Text.Contains("1 of 3"),"Dashboard summarizes completed challenges");
            var cases=new List<object>();
            foreach(var size in new[]{(900,700),(1280,720),(1920,1080)})foreach(int dpi in new[]{96,120,144})
            {
                var viewport=Viewport(window,size.Item1,size.Item2,dpi);string label=$"{size.Item1}x{size.Item2}-{dpi}dpi";
                Assert(Math.Abs(VisualTreeHelper.GetDpi(window).PixelsPerInchX-dpi)<.1,label+": actual WPF DPI changed");
                CheckFit(window,label);Capture(window,"dashboard-"+label+".png");cases.Add(new{label,viewport,bounds=Bounds(window)});
            }
            IO.File.WriteAllText(IO.Path.Combine(output,"viewport-results.json"),JsonSerializer.Serialize(cases,new JsonSerializerOptions{WriteIndented=true}));
            Viewport(window,900,700,96);
            foreach(string tab in new[]{"Achievements","Challenges","Records","Settings"}){nav.SelectedItem=Control<TabItem>(window,tab+"Tab");Pump();Capture(window,tab.ToLowerInvariant()+"-900x700.png");}
            nav.SelectedItem=Control<TabItem>(window,"DashboardTab");Pump();
            string old=Control<TextBlock>(window,"LeftToday").Text;Control<Button>(window,"MinimizeButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Assert(!window.IsVisible,"minimize hides to tray");
            engine.Click(TrackMyClicks.Core.MouseButton.Left);engine.KeyPress();expectedClicks++;expectedKeys++;Invoke(window,"Tick");Assert(Control<TextBlock>(window,"LeftToday").Text==old,"hidden presentation remains deferred");
            Invoke(window,"TogglePause");var tray=Field<object>(window,"tray");Assert(engine.Paused&&((string)tray.GetType().GetProperty("Text")!.GetValue(tray)!).Contains("Paused"),"hidden pause retains tray state");
            engine.Click(TrackMyClicks.Core.MouseButton.Left);engine.KeyPress();Assert(engine.Lifetime.Clicks==expectedClicks&&engine.Lifetime.KeyPresses==expectedKeys,"hidden paused input remains excluded");
            Invoke(window,"TogglePause");Invoke(window,"Restore");Pump();Assert(window.IsVisible&&window.WindowState==WindowState.Normal,"restore returns normal window");
            Assert(Control<TextBlock>(window,"LeftToday").Text==engine.Today.LeftClicks.ToString("N0")&&Control<TextBlock>(window,"KeysToday").Text==engine.Today.KeyPresses.ToString("N0"),"restore catches up counts immediately");
            Assert(Control<TextBlock>(window,"ClickRateText").Text==engine.Insights.CurrentClicksPerMinute.ToString("N0"),"restore catches up live rate");
            engine.Paused=true;window.Close();window=null;
            using(var store=new Store(IO.Path.Combine(profile,"activity.sqlite3")))
            {
                var restored=new ActivityEngine(store);Assert(restored.Lifetime.Clicks==expectedClicks&&restored.Lifetime.KeyPresses==expectedKeys&&Math.Abs(restored.Lifetime.ScrollUnits-expectedScroll)<.0001,"close/restart preserves aggregates");
                Assert(restored.Paused&&!restored.NotificationsEnabled&&!restored.Metric&&restored.PixelsPerInch==96,"close/restart preserves settings");
                Assert(restored.Insights.TotalPoints==25&&restored.Insights.CompletedChallenges.Any(c=>c.Id==goal.Id),"close/restart preserves once-only reward");
            }
            Console.WriteLine($"{checks} fixed-shell WPF checks passed.");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);results.Add(ex.ToString());return 1;}
        finally{window?.Close();app.Shutdown();IO.File.WriteAllLines(IO.Path.Combine(output,"results.txt"),results.Append($"{checks} checks passed."));}
    }
    private static int Desktop(Application app,MainWindow window,string profile)
    {
        window.Title="TrackMyClicks · Layout validation";var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};string last="";
        IO.File.WriteAllText(IO.Path.Combine(output,"desktop-process.json"),JsonSerializer.Serialize(new{pid=Environment.ProcessId,hwnd=new WindowInteropHelper(window).Handle.ToInt64(),profile=IO.Path.GetFileName(profile)}));
        timer.Tick+=(_,_)=>
        {
            string command=IO.Path.Combine(output,"desktop-command.json");if(!IO.File.Exists(command))return;
            try
            {
                string json=IO.File.ReadAllText(command);if(json==last)return;last=json;using var request=JsonDocument.Parse(json);var r=request.RootElement;
                if(r.TryGetProperty("close",out var close)&&close.GetBoolean()){timer.Stop();window.Close();app.Shutdown();return;}
                window.Show();window.WindowState=WindowState.Normal;
                string tab=r.GetProperty("tab").GetString()!;Control<TabControl>(window,"NavigationTabs").SelectedItem=Control<TabItem>(window,tab+"Tab");
                var viewport=Viewport(window,r.GetProperty("width").GetInt32(),r.GetProperty("height").GetInt32(),r.GetProperty("dpi").GetInt32());Invoke(window,"Render");window.UpdateLayout();Pump();
                IO.File.WriteAllText(IO.Path.Combine(output,"desktop-ready.json"),JsonSerializer.Serialize(new{id=r.GetProperty("id").GetString(),tab,visible=window.IsVisible,state=window.WindowState.ToString(),hwnd=new WindowInteropHelper(window).Handle.ToInt64(),viewport,bounds=tab=="Dashboard"?Bounds(window):null},new JsonSerializerOptions{WriteIndented=true}));
            }
            catch(Exception ex){IO.File.WriteAllText(IO.Path.Combine(output,"desktop-error.txt"),ex.ToString());}
        };
        timer.Start();app.Run(window);return 0;
    }
    [StructLayout(LayoutKind.Sequential)]private struct NativeRect{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")]private static extern nint SendMessage(nint hwnd,uint message,nint wp,nint lp);
    [DllImport("user32.dll")]private static extern bool SetWindowPos(nint hwnd,nint insert,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")]private static extern bool GetWindowRect(nint hwnd,out NativeRect rect);
    [DllImport("user32.dll")]private static extern uint GetDpiForWindow(nint hwnd);
}
