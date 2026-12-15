using UnityEngine;
using UnityEngine.UI;

namespace PopAndProfit
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TerminalArt : MaskableGraphic
    {
        public enum Design { Frame, Card, Bottles, Upgrades, Machines, Logo }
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
            switch (design)
            {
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

