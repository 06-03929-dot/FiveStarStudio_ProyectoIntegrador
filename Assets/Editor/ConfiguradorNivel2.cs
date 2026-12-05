using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

// Arma el nivel 2 sin rehacer lo que ya existe: la plataforma (refugio de la luz), los Corredores del
// nivel 1, los Arqueros suspendidos arriba, la luz de ataque de las ventanas y los Game Over del nivel 2.
// Menú: Juego > Nivel 2 - Plataforma, enemigos y luz de ataque. Es repetible.
public static class ConfiguradorNivel2
{
    const string Fondos = "Assets/Fondos/Fondo Nivel 2/";
    const string RutaVacio = Fondos + "Vacio nivel 2..png";
    const string RutaBlanco = Fondos + "Fondo Light atac nivel 2.png";
    const string RutaLuz = Fondos + "LIght atac nivel 2.png";
    const string RutaFlecha = "Assets/Resources/Flecha/FlechaNivel2.png";
    const string RutaPlataforma = "Assets/Fondos/PlataformaFinal.fbx";
    const string RutaMaterialPlataforma = "Assets/Fondos/Materiales/Plataforma.mat";
    const string PrefabArquero = "Assets/Prefabs/Enemigos/Arquero.prefab";
    const string VideoArquero = "Assets/Cinematicas GameOver/Game+Over+Arquero+2.mp4";
    const string VideoVentana = "Assets/Cinematicas GameOver/GameOver_Ventana.mp4";

    const float AltoArquero = 4.2f;            // alto visible del Arquero en el juego
    const float AlturaArquero = 6.3f;          // altura fija a la que queda suspendido (por encima de la plataforma)
    // La plataforma ocupa el lugar del estante dibujado en el fondo del nivel 2 (medido sobre "Nivel 2.png"):
    const float CimaPlataforma = 5.26f;        // altura de la cara superior del estante
    const float CentroPlataformaX = -1.18f;    // centro del estante
    const float AnchoPlataforma = 7.59f;       // ancho del estante, con sus volutas
    const string RutaMaterialColumna = "Assets/Fondos/columna nivel 1/Columna.mat";   // la piedra de la columna del nivel 1

    [MenuItem("Juego/Nivel 2 - Plataforma, enemigos y luz de ataque")]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Detén el modo Play antes de ejecutar esta herramienta."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();

        ImportarSprite(RutaVacio, false);
        ImportarSprite(RutaBlanco, false);
        ImportarSprite(RutaLuz, true);
        ImportarSprite(RutaFlecha, false);

        // Valores del generador de Corredores del nivel 1 (mismo enemigo, mismas características).
        var nivel1 = EditorSceneManager.OpenScene("Assets/Scenes/Nivel1.unity", OpenSceneMode.Single);
        var gen1 = Object.FindFirstObjectByType<GeneradorCorredores>();
        if (gen1 == null || gen1.prefab == null) { Debug.LogError("Nivel1 no tiene el generador de Corredores."); return; }
        var valores = JsonUtility.ToJson(gen1);
        var prefabCorredor = gen1.prefab;
        var materialCorredor = gen1.materialSprite;

        var escena = EditorSceneManager.OpenScene("Assets/Scenes/Nivel2.unity", OpenSceneMode.Single);
        var murther = Object.FindFirstObjectByType<MurtherController>();
        if (murther == null) { Debug.LogError("Nivel2 no tiene a Murther."); return; }
        if (murther.GetComponent<MurtherVida>() == null) murther.gameObject.AddComponent<MurtherVida>();
        if (murther.GetComponent<MurtherCombate>() == null) murther.gameObject.AddComponent<MurtherCombate>();

