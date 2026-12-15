using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace OXP3Boost{
internal sealed partial class MainWindow{
 static Graphics pg;
 static float unit=1.1f;
 static void txt(string t,int x,int y,int w,int h,float sz,bool bold=true,bool mid=false){
  Print(pg,t,new RectangleF(x,y,w,h),sz,bold?Ink:Muted,bold,mid);
 }
 static void btn(string t,int x,int y,int w,int h,int m=0){
  Face(pg,new Rectangle(x,y,w,h),t,m==1?Tint:m==2?ActionFill:m==3?Soft:Surface,m==1?Blue:m==2?Color.White:m==3?Muted:m==4?Alert:Ink,m==1?Blue:m==2?ActionFill:Edge,unit,m==1||m==2);
 }
 static void card(string k,string s, int x,int y,int w,int h,Color color){
  Tile(pg,new Rectangle(x,y,w,h),k,s,unit,color,Surface);
 }
 static void render(bool dark){
  Dark=dark;pg.Clear(Canvas);pg.SmoothingMode=SmoothingMode.AntiAlias;
  Tile(pg,new Rectangle(13,6,204,88),"brand","Smart Boost\r\nOXP3   /   v0.7.0",unit,Ink,Canvas);
  btn(StartText(true,false),227,10,239,80,1);
  btn("자동 감시 중지",474,10,192,80,1);btn("설정 · 진단",674,10,181,80);btn("창 숨기기",863,10,122,80);
  btn(ThemeName(false),990,10,98,80,dark?0:1);btn(ThemeName(true),1090,10,98,80,dark?1:0);
  Tile(pg,new Rectangle(14,99,1172,64),"live","감시 중    /    FC27.exe\r\nCPU Boost   ON",unit,Mint,Canvas);
  using(var b=new SolidBrush(Surface)){pg.FillRectangle(b,12,171,427,483);pg.FillRectangle(b,453,171,735,483);}
  txt("등록 게임  7",26,177,207,76,18);btn("＋ 게임 등록",238,180,192,68,3);
  int i=0;
  foreach(string s in new[]{"FC27","ForzaHorizon6","SparkingZERO","ff7rebirth","LongshotLauncher","Longshot","longshot-game"}){
   DrawRow(pg,new Rectangle(20,254+i*56,411,56),s,i==4?Paused():EditLabel(),i!=4,i==0,1.05f);i++;
  }
  txt("FC27.exe",470,179,365,75,21);
  btn(EnableLabel(false),853,183,157,67,3);btn("선택 삭제",1018,183,157,67,3);
  txt("제어 범위",470,254,500,42,16);
  card("plan",EditLabel()+"\r\n"+TemperatureGuide(),465,300,711,67,Blue);
  txt("현재 기기 상태",470,371,510,42,16);
  card("bolt","CPU Boost\r\nON",465,417,236,99,Positive);
  card("heat","CPU Package\r\n68.5°C",709,417,229,99,Ink);
  card("bars",EditLabel()+"\r\n퍼포먼스",946,417,230,99,Blue);
  txt("게임 CPU  2.64   ·   퍼포먼스 ≥ 2.0 × 3s   ·   <70°C",465,520,710,51,15,false,true);
  btn("간편 테스트",465,575,229,67,3);btn("현재 상태 읽기",702,575,230,67);btn("코어 클럭 · 진단",940,575,236,67);
  txt("감시 중  ·  스마트 부스트",20,657,1150,57,15,false);
 }
 static void Main(){
  AppLang.Index=0;
  using(var both=new Bitmap(1200,1456))using(var compos=Graphics.FromImage(both)){
   compos.Clear(Color.FromArgb(112,126,138));
   for(int i=0;i<2;i++)using(var img=new Bitmap(1200,720))using(pg=Graphics.FromImage(img)){
    render(i==0);compos.DrawImageUnscaled(img,0,i*736);
   }
   both.Save("OXP3-v0.7.0-UI.png",ImageFormat.Png);
   using(var thumb=new Bitmap(both,820,995))thumb.Save("screen.png",ImageFormat.Png);
  }
  foreach(int n in new[]{16,32,48,64,128,256})using(var img=new Bitmap(n,n))using(pg=Graphics.FromImage(img)){
    pg.SmoothingMode=SmoothingMode.AntiAlias;
    Round(pg,new RectangleF(0,0,n-1,n-1),n*.25f,ActionFill,Color.Transparent);
    Glyph(pg,"bolt",n*.10f,n*.10f,n*.8f,Color.White);
    img.Save("brand"+n+".png",ImageFormat.Png);
  }
 }
}}
