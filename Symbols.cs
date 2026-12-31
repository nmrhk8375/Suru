using System.Drawing;
using System.Drawing.Drawing2D;

namespace Suru
{
    internal static class Symbols
    {
        // Vector icons for the Windows navigation and dashboard.
        public static Bitmap Draw(int kind,Color color,int size)
        {
            var image=new Bitmap(size,size);
            using(var g=Graphics.FromImage(image))
            using(var p=new Pen(color,1.65f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(size/24f,size/24f);
                switch(kind)
                {
                    case 0:
                        for(int i=0;i<4;i++) g.DrawRectangle(p,3+i%2*11,3+i/2*11,7,7);
                        break;
                    case 1:
                        g.DrawBezier(p,6,10,0,10,0,1,7,6);
                        g.DrawBezier(p,18,10,24,10,24,1,17,6);
                        g.DrawLine(p,6,2,8,5);
                        g.DrawLine(p,18,2,16,5);
                        g.DrawBezier(p,6,8,6,4,18,4,18,8);
                        g.DrawLine(p,6,8,7,17);
                        g.DrawLine(p,18,8,17,17);
                        g.DrawEllipse(p,7,15,10,6);
                        foreach(int x in new[]{9,15}) g.DrawLine(p,x,10,x,11);
                        foreach(int x in new[]{10,14}) g.DrawLine(p,x,18,x+.2f,18);
                        break;
                    case 2:
                        g.DrawBezier(p,12,2,8,8,5,11,5,14);
                        g.DrawArc(p,5,7,14,14,0,180);
                        g.DrawBezier(p,19,14,19,11,16,8,12,2);
                        g.DrawArc(p,8,10,8,8,100,75);
                        break;
                    case 3:
                        g.DrawPolygon(p,new[]{new Point(9,3),new Point(15,3),new Point(15,9),new Point(21,9),new Point(21,15),new Point(15,15),new Point(15,21),new Point(9,21),new Point(9,15),new Point(3,15),new Point(3,9),new Point(9,9)});
                        break;
                    case 4:
                        g.DrawRectangle(p,3,8,18,12);
                        g.DrawRectangle(p,15,12,6,4);
                        g.DrawRectangle(p,3,4,16,4);
                        break;
                    case 5:
                        g.DrawLine(p,3,21,21,21);
                        g.DrawLine(p,6,17,6,11);
                        g.DrawLine(p,12,17,12,3);
                        g.DrawLine(p,18,17,18,7);
                        break;
                }
            }
            return image;
        }
    }
}