        QuitarColumnas(escena);
        PonerCorredores(escena, valores, prefabCorredor, materialCorredor, murther);
        PonerArqueros(escena, murther);
        IgualarCamara(escena);
        var plataforma = PonerPlataforma(escena);
        PonerLuz(escena, plataforma);
        ConectarGameOver(escena);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 2 listo: plataforma, Corredores, Arqueros, luz de ataque y Game Over conectados.");
    }

    // ───────────── Imágenes ─────────────

    internal static void ImportarSprite(string ruta, bool legible)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) { Debug.LogError("No se encontró " + ruta); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.isReadable = legible;
        imp.SaveAndReimport();
    }

    // ───────────── Escena ─────────────

    static void QuitarColumnas(UnityEngine.SceneManagement.Scene escena)
    {
        foreach (var g in escena.GetRootGameObjects())
            if (g.name.StartsWith("Columna que cae")) Object.DestroyImmediate(g);
    }

    internal static void PonerCorredores(UnityEngine.SceneManagement.Scene escena, string valores, GameObject prefab, Material material, MurtherController murther)
    {
        var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Generador de Corredores");
        if (viejo != null) Object.DestroyImmediate(viejo);
        var go = new GameObject("Generador de Corredores");
        var gen = go.AddComponent<GeneradorCorredores>();
        JsonUtility.FromJsonOverwrite(valores, gen);          // mismos tiempos, tamaño y velocidad que en el nivel 1
        gen.prefab = prefab;
        gen.materialSprite = material;
        gen.murther = murther;
    }

    internal static void PonerArqueros(UnityEngine.SceneManagement.Scene escena, MurtherController murther)
    {
        var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Generador de Arqueros");
        if (viejo != null) Object.DestroyImmediate(viejo);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabArquero);
        if (prefab == null) { Debug.LogError("Falta " + PrefabArquero); return; }

        var go = new GameObject("Generador de Arqueros");
        var gen = go.AddComponent<GeneradorArqueros>();
        gen.prefab = prefab;
        gen.murther = murther;
        gen.altura = AlturaArquero;
        gen.escala = EscalaArquero(prefab);
        // El mismo material iluminado del Corredor para que se vea del mismo estilo.
        var corredor = Object.FindFirstObjectByType<GeneradorCorredores>();
        if (corredor != null) gen.materialSprite = corredor.materialSprite;
        Debug.Log("Arquero: escala " + gen.escala.ToString("0.00") + ", altura " + AlturaArquero);
    }

    // Alto visible típico del dibujo del Arquero → escala para que mida AltoArquero metros.
    static float EscalaArquero(GameObject prefab)
    {
        var sprite = prefab.GetComponent<SpriteRenderer>().sprite;
        float ppu = sprite != null ? sprite.pixelsPerUnit : 226f;
        var altos = new List<int>();
        foreach (var ruta in Directory.GetFiles("Assets/Enemigos/Arquero/Derecha", "frame_*.png"))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(ruta));
            var px = tex.GetPixels32();
            int abajo = int.MaxValue, arriba = -1;
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    if (px[y * tex.width + x].a > 80) { if (y < abajo) abajo = y; arriba = y; break; }
            if (arriba >= 0) altos.Add(arriba - abajo + 1);
            Object.DestroyImmediate(tex);
        }
        if (altos.Count == 0) return 2.3f;
        altos.Sort();
        float metros = altos[altos.Count / 2] / ppu;
        return Mathf.Clamp(AltoArquero / metros, 0.8f, 4f);
    }

    // Misma escala de cámara que el nivel 1 en pantalla ancha (tamaño 5.44): Murther queda del mismo tamaño
    // y abajo, con el piso a la vista (la cámara está anclada al borde inferior del fondo).
    internal const float AlturaMundo = 10.8877f;

    internal static void IgualarCamara(UnityEngine.SceneManagement.Scene escena)
    {
        var cam = escena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CamaraNivel>(true)).FirstOrDefault();
        if (cam == null) return;
        cam.alturaMundo = AlturaMundo;
        EditorUtility.SetDirty(cam);
    }

    internal static Collider2D PonerPlataforma(UnityEngine.SceneManagement.Scene escena, float cimaPlataforma = CimaPlataforma, float centroX = CentroPlataformaX, float anchoPlataforma = AnchoPlataforma)
    {
        var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Plataforma");
        if (viejo != null) Object.DestroyImmediate(viejo);
        AssetDatabase.ImportAsset(RutaPlataforma, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPlataforma);
        if (prefab == null) { Debug.LogError("Falta " + RutaPlataforma); return null; }

        var raiz = new GameObject("Plataforma");
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, raiz.transform);
        modelo.name = "Modelo";
        foreach (var col in modelo.GetComponentsInChildren<Collider>()) col.enabled = false;
        // El FBX trae dos mallas encimadas: la escultura de 660 mil vértices y la retopología de 6 mil.
        // Solo se usa la ligera.
        foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.vertexCount > 100000) mf.gameObject.SetActive(false);

        // El mismo material de la columna del nivel 1 (piedra gris con sombras malva, trama y contorno de tinta).
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialColumna);
        if (material == null) material = MaterialPlataforma();
        foreach (var r in modelo.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();

        // Mismo ancho que el estante dibujado, con su cara superior a la misma altura.
        var m = MedirActivos(modelo);
        modelo.transform.localScale *= anchoPlataforma / Mathf.Max(0.0001f, m.size.x);
        var b = MedirActivos(modelo);
        modelo.transform.position += new Vector3(centroX - b.center.x, cimaPlataforma - b.max.y, 0.6f - b.center.z);
        b = MedirActivos(modelo);

        // Colisión: solo la franja de arriba, de un solo sentido (se sube desde abajo saltando y se pisa por arriba).
        var caja = raiz.AddComponent<BoxCollider2D>();
        caja.size = new Vector2(b.size.x * 0.94f, 0.45f);
        caja.offset = new Vector2(b.center.x, cimaPlataforma - 0.225f);
        caja.usedByEffector = true;
        var efecto = raiz.AddComponent<PlatformEffector2D>();
        efecto.useOneWay = true;
        efecto.surfaceArc = 170f;
        efecto.useSideFriction = false;
        efecto.useSideBounce = false;
        Debug.Log("Plataforma: " + b.size.x.ToString("0.0") + " x " + b.size.y.ToString("0.0") + " m, cima en y=" + b.max.y.ToString("0.00") + ", x de " + b.min.x.ToString("0.0") + " a " + b.max.x.ToString("0.0"));
        return caja;
    }

    static Bounds MedirActivos(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(false);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Material MaterialPlataforma()
    {
        var shader = Shader.Find("Five Star/Murther Tinta");
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialPlataforma);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, RutaMaterialPlataforma);
        }
        material.shader = shader;
        // Colores del estante dibujado en el fondo: piedra gris con sombras malva.
        material.SetColor("_BaseColor", new Color(0.3f, 0.29f, 0.33f));
        material.SetColor("_ColorSombra", new Color(0.17f, 0.15f, 0.22f));
        material.SetFloat("_Umbral", 0.5f);
        material.SetFloat("_Suavidad", 0.05f);
        material.SetColor("_Emision", Color.black);
        material.SetFloat("_Trama", 0.85f);
        material.SetFloat("_TramaEscala", 6f);
        material.SetFloat("_TramaGrosor", 0.3f);
        material.SetFloat("_TramaCruzada", 0.7f);
        material.SetFloat("_UmbralProfundo", 0.36f);
        material.SetColor("_ColorBorde", new Color(0.16f, 0.15f, 0.2f));
        material.SetFloat("_AnchoBorde", 0.3f);
        material.SetFloat("_Contraluz", 0.6f);
        material.SetFloat("_TamBrillo", 0f);
        material.SetColor("_ColorContorno", new Color(0.015f, 0.012f, 0.018f));
        material.SetFloat("_GrosorContorno", 0.05f);
        material.SetFloat("_LuzPropia", 1f);
        material.SetVector("_DirLuzPropia", new Vector4(-0.55f, 0.45f, -0.7f, 0f));
        material.SetColor("_ColorLuzPropia", new Color(0.85f, 0.85f, 0.9f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static void PonerLuz(UnityEngine.SceneManagement.Scene escena, Collider2D plataforma)
    {
        foreach (var n in new[] { "Ventanas de luz", "Luz de ataque", "Luz de ataque Nivel 2" })
        {
            var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == n);
            if (viejo != null) Object.DestroyImmediate(viejo);
        }
        var fondo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Fondo");
        if (fondo == null) { Debug.LogError("Nivel2 no tiene el Fondo."); return; }
        var sprites = new Dictionary<string, Sprite>
        {
            ["vacio"] = AssetDatabase.LoadAssetAtPath<Sprite>(RutaVacio),
            ["blanco"] = AssetDatabase.LoadAssetAtPath<Sprite>(RutaBlanco),
            ["luz"] = AssetDatabase.LoadAssetAtPath<Sprite>(RutaLuz),
        };
        var mascara = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaLuz);

        // Detrás del dibujo (las ventanas son huecos) y delante de él para la luz.
        var ventanas = NuevoSprite("Ventanas de luz", fondo.transform, sprites["vacio"], 0.5f, -110);
        var luz = NuevoSprite("Luz de ataque", fondo.transform, sprites["luz"], -0.2f, -90);
        luz.gameObject.SetActive(true);

        var go = new GameObject("Luz de ataque Nivel 2");
        var control = go.AddComponent<LuzAtaqueNivel2>();
        control.fondo = fondo.GetComponent<SpriteRenderer>();
        control.ventanas = ventanas;
        control.luz = luz;
        control.ventanaVacia = sprites["vacio"];
        control.ventanaBlanca = sprites["blanco"];
        control.mascaraLuz = mascara;
        control.refugios = plataforma != null ? new[] { plataforma } : new Collider2D[0];
        EditorUtility.SetDirty(control);
    }

    internal static SpriteRenderer NuevoSprite(string nombre, Transform fondo, Sprite sprite, float z, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(null);
        go.transform.position = fondo.position + new Vector3(0f, 0f, z);
        go.transform.localScale = fondo.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = orden;
        return sr;
    }

    static void ConectarGameOver(UnityEngine.SceneManagement.Scene escena)
    {
        var go = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Game Over");
        if (go == null) go = new GameObject("Game Over");
        var control = go.GetComponent<GameOverControlador>();
        if (control == null) control = go.AddComponent<GameOverControlador>();
        control.videoCorredor = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/Game+over+Corredor+2.mp4");
        control.videoColumna = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/GameOver_Columna.mp4");
        control.videoArquero = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoArquero);
        control.videoVentana = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoVentana);
        if (control.videoArquero == null || control.videoVentana == null) Debug.LogError("Faltan los videos GameOver_Arquero / GameOver_Ventana.");
        EditorUtility.SetDirty(control);
    }

    static Bounds Medir(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
