using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        void ShowPanoramas()
        {
            if(!game.CanTrade)return;
            var p=game.Economy.Profile;
            var card=OpenModal(L.P("Карты","Worlds"));
            card.AddToClassList("map-card");
            var finds=new[]{
                new[]{BlockKind.Diamond,BlockKind.Emerald,BlockKind.Amethyst},
                new[]{BlockKind.Garnet,BlockKind.SmokyQuartz,BlockKind.Turquoise},
                new[]{BlockKind.FireOpal,BlockKind.AncientDebris,BlockKind.SoulCrystal}};
            for(int i=0;i<3;i++)
            {
                int page=i;
                var map=(MapId)i;
                bool available=WorldCatalog.Open(p,map);
                var tile=Box(card,"map-project");
                tile.name="map-page-"+page;
                tile.style.flexShrink=0;tile.style.height=StyleKeyword.Auto;
                var scene=Box(tile,"construction-scene");
                DrawConstruction(scene,page,p.bridgeStone,p.bridgeIron,p.portalObsidian);
                var strip=Box(tile,"daily-head");
                BoldText(strip,WorldCatalog.Name(map),"daily-title");
                foreach(var k in finds[i])
                {
                    var icon=Icon(strip,PixelArt.ResourceIcon(k),"recipe-icon");
                    if(!p.discovered[(int)k])icon.style.unityBackgroundImageTintColor=(Color)RGB(32,40,44);
                }
                Text(strip,available?p.mapRecords[page]+L.P(" м"," m"):L.P("СТРОИТЬ","BUILD"),"daily-progress");
                CardClick(tile,()=>{
                    if(!available){OpenMaps(page);return;}
                    if(game.SelectMap(map)){CloseModal();SelectTab(HubTab.Mine);}
                });
                if(game.Settings.ReducedEffects)continue;
                var board=scene.Q(className:"construction-board");
                if(board==null)continue;
                for(int n=0;n<9;n++)
                {
                    int index=n;
                    var piece=ArtPiece(board,0,0,i==0?24:5,i==0?6:4,i==0?Color.white:i==1?RGB(249,202,104):RGB(255,131,41));
                    piece.style.opacity=.57f;
                    piece.schedule.Execute(()=>{
                        float t=Time.unscaledTime;
                        piece.style.left=Mathf.Repeat(index*163+t*(page==0?6:21),476);
                        piece.style.top=page==2?205-Mathf.Repeat(index*73+t*23,184):
                            (page==0?18+index%4*10:140+index*7)+Mathf.Sin(t+index)*5;
                    }).Every(66);
                }
            }
            Button(card,L.P("ЗАКРЫТЬ","CLOSE"),()=>CloseModal(),"stone-button compact-button");
        }
    }
}
