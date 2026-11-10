// Copyright 2026 Nenad Bjelanovic
// SPDX-License-Identifier: Apache-2.0
// Modified for TMC-0002: matched process-local diagnostics; no automatic CPU-budget pass.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TrackMyClicks;
using TrackMyClicks.Core;
using IO = System.IO;

internal static class Program
{
    private const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    private static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Fields)!.GetValue(o)!;
    private static void Set(object o,string n,object v)=>o.GetType().GetField(n,Fields)!.SetValue(o,v);
    private static void Invoke(object o,string n)=>o.GetType().GetMethod(n,Fields)!.Invoke(o,null);
    private static double Now=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
    private sealed record Phase(string Name,Action Setup,bool Input=false,bool Visible=true);
    private sealed record Counts(long Left,long Right,long Middle,long Keys,double Pixels,double Scroll)
    {
        public static Counts Read(Totals t)=>new(t.LeftClicks,t.RightClicks,t.MiddleClicks,t.KeyPresses,t.DistancePixels,t.ScrollUnits);
        public static Counts operator -(Counts a,Counts b)=>new(a.Left-b.Left,a.Right-b.Right,a.Middle-b.Middle,a.Keys-b.Keys,a.Pixels-b.Pixels,a.Scroll-b.Scroll);
    }
    [STAThread] private static int Main(string[] args)
    {
        if(args.Contains("--metadata"))
        {
            foreach(var assembly in new[]{typeof(FrameworkElement).Assembly,typeof(UIElement).Assembly,typeof(Dispatcher).Assembly}.Distinct())
                foreach(var type in assembly.GetTypes().Where(t=>t.Name.Contains("DisplayClass11_0")))
                    foreach(var method in type.GetMethods(Fields|BindingFlags.DeclaredOnly).Where(m=>m.Name.Contains("<Invoke>")))
                        Console.WriteLine(type.FullName+"."+method.Name);
            return 0;
        }
        bool interactive=args.Contains("--interactive-visible");
        if(!interactive&&args.Any(a=>a is "--foreground-only" or "--probe" or "--isolate"))
        {Console.Error.WriteLine("Visible/activation diagnostics require explicit --interactive-visible.");return 2;}
        string output=IO.Path.GetFullPath(args.FirstOrDefault(a=>!a.StartsWith("--"))??IO.Path.Combine("evidence","performance",Guid.NewGuid().ToString("N")));
        int seconds=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--seconds="))?[10..]??"12");
        int warmup=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--warmup="))?[9..]??"2");
        if(seconds<5)throw new ArgumentException("Use at least five seconds per phase.");
        if(warmup<2)throw new ArgumentException("Use at least two seconds of warmup per phase.");
        IO.Directory.CreateDirectory(output);
        string profile=IO.Path.Combine(output,"profile-"+Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("TRACKMYCLICKS_DATA_DIR",profile);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var window=new MainWindow();
        var engine=Field<ActivityEngine>(window,"engine");engine.NotificationsEnabled=false;
        var appTimer=Field<DispatcherTimer>(window,"timer");var hooks=Field<object>(window,"hooks");
        nint db=Field<nint>(Field<Store>(window,"store"),"db");
        var process=Process.GetCurrentProcess();int uiThread=(int)GetCurrentThreadId();var rows=new List<object>();
        var operations=new Dictionary<string,(int Count,double Ms)>();
        var starts=new Dictionary<DispatcherOperation,(string Key,double At)>();
        var operationMethod=typeof(DispatcherOperation).GetField("_method",Fields);
        // Observe existing dispatcher work. Subscribing to CompositionTarget.Rendering would request frames.
        window.Dispatcher.Hooks.OperationStarted+=(_,e)=>
        {
            var method=operationMethod?.GetValue(e.Operation) as Delegate;
            string name=method is null?e.Operation.Priority.ToString():method.Method.DeclaringType?.FullName+"."+method.Method.Name;
            starts[e.Operation]=(name,Now);
        };
        window.Dispatcher.Hooks.OperationCompleted+=(_,e)=>
        {
            if(!starts.Remove(e.Operation,out var s))return;var old=operations.GetValueOrDefault(s.Key);
            operations[s.Key]=(old.Count+1,old.Ms+(Now-s.At)*1000);
        };
        long statements=0,commits=0;
        SqlTrace trace=(_,_,_,sql)=>{statements++;if(Marshal.PtrToStringUTF8(sql)?.StartsWith("COMMIT",StringComparison.OrdinalIgnoreCase)==true)commits++;return 0;};
        if(sqlite3_trace_v2(db,1,trace,0)!=0)throw new InvalidOperationException("SQLite trace unavailable.");
        long[] buttons=new long[3];long keys=0;double pixels=0,notches=0;var clicks=new Queue<double>();
        void CountClick(int b){if(engine.Paused)return;buttons[b]++;clicks.Enqueue(Now);}
        void CountKey(){if(!engine.Paused)keys++;}
        void CountMove(double d){if(!engine.Paused)pixels+=d;}
        void CountScroll(int d){if(!engine.Paused)notches+=Math.Abs((double)d)/120;}
        hooks.GetType().GetEvent("Click")!.AddEventHandler(hooks,(Action<int>)CountClick);
        hooks.GetType().GetEvent("Key")!.AddEventHandler(hooks,(Action)CountKey);
        hooks.GetType().GetEvent("Move")!.AddEventHandler(hooks,(Action<double>)CountMove);
        hooks.GetType().GetEvent("Scroll")!.AddEventHandler(hooks,(Action<int>)CountScroll);
        var click=Field<Action<int>>(hooks,"Click");var key=Field<Action>(hooks,"Key");
        var move=Field<Action<double>>(hooks,"Move");var scroll=Field<Action<int>>(hooks,"Scroll");
        Counts Observed()=>new(buttons[0],buttons[1],buttons[2],keys,pixels,notches);
        void Foreground(){window.Show();window.WindowState=WindowState.Normal;window.Activate();((Button)window.FindName("PauseButton")).Focus();}
        void Pause(bool p){if(engine.Paused!=p)Invoke(window,"TogglePause");}
        object content=window.Content;var phases=new Queue<Phase>();
        phases.Enqueue(new("foreground idle",()=>{Pause(false);Foreground();}));
        phases.Enqueue(new("foreground callback input",()=>{Pause(false);Foreground();},true));
        phases.Enqueue(new("foreground paused callback input",()=>{Pause(true);Foreground();},true));
        phases.Enqueue(new("hidden idle",()=>{Pause(false);window.WindowState=WindowState.Minimized;window.Hide();},false,false));
        phases.Enqueue(new("hidden callback input",()=>{},true,false));
        if(args.Contains("--isolate"))
        {
            phases.Enqueue(new("presentation skipped; sampling and insights running",()=>{Foreground();Set(window,"ready",false);}));
            phases.Enqueue(new("application timer stopped",()=>{Set(window,"ready",true);appTimer.Stop();Foreground();}));
            phases.Enqueue(new("timer and native hooks stopped",()=>((IDisposable)hooks).Dispose()));
            phases.Enqueue(new("timer/hooks stopped; dashboard detached",()=>window.Content=new TextBlock{Text="Isolated WPF window",FontSize=24}));
        }
        if(args.Contains("--foreground-only"))
        {
            phases.Clear();
            phases.Enqueue(new("foreground idle",()=>{Pause(false);Foreground();}));
            phases.Enqueue(new("foreground callback input",()=>{Pause(false);Foreground();},true));
            phases.Enqueue(new("foreground paused callback input",()=>{Pause(true);Foreground();},true));
        }
        if(args.Contains("--hidden-only"))
        {
            phases.Clear();
            phases.Enqueue(new("hidden idle",()=>{Pause(false);window.WindowState=WindowState.Minimized;window.Hide();},false,false));
            phases.Enqueue(new("hidden callback input",()=>{},true,false));
        }
        if(args.Contains("--probe"))
        {
            phases.Clear();
            phases.Enqueue(new("foreground idle",()=>{Pause(false);Foreground();}));
            phases.Enqueue(new("timer and native hooks stopped",()=>{appTimer.Stop();((IDisposable)hooks).Dispose();Foreground();}));
            phases.Enqueue(new("timer/hooks stopped; dashboard detached",()=>window.Content=new TextBlock{Text="Isolated WPF window",FontSize=24}));
        }
        if(!interactive)
        {
            phases.Clear();
            phases.Enqueue(new("hidden idle",()=>Pause(false),false,false));
            phases.Enqueue(new("hidden callback input",()=>{},true,false));
            phases.Enqueue(new("hidden paused callback input",()=>Pause(true),true,false));
        }
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        var beats=new List<double>();var active=new List<bool>();var wpfActive=new List<bool>();
        var interop=new System.Windows.Interop.WindowInteropHelper(window);var transitions=new Dictionary<string,double>();
        Phase? phase=null;bool measuring=false;double start=0,next=Now+4,lastBeat=Now,cpuStart=0,allocStart=0;
        long sqlStart=0,commitStart=0;int layouts=0,generated=0,injected=0,result=0;
        Counts before=Counts.Read(engine.Lifetime),observedBefore=Observed();Dictionary<int,double> threadsBefore=new();
        Dictionary<int,double> Threads()=>process.Threads.Cast<ProcessThread>().ToDictionary(t=>t.Id,t=>t.TotalProcessorTime.TotalMilliseconds);
        window.LayoutUpdated+=(_,_)=>layouts++;
        IO.File.WriteAllText(IO.Path.Combine(output,"process.json"),JsonSerializer.Serialize(new
        {
            pid=Environment.ProcessId,uiThread,seconds,warmup,runtime=Environment.Version.ToString(),
            assembly=typeof(MainWindow).Assembly.ManifestModule.ModuleVersionId,renderTier=System.Windows.Media.RenderCapability.Tier>>16,
            width=window.Width,height=window.Height,dpi=System.Windows.Media.VisualTreeHelper.GetDpi(window).PixelsPerInchX,os=Environment.OSVersion.VersionString,logicalCores=Environment.ProcessorCount,
            workload="Every 200ms: one rotating-button click, two presses, 12 pixels; one wheel notch per second. Existing callback delegates; not SendInput or human acceptance.",
            observer="Process/thread CPU, dispatcher operations, layouts, allocations, SQLite statement/commit counts. No Rendering observer."
        },new JsonSerializerOptions{WriteIndented=true}));
        timer.Tick+=(_,_)=>
        {
            try
            {
                double now=Now;
                if(measuring)
                {
                    beats.Add((now-lastBeat)*1000);active.Add(GetForegroundWindow()!=0&&GetForegroundWindow()==interop.Handle);wpfActive.Add(window.IsActive);lastBeat=now;
                    if(phase!.Input&&now-start<seconds&&(int)((now-start)*5)>generated)
                    {
                        generated=(int)((now-start)*5);injected++;click(injected%3);key();key();move(12);if(injected%5==0)scroll(120);
                    }
                    if(now-start<seconds)return;
                    // CPU interval ends before final flush/assertions, identically for both variants.
                    process.Refresh();double elapsed=now-start;
                    var threads=Threads()
                        .Select(t=>new{id=t.Key,ui=t.Key==uiThread,cpuCorePercent=(t.Value-threadsBefore.GetValueOrDefault(t.Key))/1000/elapsed*100})
                        .OrderByDescending(t=>t.cpuCorePercent).Take(5).ToArray();
                    double cpu=(process.TotalProcessorTime.TotalMilliseconds-cpuStart)/1000/elapsed*100;
                    double allocated=GC.GetTotalAllocatedBytes(false)-allocStart;
                    var ops=operations.OrderByDescending(p=>p.Value.Ms).Take(8).Select(p=>new{method=p.Key,count=p.Value.Count,wallMs=p.Value.Ms}).ToArray();
                    long dbStatements=statements-sqlStart,dbCommits=commits-commitStart;
                    Invoke(window,"Drain");var actual=Counts.Read(engine.Lifetime)-before;var expected=Observed()-observedBefore;
                    while(clicks.TryPeek(out double at)&&at<=Now-60)clicks.Dequeue();
                    bool accuracy=actual.Left==expected.Left&&actual.Right==expected.Right&&actual.Middle==expected.Middle&&actual.Keys==expected.Keys&&Math.Abs(actual.Pixels-expected.Pixels)<1e-7*Math.Max(1,expected.Pixels)&&Math.Abs(actual.Scroll-expected.Scroll)<1e-8,rateAccuracy=engine.Insights.CurrentClicksPerMinute==clicks.Count;
                    var row=new
                    {
                        name=phase.Name,seconds=elapsed,cpuCorePercent=cpu,workingSetMB=process.WorkingSet64/1048576d,
                        privateMB=process.PrivateMemorySize64/1048576d,allocatedBytes=allocated,
                        nativeWindow=interop.Handle.ToInt64(),nativeForeground=GetForegroundWindow().ToInt64(),activeFraction=active.Count(a=>a)/(double)active.Count,wpfActiveFraction=wpfActive.Count(a=>a)/(double)wpfActive.Count,visible=window.IsVisible,
                        heartbeatMaxMs=beats.Max(),heartbeatP95Ms=beats.Order().ElementAt((int)(beats.Count*.95)),
                        layouts,dispatcher=ops,threads,dbStatements,dbCommits,actual,expected,accuracy,
                        currentClicks=engine.Insights.CurrentClicksPerMinute,expectedClicks=clicks.Count,rateAccuracy,injected
                    };
                    rows.Add(row);Console.WriteLine(JsonSerializer.Serialize(row));
                    IO.File.WriteAllText(IO.Path.Combine(output,"measurements.json"),JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
                    if(!accuracy||!rateAccuracy)result=1;
                    if(phase.Visible&&active.Count(a=>a)<active.Count*.95)result=1;
                    measuring=false;phase=null;
                }
                if(phase is null)
                {
                    if(phases.Count==0){timer.Stop();window.Content=content;Set(window,"ready",true);sqlite3_trace_v2(db,0,null,0);window.Close();app.Shutdown();return;}
                    phase=phases.Dequeue();var watch=Stopwatch.StartNew();phase.Setup();transitions[phase.Name]=watch.Elapsed.TotalMilliseconds;
                    IO.File.WriteAllText(IO.Path.Combine(output,"transitions.json"),JsonSerializer.Serialize(transitions,new JsonSerializerOptions{WriteIndented=true}));
                    next=Now+warmup;return;
                }
                if(now<next)return;
                Invoke(window,"Drain");before=Counts.Read(engine.Lifetime);observedBefore=Observed();
                layouts=0;operations.Clear();beats.Clear();active.Clear();wpfActive.Clear();process.Refresh();threadsBefore=Threads();cpuStart=process.TotalProcessorTime.TotalMilliseconds;
                allocStart=GC.GetTotalAllocatedBytes(false);sqlStart=statements;commitStart=commits;generated=0;injected=0;start=lastBeat=Now;measuring=true;
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex);result=1;timer.Stop();sqlite3_trace_v2(db,0,null,0);window.Content=content;Set(window,"ready",true);window.Close();app.Shutdown();
            }
        };
        timer.Start();if(interactive)app.Run(window);else app.Run();GC.KeepAlive(trace);return result;
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate int SqlTrace(uint kind,nint context,nint statement,nint text);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]private static extern int sqlite3_trace_v2(nint db,uint mask,SqlTrace? callback,nint context);
    [DllImport("kernel32.dll")]private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]private static extern nint GetForegroundWindow();
}
