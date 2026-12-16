using System;
using System.IO;
using System.Linq;
using OXP3Boost;
class Checks{
 static int count;
 static void Check(bool pass,string test){if(!pass)throw new Exception(test);++count;Console.WriteLine("PASS "+test);}
 static void Main(string[] args){
        if(args.Length==1 && args[0]=="--report"){
            try{
                string report=LocalReport.Create(Paths.DirectoryPath);Console.WriteLine(report);
                try{System.Diagnostics.Process.Start("explorer.exe","/select,\""+report+"\"");}catch{}
            }catch(Exception ex){Console.WriteLine(ex.Message);Environment.ExitCode=1;}
            return;
        }
            var t = new DateTime(2026, 1, 1);
            var exit = new ExitWhenIdle();
            Check(!exit.Ready(Match.Running,false,false,t),"no exit during game");
            Check(!exit.Ready(Match.NotRunning,true,false,t),"no exit during cleanup");
            Check(!exit.Ready(Match.NotRunning,false,true,t),"no exit during test");
            Check(!exit.Ready(Match.NotRunning,false,false,t),"grace period starts");
            Check(!exit.Ready(Match.Unknown,false,false,t.AddSeconds(4)),"uncertain path resets grace");
            Check(!exit.Ready(Match.NotRunning,false,false,t.AddSeconds(5)),"restart grace");
            Check(exit.Ready(Match.NotRunning,false,false,t.AddSeconds(8)),"exit when restored and idle");
            exit.Reset();
            Check(!exit.Ready(Match.NotRunning,false,false,t.AddSeconds(10)),"reopening cancels exit");
            var s = new WatchPolicy(false);
            Check(s.Decide(true, Match.NotRunning, t) == null, "idle leaves OneXConsole alone");
            Check(s.Decide(false, Match.Running, t) == null, "disabled does not start a session");
            Check(s.Decide(true, Match.Running, t) == true, "registered process requests ON");
            s.Begin();
            Check(s.Decide(true, Match.NotRunning, t) == null, "brief absence is debounced");
            Check(s.Decide(true, Match.Running, t.AddSeconds(2)) == true, "second game keeps ON");
            Check(s.Decide(true, Match.NotRunning, t.AddSeconds(3)) == null, "new absence restarts debounce");
            Check(s.Decide(true, Match.Unknown, t.AddSeconds(6)) == null, "unknown process never requests OFF");
            Check(s.Decide(true, Match.NotRunning, t.AddSeconds(7)) == null, "debounce after unknown");
            Check(s.Decide(true, Match.NotRunning, t.AddSeconds(10)) == false, "last process exits -> OFF");
            s.Finish();
            Check(s.Decide(true, Match.NotRunning, t.AddSeconds(16)) == null, "OFF is not repeated at idle");
            var recovery = new WatchPolicy(true);
            Check(recovery.Decide(false, Match.NotRunning, t) == null
                && recovery.Decide(false, Match.NotRunning, t.AddSeconds(3)) == false, "persisted pending recovery");
        string sid="S-1-5-21-1-2-3-1001";
        string file=Path.Combine(Path.GetTempPath(),"v0.7.0","OXP3Boost.exe");
        string xml="<Task xmlns='http://schemas.microsoft.com/windows/2004/02/mit/task'>"+
            "<Triggers><LogonTrigger><UserId>"+sid+"</UserId></LogonTrigger></Triggers>"+
            "<Principals><Principal><UserId>"+sid+"</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"+
            "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>"+
            "<Actions><Exec><Command>"+file+"</Command><WorkingDirectory>"+Path.GetDirectoryName(file)+"</WorkingDirectory><Arguments>--login-task</Arguments></Exec></Actions></Task>";
        Check(LoginTask.Matches(xml,sid,file),"interactive elevated user logon XML, unlimited battery session");
        Check(!LoginTask.Matches(xml.Replace("HighestAvailable","LeastPrivilege"),sid,file),"reject non-elevated task");
        Check(!LoginTask.Matches(xml.Replace("false","true"),sid,file),"reject AC-only task");
        Check(!LoginTask.Matches(xml.Replace("--login-task","--x"),sid,file),"reject wrong startup flag");
        Check(!LoginTask.Matches(xml,sid+"2",file) && !LoginTask.Matches(xml,sid,file+"2"),"different user or path rejected");
        Check(!LoginTask.Matches(xml.Replace("</Actions>","<Exec/></Actions>"),sid,file),"reject multiple commands");
        Check(LoginTask.Legacy(xml,sid,file) && !LoginTask.Legacy(xml,sid,file+"2"),"identify legacy task by user, argument and exact path");
 var h=new HeatPolicy();
 Check(!h.Observe(new GameMetrics{Temp=77.9,Poll=1}) && !h.Cool,"normal stage");
 Check(h.Observe(new GameMetrics{Temp=78,Poll=2}) && h.Cool,"cool stage at 78");
 Check(!h.Observe(new GameMetrics{Temp=73,Poll=2}) && !h.Observe(new GameMetrics{Poll=3}) && h.Cool,"stale or missing sample cannot raise limits");
 Check(!h.Observe(new GameMetrics{Temp=76,Poll=4}) && h.Cool,"hold stage in band");
 Check(h.Observe(new GameMetrics{Temp=75,Poll=5}) && !h.Cool,"normal at 75");
 // File-backed fixture keeps these checks separate from any live sensor producer.
 string fixture=Path.GetTempFileName();
 try{
  using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateFromFile(fixture,FileMode.Open,null,1024))
  using(var a=map.CreateViewAccessor()){
   a.Write(0,0x53695748);a.Write(4,2);a.Write(12,200L);
   a.Write(20,44);a.Write(24,264);a.Write(28,1);
   a.Write(32,308);a.Write(36,460);a.Write(40,1);
   var cpuName=System.Text.Encoding.ASCII.GetBytes("CPU [#0]");
   var name=System.Text.Encoding.ASCII.GetBytes("CPU Package");
   a.WriteArray(52,cpuName,0,cpuName.Length);
   a.Write(308,1);a.WriteArray(320,name,0,name.Length);
   a.Write(308+444,(byte)'C');a.Write(308+284,68.75);
   Check(GameMetrics.Hwi(a,200).Temp==68.75 && GameMetrics.Hwi(a,201).Recent,"CPU Package sensor fixture");
   Check(!GameMetrics.Hwi(a,205).Recent && !GameMetrics.Hwi(a,208).Temp.HasValue,"sensor age limits");
   a.Write(308+444,(byte)'F');a.Write(308+284,176.0);
   Check(GameMetrics.Hwi(a,201).Temp==80,"Fahrenheit conversion");
   a.Write(308+284,Double.NaN);
   Check(!GameMetrics.Hwi(a,201).Temp.HasValue,"reject invalid reading");
  }
 }finally{File.Delete(fixture);}
 var probe=new GameDemand();
 Check(probe.Sample(1,10,100,1)==null && probe.Sample(1,10,20000100,2)==2,"CPU seconds to logical equivalents");
 Check(probe.Sample(2,10,45000100,3)==null && probe.Sample(2,11,65000100,4)==null && probe.Sample(2,11,85000100,15)==null,"identity and sleep reset demand");
 var q=new HeatPolicy();
 Action<int,double,double?> feed=(i,temp,d)=>q.Observe(new GameMetrics{Temp=temp,Poll=i+10},d,i);
 for(int i=0;i<12;i++)feed(i,70,5);
 Check(q.Level==Stage.Smart,"70 excluded");
 for(int i=12;i<16;i++)feed(i,66,1.99);
 Check(q.Level==Stage.Smart,"light load excluded");
 for(int i=16;i<19;i++)feed(i,69,2);
 Check(q.Level==Stage.Smart,"brief burst excluded");
 feed(19,69,2);Check(q.Level==Stage.Performance,"3s sustained 2 CPU equivalents");
 feed(20,72,2);Check(q.Level==Stage.Performance,"thermal hysteresis");
 feed(21,73,2);Check(q.Level==Stage.Smart,"warm exit");
 for(int i=22;i<34;i++)feed(i,60,4);
 Check(q.Level==Stage.Smart,"performance re-entry delay");
 feed(34,60,3);Check(q.Level==Stage.Performance,"re-arm after 10s plus 3s");
 for(int i=35;i<40;i++)feed(i,65,1.20);
 Check(q.Level==Stage.Performance,"brief dip hold");
 feed(40,65,1.20);Check(q.Level==Stage.Smart,"5s low load");
 feed(41,82,null);feed(42,81,null);
 for(int i=43;i<48;i++)feed(i,83,null);
 Check(q.Level==Stage.Cool,"hot timer resets below 82");
 feed(48,82,null);Check(q.Level==Stage.Protect,"5s sustained heat");
 feed(49,80,null);Check(q.Level==Stage.Protect,"80 holds protection");
 q.Observe(new GameMetrics(),null,50);Check(q.Level==Stage.Protect,"missing temperature never relaxes thermal stage");
 feed(51,79,null);Check(q.Level==Stage.Cool,"79 recovers to cool");
 feed(52,75,null);Check(q.Level==Stage.Smart,"75 recovers to smart");
 q=new HeatPolicy();
 for(int i=0;i<4;i++)feed(i,67,3);
 q.Observe(new GameMetrics(),null,4);
 Check(q.Level==Stage.Smart,"sensor lost exits performance immediately");
 q=new HeatPolicy();
 for(int i=0;i<4;i++)feed(i,67,3);
 for(int i=4;i<=8;i++)q.Observe(new GameMetrics{Temp=67,Poll=13},3,i);
 Check(q.Level==Stage.Smart,"frozen sensor exits performance");
 q=new HeatPolicy();
 for(int i=0;i<9;i++)q.Observe(new GameMetrics{Temp=82,Poll=1},null,i);
 Check(q.Level==Stage.Cool,"one stale reading cannot trigger sustained heat");
 q=new HeatPolicy();
 for(int i=0;i<12;i++)feed(i,60,null);
 Check(q.Level==Stage.Smart,"missing game CPU data prevents upward probe");
 var caps=new System.Collections.Generic.List<SavedLimit>{new SavedLimit{Target=1500},new SavedLimit{Target=2000,AC=1700},new SavedLimit{Target=3000,DC=2900}};
 foreach(var stage in new[]{Stage.Protect,Stage.Performance,Stage.Cool,Stage.Smart}){
   HeatPolicy.Retarget(caps,stage);
   var goal=stage==Stage.Protect?2600:stage==Stage.Performance?3400:stage==Stage.Cool?2800:3000;
   Check(caps[0].Target==1500 && caps[1].Target==(goal==3400?2200:goal-1000) && caps[2].Target==goal && caps[1].Limited(caps[1].AC)<=1700 && caps[2].Limited(caps[2].DC)<=2900,"LP E P target and AC/DC constraints for "+stage);
 }
 var c=new CostTotals(); c.Add(2,.16,20,8);c.Add(1,.16,26,8);
 Check(Math.Abs(c.Cpu(8)-4.0/3)<1e-6 && c.Peak==2 && c.AverageMb==22 && c.MaxMb==26 && c.Row(8).Split(',').Length==11,"resource average, peak and CSV schema");
 var cfg=new Settings();cfg.Adaptive.Add(new GamePower{File="Demo.exe",Preview=true});
 Check(GamePower.For(cfg,"play.exe").OwnsCpu && !GamePower.For(cfg,"DEMO.EXE").OwnsCpu,"pause and enabled profiles");
 for(int i=0;i<8;i++){
   AppLang.Index=i;
   Check(MainWindow.StartText(true,false).Contains("ADMIN") && MainWindow.ThemeName(true)!=MainWindow.ThemeName(false),"theme and startup language "+i);
 }
 Console.WriteLine(count+" checks passed.");
 }}
