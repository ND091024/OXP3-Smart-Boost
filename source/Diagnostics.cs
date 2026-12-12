using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace OXP3Boost
{
    internal sealed partial class MainWindow
    {
        private readonly System.Windows.Forms.Timer sensors=new System.Windows.Forms.Timer{Interval=1600};
        private readonly ClockReader reader=new ClockReader();
        private readonly Dictionary<int,int> peak=new Dictionary<int,int>();
        private readonly List<string> journal=new List<string>();
        private readonly Label heading=new Label(),caption=new Label(),trace=new Label(),message=new Label();
        private readonly Label[,] cells=new Label[14,4];
        private TableLayoutPanel diagnostics,mainGrid;
        private string sensorError="",sourceName="확인 중";
        private CoreReading[] readings=new CoreReading[0];
        private PlanSample latest;
        private Incidents incidents=new Incidents();
        private bool sampling,diagnosticsOpen;
        private int generation,acSide=-1,measuredGeneration=-1;
        private DateTime collected,checkLimits,sessionStart,retrySensor;
        private Profile lastProfile;
        private Guid watched;
        private bool runningSession;
        private string lastIssue="",segmentCaps="";

        private void DiagnosticEvent(string line)
        {
            string stamp=DateTime.Now.ToString("HH:mm:ss.fff");
            journal.Insert(0,stamp+"   "+line);
            if(journal.Count>120)journal.RemoveAt(120);
            Paths.Log(line);
            EventLine(line);
        }
        private void StartRecord(Profile profile,Guid plan)
        {
            if(runningSession && lastProfile==profile && watched==plan)return;
            if(runningSession)FinishRecord("모드 또는 전원 관리 옵션 전환");
            generation++; sessionStart=DateTime.Now;
            segmentCaps="";peak.Clear();journal.Clear();incidents=new Incidents();latest=null;
            lastIssue="";watched=plan;lastProfile=profile;runningSession=true;
            checkLimits=DateTime.MinValue;
            BeginThermal(profile,plan);
            DiagnosticEvent(profile+" 시작 · "+sessionStart.ToString("HH:mm:ss"));
            Paths.Log("진단 계획 "+plan+" · C 번호는 Windows 전원 효율 클래스");
            UpdateDiagnostics();
        }
        private void FinishRecord(string reason)
        {
            if(!runningSession)return;
            DiagnosticEvent(reason+" · 상한 변경 "+incidents.Changes+"회 / 복구 확인 "+incidents.Recovered+"회");
            Paths.Log("구간 최고 추정 MHz "+string.Join(", ",peak.OrderBy(t=>t.Key).Select(t=>"CPU"+t.Key+"="+t.Value)));
            EndThermal();
            runningSession=false;generation++;latest=null;
            UpdateDiagnostics();
        }
        private void Track(PlanSample sample)
        {
            latest=sample;
            if(!runningSession || watched!=sample.Plan || lastProfile!=Profile.Smart)return;
            if(segmentCaps=="" && sample.Expected.Count>0){
                segmentCaps=String.Join("  ",sample.Expected)+" MHz";
                DiagnosticEvent("Smart 상한 · "+segmentCaps);
            }
            var detail=incidents.Observe(sample,DateTime.UtcNow);
            if(detail!=null) {
                recentDrift=DateTime.UtcNow;
                DiagnosticEvent(detail+MetricSuffix());
                Paths.Log("변경 당시 AC/DC · "+sample.Observed()+" · 부스트 "+sample.Boost[0]+"/"+sample.Boost[1]+" · "+sourceName);
            }
            string restored=incidents.Confirm(sample,DateTime.UtcNow);
            if(restored!=null){recentDrift=DateTime.UtcNow;DiagnosticEvent(restored);}
            UpdateDiagnostics();
        }

        // Called inside the single watcher. No parallel power writes or diagnosis callbacks.
        private async Task<bool> NeedsRepair(Profile mode)
        {
            if(DateTime.UtcNow<checkLimits)return false;
            checkLimits=DateTime.UtcNow.AddSeconds(mode==Profile.Smart?2:8);
            PlanSample sample;
            try{sample=await Task.Run(()=>PowerPolicy.Inspect(mode==Profile.Smart));}
            catch(Exception e){
                latest=null;
                if(lastIssue!=e.Message){lastIssue=e.Message;DiagnosticEvent("정책 조회 보류 · "+e.Message);}
                return false;
            }
            if(sample.Plan!=lastPlan){
                DiagnosticEvent("전원 관리 옵션 변경 · 새 계획 확인");
                return true;
            }
            Track(sample);
            if(sample.Boost.Any(v=>v!=PowerPolicy.Mode(true))){
                DiagnosticEvent("부스트 변경 · 어댑터/배터리 "+sample.Boost[0]+"/"+sample.Boost[1]);
                return true;
            }
            return sample.Drift;
        }

        private async Task VerifiedRecord(Profile mode,Guid id)
        {
            if(mode==Profile.Off){FinishRecord("게임 종료 · OFF 및 상한 복원");return;}
            StartRecord(mode,id);
            try{
                var snap=await Task.Run(()=>PowerPolicy.Inspect(mode==Profile.Smart));
                Track(snap);
                if(snap.Drift)checkLimits=DateTime.MinValue;
            }catch(Exception e){DiagnosticEvent("설정 읽기 지연 · "+e.Message);}
        }
        private void StopSampling()
        {
            ReleaseThermal();
            sensors.Stop();sensors.Dispose();
            if(!sampling)reader.Dispose();
        }
        private async Task SampleClocks()
        {
            if(sampling || exiting || IsDisposed)return;
            if(!runningSession && !(diagnosticsOpen && Visible)){
                if(measuredGeneration>=0){reader.Dispose();measuredGeneration=-1;}
                sensors.Stop();
                return;
            }
            if(DateTime.UtcNow<retrySensor)return;
            sampling=true;
            int token=generation;
            bool restart=token!=measuredGeneration;
            try{
                var data=await Task.Run(()=>reader.Collect(restart));
                if(token!=generation || exiting || IsDisposed)return;
                measuredGeneration=token;readings=data;collected=DateTime.Now;
                sensorError=data.Any(c=>c.Ratio>0)?"":restart?"첫 측정 대기 중":"유효한 표본 없음";
                if(runningSession && lastMatch==Match.Running && targetVerified){
                    SplitPeaks(data);
                    foreach(var c in data)if(c.MHz>0 && (!peak.ContainsKey(c.Id)||peak[c.Id]<c.MHz))peak[c.Id]=c.MHz;
                }
                if(diagnosticsOpen && Visible && !runningSession){
                    try{
                        var sample=await Task.Run(()=>PowerPolicy.Inspect(false));
                        if(token==generation && !runningSession)latest=sample;
                    }catch{if(token==generation)latest=null;}
                }
            }catch(Exception ex){
                sensorError=ex.Message;reader.Dispose();readings=new CoreReading[0];
                retrySensor=DateTime.UtcNow.AddSeconds(15);
                Paths.Log("클럭 읽기 · "+sensorError);
            }finally{
                sampling=false;
                if(exiting||IsDisposed)reader.Dispose();
                else UpdateDiagnostics();
            }
        }

        private static string Number(int n){return n>0?n.ToString("N0"):"—";}
        private void UpdateDiagnostics()
        {
            if(IsDisposed || exiting)return;
            var line="변경 "+incidents.Changes+"회   /   복구 "+incidents.Recovered+"회";
            history.Text="코어 클럭 · 진단"+(incidents.Changes>0?"  ("+incidents.Changes+")":"");
            if(!diagnosticsOpen || !Visible)return;
            if(!message.Text.StartsWith("저장 "))
                message.Text=segmentCaps!=""?"게임 중 Smart 목표   ·   "+segmentCaps+"    |    현재 상한은 "+sourceName+" 기준입니다.":"구간 최고는 게임 실행 중 측정한 값입니다.   — 는 측정 대기 또는 자료 없음입니다.";
            DrawHeat();
            heading.Text=(runningSession?lastProfile+" 실행 중":sessionStart==DateTime.MinValue?"대기 중":"OFF · 직전 "+lastProfile)+
                "     "+line+(incidents.Waiting && runningSession?"   · 확인 중":"");
            caption.Text=sourceName+"   ·   "+(collected==DateTime.MinValue?"측정 준비":collected.ToString("HH:mm:ss"))+
                "   ·   단위 MHz   ·   "+(sensorError==""?"Windows 성능 카운터 기반 추정치":sensorError);
            for(int i=0;i<14;i++){
                var row=i<readings.Length?readings[i]:null;
                if(row==null){for(int j=0;j<4;j++)cells[i,j].Text="";continue;}
                cells[i,0].Text=row.Label+"  "+row.Id+"  · C"+row.Class;
                cells[i,1].Text=measuredGeneration!=generation?"—":row.MHz>0?Number(row.MHz):row.Ratio>0?row.Ratio.ToString("0")+"%":"—";
                cells[i,2].Text=peak.ContainsKey(row.Id)?Number(peak[row.Id]):"—";
                cells[i,3].Text=latest==null?"—":latest.Display(row.Class,acSide);
            }
            trace.Text=journal.Count==0?"Smart 실행 중 상한값이 바뀌면 이곳에 기록됩니다.":String.Join(Environment.NewLine,journal.Take(3));
        }

        private void RecordSource()
        {
            int side=-1;
            try{
                var status=SystemInformation.PowerStatus.PowerLineStatus;
                if(status==PowerLineStatus.Online)side=0;
                if(status==PowerLineStatus.Offline)side=1;
            }catch{}
            string name=side==0?"어댑터":side==1?"배터리":"전원 미확인";
            if(side!=acSide && runningSession && acSide>=0)DiagnosticEvent("전원 변경 · "+sourceName+" → "+name);
            acSide=side;sourceName=name;
        }
        private void SaveDiagnostic()
        {
            try{
                string dir=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if(String.IsNullOrWhiteSpace(dir))throw new IOException("문서 폴더를 확인할 수 없습니다.");
                string file="OXP3-Diag-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt";
                var sb=new StringBuilder("OXP3 Smart Boost 0.6.3 · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine().AppendLine(heading.Text).AppendLine(caption.Text);
                if(sessionStart!=DateTime.MinValue)sb.AppendLine("측정 구간 시작 "+sessionStart.ToString("yyyy-MM-dd HH:mm:ss"));
                if(segmentCaps!="")sb.AppendLine("게임 중 Smart 상한 "+segmentCaps);
                sb.AppendLine("논리 CPU / 그룹 / 기준 MHz / 성능 % / 추정 MHz / 구간 최고 추정 MHz / 현재 상한");
                foreach(var c in readings)sb.AppendLine(c.Id+" / "+c.Label+" C"+c.Class+" / "+Number(c.Base)+" / "+
                    (c.Ratio>0?c.Ratio.ToString("0.00"):"—")+" / "+Number(c.MHz)+" / "+(peak.ContainsKey(c.Id)?Number(peak[c.Id]):"—")+
                    " / "+(latest==null?"—":latest.Display(c.Class,acSide)));
                if(latest!=null)sb.AppendLine("현재 상한 AC/DC (같으면 1개) "+latest.Observed());
                sb.AppendLine("변경 시각은 앱이 차이를 읽은 시각입니다. 변경한 프로세스와 실제 순간 클럭은 측정하지 않습니다.");
                foreach(var item in journal.AsEnumerable().Reverse())sb.AppendLine(item);
                ThermalReport(sb);
                File.WriteAllText(Path.Combine(dir,file),sb.ToString(),Encoding.UTF8);
                message.Text="저장 완료   ·   문서 폴더   /   "+file;
            }catch(Exception e){message.Text="저장 실패 · "+e.Message;}
        }
        private static void Style(Label label,int size,bool bold)
        {
            label.Dock=DockStyle.Fill;label.TextAlign=ContentAlignment.MiddleLeft;
            label.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);
            label.AutoEllipsis=true;label.UseMnemonic=false;
        }
        private void SetupDiagnostics(TableLayoutPanel home)
        {
            mainGrid=home;
            diagnostics=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=8,Visible=false,
                BackColor=Color.FromArgb(243,246,250),Padding=new Padding(12)};
            diagnostics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(var n in new[]{8,6,8,6,43,12,7,10})diagnostics.RowStyles.Add(new RowStyle(SizeType.Percent,n));
            Style(heading,15,true);Style(caption,11,false);Style(trace,11,false);Style(message,10,false);
            heading.ForeColor=Color.FromArgb(22,68,119);
            diagnostics.Controls.Add(heading,0,0);diagnostics.Controls.Add(caption,0,1);
            var table=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=9,RowCount=8};
            foreach(var n in new[]{16,11,11,11,2,16,11,11,11})table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,n));
            for(int row=0;row<8;row++)table.RowStyles.Add(new RowStyle(SizeType.Percent,12.5f));
            for(int i=0;i<16;i++)for(int j=0;j<4;j++){
                int r=i%8;
                var l=new Label{Margin=new Padding(0,1,0,1),Padding=new Padding(4,0,0,0)};
                Style(l,11,r==0 || j==1);
                l.ForeColor=r==0?Color.White:j==1?Color.FromArgb(0,104,116):Color.FromArgb(31,56,87);
                l.BackColor=r==0?Color.FromArgb(34,64,102):r%2==1?Color.White:Color.FromArgb(232,238,246);
                if(r==0)l.Text=new[]{"논리 CPU","현재 추정","구간 최고","현재 상한"}[j];
                else cells[(i/8)*7+r-1,j]=l;
                table.Controls.Add(l,j+5*(i/8),r);
            }
            Style(heatLabel,12,true);
            heatLabel.Padding=new Padding(8,0,0,0);
            diagnostics.Controls.Add(heatLabel,0,2);
            Style(loadLabel,11,false);diagnostics.Controls.Add(loadLabel,0,3);
            diagnostics.Controls.Add(table,0,4);diagnostics.Controls.Add(trace,0,5);diagnostics.Controls.Add(message,0,6);
            var actions=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=4};
            for(int i=0;i<4;i++)actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            var handlers=new Action[]{delegate{diagnosticsOpen=false;diagnostics.Visible=false;mainGrid.Visible=true;},
                SaveDiagnostic,OpenLog,HideSettings};
            for(int i=0;i<4;i++){
                int ix=i;
                var b=new Button{Dock=DockStyle.Fill,Text=new[]{"설정으로","진단 저장","기록 열기","창 숨기기"}[i]};
                b.Click+=delegate{handlers[ix]();};actions.Controls.Add(b,i,0);
            }
            diagnostics.Controls.Add(actions,0,7);Controls.Add(diagnostics);
            SetupThermal();
            sensors.Tick+=async delegate{if(exiting)return;if(runningSession || (diagnosticsOpen && Visible))RecordSource();await SampleClocks();};
        }
        private async Task OpenDiagnostics()
        {
            mainGrid.Visible=false;diagnosticsOpen=true;diagnostics.Visible=true;
            message.Text="구간 최고는 게임 실행 중 측정한 값입니다.  — 는 측정 대기 또는 자료 없음입니다.";
            sensors.Start();RecordSource();UpdateDiagnostics();
            if(runningSession)checkLimits=DateTime.MinValue;
            else {thermalTimer.Start();await ReadMetrics();}
            await SampleClocks();
        }
    }
}
