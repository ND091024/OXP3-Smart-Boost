using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OXP3Boost
{
    internal sealed partial class MainWindow
    {
        private readonly Label heatLabel=new Label(),loadLabel=new Label();
        private readonly Timer thermalTimer=new Timer{Interval=1000};
        private readonly Timer wake=new Timer{Interval=150};
        private readonly LoadMeter meter=new LoadMeter();
        private readonly SchemeWatch changes=new SchemeWatch();
        private HeatPolicy heat=new HeatPolicy();
        private GameMetrics metrics=new GameMetrics{Status=AppLang.T(213,"온도 확인 중")};
        private string sessionSensor="",lastSensorError="";
        private bool readingMetrics,signalPending;
        private Stage appliedStage;
        private GameDemand demand=new GameDemand();
        private readonly int[] stagePolls=new int[4];
        private int loadSamples,loadHigh;
        private double loadPeak;
        private string sessionExe="";
        private string SessionStats(){
            return String.Format(System.Globalization.CultureInfo.InvariantCulture,
                "polls Smart={0} Perf={1} Cool={2} Protect={3} TempValid={4} TempMax={5:0.0} CPUvalid={6} CPUge2={7} CPUeqMax={8:0.00} Changes={9}",
                stagePolls[0],stagePolls[1],stagePolls[2],stagePolls[3],heat.Valid,heat.Max,loadSamples,loadHigh,loadPeak,limitEvents);
        }
        static string StageName(Stage value){
            switch(value){
                case Stage.Performance:return L("퍼포먼스|Performance|性能優先|性能|Rendimiento|Desempenho|Leistung|Performance");
                case Stage.Cool:return AppLang.T(217,"저발열");
                case Stage.Protect:return L("발열 억제|Thermal limit|発熱抑制|控温|Límite térmico|Limite térmico|Hitzeschutz|Limite thermique");
                default:return L("스마트|Smart|スマート|智能|Smart|Smart|Smart|Smart");
            }
        }
        static string StageChanges(){return L("단계 전환|Stage changes|段階変更|阶段切换|Cambios|Mudanças|Stufenwechsel|Transitions");}
        private uint gamePid;
        private readonly Queue<string> samples=new Queue<string>();
        private DateTime recentDrift,previousClock,lastStage,lastWake;
        private int stableP,stableE,shiftP,shiftE,limitEvents;
        private long metricsPolls;
        private void SetupThermal()
        {
            // The registry notification is only a reason to re-read policy.
            // Only CheckGames may request a write, after matching the EXE again.
            changes.Start=delegate{
                if(exiting || IsDisposed || !IsHandleCreated)return;
                try{BeginInvoke((Action)delegate{
                    if(exiting || !runningSession || lastProfile!=Profile.Smart)return;
                    signalPending=true;
                    if(!wake.Enabled)wake.Start();
                });}catch(InvalidOperationException){}
            };
            wake.Tick+=async delegate{
                if(exiting || !runningSession || lastProfile!=Profile.Smart){wake.Stop();return;}
                if(busy)return;
                wake.Stop();
                if(!signalPending)return;
                signalPending=false;
                if(changes.Changed()){
                    checkLimits=DateTime.MinValue;
                    if((DateTime.UtcNow-lastWake).TotalSeconds>=1){
                        lastWake=DateTime.UtcNow;
                        await CheckGames();
                    }
                }
            };
            thermalTimer.Tick+=async delegate{
                if(exiting)return;
                if(!runningSession && !(diagnosticsOpen && Visible)){thermalTimer.Stop();return;}
                await ReadMetrics();
            };
        }
        private void BeginThermal(Profile profile,Guid plan)
        {
            demand=new GameDemand();heat=new HeatPolicy{Level=profile==Profile.Smart?appliedStage:Stage.Smart};metrics=new GameMetrics{Status=AppLang.T(213,"온도 확인 중")};samples.Clear();
            sessionSensor=lastSensorError="";
            metricsPolls=0;Array.Clear(stagePolls,0,4);
            loadSamples=loadHigh=0;loadPeak=0;sessionExe=testActive?"CPU-Test.exe":GameScan.Matched;
            stableP=stableE=shiftP=shiftE=limitEvents=0;
            recentDrift=previousClock=DateTime.MinValue; lastStage=DateTime.UtcNow;
            try{meter.Reset();}catch(Exception e){Paths.Log(AppLang.T(214,"앱 부하 측정 불가 ")+e.Message);}
            if(profile==Profile.Smart){
                changes.Open(plan);
                Paths.Log(changes.Active?AppLang.T(215,"전원 정책 알림 감시 시작"):AppLang.T(216,"전원 정책 주기 확인 사용"));
            }
            if(diagnosticsOpen && Visible)sensors.Start();thermalTimer.Interval=1000;thermalTimer.Start();
        }
        private void EndThermal()
        {
            changes.Dispose();signalPending=false;wake.Stop();
            try{meter.Update(true);Paths.Log(meter.Summary());}catch{}
            if(!diagnosticsOpen || !Visible)thermalTimer.Stop();
            else {thermalTimer.Interval=1000;thermalTimer.Start();}
            Paths.Log(HeatSummary());
            BootLog.Add("CPU SUMMARY",gamePid,sessionExe,SessionStats());
        }
        private void ReleaseThermal()
        {
            thermalTimer.Dispose();wake.Dispose();changes.Dispose();meter.Dispose();
        }
        private string HeatBadge()
        {
            if(!runningSession)return "";
            return (lastProfile==Profile.Smart?" "+StageName(appliedStage):"")+
                (metrics.Temp.HasValue?"  "+Temp():AppLang.T(219,"  ·  온도 미연결"));
        }
        private string Temp(){return metrics.Temp.HasValue?metrics.Temp.Value.ToString("0.0")+"°C":"—";}
        private string MetricSuffix()
        {
            return "  ·  "+Temp();
        }
        private void SplitPeaks(CoreReading[] data)
        {
            DateTime now=DateTime.UtcNow;
            bool boundary=previousClock==DateTime.MinValue || incidents.Waiting || recentDrift>=previousClock.AddSeconds(-2.5) || lastStage>=previousClock;
            previousClock=now;
            int p=0,e=0;
            foreach(var r in data){
                if(r.Label=="P"||r.Label=="P+E")p=Math.Max(p,r.MHz);
                else e=Math.Max(e,r.MHz);
            }
            if(boundary){shiftP=Math.Max(p,shiftP);shiftE=Math.Max(e,shiftE);}
            else{stableP=Math.Max(p,stableP);stableE=Math.Max(e,stableE);}
        }

        private async Task ReadMetrics()
        {
            if(readingMetrics || exiting || IsDisposed)return;
            readingMetrics=true;
            int token=generation;

            try{
                var next=await Task.Run(()=>GameMetrics.Read());
                if(token!=generation || exiting || IsDisposed)return;
                metrics=next;
                int delay=next.Temp.HasValue || next.Status==AppLang.T(210,"HWiNFO 갱신 중")?1000:5000;
                if(thermalTimer.Interval!=delay)thermalTimer.Interval=delay;
                if(!runningSession){DrawHeat();return;}
                if(metricsPolls==0 || !sessionSensor.StartsWith(next.Status+" · ",StringComparison.Ordinal)){
                    sessionSensor=next.Status+" · "+next.Layout;
                    if(!next.Temp.HasValue)lastSensorError=sessionSensor;
                }
                metricsPolls++;
                try{meter.Update(false);}catch{}
                bool newPoll=next.Temp.HasValue && next.Poll>heat.LastPoll;
                uint id=gamePid==0?GameScan.MatchedPid:gamePid;
                double tick=GameDemand.Now;
                double? load=demand.Read(!testActive && next.Temp.HasValue && (next.Temp<70 || heat.Level==Stage.Performance)?id:0,tick);
                if(targetVerified)stagePolls[(int)appliedStage]++;
                if(load.HasValue){loadSamples++;loadPeak=Math.Max(loadPeak,load.Value);if(load.Value>=2)loadHigh++;}
                bool changed=heat.Observe(next,load,tick);
                if(newPoll && next.Temp>=80 && heat.HotSamples==1)DiagnosticEvent(AppLang.T(220,"첫 80°C 이상 표본")+MetricSuffix());
                if(changed && lastProfile==Profile.Smart)
                    DiagnosticEvent("→ "+StageName(heat.Level)+MetricSuffix());
                if(next.Temp.HasValue && (metricsPolls%5==0 || next.Temp>=78)){
                    if(samples.Count>=900)samples.Dequeue();
                    samples.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff")+"  "+StageName(appliedStage)+
                        "  "+Temp()+"  "+incidents.Changes);
                }
                if(lastProfile==Profile.Smart && appliedStage!=heat.Level && targetVerified && !busy)await CheckGames();
                if(!IsDisposed && !exiting && Visible){DrawButtons();UpdateDiagnostics();}
            }catch(Exception e){Paths.Log(AppLang.T(223,"온도 진단 오류 ")+e.Message);}
            finally{readingMetrics=false;}
        }
        private string HeatSummary()
        {
            return AppLang.T(224,"CPU Package 최고 ")+(heat.Valid==0?"—":heat.Max.ToString("0.0")+"°C")+AppLang.T(225," · 80°C 이상 ")+heat.HotSamples+
                " / "+heat.Valid+AppLang.T(230," 표본")+" · "+StageChanges()+" "+limitEvents+AppLang.T(17,"회");
        }
        private void DrawHeat()
        {
            if(!diagnosticsOpen || !Visible)return;
            string source=metrics.Temp.HasValue?"CPU Package  "+Temp():metrics.Status;
            string status=lastProfile==Profile.Smart?StageName(appliedStage):lastProfile.ToString();
            heatLabel.Text=source+"    ·    "+(sessionStart==DateTime.MinValue?TemperatureGuide():(runningSession?"":AppLang.T(227,"직전 "))+status+
                AppLang.T(228,"    ·    최고 ")+(heat.Valid>0?heat.Max.ToString("0.0")+"°C":"—")+AppLang.T(229,"    ·    80°C 이상 ")+heat.HotSamples+" / "+heat.Valid+AppLang.T(230," 표본"));
            heatLabel.BackColor=Dark?(!metrics.Temp.HasValue?Color.FromArgb(65,49,15):metrics.Temp>=78?Color.FromArgb(80,37,26):Color.FromArgb(9,57,46)):!metrics.Temp.HasValue?Color.FromArgb(255,242,209):metrics.Temp>=78?Color.FromArgb(255,226,213):Color.FromArgb(218,243,235);
            heatLabel.ForeColor=Ink;
            loadLabel.Text=(sessionStart==DateTime.MinValue?AppLang.T(39,"대기 중"):(runningSession?"":AppLang.T(227,"직전  "))+meter.Brief())+
                (runningSession && lastProfile==Profile.Smart?(changes.Active?AppLang.T(231,"    ·    정책 알림 감시"):AppLang.T(232,"    ·    주기 감시")):"")+
                "   ·   "+StageChanges()+" "+limitEvents+AppLang.T(17,"회");
            if((message.Text.StartsWith(AppLang.T(56,"저장 완료   ·   문서 폴더   /")) || message.Text.StartsWith(AppLang.T(57,"저장 실패 ·"))))return;
            if(metrics.Temp.HasValue)
                message.Text=(runningSession && segmentCaps!=""?AppLang.T(234,"Smart 목표  ")+segmentCaps+"   ·   ":AppLang.T(235,"온도 연결됨   ·   "))+metrics.Layout;
            else if(metrics.Status==AppLang.T(199,"HWiNFO 공유 꺼짐"))
                message.Text=AppLang.T(236,"HWiNFO 센서와 Shared Memory Support를 확인하세요. 자동으로 다시 확인합니다.");
            else if(metrics.Status==AppLang.T(211,"HWiNFO 읽기 권한 없음"))
                message.Text=AppLang.T(237,"공유 메모리 접근이 거부됐습니다. HWiNFO와 앱의 실행 권한을 확인하세요.");
            else message.Text=metrics.Layout.Length>0?metrics.Layout+AppLang.T(238,"   ·   진단 저장 가능"):AppLang.T(239,"온도 센서를 확인하고 있습니다.");
        }
        private void ThermalReport(StringBuilder b)
        {
            b.AppendLine(HeatSummary()).AppendLine(SessionStats()).AppendLine(meter.Summary()).AppendLine(UsageLog.Last);
            b.AppendLine(AppLang.T(240,"게임 중 센서 조회 ")+metricsPolls+AppLang.T(241,"회 · ")+sessionSensor+" · "+TemperatureGuide());
            if(lastSensorError!="")b.AppendLine(AppLang.T(243,"게임 중 마지막 센서 오류 · ")+lastSensorError);
            b.AppendLine(AppLang.T(244,"현재 센서 · ")+metrics.Status+" "+Temp()+" · "+metrics.Layout+" · poll "+metrics.Poll);
            b.AppendLine(AppLang.T(245,"안정 구간 추정 최고 P / E 계열 ")+stableP+" / "+stableE+AppLang.T(246," MHz · 전환·불일치 인접 구간 ")+shiftP+" / "+shiftE+AppLang.T(247," MHz (0은 표본 없음)"));
            b.AppendLine("Time / CPU Smart / CPU Package / Changes");
            foreach(string line in samples)b.AppendLine(line);
        }
    }
}
