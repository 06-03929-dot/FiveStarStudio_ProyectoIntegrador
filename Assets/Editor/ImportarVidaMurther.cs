using UnityEditor;
using UnityEngine;

// Ajustes de importación de los cuadros de la interfaz (vida de Murther y frasco de tinta): sin redondear a potencias de dos,
// con bordes transparentes limpios y sin mipmaps (se muestran en la interfaz).
public class ImportarVidaMurther : AssetPostprocessor
{
    const string Carpeta = "Assets/Resources/VidaMurther/";

    public override uint GetVersion() { return 6; }

    void OnPreprocessTexture()
    {
        var imp = (TextureImporter)assetImporter;
        if (assetPath.StartsWith("Assets/Resources/Llave_Hueso_Maya/") && assetPath.EndsWith(".png"))
        {
            imp.textureType = assetPath.EndsWith("_normal.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.maxTextureSize = 2048;
            return;
        }
        if (assetPath == "Assets/Resources/Llave/llave_hueso_normal.png")
        {
            imp.textureType = TextureImporterType.NormalMap;
            imp.maxTextureSize = 1024;
            return;
        }
        if (assetPath == "Assets/Resources/Llave/llave_hueso_color.png")
        {
            imp.maxTextureSize = 1024;
            return;
        }
        if (assetPath.StartsWith("Assets/Resources/Piedra/"))
        {
            imp.textureType = TextureImporterType.Default;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            return;
        }
        if (!assetPath.StartsWith(Carpeta) && !assetPath.StartsWith("Assets/Resources/TintaChina/")) return;
        imp.textureType = TextureImporterType.Default;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.maxTextureSize = 1024;
    }
}
