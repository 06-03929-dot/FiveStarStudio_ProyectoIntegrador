using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

// Arma el nivel 3: el dibujo del muro con el bosque detrás, los enemigos de los niveles 1 y 2, el Wendigo, la
// plataforma del nivel 2 (refugio de la luz), la luz de ataque y el Game Over del Wendigo. Las columnas del nivel 1
// ya están en la escena. Menú: Juego > Nivel 3 - Fondo, Wendigo y luz de ataque. Es repetible.
public static class ConfiguradorNivel3
{
    const string Fondos = "Assets/Fondos/Fondo Nivel 3/";
    const string RutaMuro = Fondos + "Nivel 3.png";                       // muro con huecos (cielo y ventana)
    const string RutaBosque = Fondos + "Bosque del limbo nivel 3.png";    // lo que se ve detrás del muro
    const string RutaVacio = Fondos + "Vacío nivel 3_.png";
    const string RutaBlanco = Fondos + "Fondo light ataca nivel 3.png";
    const string RutaLuz = Fondos + "Light atac nivel 3.png";
    const string PrefabWendigo = "Assets/Prefabs/Enemigos/Wendigo.prefab";
    const string VideoWendigo = "Assets/Cinematicas GameOver/Game+Over+Wendigo+2.mp4";

    // La plataforma del nivel 2 ocupa el estante dibujado en el fondo del nivel 3 (medido sobre "Nivel 3.png").
    const float CimaPlataforma = 3.7f, CentroPlataformaX = -0.29f, AnchoPlataforma = 7.4f;

    // Orificio de la ventana, medido sobre "Nivel 3.png" (centro, en fracciones del dibujo desde arriba-izquierda).
    const float VentanaU = 0.481f, VentanaV = 0.445f;

    [MenuItem("Juego/Nivel 3 - Fondo, Wendigo y luz de ataque")]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Detén el modo Play antes de ejecutar esta herramienta."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();

        ConfiguradorNivel2.ImportarSprite(RutaMuro, false);
        ConfiguradorNivel2.ImportarSprite(RutaBosque, false);
        ConfiguradorNivel2.ImportarSprite(RutaVacio, false);
        ConfiguradorNivel2.ImportarSprite(RutaBlanco, false);
        ConfiguradorNivel2.ImportarSprite(RutaLuz, true);

        var nivel1 = EditorSceneManager.OpenScene("Assets/Scenes/Nivel1.unity", OpenSceneMode.Single);
        var gen1 = Object.FindFirstObjectByType<GeneradorCorredores>();
        if (gen1 == null || gen1.prefab == null) { Debug.LogError("Nivel1 no tiene el generador de Corredores."); return; }
        var valores = JsonUtility.ToJson(gen1);
        var prefabCorredor = gen1.prefab;
        var materialCorredor = gen1.materialSprite;

