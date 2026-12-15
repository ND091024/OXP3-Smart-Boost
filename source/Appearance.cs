using System;
using System.Drawing;
using System.Windows.Forms;
namespace OXP3Boost {
    internal sealed partial class MainWindow {
        // One main form per app. No theme timer, registry watcher or game hook.
        internal static bool Dark;
        static Color Ink {get{return Dark?Color.FromArgb(239,243,249):Color.FromArgb(24,40,63);}}
        static Color Blue {get{return Dark?Color.FromArgb(84,229,194):Color.FromArgb(0,110,93);}}
        static Color Muted {get{return Dark?Color.FromArgb(182,193,207):Color.FromArgb(78,95,118);}}
        static Color Canvas {get{return Dark?Color.FromArgb(12,15,19):Color.FromArgb(239,243,246);}}
        internal static Color Surface {get{return Dark?Color.FromArgb(25,28,34):Color.White;}}
        internal static Color Tint {get{return Dark?Color.FromArgb(15,57,53):Color.FromArgb(220,247,238);}}
        static Color Edge {get{return Dark?Color.FromArgb(76,87,104):Color.FromArgb(211,221,235);}}
        static Color ActionFill {get{return Color.FromArgb(0,110,93);}}
        static Color Alert {get{return Dark?Color.FromArgb(255,143,148):Color.FromArgb(183,27,41);}}
        static Color Positive {get{return Dark?Color.FromArgb(92,231,161):Color.FromArgb(0,106,57);}}
        readonly Button startButton=new Touch(),lightButton=new Touch(),darkButton=new Touch();
        internal static string ThemeName(bool black){
            return black?L("블랙|Black|黒|黑色|Negro|Preto|Schwarz|Noir"):L("화이트|White|白|白色|Blanco|Branco|Weiß|Blanc");
        }
        internal static string WindowsStartLabel(){
            return L("Windows 자동 실행|Windows startup|Windows 自動起動|Windows 自启动|Inicio con Windows|Iniciar com Windows|Windows-Autostart|Au démarrage");
        }
        internal static string StartText(bool enabled,bool failed){
            return WindowsStartLabel()+"\r\n"+(failed?L("확인 필요|Check|要確認|需确认|Revisar|Verificar|Prüfen|Vérifier"):
                enabled?L("켜짐 · ADMIN|On · ADMIN|オン · ADMIN|开 · ADMIN|Sí · ADMIN|Sim · ADMIN|An · ADMIN|Oui · ADMIN"):
                L("꺼짐|Off|オフ|关|No|Não|Aus|Non"));
        }
        void PaintStartup(){
            bool failed=startupInfo==AppLang.T(91,"시작 설정 확인 실패");
            bool on=!failed && startup.Checked;
            startButton.Text=StartText(on,failed);
            startButton.AccessibleName=startButton.Text.Replace("\r\n"," ");
            startup.AccessibleName=WindowsStartLabel();
            Accent(startButton,on);
            startButton.ForeColor=startup.ForeColor=failed?Alert:on?Positive:Ink;
            if(on || failed)startButton.FlatAppearance.BorderColor=failed?Alert:Positive;
        }
        void ChooseTheme(bool black){
            if(black==Dark)return;
            settings.BlackTheme=black;
            try{Paths.Save(settings);}
            catch(Exception ex){settings.BlackTheme=Dark;ShowError(ex);return;}
            Dark=black;
            ApplyTheme();
            DrawButtons();
        }
        void ApplyTheme(){
            SuspendLayout();
            try{
                ColorTree(this,Canvas);
                liveLine.BackColor=Dark?Tint:Ink;liveLine.ForeColor=Color.White;
                tip.BackColor=Tint;tip.ForeColor=Blue;
                heading.ForeColor=Blue;notice.ForeColor=details.ForeColor=Muted;
                events.BackColor=details.BackColor=Canvas;
                PaintStartup();
                Accent(lightButton,!Dark);Accent(darkButton,Dark);
                lightButton.AccessibleName=ThemeName(false);darkButton.AccessibleName=ThemeName(true);
                register.BackColor=ActionFill;register.ForeColor=Color.White;register.FlatAppearance.BorderColor=ActionFill;
                delete.ForeColor=Alert;remove.ForeColor=Alert;
                tip.BackColor=Surface;tip.ForeColor=Muted;
                games.Invalidate();Invalidate(true);
            }finally{ResumeLayout(true);}
        }
        static void ColorTree(Control c,Color parent){
            var tag=c.Tag as string;
            var b=c as Button;
            if(b!=null){
                b.UseVisualStyleBackColor=false;b.FlatStyle=FlatStyle.Flat;
                b.FlatAppearance.MouseOverBackColor=Dark?Color.FromArgb(43,61,84):Color.FromArgb(220,234,255);
                b.FlatAppearance.MouseDownBackColor=Tint;
                Accent(b,false);
                return;
            }
            Color bg=tag=="surface"?Surface:parent,fg=Ink;
            if(tag=="diag-head"){bg=Color.FromArgb(34,64,102);fg=Color.White;}
            else if(tag!=null && tag.StartsWith("diag-")){
                bg=tag.EndsWith("-alt")?Canvas:Surface;
                if(tag.StartsWith("diag-current"))fg=Dark?Color.FromArgb(94,223,222):Color.FromArgb(0,104,116);
            }
            if(c is ListBox || c is NumericUpDown || c is ComboBox)bg=Surface;
            var combo=c as ComboBox;if(combo!=null)combo.FlatStyle=FlatStyle.Flat;
            var box=c as CheckBox;if(box!=null)box.UseVisualStyleBackColor=false;
            c.BackColor=bg;c.ForeColor=fg;
            if(c is Form || c is Panel || c is GroupBox)
                foreach(Control child in c.Controls)ColorTree(child,bg);
        }
    }
}
