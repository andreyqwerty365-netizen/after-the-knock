using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    // Original, deliberately imperfect illustrations, kept independent of world state.
    public static class ShelterArt
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        public static Sprite Portrait(string id)
        {
            string key = "portrait_" + id;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            var p = new Painter(240, 300, C("132127"));
            Color coat = id == "vera" ? C("657d80") : id == "lev" ? C("88734f") : id == "nina" ? C("7c6171") : id == "mark" ? C("776b55") : C("b6af8f");
            for (int y = 15; y < 300; y += 32) p.Line(0, y, 240, y + 8, C("263630"), 1);
            p.Circle(120, 125, 74, C("0d181b"));
            p.Poly(new[] { V(24,300), V(49,228), V(94,202), V(148,204), V(199,231), V(237,300) }, coat * .78f);
            p.Poly(new[] { V(95,173), V(95,218), V(131,236), V(158,204), V(147,168) }, C("9b8772"));
            p.Poly(new[] { V(68,90), V(120,63), V(173,102), V(160,171), V(131,195), V(88,169) }, C("baa38a"));
            p.Poly(new[] { V(68,90), V(120,63), V(122,184), V(88,169) }, C("747164"));
            Color hair = id == "lev" ? C("88877a") : C("353b34");
            if(id != "mark")p.Poly(new[] { V(63,114), V(55,67), V(104,42), V(152,48), V(178,79), V(162,123), V(141,83), V(95,99) }, hair);
            if (id == "vera" || id == "nina") p.Poly(new[] { V(65,80), V(87,110), V(76,211), V(49,188) }, hair);
            p.Line(83,123,106,122,C("26332e"),3); p.Line(139,121,161,126,C("26332e"),3);
            p.Line(125,126,117,153,C("655e4e"),2); p.Line(112,166,144,164,C("675247"),2);
            p.Line(78,242,102,300,coat * 1.2f,3); p.Line(162,230,136,300,coat * 1.2f,3);
            if(id == "vera")p.Poly(new[]{V(83,210),V(110,227),V(145,213),V(161,228),V(116,244),V(85,234)},C("985b40"));
            if (id == "stranger") p.Line(107,164,149,168,C("d2b68a"),3);
            p.Grain(17);
            return Cache[key] = p.Sprite();
        }

        public static Sprite Room(string id)
        {
            if (Cache.TryGetValue(id, out Sprite cached)) return cached;
            var p = new Painter(600, 340, C("1b2a2d"));
            p.Poly(new[] { V(0,225),V(390,205),V(600,248),V(600,340),V(0,340) }, C("343a31"));
            p.Poly(new[] { V(390,0),V(600,0),V(600,248),V(390,205) }, C("101d23"));
            for (int y = 245; y < 340; y += 23) p.Line(0,y,600,y+12,C("46503f"),1);
            if (id == "kitchen")
            {
                p.Box(40,38,130,150,C("152b2b"),C("718c7e"));
                for(int x=60;x<165;x+=38) p.Line(x,40,x,186,C("435f56"),3);
                p.Box(58,230,321,36,C("765c3e"),C("baa16c")); p.Line(79,266,79,337,C("655339"),12);p.Line(352,266,352,324,C("655339"),12);
                p.Circle(183,217,29,C("243d38"));p.Line(160,211,205,211,C("c3b078"),4);
                p.Box(439,147,116,117,C("4e5042"),C("7c8064"));p.Circle(493,164,30,C("151f1c"));p.Line(489,132,486,24,C("555d4e"),22);
                p.Box(250,63,98,97,C("505748"),C("839276"));p.Line(297,70,297,151,C("a1aa88"),2);
                p.Box(276,212,35,19,C("ba9d62"),C("e1c886"));
            }
            else if (id == "infirmary")
            {
                p.Box(48,167,333,86,C("718879"),C("c8cdb0"));p.Box(55,168,87,53,C("b9c3a5"),C("e0e0bd"));
                p.Line(60,254,60,322,C("7d8b81"),8);p.Line(365,254,365,313,C("7d8b81"),8);
                p.Box(452,94,91,158,C("58756e"),C("a7baa3"));p.Line(475,126,515,126,C("c4a271"),9);p.Line(495,106,495,147,C("c4a271"),9);
                p.Box(68,38,178,91,C("79938a"),C("afc2a7"));p.Line(157,41,157,127,C("253f3d"),4);
                p.Line(305,32,305,164,C("8aa093"),5);p.Circle(305,64,24,C("b9c6a3"));
                p.Line(397,194,397,294,C("648279"),4);p.Line(386,293,416,293,C("648279"),4);
            }
            else if (id == "bedroom")
            {
                for(int i=0;i<2;i++){p.Box(35+i*202,180+i*22,179,59,C("424e4a"),C("879385"));p.Box(40+i*202,180+i*22,44,37,C("aba88c"),C("d2cdb0"));p.Line(48+i*202,240+i*22,48+i*202,299+i*22,C("484c3d"),9);}
                p.Box(70,28,138,114,C("1a4244"),C("93a691"));p.Line(137,29,137,141,C("c2b895"),6);
                p.Box(480,205,64,54,C("605039"),C("ac9565"));p.Circle(512,175,24,C("d1ab62"));p.Line(511,184,511,207,C("ae955b"),6);
                p.Box(279,47,63,65,C("5c5c4c"),C("929c80"));
            }
            else
            {
                for(int i=0;i<3;i++){p.Box(38+i*124,51,106,184,C("1c3029"),C("6b8167"));for(int j=0;j<4;j++){p.Line(39+i*124,96+j*43,142+i*124,96+j*43,C("8d9e7a"),4);p.Box(53+i*124,63+j*43,45,30,C("87794c"),C("b9ae7d"));}}
                p.Box(448,199,99,74,C("5d5b43"),C("b5a26a"));p.Line(461,218,532,218,C("c9b777"),4);
                p.Circle(404,296,7,C("252d25"));p.Line(400,299,365,306,C("bbb294"),2);
            }
            p.Grain(23);return Cache[id] = p.Sprite();
        }

        public static Sprite Map()
        {
            if (Cache.TryGetValue("map", out Sprite cached)) return cached;
            var p = new Painter(600, 340, C("273830"));
            for(int i=0;i<20;i++){int x=(i*83+19)%600;int y=(i*61+32)%340;p.Circle(x,y,19+(i%4)*7,C("32473a"));}
            p.Line(98,263,240,188,C("c7b775"),3);p.Line(240,188,372,112,C("c7b775"),3);p.Line(372,112,486,81,C("c7b775"),3);
            p.Box(73,237,51,37,C("698073"),C("e2cd8c"));p.Circle(244,187,8,C("e2cd8c"));p.Box(356,93,31,29,C("7e8d72"),C("bdc79a"));p.Circle(485,80,12,C("c9bc81"));
            p.Line(455,19,455,46,C("c7cbb0"),3);p.Line(445,28,455,19,C("c7cbb0"),2);p.Line(465,28,455,19,C("c7cbb0"),2);
            p.Grain(39);return Cache["map"]=p.Sprite();
        }

        public static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
        static Vector2 V(float x,float y)=>new Vector2(x,y);
        sealed class Painter
        {
            readonly int w,h; readonly Color32[] pixels;
            public Painter(int width,int height,Color bg){w=width;h=height;pixels=new Color32[w*h];for(int i=0;i<pixels.Length;i++)pixels[i]=bg;}
            void Set(int x,int y,Color c){if(x>=0&&x<w&&y>=0&&y<h)pixels[(h-1-y)*w+x]=c;}
            public void Rect(int x,int y,int width,int height,Color c){for(int j=y;j<y+height;j++)for(int i=x;i<x+width;i++)Set(i,j,c);}
            public void Line(int x,int y,int xx,int yy,Color c,int thick){int n=Math.Max(Math.Abs(xx-x),Math.Abs(yy-y));if(n==0)n=1;for(int i=0;i<=n;i++){float t=(float)i/n;Rect(Mathf.RoundToInt(Mathf.Lerp(x,xx,t))-thick/2,Mathf.RoundToInt(Mathf.Lerp(y,yy,t))-thick/2,thick,thick,c);}}
            public void Circle(int x,int y,int r,Color c){for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++)if(i*i+j*j<=r*r)Set(x+i,y+j,c);}
            public void Box(int x,int y,int ww,int hh,Color fill,Color edge){Rect(x,y,ww,hh,fill);Line(x,y,x+ww,y,edge,2);Line(x,y,x,y+hh,edge,2);Line(x+ww,y,x+ww,y+hh,edge,2);Line(x,y+hh,x+ww,y+hh,edge,2);Poly(new[]{V(x,y),V(x+12,y-8),V(x+ww+12,y-8),V(x+ww,y)},edge*.8f);}
            public void Poly(Vector2[] points,Color color){int minY=h,maxY=0;foreach(var v in points){minY=Math.Min(minY,(int)v.y);maxY=Math.Max(maxY,(int)v.y);}for(int y=minY;y<=maxY;y++){var crossings=new List<int>();for(int i=0;i<points.Length;i++){Vector2 a=points[i],b=points[(i+1)%points.Length];if((a.y<=y&&b.y>y)||(b.y<=y&&a.y>y))crossings.Add((int)(a.x+(y-a.y)/(b.y-a.y)*(b.x-a.x)));}crossings.Sort();for(int i=0;i+1<crossings.Count;i+=2)for(int x=crossings[i];x<=crossings[i+1];x++)Set(x,y,color);}}
            public void Grain(int seed){var rng=new System.Random(seed);for(int y=0;y<h;y++)for(int x=0;x<w;x++){int index=(h-1-y)*w+x;Color c=pixels[index];float grain=(float)(rng.NextDouble()-.5)*.075f;c+=new Color(grain,grain,grain,0);if(y%3==0)c*=.9f;c.a=1;pixels[index]=c;}}
            public Sprite Sprite(){var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Original shelter illustration",filterMode=FilterMode.Bilinear};texture.SetPixels32(pixels);texture.Apply();return UnityEngine.Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100);}
        }
    }
}
