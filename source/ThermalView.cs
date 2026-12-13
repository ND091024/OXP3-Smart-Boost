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
        private bool appliedLower,readingMetrics,signalPending;
        private uint fpsGame,lastStamp;
        private readonly Queue<string> samples=new Queue<string>();
        private DateTime recentDrift,previousClock,lastStage,lastWake;
        private int stableP,stableE,shiftP,shiftE,limitEvents;
        private long metricsPolls;
        private double fpsBelow,fpsHot;
        private int countBelow,countHot;
        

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
            heat=new HeatPolicy{Cool=profile==Profile.Smart && appliedLower};metrics=new GameMetrics{Status=AppLang.T(213,"온도 확인 중")};samples.Clear();
            sessionSensor=lastSensorError="";
            countBelow=countHot=0;fpsBelow=fpsHot=0;lastStamp=0;metricsPolls=0;
            stableP=stableE=shiftP=shiftE=limitEvents=0;
            recentDrift=previousClock=DateTime.MinValue; lastStage=DateTime.UtcNow;
            try{meter.Reset();}catch(Exception e){Paths.Log(AppLang.T(214,"앱 부하 측정 불가 ")+e.Message);}
            if(profile==Profile.Smart){
                changes.Open(plan);
                Paths.Log(changes.Active?AppLang.T(215,"전원 정책 알림 감시 시작"):AppLang.T(216,"전원 정책 주기 확인 사용"));
            }
            sensors.Start();thermalTimer.Interval=1000;thermalTimer.Start();
        }
        private void EndThermal()
        {
            changes.Dispose();signalPending=false;wake.Stop();
            try{meter.Update(true);Paths.Log(meter.Summary());}catch{}
            if(!diagnosticsOpen || !Visible)thermalTimer.Stop();
            else {thermalTimer.Interval=1000;thermalTimer.Start();}
            Paths.Log(HeatSummary());
        }
        private void ReleaseThermal()
        {
            thermalTimer.Dispose();wake.Dispose();changes.Dispose();meter.Dispose();
        }
        private string HeatBadge()
        {
            if(!runningSession)return "";
            return (lastProfile==Profile.Smart?(appliedLower?AppLang.T(217," 저발열"):AppLang.T(218," 기본")):"")+
                (metrics.Temp.HasValue?"  "+Temp():AppLang.T(219,"  ·  온도 미연결"));
        }
        private string Temp(){return metrics.Temp.HasValue?metrics.Temp.Value.ToString("0.0")+"°C":"—";}
        private string MetricSuffix()
        {
            return "  ·  "+Temp()+(metrics.Fps.HasValue?"  ·  "+metrics.Fps.Value.ToString("0.0")+" FPS":"");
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
            uint pid=runningSession?fpsGame:0;
            try{
                var next=await Task.Run(()=>GameMetrics.Read(pid));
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
                bool changed=heat.Observe(next);
                if(next.Fps.HasValue && next.FrameStamp!=lastStamp && next.Temp.HasValue){
                    lastStamp=next.FrameStamp;
                    if(next.Temp>=80){countHot++;fpsHot+=next.Fps.Value;}
                    else{countBelow++;fpsBelow+=next.Fps.Value;}
                }
                if(newPoll && next.Temp>=80 && heat.HotSamples==1)DiagnosticEvent(AppLang.T(220,"첫 80°C 이상 표본")+MetricSuffix());
                if(changed && lastProfile==Profile.Smart)
                    DiagnosticEvent((heat.Cool?AppLang.T(221,"78°C 이상 감지"):AppLang.T(222,"75°C 이하 복귀 조건 충족"))+MetricSuffix());
                if(next.Temp.HasValue || next.Fps.HasValue){
                    if(samples.Count>=900)samples.Dequeue();
                    samples.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff")+"  "+(appliedLower?AppLang.T(217,"저발열"):lastProfile.ToString())+
                        "  "+Temp()+"  "+(next.Fps.HasValue?next.Fps.Value.ToString("0.0"):"—")+"  "+incidents.Changes);
                }
                if(lastProfile==Profile.Smart && appliedLower!=heat.Cool && targetVerified && !busy)await CheckGames();
                if(!IsDisposed && !exiting && Visible){DrawButtons();UpdateDiagnostics();}
            }catch(Exception e){Paths.Log(AppLang.T(223,"온도 진단 오류 ")+e.Message);}
            finally{readingMetrics=false;}
        }
        private string HeatSummary()
        {
            return AppLang.T(224,"CPU Package 최고 ")+(heat.Valid==0?"—":heat.Max.ToString("0.0")+"°C")+AppLang.T(225," · 80°C 이상 ")+heat.HotSamples+
                " / "+heat.Valid+AppLang.T(226," 표본 · 저발열 전환 ")+limitEvents+AppLang.T(17,"회");
        }
        private void DrawHeat()
        {
            if(!diagnosticsOpen || !Visible)return;
            string source=metrics.Temp.HasValue?"CPU Package  "+Temp():metrics.Status;
            string status=lastProfile==Profile.Smart?(appliedLower?AppLang.T(217,"저발열"):AppLang.T(218,"기본")):lastProfile.ToString();
            heatLabel.Text=source+"    ·    "+(sessionStart==DateTime.MinValue?"Smart 78°C ↓  /  75°C ↑":(runningSession?"":AppLang.T(227,"직전 "))+status+
                AppLang.T(228,"    ·    최고 ")+(heat.Valid>0?heat.Max.ToString("0.0")+"°C":"—")+AppLang.T(229,"    ·    80°C 이상 ")+heat.HotSamples+" / "+heat.Valid+AppLang.T(230," 표본"))+
                (runningSession && metrics.Fps.HasValue?"   ·   "+metrics.Fps.Value.ToString("0.0")+" FPS":"");
            heatLabel.BackColor=!metrics.Temp.HasValue?Color.FromArgb(255,242,209):metrics.Temp>=78?Color.FromArgb(255,226,213):Color.FromArgb(218,243,235);
            heatLabel.ForeColor=Color.FromArgb(31,56,87);
            loadLabel.Text=(sessionStart==DateTime.MinValue?AppLang.T(39,"대기 중"):(runningSession?"":AppLang.T(227,"직전  "))+meter.Brief())+
                (runningSession && lastProfile==Profile.Smart?(changes.Active?AppLang.T(231,"    ·    정책 알림 감시"):AppLang.T(232,"    ·    주기 감시")):"")+
                AppLang.T(233,"    ·    저발열 전환 ")+limitEvents+AppLang.T(17,"회");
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
            b.AppendLine(HeatSummary()).AppendLine(meter.Summary());
            b.AppendLine(AppLang.T(240,"게임 중 센서 조회 ")+metricsPolls+AppLang.T(241,"회 · ")+sessionSensor+AppLang.T(242," · Smart 78°C 진입 / 75°C 복귀"));
            if(lastSensorError!="")b.AppendLine(AppLang.T(243,"게임 중 마지막 센서 오류 · ")+lastSensorError);
            b.AppendLine(AppLang.T(244,"현재 센서 · ")+metrics.Status+" "+Temp()+" · "+metrics.Layout+" · poll "+metrics.Poll);
            b.AppendLine(AppLang.T(245,"안정 구간 추정 최고 P / E 계열 ")+stableP+" / "+stableE+AppLang.T(246," MHz · 전환·불일치 인접 구간 ")+shiftP+" / "+shiftE+AppLang.T(247," MHz (0은 표본 없음)"));
            b.AppendLine(AppLang.T(248,"RTSS 화면 전경 표본 평균 FPS  ·  80°C 미만 ")+(countBelow==0?"—":(fpsBelow/countBelow).ToString("0.0"))+
                " ("+countBelow+AppLang.T(249,")  ·  80°C 이상 ")+(countHot==0?"—":(fpsHot/countHot).ToString("0.0"))+" ("+countHot+")");
            b.AppendLine(AppLang.T(250,"온도 구간별 표본은 장면별 부하와 프레임 생성의 영향을 받습니다. 인과관계를 입증하지 않습니다."));
            b.AppendLine(AppLang.T(251,"시각 / 단계 / CPU Package / RTSS FPS / 누적 상한 변경 횟수 (최근 900건, 동일 센서 값 재표시 가능)"));
            foreach(string line in samples)b.AppendLine(line);
        }
    }
}
