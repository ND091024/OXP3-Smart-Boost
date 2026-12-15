using System;
using System.IO;
using System.Diagnostics;
using OXP3Boost;
class BuildGate{
 static void Main(){
  var s=new WatchPolicy(false);var h=new HeatPolicy();var m=new GameMetrics();var stats=new CostTotals();
  var t=new DateTime(2026,1,1);
  var p=Process.GetCurrentProcess();long before=GC.GetTotalMemory(true);
  int perf=0,protect=0;var meter=new GameDemand();var cpu=p.TotalProcessorTime;var watch=Stopwatch.StartNew();
  for(int i=0;i<19200;i++){
    bool? request=s.Decide(true,i%100<90?Match.Running:Match.NotRunning,t.AddMilliseconds(i*800));
    if(request==true && !s.Pending)s.Begin();
    if(request==false)s.Finish();
    m.Temp=i%30<12?68:i%30<22?83:74;m.Poll=i+1;
    var demand=meter.Sample(5,1,(long)i*30000000,i);
    h.Observe(m,demand,i);
    if(h.Level==Stage.Performance)perf++;
    if(h.Level==Stage.Protect)protect++;stats.Add(.8,.001,24,8);
  }
  watch.Stop();double cpuMs=(p.TotalProcessorTime-cpu).TotalMilliseconds;
  long retained=GC.GetTotalMemory(true)-before;
  Console.WriteLine("Policy microbenchmark only (no GUI, OS scans or device). 19200 synthetic samples.");
  Console.WriteLine("Elapsed ms {0:F3} CPU ms {1:F3} retained managed delta {2} B",watch.Elapsed.TotalMilliseconds,cpuMs,retained);
  Console.WriteLine("Performance ticks {0}, thermal protection ticks {1}, process peak working set {2} bytes",perf,protect,p.PeakWorkingSet64);
  if(perf==0||protect!=3200||h.Entries!=640||stats.Samples!=19200||s.Pending||retained>1048576 || cpuMs>1000)throw new Exception("policy regression");
  Console.WriteLine("PASS policy, thermal switching and resource aggregation");
 }
}
