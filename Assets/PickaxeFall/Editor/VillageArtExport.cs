using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace PickaxeFall.Editor
{
    public static class VillageArtExport
    {
        [MenuItem("PickaxeFall/Village/Export artist sprite kit")]
        public static void Export()
        {
            string root=Path.GetFullPath("Builds/Release090/VillageSpriteKit");Directory.CreateDirectory(root);
            void Save(string key,Sprite sprite)
            {
                string path=Path.Combine(root,key+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));
                // The kit is exported before replacement artwork is imported;
                // generated fallback textures are readable and have one sprite.
                File.WriteAllBytes(path,sprite.texture.EncodeToPNG());
            }
            for(int id=0;id<12;id++)for(int level=0;level<=3;level++)Save("buildings/"+(VillageBuilding)id+"_"+level,VillageArt.Building(id,level));
            for(int id=0;id<11;id++)Save("goods/"+(VillageGood)id,VillageArt.Product(id));
            for(int id=0;id<8;id++)for(int frame=0;frame<2;frame++)Save("residents/resident_"+id+"_"+frame,VillageArt.Resident(id,frame));
            Save("expeditions/target",VillageArt.Objective);
            Save("terrain/grass",VillageArt.Tile());Save("terrain/path",VillageArt.Tile(true));Save("terrain/tree",VillageArt.Tree);
            for(int level=1;level<=3;level++)Save("decorations/square_"+level,VillageArt.Decoration(level));
            File.WriteAllText(Path.Combine(root,"README.txt"),"PickaxeFall village placeholder sprites. Replace PNGs at the same size, with transparency. Buildings: 128x144, goods: 32x32, people: 24x32 (two walk frames), grass/path: 64x32, tree: 48x72, decorations: 64x64. Bottom-center pivot, point filtering, 32 pixels/unit. Level 0 is ruins, 1-3 are restored/upgraded. Keep filenames. Final game assets belong in Assets/PickaxeFall/Resources/Village/. See Docs/VillageArt.md.\n");
            string archive=Path.GetFullPath("Builds/Release090/PickaxeFall-Village-SpriteKit.zip");
            if(File.Exists(archive))File.Delete(archive);ZipFile.CreateFromDirectory(root,archive);
            Debug.Log("PICKAXEFALL_VILLAGE_ART_KIT_OK: "+archive);
        }
        public static void AuditAndExport(){VillageCampaignAudit.Run();Export();}
    }
}
