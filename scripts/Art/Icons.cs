using System.Drawing.Imaging;
partial class Art
{
    static void Icons()
    {
        b=new Bitmap(32,32);
        Line(14,9,24,1,ink,4); Line(15,9,25,1,amber,2);
        Poly(ink,6,6,13,0,23,10,16,16);
        Poly(0xb498fe,8,6,13,2,20,10,16,13);
        Line(9,6,13,3,cream); Line(15,12,19,9,0x7355c8,2);
        Poly(ink,0,15,23,15,23,17,32,17,31,20,25,23,20,23,20,25,24,27,24,31,5,31,5,27,9,25,9,22,4,21);
        Poly(0x8966e5,2,16,21,16,21,18,30,18,26,21,18,21,18,26,22,28,7,28,11,26,11,21,5,20);
        Box(2,16,19,2,0xe5dcff);Box(21,18,8,1,0xc0adff);Box(12,21,6,4,0x513a94);
        Box(8,28,14,1,0xbba3ff);Box(8,14,10,2,hot);Box(10,14,6,1,lemon);
        Glint(4,10,amber,2);Glint(26,12,amber,2);Dot(7,13,hot);Dot(22,11,lemon);Dot(1,6,amber);
        b.Save(root+"/Icons/logo.png");
        using var ico=new BinaryWriter(File.Create(root+"/Icons/SpriteForge.ico"));
        int[] sizes=[16,24,32,48,64,128,256];
        ico.Write((short)0);ico.Write((short)1);ico.Write((short)sizes.Length);
        int offset=6+sizes.Length*16;
        var blobs=new List<byte[]>();
        foreach(int s in sizes)
        {
            using Bitmap icon=new(s,s);
            for(int y=0;y<s;y++)for(int x=0;x<s;x++)icon.SetPixel(x,y,b.GetPixel(x*32/s,y*32/s));
            using var stream=new MemoryStream();
            icon.Save(stream,ImageFormat.Png);
            blobs.Add(stream.ToArray());
            ico.Write((byte)s);ico.Write((byte)s);ico.Write((short)0);ico.Write((short)1);ico.Write((short)32);
            ico.Write((int)stream.Length);ico.Write(offset);offset+=(int)stream.Length;
        }
        foreach(var bytes in blobs)ico.Write(bytes);
        b.Dispose();
        void Icon(string name,Action draw)
        {
            b=new Bitmap(16,16);draw();b.Save(root+"/Icons/"+name+".png");b.Dispose();
        }
        const int lilac=0xc6afff,white=0xe5ddfc,shade=0x8c74dc,black=0x2d1b32;
        Icon("settings",()=>{
            for(int i=0;i<8;i++){double a=i*Math.PI/4;Box(6+(int)Math.Round(6*Math.Cos(a)),6+(int)Math.Round(6*Math.Sin(a)),4,4,white);}
            Disc(7,7,6,white);Disc(8,8,6,white);Box(6,5,4,6,0x29263b);Box(5,6,6,4,0x29263b);
        });
        Icon("min",()=>Box(2,11,12,2,white));
        Icon("max",()=>{Box(2,2,12,2,white);Box(2,12,12,2,white);Box(2,3,2,9,white);Box(12,3,2,9,white);});
        Icon("close",()=>{Line(3,3,11,11,white,2);Line(11,3,3,11,white,2);});
        Icon("download",()=>{Box(7,1,2,9,black);Line(4,6,7,9,black,2);Line(10,6,7,9,black,2);Box(1,12,14,2,black);Box(1,10,2,3,black);Box(13,10,2,3,black);});
        Icon("folder",()=>{Box(1,2,6,4,shade);Box(1,4,14,10,shade);Box(2,5,12,6,white);Box(1,7,15,6,lilac);Box(1,7,15,1,0xe1d1ff);});
        Icon("notes",()=>{Box(2,1,12,14,lilac);Box(4,3,8,1,shade);Box(4,6,8,1,shade);Box(4,9,6,1,shade);Box(4,12,4,1,shade);});
        Icon("cube",()=>{Poly(shade,1,4,8,1,14,4,14,12,8,15,1,12);Poly(white,1,4,8,1,14,4,8,7);Poly(lilac,1,5,7,8,7,15,1,12);});
        Icon("logs",()=>{Line(2,3,6,7,lilac,2);Line(6,7,2,11,lilac,2);Box(8,11,7,2,lilac);});
        Icon("play",()=>Poly(black,3,1,14,8,3,15));
        Icon("locate",()=>{Disc(6,6,6,white);Disc(6,6,4,0x1f1b34);Line(10,10,13,13,white,3);});
        Icon("advanced",()=>{for(int j=0;j<3;j++){Box(1,3+j*5,14,1,lilac);Box(j==1?4:9,2+j*5,3,3,lilac);}});
        Icon("back",()=>{Line(2,7,13,7,white,2);Line(2,7,7,2,white,2);Line(2,7,7,12,white,2);});
        Icon("check",()=>{Line(1,7,5,11,0x72d6a0,2);Line(5,11,13,3,0x72d6a0,2);});
        Icon("link",()=>{Box(4,2,10,2,lilac);Box(12,4,2,8,lilac);Line(2,12,11,3,lilac,2);});
    }
}
