using System;
using System.Drawing;
using System.Collections.Generic;

static class SpriteRenderer {
    internal static void Draw(Graphics g, Bitmap sheet, CatModel cat, Rectangle target) {
        int elapsed = (int)((cat.Time-cat.started) % 1000000);
        int row, frame;
        switch (cat.state) {
            case Activity.Grip: row=8; frame=elapsed<140 ? 0 : 2; break;
            case Activity.Climb: row=4; frame=elapsed/80%8; break;
            case Activity.Walk: row=4; frame=elapsed/(cat.motion.Speed>cat.scale*30 ? 60 : 100)%8; break;
            case Activity.Fall: row=8; frame=3; break;
            case Activity.Land: row=8; frame=4+Math.Min(2,elapsed*3/cat.duration); break;
            case Activity.Nap: row=6; frame=elapsed/350%4; break;
            case Activity.Peek:
                row=9; frame=Math.Min(3,elapsed/100);
                target.Offset(cat.direction*Math.Min(2,elapsed/110)*cat.scale,0);
                break;
            case Activity.Prepare: row=9; frame=Math.Min(3,elapsed/80); break;
            case Activity.Jump: row=8; frame=1+Math.Min(5,elapsed*6/cat.duration); break;
            default: row=0; frame=elapsed/260%4; break;
        }
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        if (cat.direction < 0) { g.TranslateTransform(cat.Width,0); g.ScaleTransform(-1,1); }
        if(cat.state==Activity.Climb) { g.TranslateTransform(0,cat.Height); g.RotateTransform(-90); }
        g.DrawImage(sheet,target,frame*32+6,row*32+12,20,20,GraphicsUnit.Pixel);
    }

}