        // Las columnas del nivel 1 (con todos sus valores) se copian tal cual al nivel 3.
        var columnas1 = Object.FindObjectsByType<ColumnaTrampa>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(c => c.gameObject).OrderBy(g => g.transform.position.x).ToList();
        var copias = new System.Collections.Generic.List<GameObject>();
        foreach (var c in columnas1) { var cp = Object.Instantiate(c); cp.name = c.name; copias.Add(cp); }
        var escena = EditorSceneManager.OpenScene("Assets/Scenes/Nivel3.unity", OpenSceneMode.Additive);
        foreach (var g in escena.GetRootGameObjects().Where(g => g.name.StartsWith("Columna que cae")).ToList()) Object.DestroyImmediate(g);
        foreach (var cp in copias) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cp, escena);
        // Cada columna cae justo donde el fondo del nivel 3 dibuja una (las dos que cuelgan del techo del muro).
        var fondoSr = escena.GetRootGameObjects().First(g => g.name == "Fondo").GetComponent<SpriteRenderer>();
        var bf = fondoSr.bounds;
        float[] u = { 0.221f, 0.736f };                 // centro de cada columna que cuelga del techo del dibujo, en fracción del ancho
        for (int i = 0; i < copias.Count && i < 2; i++)
        {
            var p = copias[i].transform.position;
            p.x = bf.min.x + u[i] * bf.size.x;
            copias[i].transform.position = p;
        }
        Debug.Log("Columnas del nivel 1 copiadas: " + copias.Count);
        EditorSceneManager.CloseScene(nivel1, true);
        EditorSceneManager.SetActiveScene(escena);
        var murther = Object.FindFirstObjectByType<MurtherController>();
        if (murther == null) { Debug.LogError("Nivel3 no tiene a Murther."); return; }
        if (murther.GetComponent<MurtherVida>() == null) murther.gameObject.AddComponent<MurtherVida>();
        if (murther.GetComponent<MurtherCombate>() == null) murther.gameObject.AddComponent<MurtherCombate>();

        var fondo = PonerFondos(escena);
        ConfiguradorNivel2.PonerCorredores(escena, valores, prefabCorredor, materialCorredor, murther);
        ConfiguradorNivel2.PonerArqueros(escena, murther);
        ConfiguradorNivel2.IgualarCamara(escena);
        var plataforma = ConfiguradorNivel2.PonerPlataforma(escena, CimaPlataforma, CentroPlataformaX, AnchoPlataforma);
        PonerWendigo(escena, murther, fondo, materialCorredor);
        PonerLuz(escena, fondo, plataforma);
        ConectarGameOver(escena);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 3 listo: fondo, Corredores, Arqueros, Wendigo, plataforma, luz de ataque y Game Over conectados.");
    }

    // El muro (con huecos) es el "Fondo" principal; el bosque va mucho más atrás y se ve por los huecos.
    static SpriteRenderer PonerFondos(UnityEngine.SceneManagement.Scene escena)
    {
        var fondo = escena.GetRootGameObjects().First(g => g.name == "Fondo");
        var sr = fondo.GetComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RutaMuro);
        sr.sortingOrder = -100;
        EditorUtility.SetDirty(sr);
        var lejano = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Fondo Lejano");
        if (lejano != null)
        {
            var l = lejano.GetComponent<SpriteRenderer>();
            l.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RutaBosque);
            l.sortingOrder = -110;
            EditorUtility.SetDirty(l);
        }
        return sr;
    }

    static void PonerWendigo(UnityEngine.SceneManagement.Scene escena, MurtherController murther, SpriteRenderer fondo, Material material)
    {
        var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Generador de Wendigo");
        if (viejo != null) Object.DestroyImmediate(viejo);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabWendigo);
        if (prefab == null) { Debug.LogError("Falta " + PrefabWendigo); return; }
        var b = fondo.bounds;
        var go = new GameObject("Generador de Wendigo");
        var gen = go.AddComponent<GeneradorWendigo>();
        gen.prefab = prefab;
        gen.murther = murther;
        // Sin material iluminado: el Wendigo se ve con su dibujo tal cual (con el iluminado de este nivel quedaba a oscuras).
        gen.ventana = new Vector2(b.min.x + VentanaU * b.size.x, b.max.y - VentanaV * b.size.y);
        Debug.Log("Ventana del Wendigo en " + gen.ventana);
    }

    static void PonerLuz(UnityEngine.SceneManagement.Scene escena, SpriteRenderer fondoSr, Collider2D plataforma)
    {
        foreach (var n in new[] { "Ventanas de luz", "Luz de ataque", "Luz de ataque Nivel 2", "Luz de ataque Nivel 3" })
        {
            var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == n);
            if (viejo != null) Object.DestroyImmediate(viejo);
        }
        var fondo = fondoSr.gameObject;
        var vacio = AssetDatabase.LoadAssetAtPath<Sprite>(RutaVacio);
        var blanco = AssetDatabase.LoadAssetAtPath<Sprite>(RutaBlanco);
        var luzSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RutaLuz);

        // Entre el bosque y el muro (los huecos del muro se vuelven blancos con el ataque); la luz, delante del muro.
        var ventanas = ConfiguradorNivel2.NuevoSprite("Ventanas de luz", fondo.transform, vacio, 2.5f, -107);
        var luz = ConfiguradorNivel2.NuevoSprite("Luz de ataque", fondo.transform, luzSprite, -0.2f, -90);

        var go = new GameObject("Luz de ataque Nivel 3");
        var control = go.AddComponent<LuzAtaqueNivel2>();      // mismo ciclo y misma letalidad que el nivel 2
        control.fondo = fondoSr;
        control.ventanas = ventanas;
        control.luz = luz;
        control.ventanaVacia = vacio;
        control.ventanaBlanca = blanco;
        control.mascaraLuz = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaLuz);
        control.ocultarVentanasEnReposo = true;
        control.soloTrasMordida = true;           // sale 5 s después de la mordida del Wendigo
        control.refugios = plataforma != null ? new[] { plataforma } : new Collider2D[0];
        EditorUtility.SetDirty(control);
    }

    static void ConectarGameOver(UnityEngine.SceneManagement.Scene escena)
    {
        var go = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Game Over");
        if (go == null) go = new GameObject("Game Over");
        var control = go.GetComponent<GameOverControlador>();
        if (control == null) control = go.AddComponent<GameOverControlador>();
        control.videoCorredor = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/Game+over+Corredor+2.mp4");
        control.videoColumna = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/GameOver_Columna.mp4");
        control.videoArquero = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/Game+Over+Arquero+2.mp4");
        control.videoVentana = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cinematicas GameOver/GameOver_Ventana.mp4");
        control.videoWendigo = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoWendigo);
        EditorUtility.SetDirty(control);
    }
}
