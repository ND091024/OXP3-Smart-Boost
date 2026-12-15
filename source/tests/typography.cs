using System;
using System.Drawing;
using OXP3Boost;
class Metrics {
 static void Main(){
 using(var img=new Bitmap(10,10))
 using(var g=Graphics.FromImage(img))
 using(var font=new Font("Noto Sans CJK KR",10F))
 using(var small=new Font("Noto Sans CJK KR",9F,FontStyle.Bold)){
 for(int i=0;i<8;i++){AppLang.Index=i;
 Console.WriteLine("{0} {1} {2} {3}",i,g.MeasureString(MainWindow.StartText(true,false),font),g.MeasureString(MainWindow.ThemeName(false),small),g.MeasureString(MainWindow.ThemeName(true),small));}
 }}
}
