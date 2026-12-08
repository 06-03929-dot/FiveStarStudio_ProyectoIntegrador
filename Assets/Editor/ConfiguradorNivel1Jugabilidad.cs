using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

// Añade a Nivel1, sin rehacer lo que ya existe: la columna que cae, las cinemáticas de Game Over,
// la vida y los puñetazos de Murther, el tamaño del Corredor y los movimientos Idle, Run, Jump,
// Puñetazo y PuñetazoAlternado. Menú: Juego > Nivel 1 - Columna, Game Over y movimientos.
public static class ConfiguradorNivel1Jugabilidad
{
    const string Modelos = "Assets/Murther/Modelos/";
    const string Animaciones = "Assets/Murther/Animaciones";
    const string RutaControlador = "Assets/Murther/Murther.controller";
    const string RutaRig = Modelos + "Muther_rig_IK.fbx";
    const string RutaColumna = "Assets/Fondos/columna nivel 1/ColumnaFinal.fbx";
    const string RutaMaterialColumna = "Assets/Fondos/columna nivel 1/Columna.mat";
    const string VideoCorredor = "Assets/Cinematicas GameOver/Game+over+Corredor+2.mp4";
    const string VideoColumna = "Assets/Cinematicas GameOver/GameOver_Columna.mp4";

    const float AltoCorredor = 2.7f;      // alto típico visible del Corredor (Murther mide 1.95)
    const float AnchoColumna = 2.7f;      // el mismo ancho que los trozos de columna dibujados arriba
    const float AltoColumna = 12.5f;      // apoyada en el suelo todavía llega al techo de la pantalla
    const float ColumnaEnFondoY = 0.174f; // en reposo, su base queda a la altura de esos trozos (desde arriba)
    // Una columna bajo cada trozo dibujado (fracción del ancho del fondo), desfasadas para que alternen.
    static readonly (string nombre, float x, float desfase)[] Columnas =
    {
        ("Columna que cae", 0.349f, 0f),
        ("Columna que cae 2", 0.723f, 5.5f),
    };
    const string RutaGrietas = "Assets/Fondos/columna nivel 1/Grietas.png";

    [MenuItem("Juego/Nivel 1 - Columna, Game Over y movimientos")]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Detén el modo Play antes de ejecutar esta herramienta."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();

        ConfigurarAnimaciones();

        var escena = EditorSceneManager.OpenScene("Assets/Scenes/Nivel1.unity", OpenSceneMode.Single);
        var murther = Object.FindFirstObjectByType<MurtherController>();
        if (murther == null) { Debug.LogError("Nivel1 no tiene a Murther."); return; }
        if (murther.GetComponent<MurtherVida>() == null) murther.gameObject.AddComponent<MurtherVida>();
        if (murther.GetComponent<MurtherCombate>() == null) murther.gameObject.AddComponent<MurtherCombate>();

