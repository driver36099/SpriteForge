using System.Drawing.Imaging;

partial class Art
{
    static Bitmap b=null!;
    static readonly string root=Path.GetFullPath("src/SpriteForge/Assets");
    static Random rng=new(83);
    static int R(int a,int z)=>rng.Next(a,z);
    static Color C(int rgb)=>Color.FromArgb(unchecked((int)0xff000000)|rgb);
    static void Dot(int x,int y,int c)
    {
        if(x>=0&&y>=0&&x<b.Width&&y<b.Height)b.SetPixel(x,y,C(c));
    }
    static void Box(int x,int y,int w,int h,int c)
    {
        for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)Dot(i,j,c);
    }
    static void Line(int x,int y,int u,int v,int c,int w=1)
    {
        int n=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
        for(int i=0;i<=n;i++)Box(x+(int)Math.Round((u-x)*(double)i/n),y+(int)Math.Round((v-y)*(double)i/n),w,w,c);
    }
    static void Poly(int c,params int[] pts)
    {
        for(int y=0;y<b.Height;y++)
        {
            List<int> xs=[];
            for(int i=0;i<pts.Length;i+=2)
            {
                int j=(i+2)%pts.Length;
                int a=pts[i],d=pts[i+1],e=pts[j],f=pts[j+1];
                if((d<=y&&f>y)||(f<=y&&d>y))xs.Add(a+(e-a)*(y-d)/(f-d));
            }
            xs.Sort();
            for(int i=0;i+1<xs.Count;i+=2)Box(xs[i],y,xs[i+1]-xs[i]+1,1,c);
        }
    }
    static void Disc(int x,int y,int r,int c)
    {
        for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++)if(i*i+j*j<=r*r)Dot(x+i,y+j,c);
    }
    const int ink=0x100f1e,wood=0x402138,amber=0xff952f,lemon=0xffe994,hot=0xff5622,cream=0xfff7dc;
    static void Glint(int x,int y,int c,int n=2)
    {
        Box(x-n,y,n*2+1,1,c);Box(x,y-n,1,n*2+1,c);Dot(x,y,cream);
    }
    static void Tree(int x,int y,int h,int c)
    {
        int z=y-h;
        Box(x,z,1,h,c);
        for(int i=3;i<h-1;i+=Math.Max(2,h/11))
        {
            int w=i/5+1;
            Poly(c,x,z+i-h/5,x+w,z+i+2,x+w/3,z+i,x,z+i+2,x-w,z+i+1);
            for(int j=0;j<w/2;j++)Dot(x+R(-w,w+1),z+i+2,c);
        }
    }
    static void Landscape()
    {
        rng=new(21);
        int[] sky=[0x302757,0x45377a,0x554087,0x704897,0x8c509d,0xad5b9c,0xcf6c93,0xf28a82,0xffac78];
        for(int y=0;y<90;y++)
        {
            int k=Math.Min(8,y/8);
            Box(0,y,320,1,sky[k]);
            if(y%8<2 && k>0)for(int j=0;j<20;j++)Box(R(80,240),y,R(1,8),1,sky[k-1]);
        }
        for(int i=0;i<95;i++)Dot(R(15,249),R(1,44),R(0,4)==1?0xffd690:0xb794e2);
        foreach(var p in new[]{(141,16),(186,23),(126,38),(195,9),(210,29),(102,10),(77,24),(158,34)})
            Glint(p.Item1,p.Item2,0xf9bdc8,1);
        Disc(165,19,10,0x9b69b0); Disc(165,19,8,0xffcfac); Disc(166,18,8,0xfff3cc);
        Disc(170,15,7,0x604386);
        foreach(var (x,y,w) in new[]{(137,28,21),(159,28,18),(174,32,28),(100,19,18),(186,40,44),(114,40,40)})
        {
            Box(x,y,w,1,0xe68bac); Box(x+5,y-2,w/2,2,0xc179ad); Box(x-6,y+2,w/2,1,0xc179ad);
        }
        Poly(0x865297,80,74,130,38,148,52,167,40,185,59,208,38,241,72);
        Poly(0x493778,97,74,140,51,149,55,176,35,194,50,207,42,242,73);
        Poly(0xb675b4,146,59,176,35,170,45,165,44,163,49,158,50);
        Poly(0x66458e,175,38,193,51,185,48,189,54,180,48);
        Poly(0x302955,85,81,120,59,130,63,148,52,155,60,166,63,179,56,187,59,206,50,233,85);
        for(int x=100;x<250;x+=3)Tree(x,78,R(8,19),0x302955);
        for(int x=110;x<247;x+=4)Tree(x,84,R(12,28),0x1e1b3c);
        Tree(139,79,49,0x211c40);Tree(127,81,62,0x1d1b38);Tree(187,79,35,0x1e1b3c);Tree(198,79,42,0x1b1933);
        Box(0,76,320,34,0x19172d);
        for(int x=0;x<320;x+=5)Tree(x,91,R(5,16),0x19172d);
        for(int i=0;i<80;i++)Box(R(139,312),R(81,108),R(3,14),1,0x32203c);
        for(int i=0;i<45;i++)Box(R(188,310),R(82,104),R(3,18),1,0x552739);
        for(int i=0;i<18;i++)Box(R(211,291),R(83,97),R(4,17),1,0x9a4034);
        // Darken the distant western ridge for launcher text.
        for(int x=0;x<167;x++)for(int y=0;y<110;y++)
        {
            var c=b.GetPixel(x,y);
            double a=Math.Clamp((x-86+(y>65?0:(y-65)*.17)+R(0,6))/74d,0,1);
            a=Math.Round(a*9)/9;
            int channel(int f,int t)=>(int)(f+(t-f)*a);
            b.SetPixel(x,y,Color.FromArgb(channel(31,c.R),channel(27,c.G),channel(52,c.B)));
        }
        for(int i=0;i<24;i++) Dot(R(0,119),R(1,108),0x392c51);
    }
    static void Brick(int x,int y,int w,int h,int face,int top,int side)
    {
        Box(x,y,w,h,ink);Box(x+1,y+1,w-1,h-2,face);Box(x+2,y+1,w-3,1,top);
        Box(x+1,y+2,1,h-4,top);Box(x+2,y+h-2,w-2,1,side);Box(x+w-2,y+3,2,h-4,side);
        Dot(x+3,y+2,top);Dot(x+w-4,y+h-3,side);
    }
    static void Forge(int frame)
    {
        Box(291,0,29,81,0x1a1225);
        for(int i=0;i<8;i++)Brick(291,i*9,32,9,0x352039,0x57304a,0x28182f);
        Box(215,0,12,80,ink);Box(217,0,8,79,wood);Box(218,0,2,75,0x724050);Box(224,10,1,61,0xaf5140);
        Line(216,30,242,4,ink,6);Line(217,31,242,6,0x643341,3);
        Box(193,0,127,7,ink);Box(195,1,126,4,0x572a40);Box(203,4,117,1,0x8b3e3a);
        for(int x=200;x<316;x+=7)Box(x,7,4,2,ink);
        for(int y=6;y<25;y+=4){Box(207,y,3,3,ink);Dot(208,y+1,0xa76663);Dot(208,y+3,ink);}
        Box(202,26,13,13,ink);Box(204,24,9,2,ink);
        Box(205,28,7,8,0xff6e1d); Box(206,29,5,6,0xffcf57); Box(208,29,2,5,cream);
        Box(203,38,11,1,0x8b4539);Box(205,39,7,2,ink);
        Box(229,0,66,79,ink);
        for(int j=0;j<5;j++)
        {
            for(int x=230+(j%2)*8;x<293;x+=15)Brick(x,j*7,15,7,0x483049,0x6c4154,0x2d1f37);
            if(j%2==1)Brick(230,j*7,8,7,0x483049,0x6c4154,0x2d1f37);
        }
        Brick(225,14,76,7,0x5a374c,0x815365,0x311c31);
        Box(227,20,72,3,ink);
        for(int y=23;y<80;y+=9)for(int x=228;x<298;x+=14)Brick(x,y,14,9,0x543046,0x814453,0x382037);
        Disc(262,54,26,0x1c1221);Box(235,52,54,24,0x1c1221);
        for(int i=0;i<9;i++)
        {
            double a=(i-4)*Math.PI/9;
            (int,int) p(double delta,int r)=>((int)Math.Round(262+Math.Sin(a+delta)*r),(int)Math.Round(53-Math.Cos(a+delta)*r));
            var (x,y)=p(-.158,30);var(u,v)=p(.158,30);
            var (l,m)=p(.15,20);var(j,k)=p(-.15,20);
            Poly(i%2==0?0x71404b:0x5b3549,x,y,u,v,l,m,j,k);
            Line(x,y,u,v,0xa75b54);Line(x,y,j,k,0x914750);Line(j,k,l,m,0xeb6633,2);
        }
        for(int y=54;y<76;y+=8)
        {
            Brick(227,y,14,8,0x784249,0xc65b39,0x502537);
            Brick(284,y,14,8,0x69364b,0x9a4a47,0x3f1e34);
            Box(239,y+1,2,6,0xff8030);Box(285,y+1,2,6,0xff8731);
        }
        Disc(262,54,19,0x601c28);Box(243,54,40,20,0x8e2223);
        Disc(262,60,16,0xba2a20);
        for(int j=0;j<3;j++)
        {
            int[] colors=[hot,amber,lemon];
            for(int i=0;i<6;i++)
            {
                int x=247+i*6,y=67-j;
                int t=R(5,12)+(i==2||i==3?9:0)+((i+frame)%4)*2;
                t=Math.Max(3,t-j*6);
                int o=R(-4,5);
                Poly(colors[j],x-4,y,x-5,y-t/3,x-1,y-t*2/3,x+o,y-t,x+3,y-t/2,x+5,y);
            }
        }
        for(int i=0;i<12;i++)
        {
            int x=R(244,280),y=R(62,68);Box(x,y,5,3,0x42162a); Box(x+1,y,3,1,0xffba39);
        }
        Brick(224,68,76,8,0x7d3940,hot,0x512135);
        Box(239,68,50,1,0xffbf4f);
        for(int i=0;i<5;i++)Brick(227+14*i,76,14,8,0x542639,0x863538,0x281731);
        Brick(222,83,79,5,0x432239,0x9d4240,0x26162a);
        // Iron tongs, poker and firewood.
        Box(300,22,20,3,ink);
        for(int i=0;i<3;i++){int x=304+i*6;Box(x,23,2,27,ink);Box(x,26,1,20,0x8b5570);Box(x-1,45,4,8,ink);}
        foreach(var(x,y) in new[]{(291,83),(301,82),(311,82),(296,74),(305,73),(300,66)})
        {
            Box(x,y-5,21,10,0x221426);Box(x,y-4,19,2,0x683040);Disc(x,y,5,ink);Disc(x,y,4,0xab4c32);Disc(x,y,3,0x703036);Dot(x-2,y-2,amber);
        }
        for(int i=0;i<22;i++)Dot(R(234,295),R(86,100),R(1,4)==1?amber:0xbd4831);
    }
    static void Stump()
    {
        Box(173,98,57,3,ink); Box(179,101,44,1,ink);
        Box(178,81,44,17,ink);Box(181,80,39,19,0x58273b);
        for(int i=0;i<10;i++)
        {
            int x=181+4*i;
            Box(x,82,2,R(9,18),i>6?0xbc5232:0x83333b);
            Box(x,85,1,11,0x341e32);
        }
        Brick(178,89,44,5,0x3a2b47,0x675273,0x251d31);
        for(int x=181;x<220;x+=9)Box(x,90,2,2,0xb17a70);
        Box(175,78,50,6,ink);Box(177,79,46,3,0xd16b39);Box(179,79,42,1,0xffb153);
        Poly(ink,162,57,212,57,212,60,235,60,235,64,230,68,219,72,211,72,211,74,218,77,218,81,178,81,178,77,185,73,185,70,173,68,165,64);
        Poly(0x52466c,165,59,210,59,210,62,232,62,227,66,217,69,209,69,207,74,215,78,181,78,188,74,188,68,172,66);
        Poly(0x332b4a,171,63,208,63,207,72,202,75,192,74,189,66,176,66);
        Box(164,58,47,3,0xbaaddb); Box(164,58,47,1,0xffefce);
        Box(168,61,43,2,0x8377ae); Box(211,61,22,2,0xffb565);
        Line(231,63,216,68,0xac6876);Line(215,68,209,68,0xff7540);
        Box(185,76,25,2,0x7e6a99); Box(186,76,18,1,0xa992c1);Box(209,76,4,2,0xe47a51);
        Box(192,65,2,6,0x5d4a76);Box(204,66,2,6,0x241d37);
        Box(176,56,31,2,0xc8362a);Box(178,55,27,2,0xff7624);Box(181,55,16,1,lemon);
    }
    static void Hammer(int frame)
    {
        int[] x=[182,182,183,187,192,187,184,182],y=[33,33,32,39,49,41,36,33];
        double[] a=[.67,.67,.72,.44,.03,.35,.55,.67];
        double ca=Math.Cos(a[frame]),sa=Math.Sin(a[frame]);
        for(int j=-21;j<22;j++)for(int i=-19;i<42;i++)
        {
            int u=(int)Math.Round(i*ca-j*sa),v=(int)Math.Round(i*sa+j*ca);
            int c=-1;
            if(u>=0 && u<33 && Math.Abs(v)<4)c=ink;
            if(u>0 && u<31 && Math.Abs(v)<2)c=v==-1?0xffb450:v==0?0xba592e:0x853734;
            if(u>23 && u<30 && Math.Abs(v)<2 && u%2==1)c=0x733648;
            if(Math.Abs(u)<=7 && Math.Abs(v)<10)c=ink;
            if(Math.Abs(u)<6 && Math.Abs(v)<8)c=u<0?0x71658e:0x443659;
            if(u==-5 && Math.Abs(v)<8)c=0xc6badc;
            if(Math.Abs(u)<=7 && Math.Abs(v) is 5 or 6)c=v>0?0xffad59:0xc9bbec;
            if(Math.Abs(v)<=2 && Math.Abs(u)<=2)c=0x21172c;
            if(Math.Abs(u)<2 && Math.Abs(v)<2)c=0xdb7835;
            if(c!=-1)Dot(x[frame]+i,y[frame]+j,c);
        }
    }
    static void Scene(int frame)
    {
        b=new Bitmap(320,110);
        Landscape();Forge(frame);Stump();Hammer(frame);
        for(int i=0;i<19;i++)
        {
            int x=R(245,282),y=R(38,63);Dot(x,y,lemon);
        }
        foreach(var (x,y) in new[]{(167,45),(215,48),(202,53),(154,63),(177,73),(227,51),(131,67),(159,88),(171,91)})
            Glint(x,y,R(0,2)==0?hot:amber,R(0,2));
        if(frame is 4 or 5 or 6)
        {
            for(int i=0;i<22;i++)
            {
                int dx=R(-23,24),dy=R(2,17);
                Line(191+dx,55-dy,191+dx+Math.Sign(dx)*2,54-dy,R(0,2)==1?lemon:hot);
            }
        }
        b.Save(Path.Combine(root,"Sprites","forge"+frame+".png"));
        b.Dispose();
    }
    static void Main()
    {
        Directory.CreateDirectory(root+"/Sprites");
        Directory.CreateDirectory(root+"/Icons");
        for(int i=0;i<8;i++)Scene(i);
        Icons();
    }
}
