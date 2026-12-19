using UnityEngine;
using UnityEngine.UI;

namespace PopAndProfit
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TerminalArt : MaskableGraphic
    {
        public enum Design { Frame, Card, Bottles, Upgrades, Machines, Logo, Scanner, Hopper, Recycler, Belt, Supplier, Modules, Wallet, Carry, ScanTool, BuildTool, Plastic, Can, Glass, Cash, Bolt, Drink, Factory, Improve, Package, Chart, Code, Cross, Home, Check, Bin }
        public Design design;
        private VertexHelper mesh;
        private static readonly Color Cream = new Color32(255, 240, 216, 255);
        private static readonly Color Lime = new Color32(162, 205, 57, 255);
        private static readonly Color Ink = new Color32(32, 43, 62, 255);
        private static readonly Color Red = new Color32(237, 68, 48, 255);
        private static readonly Color Metal = new Color32(152, 148, 151, 255);
        private static readonly Color Peach = new Color32(225, 178, 148, 255);

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            mesh = vertices;
            mesh.Clear();
            if ((int)design >= (int)Design.Cash)
            {
                switch ((int)design-(int)Design.Cash)
                {
                    case 0: Stroke(3,6,21,6,21,20,3,20,3,6); Stroke(3,6,17,3,17,6); Stroke(21,11,14,11,14,16,21,16); break;
                    case 1: Stroke(13,2,4,14,11,14,10,22,20,9,12,9,13,2); break;
                    case 2: Stroke(8,3,16,3,16,7,19,13,19,21,5,21,5,13,8,7,8,3); Stroke(6,14,18,14); break;
                    case 3: Stroke(3,21,3,10,9,14,9,10,15,14,15,4,20,4,20,21,3,21); break;
                    case 4: Stroke(4,17,12,9,20,17); Stroke(4,10,12,2,20,10); break;
                    case 5: Stroke(3,7,12,3,21,7,21,18,12,22,3,18,3,7); Stroke(3,7,12,11,21,7); Stroke(12,11,12,22); break;
                    case 6: Stroke(4,20,4,10); Stroke(12,20,12,4); Stroke(20,20,20,13); break;
                    case 7: Stroke(4,4,9,4); Stroke(4,4,4,9); Stroke(20,4,15,4); Stroke(20,4,20,9); Stroke(4,20,9,20); Stroke(4,20,4,15); Stroke(20,20,15,20); Stroke(20,20,20,15); Stroke(3,12,21,12); break;
                    case 8: Stroke(5,5,19,19); Stroke(19,5,5,19); break;
                    case 9: Stroke(4,10,12,3,20,10,20,21,14,21,14,14,10,14,10,21,4,21,4,10); break;
                    case 10: Stroke(5,12,10,17,20,6); break;
                    case 11: Stroke(5,4,19,4,18,20,6,20,5,4); Stroke(3,4,21,4); Stroke(9,1,15,1); break;
                }
                return;
            }
            switch (design)
            {
                case Design.Wallet:
                    Box(0,0,150,110,16,SodaHudGraphic.Mint);
                    Box(-8,0,116,79,7,Ink);
                    Box(51,0,69,46,8,SodaHudGraphic.Mint);
                    Disc(39,0,9,9,Ink);
                    break;
                case Design.Carry:
                    Box(0,42,72,64,15,Cream);
                    Box(0,42,43,36,6,Ink);
                    Box(0,-13,132,104,12,Cream);
                    Box(0,-13,104,76,6,Ink);
                    break;
                case Design.ScanTool:
                    for(int side=-1;side<=1;side+=2)
                    for(int end=-1;end<=1;end+=2)
                    {
                        Box(46*side,62*end,48,15,3,Cream);
                        Box(63*side,46*end,15,48,3,Cream);
                    }
                    Box(0,0,144,14,5,SodaHudGraphic.Amber);
                    break;
                case Design.BuildTool:
                    Box(-6,-7,22,143,4,Cream,-40);
                    Box(24,38,104,36,5,Cream,-40);
                    Box(-21,70,30,44,4,SodaHudGraphic.Amber,-40);
                    break;
                case Design.Plastic:
                case Design.Glass:
                case Design.Can:
                    Product();
                    break;
                case Design.Frame:
                    Box(0, -5, 1160, 610, 35, new Color32(66, 76, 99, 255));
                    Box(0, 0, 1144, 604, 34, Peach);
                    Box(0, 6, 1132, 584, 32, Cream);
                    Box(0, 4, 1096, 552, 24, new Color32(116, 85, 79, 255));
                    Box(0, 0, 1080, 538, 20, Ink);
                    Box(0, 209, 1056, 99, 15, new Color32(42, 57, 81, 255));
                    Box(0, -286, 62, 8, 3, Lime);
                    Box(392, 210, 240, 64, 12, new Color32(87, 130, 133, 255));
                    Box(392, 210, 230, 54, 9, Ink);
                    Box(306, 210, 39, 39, 5, Lime);
                    break;
                case Design.Card:
                    Box(0,-6,300,302,24,new Color32(20,30,45,255));
                    Box(0,0,300,302,24,new Color32(117,159,179,255));
                    Box(0,0,286,288,19,new Color32(53,76,95,255));
                    break;
                case Design.Logo:
                case Design.Bottles:
                    bool logo = design == Design.Logo;
                    float x = logo ? 0 : -39;
                    Box(x, 0, 70, 115, 12, Cream, -15);
                    Box(x+20, 68, 35, 48, 6, Cream, -15);
                    Box(x+24, 92, 39, 14, 4, Cream, -15);
                    Box(x, 0, 60, 105, 9, logo ? Ink : new Color32(121,51,43,255), -15);
                    Box(x+20, 68, 25, 44, 3, logo ? Ink : Peach, -15);
                    if (logo) break;
                    Box(x+24, 92, 30, 8, 2, Red, -15);
                    Box(x, 3, 61, 37, 2, Red, -15);
                    Box(55,-9,62,91,12,Cream,-10);
                    Box(55,-9,53,81,9,Red,-10);
                    Disc(62,28,25,8,Cream);
                    Disc(62,28,19,5,new Color32(137,57,43,255));
                    break;
                case Design.Upgrades:
                    for (int i=0;i<8;i++) Box(-12,10,32,148,4,Cream,i*45);
                    Disc(-12,10,58,58,Cream);
                    Disc(-12,10,29,29,new Color32(53,76,95,255));
                    Box(53,-30,29,67,4,Lime);
                    Triangle(new Vector2(18,-4),new Vector2(88,-4),new Vector2(53,39),Lime);
                    break;
                case Design.Scanner:
                    Box(0,0,145,112,12,Cream);
                    Box(0,0,122,88,8,Ink);
                    for (int i = 0; i < 6; i++) Box(-44 + i*17,0,i%2 == 0 ? 6 : 11,58,0,Cream);
                    Box(0,0,159,12,2,Red);
                    break;
                case Design.Hopper:
                    Box(0,50,162,24,4,Cream);
                    Triangle(new(-76,29),new(76,29),new(0,-58),Peach);
                    Box(0,-47,48,32,2,Lime);
                    break;
                case Design.Recycler:
                    for (int i = 0; i < 3; i++)
                    {
                        var rotation = Quaternion.Euler(0,0,i*120);
                        var center = rotation * new Vector3(0,46);
                        Box(center.x,center.y,80,22,2,Lime,i*120);
                        Triangle(rotation*new Vector3(32,72),rotation*new Vector3(32,20),rotation*new Vector3(72,46),Cream);
                    }
                    break;
                case Design.Belt:
                    Box(0,0,176,70,33,Cream);
                    for (int i = 0; i < 3; i++) Disc(-50+i*50,0,19,19,Ink);
                    break;
                case Design.Supplier:
                    Box(0,0,138,120,10,Peach);
                    Box(0,0,18,120,0,Ink);
                    Box(0,0,138,18,0,Ink);
                    Box(40,-32,84,16,2,Lime);
                    Triangle(new(57,-6),new(57,-58),new(94,-32),Lime);
                    break;
                case Design.Modules:
                    Box(0,0,126,126,8,Cream);
                    Box(0,0,98,98,6,Ink);
                    Box(0,0,68,20,3,Lime);
                    Box(0,0,20,68,3,Lime);
                    break;
                case Design.Machines:
                    Box(28,13,122,118,16,Metal);
                    Box(14,13,113,118,14,Peach);
                    Box(14,12,82,87,6,Ink);
                    Box(14,59,64,12,3,new Color32(255,141,50,255));
                    Box(-12,-39,160,48,22,Cream);
                    Box(-12,-39,149,36,16,Metal);
                    for (int i=0;i<5;i++) Disc(-68+i*28,-39,9,9,Cream);
                    Box(-62,-70,12,16,2,Metal);
                    Box(44,-70,12,16,2,Metal);
                    break;
            }
        }
        private void Stroke(params float[] xy)
        {
            Vector2 previous = Vector2.zero;
            for (int i=0;i<xy.Length;i+=2)
            {
                var point = new Vector2(xy[i]-12,12-xy[i+1])*7.5f;
                var middle = (point+previous)/2;
                var delta = point-previous;
                if (i>0) Box(middle.x,middle.y,delta.magnitude,13,0,color,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                Disc(point.x,point.y,6.5f,6.5f,color);
                previous = point;
            }
        }

        private void Product()
        {
            bool can = design == Design.Can, glass = design == Design.Glass;
            Color accent = can ? new Color32(255,174,40,255) : glass ? new Color32(72,205,164,255) : new Color32(239,84,69,255);
            Color body = can ? accent : glass ? new Color32(24,87,82,255) : new Color32(87,42,36,255);
            var glow = accent;
            glow.a = .29f;
            var fade = accent;
            fade.a = 0;
            int start = mesh.currentVertCount;
            mesh.AddVert(Vector2.zero,glow,Vector2.zero);
            for (int i=0;i<=48;i++)
            {
                float a = i*Mathf.PI/24;
                mesh.AddVert(new Vector2(139*Mathf.Cos(a),82*Mathf.Sin(a)),fade,Vector2.zero);
                if (i>0) mesh.AddTriangle(start,start+i+1,start+i);
            }
            Disc(0,-70,42,6,new Color32(16,28,44,165));
            Vector2 Point(float x,float y) => Quaternion.Euler(0,0,-10) * new Vector2((x-60)*1.25f,(70-y)*1.25f);
            void Shape(Color fill, params Vector2[] outline)
            {
                for (int i=1;i<outline.Length-1;i++) Triangle(outline[0],outline[i],outline[i+1],fill);
            }
            void Stripe(float x,float y,float width,float height,Color fill)
            {
                var p = Point(x,y);
                Box(p.x,p.y,width*1.25f,height*1.25f,0,fill,-10);
            }
            if (!can)
                Shape(body,Point(51,18),Point(69,18),Point(71,glass?49:38),Point(81,62),Point(39,62),Point(49,glass?49:38));
            float edge = can ? 35 : 38;
            Shape(body,Point(40,can?42:56),Point(80,can?42:56),Point(120-edge,62),Point(120-edge,119),Point(78,126),Point(42,126),Point(edge,119),Point(edge,62));
            Stripe(60,83,44,39,accent);
            Stripe(60,can?42:16,can?44:24,9,can ? Color.white : accent);
            Stripe(45,85,5,49,new Color(1,1,1,.25f));
            Stripe(75,89,7,58,new Color(0,0,0,.13f));
            Shape(Cream,Point(65,66),Point(47,86),Point(61,86));
            Shape(Cream,Point(54,101),Point(73,78),Point(58,78));
        }

        private void Box(float x,float y,float width,float height,float cut,Color tint,float angle=0)
        {
            float w=width/2, h=height/2;
            Vector2[] points={new(-w+cut,-h),new(w-cut,-h),new(w,-h+cut),new(w,h-cut),new(w-cut,h),new(-w+cut,h),new(-w,h-cut),new(-w,-h+cut)};
            Quaternion rotation=Quaternion.Euler(0,0,angle);
            Vector2 center=new(x,y);
            for(int i=0;i<8;i++) Triangle(center,center+(Vector2)(rotation*points[i]),center+(Vector2)(rotation*points[(i+1)%8]),tint);
        }
        private void Disc(float x,float y,float w,float h,Color tint)
        {
            Vector2 center=new(x,y), previous=center+Vector2.right*w;
            for(int i=1;i<=40;i++)
            {
                float angle=i*Mathf.PI/20;
                Vector2 next=center+new Vector2(w*Mathf.Cos(angle),h*Mathf.Sin(angle));
                Triangle(center,previous,next,tint);
                previous=next;
            }
        }
        private void Triangle(Vector2 a,Vector2 b,Vector2 c,Color tint)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(a,tint,Vector2.zero);
            mesh.AddVert(b,tint,Vector2.zero);
            mesh.AddVert(c,tint,Vector2.zero);
            mesh.AddTriangle(start,start+2,start+1);
        }
    }
}
