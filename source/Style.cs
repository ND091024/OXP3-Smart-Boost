using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace OXP3Boost{
    internal sealed partial class MainWindow {
        static Color Mint {get{return Color.FromArgb(64,225,186);}}
        static Color Strip {get{return Dark?Color.FromArgb(17,42,45):Color.FromArgb(20,44,58);}}
        static Color Soft {get{return Dark?Color.FromArgb(34,40,49):Color.FromArgb(243,246,249);}}
        static void Round(Graphics g,RectangleF r,float radius,Color fill,Color border){
            if(r.Width<2 || r.Height<2)return;
            float d=Math.Min(Math.Min(r.Width,r.Height),2*radius);
            using(var curve=new GraphicsPath()){
                curve.AddArc(r.X,r.Y,d,d,180,90);curve.AddArc(r.Right-d,r.Y,d,d,270,90);
                curve.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);curve.AddArc(r.X,r.Bottom-d,d,d,90,90);curve.CloseFigure();
                using(var brush=new SolidBrush(fill))g.FillPath(brush,curve);
                if(border.A>0)using(var pen=new Pen(border))g.DrawPath(pen,curve);
            }
        }
        static void Print(Graphics g,string value,RectangleF r,float size,Color fg,bool bold=false,bool center=false){
            if(r.Width<2 || r.Height<2 || String.IsNullOrEmpty(value))return;
            using(var f=new Font(Environment.OSVersion.Platform==PlatformID.Win32NT?"Segoe UI":"Noto Sans CJK KR",Math.Max(6,size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var pen=new SolidBrush(fg))
            using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
                g.DrawString(value,f,pen,r,fmt);
        }
        // Icons are drawn only when an existing control is invalidated.
        static void Glyph(Graphics g,string kind,float x,float y,float size,Color fg){
            var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24,size/24);
            using(var p=new Pen(fg,1.85f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var b=new SolidBrush(fg)){
                if(kind=="exit"){g.DrawArc(p,3,3,18,18,-55,290);g.DrawLine(p,12,1,12,12);}
                if(kind=="hide"){g.DrawLine(p,12,3,12,15);g.DrawLine(p,6,10,12,16);g.DrawLine(p,18,10,12,16);g.DrawLine(p,3,21,21,21);}
                if(kind=="bolt")g.FillPolygon(b,new PointF[]{new PointF(14,1),new PointF(3,14),new PointF(11,14),new PointF(9,23),new PointF(21,9),new PointF(13,9)});
                if(kind=="cpu"){
                    g.DrawRectangle(p,5,5,14,14);g.DrawRectangle(p,9,9,6,6);
                    for(int a=8;a<18;a+=4){g.DrawLine(p,a,2,a,5);g.DrawLine(p,a,19,a,22);g.DrawLine(p,2,a,5,a);g.DrawLine(p,19,a,22,a);}
                }
                if(kind=="heat"){
                    g.DrawArc(p,9,2,6,6,180,180);g.DrawLine(p,9,5,9,13);g.DrawLine(p,15,5,15,13);
                    g.DrawArc(p,7,12,10,10,-53,286);g.DrawLine(p,12,9,12,17);g.FillEllipse(b,10,15,4,4);
                }
                if(kind=="bars"){for(int k=0;k<3;k++)g.DrawLine(p,5+7*k,19,5+7*k,14-5*k);}
                if(kind=="game"){
                    g.DrawBezier(p,2,15,3,4,5,5,12,6);g.DrawBezier(p,12,6,19,5,21,4,22,15);
                    g.DrawBezier(p,22,15,23,21,19,20,16,16);g.DrawLine(p,16,16,8,16);g.DrawBezier(p,8,16,5,20,1,21,2,15);
                    g.DrawLine(p,6,11,10,11);g.DrawLine(p,8,9,8,13);g.FillEllipse(b,14,11,2,2);g.FillEllipse(b,17,9,2,2);
                }
            }
            g.Restore(state);
        }
        static void Tile(Graphics g,Rectangle r,string kind,string text,float scale,Color fg,Color parent){
            if(r.Width<=4 || r.Height<=4)return;
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            g.SetClip(r,CombineMode.Intersect);g.TranslateTransform(r.Left,r.Top);
            float w=r.Width,h=r.Height,u=Math.Min(scale,Math.Min(w/97f,h/40f));
            string[] t=text.Replace("\r","").Split('\n');
            string a=t[0],v=t.Length>1?t[1]:"";
            using(var bg=new SolidBrush(parent))g.FillRectangle(bg,0,0,w,h);
            if(kind=="brand"){
                float s=Math.Min(h*.70f,w*.24f);
                Round(g,new RectangleF(0,(h-s)/2,s,s),s*.25f,ActionFill,Color.Transparent);
                Glyph(g,"bolt",s*.12f,h/2-s*.38f,s*.76f,Color.White);
                float x=s+7*u;
                Print(g,a,new RectangleF(x,h*.5f-22*u,w-x,24*u),Math.Min(17*u,(w-x)/6.55f),Ink,true);
                Print(g,v,new RectangleF(x,h*.50f+2*u,w-x,19*u),Math.Min(11*u,(w-x)/8f),Muted,true);
            }else if(kind=="live"){
                Round(g,new RectangleF(0,0,w,h),10*u,Strip,Color.Transparent);
                float x=21*u;
                using(var b=new SolidBrush(fg))g.FillEllipse(b,x-4*u,h*.5f-4*u,8*u,8*u);
                Print(g,a,new RectangleF(x+11*u,0,w*.69f,h),14*u,Color.White,true);
                float label=Math.Min(w*.27f,195*u);
                Print(g,v,new RectangleF(w-label,0,label,h),12*u,fg,true,true);
            }else if(kind=="plan"){
                Round(g,new RectangleF(0,0,w,h),10*u,Tint,Color.Transparent);
                Glyph(g,"cpu",14*u,h/2-12*u,24*u,fg);
                Print(g,a,new RectangleF(48*u,0,w*.48f-44*u,h),Math.Min(15*u,(w*.48f-44*u)/Math.Max(1,a.Length*(AppLang.Index==0 || AppLang.Index==2?.96f:.57f))),fg,true);
                Print(g,v,new RectangleF(w*.49f,0,w*.50f,h),Math.Min(13*u,w*.48f/Math.Max(1,v.Length*(AppLang.Index==0?.77f:.55f))),fg,true,true);
            }else{
                Round(g,new RectangleF(0,0,w,h),10*u,Soft,Color.Transparent);
                float pad=10*u,icon=Math.Min(17*u,w*.14f);
                Glyph(g,kind,pad,h*.29f-icon/2,icon,Muted);
                Print(g,a,new RectangleF(pad+icon+5*u,0,w-pad-icon-7*u,h*.57f),Math.Min(12*u,(w-pad-icon-7*u)/Math.Max(1,a.Length*(a=="CPU Package"?.59f:AppLang.Index==0 || AppLang.Index==2?.97f:.57f))),Muted,true);
                Print(g,v,new RectangleF(pad,h*.42f,w-2*pad,h*.55f),Math.Min(Math.Min(23*u,h*.32f),(w-2*pad)/Math.Max(4,v.Length*.83f)),fg,true);
            }
            g.Restore(state);
        }
        class Readout:Label{
            readonly string role;
            internal Readout(string name){role=name;DoubleBuffered=true;UseMnemonic=false;}
            protected override void OnPaint(PaintEventArgs e){
                Tile(e.Graphics,ClientRectangle,role,Text,Font.SizeInPoints>0?Font.GetHeight(e.Graphics)/17f:1f,ForeColor,Parent.BackColor);
            }
        }
        static void Face(Graphics g,Rectangle r,string label,Color bg,Color fg,Color line,float u,bool filled){
            if(r.Width<4 || r.Height<4)return;
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            Round(g,new RectangleF(r.X+1,r.Y+1,r.Width-2,r.Height-2),9*u,bg,line);
            var a=label.Replace("\r","").Split('\n');
            for(int k=0;k<a.Length;k++){
                float band=Math.Min(r.Height/a.Length,23*u);
                var area=new RectangleF(r.X+3,r.Y+(r.Height-band*a.Length)*.5f+band*k,r.Width-6,band);
                float size=Math.Min((a.Length>1?12:13.5f)*u,area.Height*.68f);
                if(a[k].Length>1)size=Math.Min(size,(area.Width-3)/Math.Max(1,a[k].Length*(AppLang.Index==0 || AppLang.Index==2 || AppLang.Index==3?.88f:.59f)));
                Print(g,a[k],area,size,fg,filled || k==1,true);
            }
            g.Restore(state);
        }
        sealed class Touch:Button{
            bool over,down;
            internal Touch(){DoubleBuffered=true;UseMnemonic=false;}
            protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
            protected override void OnMouseLeave(EventArgs e){over=down=false;Invalidate();base.OnMouseLeave(e);}
            protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
            protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
            protected override void OnPaint(PaintEventArgs e){
                e.Graphics.Clear(Parent==null?Canvas:Parent.BackColor);
                bool fill=BackColor==ActionFill;
                Color bg=!Enabled?Soft:down?Tint:over && !fill?FlatAppearance.MouseOverBackColor:BackColor;
                string role=Tag as string;
                if(Enabled && (role=="exit" || role=="hide") && Width>=8 && Height>=8){
                    bool quit=role=="exit";
                    Color fg=quit?Alert:Ink;
                    if(quit)bg=Dark?(over || down?Color.FromArgb(84,40,48):Color.FromArgb(55,32,38)):
                        (over || down?Color.FromArgb(255,217,221):Color.FromArgb(255,242,243));
                    var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                    float u=Math.Min(Font.GetHeight(g)/17f,Math.Min(Height/40f,Width/118f));
                    Round(g,new RectangleF(1,1,Width-2,Height-2),9*u,bg,quit?Alert:Edge);
                    float n=Math.Min(14*u,(Width-40*u)/Math.Max(1,Text.Length*(AppLang.Index==0||AppLang.Index==2||AppLang.Index==3?1f:.66f)));
                    float span=Math.Min(Width-10*u,26*u+Text.Length*n*(AppLang.Index==0||AppLang.Index==2||AppLang.Index==3?1f:.66f));
                    Glyph(g,role,(Width-span)/2,Height/2-9*u,18*u,fg);
                    Print(g,Text,new RectangleF(26*u,0,Width-26*u,Height),n,fg,true,true);
                }else Face(e.Graphics,ClientRectangle,Text,bg,!Enabled?Muted:down?Blue:ForeColor,Focused && ShowFocusCues?Blue:FlatAppearance.BorderColor,
                    Font.GetHeight(e.Graphics)/17f,fill || BackColor==Tint);
                if(Focused && ShowFocusCues && Width>12 && Height>12)ControlPaint.DrawFocusRectangle(e.Graphics,new Rectangle(5,5,Width-10,Height-10),ForeColor,bg);
            }
        }
        static void DrawRow(Graphics g,Rectangle r,string name,string mode,bool enabled,bool chosen,float u){
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var b=new SolidBrush(Surface))g.FillRectangle(b,r);
            float h=r.Height,w=r.Width,s=Math.Min(h*.64f,40*u),x=r.X+11*u,y=r.Y;
            if(chosen)Round(g,new RectangleF(r.X+2,y+2,w-4,h-4),9*u,Tint,Color.Transparent);
            Round(g,new RectangleF(x,y+(h-s)/2,s,s),8*u,chosen?ActionFill:Soft,Color.Transparent);
            Glyph(g,"game",x+s*.17f,y+h*.5f-s*.33f,s*.66f,chosen?Color.White:Muted);
            x+=s+9*u;
            Print(g,name,new RectangleF(x,y+h*.04f,r.Right-x-26*u,h*.5f),14*u,chosen?Blue:Ink,true);
            Print(g,mode,new RectangleF(x,y+h*.49f,r.Right-x-24*u,h*.43f),12*u,Muted);
            using(var b=new SolidBrush(enabled?Positive:Muted))g.FillEllipse(b,r.Right-20*u,y+h*.5f-3.5f*u,7*u,7*u);
            g.Restore(state);
        }
    }
}
