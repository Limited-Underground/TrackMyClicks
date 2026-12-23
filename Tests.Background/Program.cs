// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
// TMC-0005: these checks never show, activate or resize a window, or inject desktop input.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using TrackMyClicks;
using TrackMyClicks.Core;
using IO=System.IO;

internal static class Program
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    private static readonly List<string> results=new();
    private static void Check(bool pass,string name){if(!pass)throw new InvalidOperationException("FAIL: "+name);results.Add("PASS: "+name);Console.WriteLine(results[^1]);}
    private static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Flags)!.GetValue(o)!;
    private static void Invoke(object o,string n)=>o.GetType().GetMethod(n,Flags,null,Type.EmptyTypes,null)!.Invoke(o,null);
    [STAThread]private static int Main(string[] args)
    {
        string output=IO.Path.GetFullPath(args.FirstOrDefault()??IO.Path.Combine("evidence","background",Guid.NewGuid().ToString("N")));
        IO.Directory.CreateDirectory(output);string data=IO.Path.Combine(output,"profile-"+Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("TRACKMYCLICKS_DATA_DIR",data);
        int exit=0;MainWindow? window=null;object? nativeHooks=null;object? tray=null;Store? ownerStore=null;
        var app=new TrackMyClicks.App();app.InitializeComponent();
        app.Startup+=(_,_)=>app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>
        {
            try
            {
                window=(MainWindow)app.MainWindow;nativeHooks=Field<object>(window,"hooks");tray=Field<object>(window,"tray");ownerStore=Field<Store>(window,"store");
                var engine=Field<ActivityEngine>(window,"engine");
                Check(app.StartupUri is null&&app.ShutdownMode==ShutdownMode.OnExplicitShutdown,"real App startup has no automatic dashboard URI");
                Check(!window.IsVisible&&!window.IsActive&&!window.ShowActivated&&new WindowInteropHelper(window).Handle==0,"real startup leaves dashboard hidden without creating its HWND");
                Check((bool)tray.GetType().GetProperty("Visible")!.GetValue(tray)!,"tray icon exists while dashboard is hidden");
                Check(Field<nint>(nativeHooks,"mouse")!=0&&Field<nint>(nativeHooks,"keyboard")!=0,"real native hooks install without a dashboard window");
                ((IDisposable)nativeHooks).Dispose(); // deterministic callback tests; no extra global hooks or OS injection.
                Check(!engine.NotificationsEnabled,"new profile defaults to notification opt-out");
                window.Activated+=(_,_)=>exit=1;
                var click=Field<Action<int>>(nativeHooks,"Click");var key=Field<Action>(nativeHooks,"Key");
                var move=Field<Action<double>>(nativeHooks,"Move");var scroll=Field<Action<int>>(nativeHooks,"Scroll");
                for(int i=0;i<10;i++){click(i%3);key();key();move(12);scroll(120);}
                Invoke(window,"Tick");
                Check(engine.Lifetime.Clicks==10&&engine.Lifetime.KeyPresses==20&&engine.Lifetime.DistancePixels==120&&engine.Lifetime.ScrollUnits==10,"hidden callback activity drains into every aggregate");
                Check(engine.Insights.CurrentClicksPerMinute==10,"hidden rolling rate counts real observations");
                Check(!window.IsVisible&&!window.IsActive&&new WindowInteropHelper(window).Handle==0,"counting/timer work never opens or activates the dashboard");
                Check(Field<string>(window,"lastRender")==""&&Field<Dictionary<string,ExpansionCard>>(window,"badgeViews").Count==0,"hidden startup and ticks do not construct dashboard presentation");
                Invoke(window,"TogglePause");
                for(int i=0;i<5;i++){click(0);key();move(5);scroll(120);}
                Invoke(window,"Tick");
                Check(engine.Paused&&engine.Lifetime.Clicks==10&&engine.Lifetime.KeyPresses==20,"hidden pause excludes new activity");
                Check(((string)tray.GetType().GetProperty("Text")!.GetValue(tray)!).Contains("Paused"),"pause changes tray status without a popup");
                Invoke(window,"TogglePause");click(0);Invoke(window,"Tick");
                Check(!engine.Paused&&engine.Lifetime.Clicks==11,"hidden resume continues tracking");
                window.GetType().GetMethod("QueueNotice",Flags)!.Invoke(window,["Synthetic milestone"]);Invoke(window,"FlushNotices");
                Check(Field<List<string>>(window,"notices").Count==0,"disabled notifications enqueue and show no achievement popup");
                Check(!window.IsVisible&&exit==0,"pause/resume/notices never activate the hidden tracker");
                engine.Save();
                using(var verifier=new Store(IO.Path.Combine(data,"activity.sqlite3")))
                    Check(verifier.ReadTotals("lifetime").Clicks==11&&verifier.ReadSetting("notifications")=="0","hidden totals and opt-out persist atomically");
                PreferenceTests(output);HookTests();
                nativeHooks.GetType().GetProperty("CallbackFailure",Flags)!.SetValue(nativeHooks,new InvalidOperationException("Synthetic observer failure"));
                Invoke(window,"Tick");
                Check(engine.Paused&&!Field<DispatcherTimer>(window,"timer").IsEnabled,"hook observer failure stops tracking outside the callback");
                Check(!window.IsVisible&&new WindowInteropHelper(window).Handle==0,"failure reporting is passive and leaves the dashboard hidden");
                Check(((string)tray.GetType().GetProperty("Text")!.GetValue(tray)!).Contains("Stopped"),"failure is available in tray status without modal UI");
                window.Close();
            }
            catch(Exception ex){Console.Error.WriteLine(ex);results.Add(ex.ToString());exit=1;window?.Close();app.Shutdown(1);}
        }));
        app.Run();
        try
        {
            Check(nativeHooks is not null&&Field<nint>(nativeHooks,"mouse")==0&&Field<nint>(nativeHooks,"keyboard")==0,"exit leaves native hook handles released");
            Check(window is not null&&!Field<DispatcherTimer>(window,"timer").IsEnabled,"exit stops dispatcher sampling");
            Check(ownerStore is not null&&Field<nint>(ownerStore,"db")==0,"exit closes SQLite");
            Check(tray is not null&&!(bool)tray.GetType().GetProperty("Visible")!.GetValue(tray)!,"exit removes tray icon");
        }
        catch(Exception ex){results.Add(ex.ToString());exit=1;}
        IO.File.WriteAllLines(IO.Path.Combine(output,"results.txt"),results.Append($"{results.Count} checks recorded; exit {exit}."));
        Console.WriteLine($"{results.Count} passive startup/forwarding/lifecycle checks; exit {exit}.");return exit;
    }
    private static void PreferenceTests(string output)
    {
        foreach(bool setting in new[]{true,false})
        {
            string p=IO.Path.Combine(output,"preference-"+setting+"-"+Guid.NewGuid().ToString("N")+".sqlite3");
            using(var store=new Store(p)){var engine=new ActivityEngine(store){NotificationsEnabled=setting};engine.Save();}
            using(var store=new Store(p))Check(new ActivityEngine(store).NotificationsEnabled==setting,"saved notification preference "+setting+" survives restart");
        }
    }
    private static void HookTests()
    {
        Type type=typeof(MainWindow).Assembly.GetType("TrackMyClicks.InputHooks",true)!;
        int forwards=0,presses=0,clicks=0;var argsSeen=new List<(int,nint,nint)>();
        Func<nint,int,nint,nint,nint> next=(_,code,msg,data)=>{forwards++;argsSeen.Add((code,msg,data));return 731;};
        object hook=Activator.CreateInstance(type,Flags,null,[false,next],null)!;
        type.GetEvent("Key")!.AddEventHandler(hook,(Action)(()=>presses++));type.GetEvent("Click")!.AddEventHandler(hook,(Action<int>)(_=>clicks++));
        var mouse=type.GetMethod("Mouse",Flags)!;var keyboard=type.GetMethod("Keyboard",Flags)!;
        nint md=Marshal.AllocHGlobal(Marshal.SizeOf(type.GetNestedType("MouseInfo",BindingFlags.NonPublic)!));nint kd=Marshal.AllocHGlobal(4);
        try
        {
            Marshal.Copy(new byte[32],0,md,32);Marshal.WriteInt32(kd,65);
            foreach(int msg in new[]{0x201,0x204,0x207,0x200,0x20A,0x20E,0x202})
                Check((nint)mouse.Invoke(hook,[0,(nint)msg,md])! ==731,"mouse message "+msg+" returns downstream result");
            Check(clicks==3,"only left/right/middle down events count");
            foreach(int msg in new[]{0x100,0x100,0x101,0x104,0x105})
                Check((nint)keyboard.Invoke(hook,[0,(nint)msg,kd])! ==731,"keyboard message "+msg+" returns downstream result");
            Check(presses==2,"repeat suppression affects counts only");
            Check((nint)mouse.Invoke(hook,[-1,(nint)0x201,nint.Zero])! ==731&&(nint)keyboard.Invoke(hook,[-1,(nint)0x100,nint.Zero])! ==731,"negative hook codes forward without reading input data");
            type.GetEvent("Click")!.AddEventHandler(hook,(Action<int>)(_=>throw new IO.IOException("Synthetic mouse observer failure")));
            int before=forwards;Check((nint)mouse.Invoke(hook,[0,(nint)0x201,md])! ==731&&forwards==before+1,"throwing mouse observer still forwards");
            type.GetEvent("Key")!.AddEventHandler(hook,(Action)(()=>throw new IO.IOException("Synthetic key observer failure")));
            Marshal.WriteInt32(kd,66);before=forwards;Check((nint)keyboard.Invoke(hook,[0,(nint)0x100,kd])! ==731&&forwards==before+1,"throwing key observer still forwards");
            Check(type.GetProperty("CallbackFailure",Flags)!.GetValue(hook) is Exception,"callback failure is retained in memory for dispatcher handling");
            Check(argsSeen.All(a=>a.Item1 is 0 or -1)&&argsSeen[^1].Item3==kd,"forwarding preserves original callback arguments");
        }
        finally{Marshal.FreeHGlobal(md);Marshal.FreeHGlobal(kd);((IDisposable)hook).Dispose();}
    }
}
