using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
namespace OXP3Boost {
    internal sealed partial class MainWindow {
        // Status text remains available to accessibility tools, even for owner-drawn items.
        sealed class GameRow {
            internal string Mode,State,Game;
            public override string ToString(){return Mode+"  "+State+"  "+Game;}
        }
        GameRow MenuRow(string file){
            bool on=GamePower.For(settings,file).OwnsCpu;
            return new GameRow{Mode=on?EditLabel():Paused(),State=on?"CPU":"—",Game=Path.GetFileNameWithoutExtension(file)};
        }
        const TextFormatFlags RowFlags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
        void MeasureRows(){
            games.ItemHeight=Math.Min(230,Math.Max(54,games.Font.Height*3));
            games.Invalidate();
        }
        void DrawGameRow(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=games.Items.Count)return;
            var row=games.Items[e.Index] as GameRow;if(row==null)return;
            bool chosen=(e.State & DrawItemState.Selected)!=0;
            var r=e.Bounds;
            DrawRow(e.Graphics,r,row.Game,row.Mode,row.State=="CPU",chosen,Font.GetHeight(e.Graphics)/17f);
            if(chosen && (e.State & DrawItemState.Focus)!=0 && games.Focused)e.DrawFocusRectangle();
        }
    }
}