        ColocarColumna(escena);
        ConectarGameOver(escena);
        AjustarCorredor();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 1 listo: columna, Game Over, puñetazos y movimientos conectados.");
    }

    // ───────────── Animaciones ─────────────

    static void ConfigurarAnimaciones()
    {
        // (archivo, nombre, inicio y fin en segundos, en bucle). Los tramos salen de las claves de Maya:
        // Jump trae dos saltos seguidos (se usa el primero) y PuñetazoAlternado empieza con el golpe simple.
        Recortar(Modelos + "Run.fbx", "Run", 0.25f, 5.0f, true);
        Recortar(Modelos + "Jump.fbx", "Salto", 0.71f, 2.05f, false);
        Recortar(Modelos + "Puñetazo.fbx", "Puno", 0f, 0.5f, false);
        Recortar(Modelos + "PuñetazoAlternado.fbx", "PunoAlt", 0.5f, 1.25f, false);

        if (!AssetDatabase.IsValidFolder(Animaciones)) AssetDatabase.CreateFolder("Assets/Murther", "Animaciones");
        var idle = CopiarClip(Modelos + "Iddle.fbx", "Idle", true);
        var run = CopiarClip(Modelos + "Run.fbx", "Run", true);
        var salto = CopiarClip(Modelos + "Jump.fbx", "Salto", false);
        var puno = CopiarClip(Modelos + "Puñetazo.fbx", "Puno", false);
        var alterno = CopiarClip(Modelos + "PuñetazoAlternado.fbx", "PunoAlt", false);
        ArmarControlador(idle, run, salto, puno, alterno);
        ConfiguradorPlumilla.AgregarEstados();          // plumilla y proyectiles: se rehacen junto con el controlador
    }

    static void Recortar(string ruta, string nombre, float desde, float hasta, bool bucle)
    {
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (imp == null) { Debug.LogError("No se encontró " + ruta); return; }
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.SaveAndReimport();

        var clips = imp.defaultClipAnimations;
        if (clips.Length == 0) { Debug.LogError(ruta + " no trae animación."); return; }
        float fps = imp.importedTakeInfos.Length > 0 ? imp.importedTakeInfos[0].sampleRate : 24f;
        var c = clips[0];
        c.name = nombre;
        float primero = c.firstFrame, ultimo = c.lastFrame;
        c.firstFrame = Mathf.Clamp(desde * fps, primero, ultimo);
        c.lastFrame = Mathf.Clamp(hasta * fps, c.firstFrame + 1f, ultimo);
        c.loopTime = bucle;
        c.loopPose = bucle;
        imp.clipAnimations = new[] { c };
        imp.SaveAndReimport();
    }

    // Copia la animación a un .anim cuyas rutas coinciden con la jerarquía del modelo del personaje
    // (los archivos con una malla extra, como los puñetazos, traen un nivel de carpeta de más).
    public static AnimationClip CopiarClip(string ruta, string nombre, bool bucle)
    {
        var origen = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        var rig = AssetDatabase.LoadAssetAtPath<GameObject>(RutaRig);
        if (origen == null || rig == null) { Debug.LogError("Falta la animación " + nombre + " o el modelo."); return null; }

        var copia = new AnimationClip { frameRate = origen.frameRate };
        int bien = 0, sinDestino = 0;
        var porNombre = RutasPorNombre(rig.transform);
        string ejemploSinDestino = null;
        foreach (var enlace in AnimationUtility.GetCurveBindings(origen))
        {
            string camino = Resolver(rig.transform, porNombre, enlace.path);
            if (camino == null) { sinDestino++; ejemploSinDestino = enlace.path; continue; }
            var nuevo = enlace;
            nuevo.path = camino;
            AnimationUtility.SetEditorCurve(copia, nuevo, AnimationUtility.GetEditorCurve(origen, enlace));
            bien++;
        }
        var ajustes = AnimationUtility.GetAnimationClipSettings(origen);
        ajustes.loopTime = bucle;
        AnimationUtility.SetAnimationClipSettings(copia, ajustes);

        string destino = Animaciones + "/" + nombre + ".anim";
        copia.name = nombre;
        var existente = AssetDatabase.LoadAssetAtPath<AnimationClip>(destino);
        if (existente != null)
        {
            EditorUtility.CopySerialized(copia, existente);        // conserva el GUID
            copia = existente;
        }
        else AssetDatabase.CreateAsset(copia, destino);
        Debug.Log("Animación " + nombre + ": " + bien + " curvas conectadas, " + sinDestino + " sin destino, " + copia.length.ToString("0.00") + " s"
                  + (ejemploSinDestino != null ? " (p. ej. '" + ejemploSinDestino + "')" : ""));
        return copia;
    }

    // Busca la ruta equivalente en el modelo: igual, sin carpetas de más o, si los nombres traen
    // otro prefijo ("MurtherElastico:..."), por el nombre del control, que es único en el rig.
    static string Resolver(Transform rig, Dictionary<string, string> porNombre, string camino)
    {
        if (string.IsNullOrEmpty(camino)) return null;
        for (string c = camino; c != null; )
        {
            if (rig.Find(c) != null) return c;
            int corte = c.IndexOf('/');
            c = corte < 0 ? null : c.Substring(corte + 1);
        }
        string hoja = SinPrefijo(camino.Substring(camino.LastIndexOf('/') + 1));
        return porNombre.TryGetValue(hoja, out var ruta) ? ruta : null;
    }

    static string SinPrefijo(string nombre)
    {
        int i = Mathf.Max(nombre.LastIndexOf(':'), -1);
        string n = nombre.Substring(i + 1);
        return n.StartsWith("MurtherElastico_") ? n.Substring("MurtherElastico_".Length) : n;
    }

    static Dictionary<string, string> RutasPorNombre(Transform rig)
    {
        var rutas = new Dictionary<string, string>();
        foreach (var t in rig.GetComponentsInChildren<Transform>(true))
        {
            if (t == rig) continue;
            string clave = SinPrefijo(t.name);
            if (!rutas.ContainsKey(clave)) rutas[clave] = AnimationUtility.CalculateTransformPath(t, rig);
        }
        return rutas;
    }

    // Reutiliza Murther.controller (mismo GUID, la escena no cambia de referencia).
    static void ArmarControlador(AnimationClip idle, AnimationClip run, AnimationClip salto, AnimationClip puno, AnimationClip alterno)
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaControlador);
        if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(RutaControlador);
        var sm = c.layers[0].stateMachine;
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
        foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);
        for (int i = c.parameters.Length - 1; i >= 0; i--) c.RemoveParameter(i);

        c.AddParameter("Aire", AnimatorControllerParameterType.Bool);
        c.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
        c.AddParameter("Puno", AnimatorControllerParameterType.Trigger);
        c.AddParameter("PunoAlt", AnimatorControllerParameterType.Trigger);

        var eIdle = Estado(sm, "Idle", idle, 1f);
        var eRun = Estado(sm, "Run", run, 1.4f);
        var eSalto = Estado(sm, "Salto", salto, 1.4f);
        var ePuno = Estado(sm, "Puno", puno, 1.2f);
        var eAlt = Estado(sm, "PunoAlt", puno, 0.9f);      // golpes rectos: el cuerpo se mueve como en Puñetazo
        sm.defaultState = eIdle;

        var t1 = Paso(eIdle, eRun, 0.08f);
        t1.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Velocidad");
        t1.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aire");
        Paso(eRun, eIdle, 0.1f).AddCondition(AnimatorConditionMode.Less, 0.5f, "Velocidad");
        Paso(eIdle, eSalto, 0.05f).AddCondition(AnimatorConditionMode.If, 0f, "Aire");
        Paso(eRun, eSalto, 0.05f).AddCondition(AnimatorConditionMode.If, 0f, "Aire");
        Paso(eSalto, eIdle, 0.08f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Aire");

        foreach (var par in new[] { (ePuno, "Puno"), (eAlt, "PunoAlt") })
        {
            var entrada = sm.AddAnyStateTransition(par.Item1);
            entrada.AddCondition(AnimatorConditionMode.If, 0f, par.Item2);
            entrada.hasExitTime = false;
            entrada.duration = 0.03f;
            var salida = par.Item1.AddTransition(eIdle);
            salida.hasExitTime = true;
            salida.exitTime = 0.95f;
            salida.duration = 0.08f;
        }
        EditorUtility.SetDirty(c);
    }

    static AnimatorState Estado(AnimatorStateMachine sm, string nombre, Motion clip, float velocidad)
    {
        var s = sm.AddState(nombre);
        s.motion = clip;
        s.speed = velocidad;
        return s;
    }

    static AnimatorStateTransition Paso(AnimatorState de, AnimatorState a, float duracion)
    {
        var t = de.AddTransition(a);
        t.hasExitTime = false;
        t.duration = duracion;
        return t;
    }

    // ───────────── Columna ─────────────

    static void ColocarColumna(UnityEngine.SceneManagement.Scene escena)
    {
        foreach (var g in escena.GetRootGameObjects())
            if (g.name.StartsWith("Columna que cae")) Object.DestroyImmediate(g);
        var fondo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Fondo");

        // Reimportar para que NormalesSuavesContorno prepare el contorno de tinta de la columna.
        AssetDatabase.ImportAsset(RutaColumna, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaColumna);
        if (fondo == null || prefab == null) { Debug.LogError("Falta el Fondo de Nivel1 o ColumnaFinal.fbx."); return; }
        var b = fondo.GetComponent<SpriteRenderer>().bounds;

        var material = MaterialColumna();
        var grietas = SpriteGrietas();
        foreach (var c in Columnas)
            CrearColumna(c.nombre, b.min.x + b.size.x * c.x, b.max.y - b.size.y * ColumnaEnFondoY, c.desfase, prefab, material, grietas);
    }

    static void CrearColumna(string nombre, float x, float alturaArriba, float desfase,
                             GameObject prefab, Material material, Sprite grietas)
    {
        var raiz = new GameObject(nombre);                 // pivote = base de la columna
        var visual = new GameObject("Visual").transform;
        visual.SetParent(raiz.transform, false);
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
        foreach (var col in modelo.GetComponentsInChildren<Collider>()) col.enabled = false;

        // Ancho como el dibujo y alto suficiente para llegar al techo (se estira "Visual" en vertical,
        // que no depende de los ejes con los que venga el FBX).
        var m = Medir(modelo);
        modelo.transform.localScale *= AnchoColumna / Mathf.Max(0.0001f, m.size.x);
        m = Medir(modelo);
        modelo.transform.position += new Vector3(-m.center.x, -m.min.y, -m.center.z);
        visual.localScale = new Vector3(1f, AltoColumna / Mathf.Max(0.0001f, Medir(modelo).size.y), 1f);
        var medida = Medir(modelo);

        foreach (var r in modelo.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();

        // Grietas: justo delante de la cara de la columna, desde la base hacia arriba.
        var g = new GameObject("Grietas").AddComponent<SpriteRenderer>();
        g.transform.SetParent(raiz.transform, false);
        g.sprite = grietas;
        g.sortingOrder = 8;
        var tam = grietas.bounds.size;
        g.transform.localScale = new Vector3(AnchoColumna * 0.82f / tam.x, 7f / tam.y, 1f);
        g.transform.localPosition = new Vector3(0f, 0.05f, medida.min.z - 0.05f);
        g.enabled = false;

        var rb = raiz.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var caja = raiz.GetComponent<BoxCollider2D>();
        if (caja == null) caja = raiz.AddComponent<BoxCollider2D>();
        caja.size = new Vector2(AnchoColumna * 0.88f, AltoColumna);
        caja.offset = new Vector2(0f, AltoColumna * 0.5f);

        var trampa = raiz.AddComponent<ColumnaTrampa>();
        trampa.visual = visual;
        trampa.grietas = g;
        trampa.desfaseInicial = desfase;
        trampa.alturaArriba = alturaArriba;
        trampa.alturaSuelo = 0f;
        raiz.transform.position = new Vector3(x, alturaArriba, 0.6f);
        Debug.Log(nombre + ": " + AnchoColumna + " x " + medida.size.y.ToString("0.0") + " m en x=" + x.ToString("0.00")
                  + ", baja de y=" + alturaArriba.ToString("0.00") + " a 0.");
    }

    // Mismo trazo que el resto del juego: bandas con sombra malva, rayado y contorno de tinta.
    static Material MaterialColumna()
    {
        var shader = Shader.Find("Five Star/Murther Tinta");
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialColumna);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, RutaMaterialColumna);
        }
        material.shader = shader;
        material.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.34f));
        material.SetColor("_ColorSombra", new Color(0.3f, 0.27f, 0.34f));
        material.SetFloat("_Umbral", 0.56f);
        material.SetFloat("_Suavidad", 0.04f);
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
        material.SetFloat("_GrosorContorno", 0.065f);
        material.SetFloat("_LuzPropia", 1f);
        material.SetVector("_DirLuzPropia", new Vector4(-0.55f, 0.45f, -0.7f, 0f));
        material.SetColor("_ColorLuzPropia", new Color(0.95f, 0.88f, 0.8f));
        EditorUtility.SetDirty(material);
        return material;
    }

    // Grietas "a tinta": trazos quebrados que suben desde la base, con ramas y un filo claro.
    static Sprite SpriteGrietas()
    {
        const int an = 256, al = 640;
        var px = new Color[an * al];
        var azar = new System.Random(11);
        var inicio = new[] { 120f, 60f, 190f, 145f };
        var largo = new[] { 600f, 330f, 270f, 180f };
        for (int i = 0; i < inicio.Length; i++)
            Trazar(px, an, al, azar, new Vector2(inicio[i], 0f), Mathf.PI * 0.5f, largo[i], 7f - i, 2);

        var tex = new Texture2D(an, al, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        File.WriteAllBytes(RutaGrietas, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(RutaGrietas, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaGrietas);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        var ajustes = new TextureImporterSettings();
        imp.ReadTextureSettings(ajustes);
        ajustes.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        imp.SetTextureSettings(ajustes);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaGrietas);
    }

    static void Trazar(Color[] px, int an, int al, System.Random azar, Vector2 p, float angulo, float largo, float grosor, int ramas)
    {
        float recorrido = 0f;
        while (recorrido < largo)
        {
            float paso = 18f + (float)azar.NextDouble() * 26f;
            float a = angulo + ((float)azar.NextDouble() - 0.5f) * 1.5f;
            var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * paso;
            q.x = Mathf.Clamp(q.x, 12f, an - 12f);
            float g = Mathf.Max(1.2f, grosor * (1f - recorrido / largo));
            var filo = new Vector2(g * 0.9f, -g * 0.4f);
            Segmento(px, an, al, p + filo, q + filo, g * 0.45f, new Color(0.62f, 0.58f, 0.62f, 0.75f));
            Segmento(px, an, al, p, q, g, new Color(0.012f, 0.008f, 0.014f, 1f));
            if (ramas > 0 && azar.NextDouble() < 0.28)
                Trazar(px, an, al, azar, q, angulo + (azar.NextDouble() < 0.5 ? -1.1f : 1.1f), largo * 0.22f, g * 0.65f, ramas - 1);
            p = q;
            recorrido += paso;
        }
    }

    static void Segmento(Color[] px, int an, int al, Vector2 a, Vector2 b, float radio, Color color)
    {
        int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - radio - 2)), x1 = Mathf.Min(an - 1, (int)(Mathf.Max(a.x, b.x) + radio + 2));
        int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - radio - 2)), y1 = Mathf.Min(al - 1, (int)(Mathf.Max(a.y, b.y) + radio + 2));
        var ab = b - a;
        float largo2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var punto = new Vector2(x, y);
                float t = Mathf.Clamp01(Vector2.Dot(punto - a, ab) / largo2);
                float cubre = Mathf.Clamp01(radio - Vector2.Distance(punto, a + ab * t) + 0.5f) * color.a;
                if (cubre <= 0f) continue;
                var antes = px[y * an + x];
                var mezcla = Color.Lerp(antes, color, antes.a < 0.01f ? 1f : cubre);
                mezcla.a = cubre + antes.a * (1f - cubre);
                px[y * an + x] = mezcla;
            }
    }

    static Bounds Medir(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ───────────── Game Over y Corredor ─────────────

    static void ConectarGameOver(UnityEngine.SceneManagement.Scene escena)
    {
        var go = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Game Over");
        if (go == null) go = new GameObject("Game Over");
        var control = go.GetComponent<GameOverControlador>();
        if (control == null) control = go.AddComponent<GameOverControlador>();
        control.videoCorredor = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoCorredor);
        control.videoColumna = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoColumna);
        if (control.videoCorredor == null || control.videoColumna == null) Debug.LogError("Faltan los videos de Game Over.");
    }

    static void AjustarCorredor()
    {
        var generador = Object.FindFirstObjectByType<GeneradorCorredores>();
        if (generador == null || generador.prefab == null) { Debug.LogError("Nivel1 no tiene el generador de Corredores."); return; }
        var sprite = generador.prefab.GetComponent<SpriteRenderer>().sprite;
        if (sprite == null) return;

        // Alto visible de cada cuadro (la mitad de ellos mide más que esto y la otra mitad menos).
        var altos = new List<int>();
        foreach (var ruta in Directory.GetFiles("Assets/Enemigos/Corredor/Derecha", "frame_*.png"))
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
        if (altos.Count == 0) return;
        altos.Sort();
        float metros = altos[altos.Count / 2] / sprite.pixelsPerUnit;
        generador.escala = Mathf.Clamp(AltoCorredor / metros, 0.8f, 3f);
        EditorUtility.SetDirty(generador);
        Debug.Log("Corredor: alto típico " + metros.ToString("0.00") + " m -> escala " + generador.escala.ToString("0.00") + " (" + AltoCorredor + " m)");
    }
}
