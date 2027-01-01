using System;
using System.Windows;
using System.Windows.Media;

namespace Flux
{
    // Vector artwork shares the same geometry for all connection states.
    public class Portal : FrameworkElement
    {
        public bool Connected, Live;
        static Color C(string value) { return (Color)ColorConverter.ConvertFromString("#" + value); }
        static Brush B(string value) { return new SolidColorBrush(C(value)); }
        static Pen P(string value, double w) { return new Pen(B(value), w); }
        static LinearGradientBrush Gradient(string a, string b) { return new LinearGradientBrush(C(a), C(b), 65); }
        static void Round(DrawingContext d, Brush fill, Pen pen, double x, double y, double w, double h, double r)
        {
            d.DrawRoundedRectangle(fill, pen, new Rect(x,y,w,h), r,r);
        }

        protected override void OnRender(DrawingContext d)
        {
            double s = Math.Min(ActualWidth/480,ActualHeight/256);
            d.PushTransform(new TranslateTransform((ActualWidth-480*s)/2,(ActualHeight-256*s)/2));
            d.PushTransform(new ScaleTransform(s,s));
            var center = new Point(224,124);
            var accent = Connected ? "6FF5CC" : "7BA6A8";
            d.DrawEllipse(new RadialGradientBrush(C(Connected ? "414CEEC5" : "2238CBAC"),C("0032CAAD")),null,center,249,166);
            for (int x=12; x<478; x+=14)
                for (int y=10; y<250; y+=14)
                    d.DrawEllipse(B("235FBCB1"),null,new Point(x,y),0.85,0.85);
            for (int i=0; i<5; i++)
                d.DrawEllipse(null,P(i==1 ? "3158DABA" : "1858DABA",1),center,54+29*i,54+29*i);

            // Monitor body and base
            d.PushTransform(new SkewTransform(0, -5, 341, 125));
            Round(d,Gradient("10242A","547071"),null,335,163,25,37,3);
            Round(d,Gradient("6F9092","20383B"),P("688688",1),307,197,81,6,3);
            Round(d,B("0C191D"),P("40555B",1),251,59,198,125,11);
            Round(d,Gradient("344D52","17282E"),P("82A6A7",1.2),247,56,198,125,11);
            Round(d,Gradient("13252D","0B141B"),P("08151D",2),254,63,184,105,6);
            d.DrawEllipse(B(accent),null,new Point(346,174),1.6,1.6);
            d.Pop();

            // Phone frame and side buttons
            d.PushTransform(new RotateTransform(-9,108,127));
            Round(d,B("273D43"),P("50656B",1),71,46,84,163,16);
            Round(d,Gradient("547779","16272C"),P("A7C3C3",1.2),67,44,84,163,16);
            Round(d,Gradient("0B161B","1A353A"),P("061219",2),72,49,74,153,12);
            Round(d,B("071015"),null,99,53,20,5,3);
            Round(d,B("9EB7B9"),null,98,195,22,2,1);
            Round(d,B("799899"),null,65,87,2,26,1);
            d.Pop();

            // The waveform bridges both displays only when Android is online.
            for (int n=0; n<17; n++) {
                var wave = new StreamGeometry();
                using (var g = wave.Open()) {
                    for (int x=79; x<=430; x+=1) {
                        double k = x-224;
                        double amplitude = (Live ? 49 : 32) * Math.Min(1, Math.Abs(k)/65);
                        double y = 124 + Math.Sin(k/30.0+n*.115)*amplitude + (n-8)*1.8;
                        if (x==79 || (!Connected && x==266)) g.BeginFigure(new Point(x,y),false,false);
                        else if (Connected || x<182 || x>266) g.LineTo(new Point(x,y),true,true);
                    }
                }
                d.DrawGeometry(null,P((n%8 == 0 ? "BA" : "54")+accent, n==8?1.8:1),wave);
            }
            d.DrawEllipse(B("12282D"),P(accent,1.5),center,30,30);
            var stroke = P(accent,2.8);
            stroke.StartLineCap = stroke.EndLineCap = PenLineCap.Round;
            d.DrawGeometry(null,stroke,Geometry.Parse("M209,120 Q224,106 239,120 M214,126 Q224,116 234,126 M219,132 Q224,127 229,132"));
            d.DrawEllipse(B(accent),null,new Point(224,137),1.8,1.8);
            if (!Connected) {
                var cut = Geometry.Parse("M208,108 L240,140");
                d.DrawGeometry(null,P("12282D",7),cut);
                d.DrawGeometry(null,P(accent,2),cut);
            }
            d.Pop();
            d.Pop();
        }
    }
}
