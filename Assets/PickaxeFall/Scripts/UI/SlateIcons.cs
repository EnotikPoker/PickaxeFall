using System.Collections.Generic;
using UnityEngine;

namespace PickaxeFall
{
    internal static class SlateIcons
    {
        static readonly Dictionary<string,Sprite> cache = new();
        static readonly Dictionary<string,string[]> glyph=new(){
            ["cross"]=new[]{"ff.....ff",".ff...ff.","..ff.ff..","...fff...","....f....","...fff...","..ff.ff..",".ff...ff.","ff.....ff"},
            ["play"]=new[]{"ff.......","ffff.....","ffffff...","ffffffff.","fffffffff","ffffffff.","ffffff...","ffff.....","ff......."},
            ["star"]=new[]{"....y....","...yyy...","...yyy...","yyyyyyyyy",".yyyyyyy.","..yyyyy..","..yy.yy..",".yy...yy."},
            ["arrow"]=new[]{".....ww..","......ww.","wwwwwwwww","......ww.",".....ww.."},
            ["bird"]=new[]{"ss.......ss",".ss.....ss.","..ss...ss..","...ss.ss...","....sss...."},
            ["fly"]=new[]{"rrr...ooo","orry.yooo",".ookkkyy.","..okkkyo.","..y.k.y.."},
            ["grass"]=new[]{"....g..g.",".g..g.g..","..g.g.g..","..gggg...","...ggg..."},
            ["spark"]=new[]{"...y...","...w...","..www..","ywwwwwy","..www..","...w...","...y..."},
            ["coin"]=new[]{"....kkkk....","..kkyyyykk..",".kywwwyyyok.",".kwwyyyoook.","kywyoooyyook","kywyoyaoyook","kyyyoyaoyook","koyyoooyoaak",".koyyyyoaak.",".kaooooaask.","..kkaaaakk..","....kkkk...."},
            ["book"]=new[]{"...kkkkkkkkkk.","..krhhhhhhhrkk",".kahhhhhhhrrkk",".kahrwwwwhrkwk",".kahrwwwwhrkwk",".kahrhhhhhrkwk",".kahrhhhhhrkwk",".kahrhhyyhrkwk",".krhhhhhhhrkwk",".kkkkkkkkkkkwk",".kwwwwrwrwwwkk",".kdddhrhrdddk.",".kkkkkrhrkkkk.","......r.r....."},
            ["bag"]=new[]{"....kkkkkk....","...koaaaaok...","...kok..kok...","..kkkkoookkk..",".koooooooooak.","kooyoooooooaak","koyoooooooaaak","kaakkkkkkkkaak","kkkooooooookkk","kakaaaaaaaakak","kakkkkyykkkkak","kakoooyyoookak","kkkooooooaakkk","..kaaaaaaaak..","...kkkkkkkk..."},
            ["anvil"]=new[]{"....kkkkkkkkkk","....kwwwwwwwwk","kkkkkdddddddkk","ksddddddddddk.",".kssssssssssk.","..kkkkdssskk..",".....kdssk....",".....kdssk....","....kdssssk...","...kdssssssk..","..kkkkkkkkkkk.","..kooaaooaook.","..kaakaaakook.","..kkkkkkkkkkk."},
            ["map"]=new[]{"........kk....","....kk.kggkk..","..kkwwkgwwyykk","kkwwgykwwrrrwk","kwggwykwrrrrrk","kgwwyykwrwrwrk","kwwyywkywrrrwk","kwyybwkyywrwyk","kwwbbgkyyyrywK","kwbgggkwwwwwgk","kbbgwgkyyggggk","kywwkkgyggkkwk","kykk..kkgk..kk","kk......k....."},
            ["gear"]=new[]{".....kkkk.....","..kk.kwwk.kk..",".kwwkkwwkkwwk.",".kdwwwwwwwwdk.","..kwwkkkkwwk..","kkwwkddddkwwkk","kdwwkdkkdkwwdk","kdwwkdkkdkwwdk","kkwwkddddkwwkk","..kwwkkkkwwk..",".kdwwwwwwwwdk.",".ksdkkddkkdsk.","..kk.kddk.kk..",".....kkkk....."},
            ["roll"]=new[]{"....ffff...f..","..ffffffff.f..",".fff....ffff..",".ff......fff..","ff.....fffff..","ff............","ff..........ff","............ff","..fffff.....ff","..fff......ff.","..ffff....fff.","..f.ffffffff..","..f...ffff...."},
            ["eye"]=new[]{"....kkkkkk....","..kkwwwwwwkk..",".kwwkkkkwwwwk.","kwwkbwwbkswwwk","kwwkbbkkkswwwk","kwwkbbbbkswwwk",".kwwkkkkwwwdk.","..kkddddddkk..","....kkkkkk...."},
            ["sound"]=new[]{".....kk...k...","....kwk....k..","...kwwk.k...k.","kkkkwwk..k..k.","kwwwwwk..k..k.","kddwwwk..k..k.","kkkkddk..k..k.","...kddk.k..k..","....kdk...k...",".....kk......."},
            ["screen"]=new[]{"kkkkkkkkkkkkkk","kddddddddddddk","kdkbbwwbbbbbsk","kdkbwbbbbbbbsk","kdkbbbbbbbbbsk","kdkbbbbbbbbbsk","kdkbbbbbbbbbsk","kdsssssssssssk","kkkkkkkkkkkkkk",".....kddk.....","....kddddk....","...kkkkkkkk..."},
            ["game"]=new[]{"..kkkkkkkkkk..",".kddddddddddk.",".kdwkdddddrdk.","kdkkkdddgddrdk","kddwkddddgdddk","kddddkkkkddddk","kdddk....kdddk","kddk......kddk",".kk........kk."},
            ["info"]=new[]{"...kkkkkk...","..kbbbbbbk..",".kbbwwwbbbk.","kbbbbbbbbbsk","kbbwwwwbbbsk","kbbbbwwbbbsk","kbbbbwwbbbsk","kbbbbwwbbbsk",".kbwwwwwwsk.","..kssssssk..","...kkkkkk..."},
            ["sun"]=new[]{".....y.....",".y...y...y.","..y.....y..","....yyy....","...ywwwy...","yy.ywwwy.yy","...ywwwy...","....yyy....","..y.....y..",".y...y...y.",".....y....."},
            ["bolt"]=new[]{".....kkk","....kyyk","...kyyk.","..kyyk..",".kyyykkk","kyyyyyyk","kkkyyyk.","..kyyk..",".kyyk...",".kyk....","kkk....."},
            ["down"]=new[]{"...fff...","...fff...","...fff...","...fff...","fffffffff",".fffffff.","..fffff..","...fff...","....f...."},
            ["heart"]=new[]{".kkk..kkk.","krrrkkrhkk","krwrrrrrhk","krrrrrrrhk",".krrrrrhk.","..krrrhk..","...krhk...","....kk...."},
            ["check"]=new[]{"........ff",".......fff","......fff.","ff...fff..","fff.fff...",".fffff....","..fff.....","...f......"},
            ["pause"]=new[]{"fff..fff","fff..fff","fff..fff","fff..fff","fff..fff","fff..fff","fff..fff","fff..fff","fff..fff"},
            ["flag"]=new[]{"kkkkkkkkk.","koyyyyyyk.","koyooooook","koyyyyyykk","koyyyyykk.","kokkkkkk..","kok.......","kok.......","kok.......","kkk......."},
        };
        public static Sprite Get(string id)
        {
            if(cache.TryGetValue(id,out var icon) && icon) return icon;
            var custom=Resources.Load<Sprite>("UI/"+id);
            if(custom)return cache[id]=custom;
            var lines=glyph[id];
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[1024];
            for(int y=0;y<lines.Length;y++)
            for(int x=0;x<lines[y].Length;x++)
            {
                int c=lines[y][x] switch
                {
                    'k' or 'K'=>0x181826,'f'=>0xfff8e6,'w'=>0xfff8de,'s'=>0x506075,'d'=>0xb7c9d3,
                    'b'=>0x43acdc,'y'=>0xffda4a,'o'=>0xe68c36,'a'=>0x85402c,
                    'g'=>0x72bc55,'r'=>0xee4834,'h'=>0x962733,_=>-1
                };
                if(c<0)continue;
                int index=32*(14+lines.Length-2*y)+16-lines[0].Length+2*x;
                pixels[index]=pixels[index+1]=pixels[index+32]=pixels[index+33]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,!Application.isEditor);
            return cache[id]=Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*.5f,32);
        }
    }
}
