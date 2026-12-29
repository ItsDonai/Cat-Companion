using System;
using System.Drawing;
using System.Collections.Generic;

static class SpriteRenderer {
    internal static void Draw(Graphics g, Bitmap sheet, CatModel cat, Rectangle target) {
        int elapsed = (int)((cat.Time-cat.started) % 1000000);
        int row, frame;
        switch (cat.state) {
            case Activity.Climb:
            case Activity.Walk: row=4; frame=elapsed/(cat.game.toy==Toy.None && !cat.motion.approaching ? 100 : 60)%8; break;
            case Activity.Nap: row=6; frame=elapsed/350%4; break;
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
