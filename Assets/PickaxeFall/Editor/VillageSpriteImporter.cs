using UnityEditor;
using UnityEngine;

namespace PickaxeFall.Editor
{
    // Artist replacements use the same import contract as procedural fallbacks.
    public sealed class VillageSpriteImporter:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/PickaxeFall/Resources/Village/",System.StringComparison.Ordinal))return;
            var texture=(TextureImporter)assetImporter;texture.textureType=TextureImporterType.Sprite;
            texture.spriteImportMode=SpriteImportMode.Single;texture.spritePixelsPerUnit=32;
            texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
            texture.mipmapEnabled=false;texture.alphaIsTransparency=true;
            texture.textureCompression=TextureImporterCompression.Uncompressed;
            var settings=new TextureImporterSettings();texture.ReadTextureSettings(settings);
            settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,0);texture.SetTextureSettings(settings);
        }
    }
}
