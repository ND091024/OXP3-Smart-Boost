using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace OXP3Boost {
    internal sealed partial class MainWindow {

        readonly Label selectedGame=new Label(),gameCount=new Label(),tip=new Label(),liveLine=new Readout("live"),details=new Label();
        readonly Button tools=new Touch(),toggle=new Touch(),delete=new Touch();
        readonly Button inspect=new Touch(),homeTest=new Touch(),homeRead=new Touch();
        readonly Panel body=new Panel();
        TableLayoutPanel home,options;
        bool reloading,editOK,adminMissing;
        string pageName;
        readonly Label profileCard=new Readout("plan"),boostCard=new Readout("bolt"),thermalCard=new Readout("heat"),sensorCard=new Readout("bars");
        internal static string L(string text){return text.Split('|')[AppLang.Index];}
        static string EditLabel(){return L("스마트 부스트|Smart Boost|スマートブースト|智能加速|Boost inteligente|Boost inteligente|Smart Boost|Boost intelligent");}
        static string Paused(){return L("사용 안 함|Disabled|無効|已停用|Desactivado|Desativado|Deaktiviert|Désactivé");}
        static string EnableLabel(bool paused){return paused?L("사용하기|Enable|有効にする|启用|Activar|Ativar|Aktivieren|Activer"):L("사용 중지|Disable|無効にする|停用|Desactivar|Desativar|Deaktivieren|Désactiver");}
        static string TemperatureGuide(){return L("4단계|4 stages|4段階|4 阶段|4 etapas|4 níveis|4 Stufen|4 niveaux")+"  ·  70 / 78 / 82°C  ›";}
        static string StageGuide(){
            return String.Join("\r\n",new[]{
                StageName(Stage.Performance)+"    <70°C  ·  CPU ≥2.0 × 3s    →    3400 / 2200 MHz",
                StageName(Stage.Smart)+"    →    3000 / 2000 MHz",
                StageName(Stage.Cool)+"    ≥78°C    →    2800 / 1800 MHz",
                StageName(Stage.Protect)+"    ≥82°C × 5s    →    2600 / 1600 MHz",
                "", "P / E  ·  LP-E 1500 MHz",
                L("CPU 2.0 = 논리 코어 2개 분량의 게임 부하|CPU 2.0 = game load of 2 logical CPUs|CPU 2.0 = ゲーム負荷が論理コア2個分|CPU 2.0 = 游戏占用相当于两个逻辑核心|CPU 2.0 = carga de juego de 2 CPU lógicas|CPU 2.0 = jogo usando 2 CPUs lógicas|CPU 2.0 = Spiellast von 2 logischen CPUs|CPU 2.0 = charge du jeu de 2 processeurs logiques"),
                StageName(Stage.Performance)+" → "+StageName(Stage.Smart)+"    ≥73°C  /  CPU <1.25 × 5s",
                StageName(Stage.Protect)+" ≤79°C → "+StageName(Stage.Cool)+"    ·    ≤75°C → "+StageName(Stage.Smart),
                "HWiNFO  ·  CPU Package"});
        }
        static string EmptyTitle(){return L("게임을 등록하세요|Add your first game|ゲームを登録|添加游戏|Añade un juego|Adicione um jogo|Spiel hinzufügen|Ajouter un jeu");}
        static string SensorHelp(){return L("온도 제어를 사용하려면 HWiNFO 공유 메모리를 켜세요.|Enable HWiNFO shared memory for temperature control.|温度制御には HWiNFO の共有メモリをオンにしてください。|请启用 HWiNFO 共享内存以使用温度控制。|Activa la memoria compartida de HWiNFO para el control térmico.|Ative a memória compartilhada do HWiNFO para controle térmico.|Für Temperaturregelung HWiNFO-Speicherfreigabe aktivieren.|Activez la mémoire partagée HWiNFO pour la gestion thermique.");}
        static string ManualHint(){return L("와트는 원엑스콘솔에서 직접 설정하세요.|Set wattage directly in OneXConsole.|電力はOneXConsoleで設定します。|请在OneXConsole中设置功耗。|Ajusta la potencia en OneXConsole.|Ajuste a potência no OneXConsole.|Leistung in OneXConsole einstellen.|Réglez la puissance dans OneXConsole.");}
        string SelectedFile(){int i=games.SelectedIndex;return i>=0 && i<settings.Games.Count?settings.Games[i]:"";}
        static TableLayoutPanel LayoutBox(float[] cols,params float[] rows){
            var t=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,ColumnCount=cols.Length,RowCount=rows.Length};
            foreach(float x in cols)t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,x));
            foreach(float y in rows)t.RowStyles.Add(new RowStyle(SizeType.Percent,y));
            return t;
        }
        static void Put(TableLayoutPanel grid,Control c,int x,int y,int span=1){
            c.Dock=DockStyle.Fill;
            var b=c as Button;
            if(b!=null){
                b.AutoSize=false;b.Padding=new Padding(2);b.Margin=new Padding(4);
                b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Edge;
                b.UseVisualStyleBackColor=false;b.BackColor=Color.White;b.ForeColor=Ink;b.AutoEllipsis=true;
            }
            var l=c as Label;
            if(l!=null){l.AutoEllipsis=true;l.TextAlign=ContentAlignment.MiddleLeft;l.ForeColor=Ink;l.Padding=new Padding(6,0,3,0);}
            grid.Controls.Add(c,x,y);if(span>1)grid.SetColumnSpan(c,span);
        }
        static Label Heading(string name,float n){
            return new Label{Text=name,Font=new Font("Segoe UI",n,FontStyle.Bold)};
        }
        static void Accent(Button b,bool active){
            b.BackColor=active?Tint:Surface;b.ForeColor=active?Blue:Ink;
            b.FlatAppearance.BorderColor=active?Blue:Edge;
        }
        static void Bind(Button b,string label,Action action){
            b.Text=label;b.Click+=delegate{action();};
        }
        void BuildTouchLayout(CheckBox startup,Button minimize,Button quit){
            SuspendLayout();
            Font=new Font("Segoe UI",10F);BackColor=Canvas;
            ClientSize=new Size(1024,650);MinimumSize=new Size(800,510);WindowState=FormWindowState.Maximized;
            pageName=L("설정 · 진단|Settings · Tests|設定・診断|设置与诊断|Ajustes · Pruebas|Ajustes · Testes|Optionen · Tests|Options · Tests");
            var grid=LayoutBox(new float[]{100},12,10,66,12);grid.Padding=new Padding(10,5,10,6);
            var head=LayoutBox(new float[]{21,22,19,18,20},100);
            Put(head,new Readout("brand"){Text="Smart Boost\r\nOXP3   /   v0.7.2"},0,0);
            Put(head,startButton,1,0);Put(head,enable,2,0);Put(head,tools,3,0);
            startButton.Click+=delegate{if(!changingStartup)startup.Checked=!startup.Checked;};
            var themes=LayoutBox(new float[]{50,50},100);
            Put(head,themes,4,0);Put(themes,lightButton,0,0);Put(themes,darkButton,1,0);
            Bind(lightButton,ThemeName(false),delegate{ChooseTheme(false);});
            Bind(darkButton,ThemeName(true),delegate{ChooseTheme(true);});
            foreach(var b in new[]{lightButton,darkButton}){
                b.Margin=new Padding(1,4,1,4);b.Padding=Padding.Empty;
                b.Font=new Font("Segoe UI",9F,FontStyle.Bold);
            }
            minimize.Padding=startButton.Padding=Padding.Empty;
            startup.AutoSize=false;startup.Padding=new Padding(7,0,2,0);startup.TextAlign=ContentAlignment.MiddleLeft;
            Put(grid,head,0,0);Put(grid,liveLine,0,1);
            liveLine.BackColor=Ink;liveLine.ForeColor=Color.White;liveLine.Margin=new Padding(4,2,4,5);
            liveLine.Font=new Font("Segoe UI",10F,FontStyle.Bold);
            Put(grid,body,0,2);
            var footer=LayoutBox(new float[]{64,19,17},100);
            minimize.Tag="hide";quit.Tag="exit";
            minimize.AccessibleDescription=L("트레이에 유지|Keep in tray|トレイに常駐|保留在托盘|Mantener en bandeja|Manter na bandeja|Im Infobereich behalten|Garder dans la zone de notification");
            Put(grid,footer,0,3);Put(footer,notice,0,0);Put(footer,minimize,1,0);Put(footer,quit,2,0);
            notice.ForeColor=Muted;notice.Click+=delegate{if(notice.Text.Length>0)MessageBox.Show(this,notice.Text,Text);};
            home=LayoutBox(new float[]{37,63},100);body.Controls.Add(home);
            var side=LayoutBox(new float[]{54,46},13,70,17);
            side.Margin=new Padding(2,3,7,3);side.Padding=new Padding(5);side.Tag="surface";
            Put(home,side,0,0);Put(side,gameCount,0,0,2);gameCount.Font=new Font("Segoe UI",11F,FontStyle.Bold);
            Put(side,games,0,1,2);games.BorderStyle=BorderStyle.None;
            add.Text=L("＋ 실행 중인 게임|＋ Running game|＋ 実行中|＋ 运行中|＋ En ejecución|＋ Em execução|＋ Laufend|＋ En cours");browse.Text=L("＋ EXE 선택|＋ EXE file|＋ EXE 選択|＋ 选择 EXE|＋ Archivo EXE|＋ Arquivo EXE|＋ EXE-Datei|＋ Fichier EXE");
            browse.Click+=delegate{EditList(AddGame);};
            Put(side,add,0,2);Put(side,browse,1,2);
            var right=LayoutBox(new float[]{100},16,9,16,9,23,11,16);
            right.Margin=new Padding(6,3,2,3);right.Tag="surface";right.Padding=new Padding(8);
            Put(home,right,1,0);
            var bar=LayoutBox(new float[]{54,23,23},100);
            Put(bar,selectedGame,0,0);selectedGame.UseMnemonic=false;selectedGame.Font=new Font("Segoe UI",13F,FontStyle.Bold);
            selectedGame.Click+=delegate{if(SelectedFile()!="")MessageBox.Show(this,SelectedFile(),Text);};
            Put(bar,toggle,1,0);Put(bar,delete,2,0);
            toggle.Click+=delegate{EditList(ToggleGame);};
            Bind(delete,AppLang.T(104,"선택 삭제"),ConfirmRemoval);
            Put(right,bar,0,0);
            Put(right,Heading(L("제어 범위|Controls|制御範囲|控制范围|Controles|Controles|Steuerung|Contrôles"),10),0,1);
            Put(right,profileCard,0,2);
            profileCard.Cursor=Cursors.Hand;
            profileCard.Click+=delegate{MessageBox.Show(this,StageGuide(),EditLabel(),MessageBoxButtons.OK,MessageBoxIcon.Information);};
            Put(right,Heading(L("현재 기기 상태|Device status|現在の状態|设备状态|Estado del equipo|Estado do dispositivo|Gerätestatus|État de l’appareil"),10),0,3);
            var cards=LayoutBox(new float[]{34,33,33},100);
            Put(cards,boostCard,0,0);Put(cards,thermalCard,1,0);Put(cards,sensorCard,2,0);
            foreach(var card in new[]{profileCard,boostCard,thermalCard,sensorCard}){
                card.TextAlign=ContentAlignment.MiddleCenter;card.Margin=new Padding(4);
                card.Font=Font;
            }
            Put(right,cards,0,4);
            Put(right,tip,0,5);tip.Text=ManualHint();tip.TextAlign=ContentAlignment.MiddleCenter;
            var foot=LayoutBox(new float[]{34,33,33},100);
            var homeDiag=new Touch();
            Put(foot,homeTest,0,0);Put(foot,homeRead,1,0);Put(foot,homeDiag,2,0);
            homeTest.Text=AppLang.T(153,"간편 테스트");homeTest.Click+=async delegate{await QuickTest();};
            homeRead.Text=AppLang.T(152,"현재 상태 읽기");homeRead.Click+=async delegate{await InspectFse();};
            homeDiag.Text=AppLang.T(32,"코어 클럭 · 진단");homeDiag.Click+=async delegate{await OpenDiagnostics();};
            Put(right,foot,0,6);
            options=LayoutBox(new float[]{34,33,33},16,16,16,16,36);
            options.Tag="surface";options.Visible=false;body.Controls.Add(options);
            Bind(tools,pageName,delegate{SwitchTools(!options.Visible);});
            var lang=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Language"};
            lang.Items.AddRange(AppLang.Names);lang.SelectedIndex=AppLang.Saved;
            lang.SelectionChangeCommitted+=delegate{try{MessageBox.Show(this,AppLang.Save(lang.SelectedIndex),"Language");}catch(Exception ex){ShowError(ex);}};

            Put(options,startup,0,0);Put(options,Heading(L("언어|Language|言語|语言|Idioma|Idioma|Sprache|Langue"),10),1,0);Put(options,lang,2,0);lang.Dock=DockStyle.None;lang.Anchor=AnchorStyles.Left|AnchorStyles.Right;
            var report=new Touch();
            SetButton(inspect,AppLang.T(152,"현재 상태 읽기"),async delegate{await InspectFse();});
            SetButton(cycle,AppLang.T(153,"간편 테스트"),async delegate{await QuickTest();});
            Put(options,history,0,1);Put(options,cycle,1,1);Put(options,inspect,2,1);
            var logs=new Touch();Bind(logs,AppLang.T(110,"로그 열기"),OpenLog);
            Put(options,logs,0,2);Put(options,report,1,2,2);
            report.Text=L("보고서 저장|Export report|レポート保存|导出报告|Exportar informe|Exportar relatório|Bericht speichern|Exporter le rapport");
            report.Click+=async delegate{report.Enabled=false;try{var path=await Task.Run(()=>LocalReport.Create(Paths.DirectoryPath));MessageBox.Show(this,path,report.Text);}catch(Exception ex){ShowError(ex);}finally{if(!report.IsDisposed)report.Enabled=true;}};
            Put(options,summary,0,3,2);Put(options,remove,2,3);
            Put(options,events,0,4,2);Put(options,details,2,4);
            events.BackColor=details.BackColor=Canvas;
            details.Click+=delegate{MessageBox.Show(this,details.Text,Text);};
            summary.Click+=delegate{MessageBox.Show(this,summary.Text+"\r\n"+UsageLog.Last,Text);};
            Controls.Add(grid);SetupDiagnostics(grid);
            ResumeLayout(true);
            EventLine(AppLang.T(155,"창을 닫아도 감시는 계속됩니다. 다시 열려면 OXP3Boost.exe를 실행하세요."));
        }
        void SwitchTools(bool on){
            home.Visible=!on;options.Visible=on;
            tools.Text=on?L("← 게임 목록|← Games|← ゲーム一覧|← 游戏列表|← Juegos|← Jogos|← Spiele|← Jeux"):pageName;

            DrawButtons();
        }
        bool Confirm(string message){
            return MessageBox.Show(this,message,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void ConfirmRemoval(){
            string file=SelectedFile();if(!editOK || file=="")return;
            if(Confirm(remove.Text+"?\r\n"+file) && editOK && Native.Same(file,SelectedFile()))EditList(RemoveGame);
        }
        void ChooseProfile(){DrawButtons();}
        void ToggleGame(){
            string file=SelectedFile();if(file=="" || !editOK)return;
            var before=settings.Adaptive;bool pause=GamePower.For(settings,file).OwnsCpu;
            settings.Adaptive=before.Where(g=>!Native.Same(file,g.File)).ToList();
            if(pause)settings.Adaptive.Add(new GamePower{File=file,Preview=true});
            try{Paths.Save(settings);}
            catch{settings.Adaptive=before;throw;}
            ReloadList(games.SelectedIndex);
        }
        void DrawHome(bool editable){
            if(home==null)return;
            editOK=editable;
            if(!Visible && !settingsOpen)return;
            Accent(enable,settings.Enabled);
            enable.Text=L("게임 자동 감시|Game monitoring|ゲーム監視|游戏监控|Monitor de juegos|Monitor de jogos|Spielüberwachung|Suivi des jeux")+"\r\n"+(settings.Enabled?L("켜짐|On|オン|开|Sí|Sim|An|Oui"):L("꺼짐|Off|オフ|关|No|Não|Aus|Non"));
            enable.AccessibleDescription=settings.Enabled?AppLang.T(121,"자동 감시 중지"):AppLang.T(107,"자동 감시 시작");
            string state=settings.Enabled?AppLang.T(112,"감시 중"):AppLang.T(113,"감시 꺼짐");
            gameCount.Text=L("등록 게임|Games|ゲーム|已注册|Juegos|Jogos|Spiele|Jeux")+"  "+games.Items.Count;
            string file=SelectedFile();bool set=file!="",paused=set && !GamePower.For(settings,file).OwnsCpu;
            selectedGame.Text=set?Path.GetFileName(file):EmptyTitle();
            homeTest.Enabled=cycle.Enabled=editable;homeRead.Enabled=inspect.Enabled=!busy && !testActive;
            tip.Text=adminMissing && !runningSession?L("관리자 권한 권장  ·  OXP3 Smart Boost|Run as admin  ·  OXP3 Smart Boost|管理者として起動  ·  OXP3 Smart Boost|建议以管理员身份启动  ·  OXP3 Smart Boost|Ejecuta como administrador  ·  OXP3 Smart Boost|Execute como administrador  ·  OXP3 Smart Boost|Als Administrator starten  ·  OXP3 Smart Boost|Lancer en administrateur  ·  OXP3 Smart Boost"):runningSession && !metrics.Temp.HasValue?SensorHelp():ManualHint();
            if(runningSession && !testActive && metrics.Temp.HasValue && (metrics.Temp<70 || appliedStage==Stage.Performance)){
                string text=heat.Demand.HasValue?heat.Demand.Value.ToString("0.00"):"—";
                tip.Text=L("게임 CPU|Game CPU|ゲーム CPU|游戏 CPU|CPU del juego|CPU do jogo|Spiel-CPU|CPU du jeu")+"  "+text+"   ·   "+StageName(Stage.Performance)+" ≥ 2.0 × 3s   ·   <70°C";
            }
            if(!set && !adminMissing && !runningSession)tip.Text=AppLang.T(117,"게임 EXE를 등록한 뒤 자동 감시 시작을 누르세요.");
            if(!editable)gameCount.Text+="  ·  "+L("편집 잠김|Locked|ロック中|已锁定|Bloqueado|Bloqueado|Gesperrt|Verrouillé");
            toggle.Text=EnableLabel(paused);
            delete.Enabled=toggle.Enabled=remove.Enabled=editable && set;
            profileCard.Text=!set?EditLabel():paused?Paused():EditLabel()+"\r\n"+TemperatureGuide();
            profileCard.BackColor=set && !paused?Tint:Canvas;
            profileCard.ForeColor=set && !paused?Blue:Muted;
            bool verified=runningSession && targetVerified && attemptedTarget==Profile.Smart;
            string waiting=AppLang.T(39,"대기 중");
            string current=verified?"ON":policy.Pending?AppLang.T(124,"전환 확인 중"):waiting;
            boostCard.Text="CPU Boost\r\n"+current;
            thermalCard.Text="CPU Package\r\n"+(runningSession?Temp():"—");
            sensorCard.Text=EditLabel()+"\r\n"+(verified?StageName(appliedStage):"—");
            boostCard.BackColor=thermalCard.BackColor=sensorCard.BackColor=Canvas;
            boostCard.ForeColor=verified?Positive:Muted;
            thermalCard.ForeColor=runningSession && metrics.Temp>=78?Alert:Ink;
            sensorCard.ForeColor=verified?(appliedStage==Stage.Protect?Alert:Blue):Muted;
            liveLine.ForeColor=policy.Pending && !verified?Color.FromArgb(255,199,100):settings.Enabled || verified?Mint:Color.LightGray;
            string title=runningSession?Path.GetFileName(GameScan.Matched):"";
            if(testActive)title=AppLang.T(153,"간편 테스트");
            liveLine.Text=(exitRequested?L("종료 대기|Exit pending|終了待ち|等待退出|Salida pendiente|Saída pendente|Beenden ausstehend|Fermeture en attente"):state)+(title!=""?"    /    "+title:"")+"\r\nCPU Boost   "+current;
            details.Text=startupInfo+"\r\n"+(runningSession?metrics.Status+" "+Temp():"")+"\r\n"+UsageLog.Last;
        }
    }
}
