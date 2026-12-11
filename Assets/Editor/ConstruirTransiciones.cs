using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Arma las escenas Transicion1 (nivel 1 -> 2) y Transicion2 (nivel 2 -> 3): copia del nivel con su castillo, luces y
// Murther de verdad, sin enemigos, trampas ni Game Over. TransicionDeNivel las anima.
// Menú: Juego > Transiciones de nivel. Es repetible (rehace las dos escenas).
public static class ConstruirTransiciones
{
    static readonly string[] Conservar =
    {
        "Fondo", "Main Camera", "Suelo", "ParedIzquierda", "ParedDerecha", "Luz Direccional", "Murther",
        "Volumen Global", "Fondo Lejano", "Luces del Escenario", "Ventanas de luz",
    };

    [MenuItem("Juego/Transiciones de nivel")]
    public static void Construir()
    {
        Sprite wendigo = null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemigos/Wendigo.prefab");
        if (prefab != null) { var sr = prefab.GetComponentInChildren<SpriteRenderer>(true); if (sr != null) wendigo = sr.sprite; }

        Hacer("Nivel1", "Transicion1", 1, null);
        Hacer("Nivel2", "Transicion2", 2, wendigo);

        var escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var nombre in new[] { "Transicion1", "Transicion2" })
        {
            string ruta = "Assets/Scenes/" + nombre + ".unity";
            if (!escenas.Exists(e => e.path == ruta)) escenas.Add(new EditorBuildSettingsScene(ruta, true));
        }
        EditorBuildSettings.scenes = escenas.ToArray();
        Debug.Log("Transiciones listas: Transicion1 y Transicion2 (registradas en Build Settings).");
    }

    static void Hacer(string origen, string nuevo, int indice, Sprite wendigo)
    {
        string o = "Assets/Scenes/" + origen + ".unity", n = "Assets/Scenes/" + nuevo + ".unity";
        AssetDatabase.DeleteAsset(n);
        AssetDatabase.CopyAsset(o, n);
        var escena = EditorSceneManager.OpenScene(n, OpenSceneMode.Single);

        foreach (var raiz in escena.GetRootGameObjects())
            if (System.Array.IndexOf(Conservar, raiz.name) < 0) Object.DestroyImmediate(raiz);

        var murther = GameObject.Find("Murther");
        if (murther != null)
        {
            // Solo queda el movimiento y la animación: sin vida, combate, tinta, audio ni golpes.
            for (int pasada = 0; pasada < 6; pasada++)
                foreach (var mb in murther.GetComponents<MonoBehaviour>())
                    if (mb != null && !(mb is MurtherController)) Object.DestroyImmediate(mb);
        }

        var go = new GameObject("Transicion");
        var t = go.AddComponent<TransicionDeNivel>();
        t.indice = indice;

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }
}
