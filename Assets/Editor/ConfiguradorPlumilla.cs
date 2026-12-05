using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Añade a Murther.controller las animaciones de la carpeta Assets/Murther: plumilla (correr, saltar, recoger y
// las tres estocadas) y los proyectiles (puño y cabeza). Es repetible y la llama ConfiguradorNivel1Jugabilidad
// al rehacer el controlador. Menú: Juego > Murther - Plumilla y proyectiles.
public static class ConfiguradorPlumilla
{
    const string Carpeta = "Assets/Murther/";
    const string RutaControlador = "Assets/Murther/Murther.controller";

    [MenuItem("Juego/Murther - Plumilla y proyectiles")]
    public static void AgregarEstados()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaControlador);
        if (c == null) { Debug.LogError("Falta " + RutaControlador + ". Ejecuta Juego > Nivel 1 - Columna, Game Over y movimientos."); return; }

        var plumillaRun = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "PlumillaCorriendo.fbx", "PlumillaRun", true);
        var saltoPlumilla = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "SaltoConPlumilla.fbx", "SaltoPlumilla", false);
        var recoger = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "PlumillaRecogida.fbx", "PlumillaRecogida", false);
        var frontal = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "EstocadaFrontal (1).fbx", "EstocadaFrontal", false);
        var arriba = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "EstocadaArriba (2).fbx", "EstocadaArriba", false);
        var caida = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "CaidaEstocada.fbx", "CaidaEstocada", false);
        var punoProy = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "PuñoProyectil.fbx", "PunoProyectil", false);
        var cabezaProy = ConfiguradorNivel1Jugabilidad.CopiarClip(Carpeta + "MurtherProyectil (1).fbx", "CabezaProyectil", false);

        CrearMaterialesPlumilla();
        HacerLegibleLaPlumilla();

        var sm = c.layers[0].stateMachine;
        Parametro(c, "Plumilla", AnimatorControllerParameterType.Bool);
        foreach (var t in new[] { "Estocada", "EstocadaArriba", "Caida", "Recoger", "PunoProyectil", "CabezaProyectil" })
            Parametro(c, t, AnimatorControllerParameterType.Trigger);

        // Quita lo añadido antes (para poder repetir) y arma de nuevo.
        foreach (var n in new[] { "PlumillaRun", "SaltoPlumilla", "PlumillaRecogida", "EstocadaFrontal", "EstocadaArriba", "CaidaEstocada", "PunoProyectil", "CabezaProyectil" })
        {
            var viejo = sm.states.FirstOrDefault(s => s.state.name == n);
            if (viejo.state != null) sm.RemoveState(viejo.state);
        }
        foreach (var t in sm.anyStateTransitions.ToArray())
            if (t.destinationState == null) sm.RemoveAnyStateTransition(t);

        var eIdle = Estado(sm, "Idle");
        var eRun = Estado(sm, "Run");
        var eSalto = Estado(sm, "Salto");
        if (eIdle == null || eRun == null || eSalto == null) { Debug.LogError("El controlador no tiene Idle, Run o Salto."); return; }

        // Con plumilla se usan sus propias versiones de correr y saltar.
        foreach (var (de, a) in new[] { (eIdle, eRun), (eIdle, eSalto), (eRun, eSalto) })
            foreach (var t in de.transitions.Where(x => x.destinationState == a))
                if (!t.conditions.Any(k => k.parameter == "Plumilla")) t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Plumilla");

        var ePRun = Nuevo(sm, "PlumillaRun", plumillaRun, 1f);
        var ePSalto = Nuevo(sm, "SaltoPlumilla", saltoPlumilla, 1f);
        var eRecoger = Nuevo(sm, "PlumillaRecogida", recoger, 1f);
        var eFrontal = Nuevo(sm, "EstocadaFrontal", frontal, 1.35f);
        var eArriba = Nuevo(sm, "EstocadaArriba", arriba, 1.2f);
        var eCaida = Nuevo(sm, "CaidaEstocada", caida, 1.3f);
        var ePuno = Nuevo(sm, "PunoProyectil", punoProy, 1.2f);
        var eCabeza = Nuevo(sm, "CabezaProyectil", cabezaProy, 1.2f);

        var t1 = Paso(eIdle, ePRun, 0.08f);
        t1.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Velocidad");
        t1.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aire");
        t1.AddCondition(AnimatorConditionMode.If, 0f, "Plumilla");
        Paso(ePRun, eIdle, 0.1f).AddCondition(AnimatorConditionMode.Less, 0.5f, "Velocidad");
        Paso(eRun, ePRun, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "Plumilla");
        Paso(ePRun, eRun, 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Plumilla");

        foreach (var origen in new[] { eIdle, ePRun })
        {
            var s = Paso(origen, ePSalto, 0.05f);
            s.AddCondition(AnimatorConditionMode.If, 0f, "Aire");
            s.AddCondition(AnimatorConditionMode.If, 0f, "Plumilla");
        }
        Paso(ePSalto, eIdle, 0.08f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Aire");

        foreach (var par in new[] { (eFrontal, "Estocada"), (eArriba, "EstocadaArriba"), (eCaida, "Caida"), (eRecoger, "Recoger"), (ePuno, "PunoProyectil"), (eCabeza, "CabezaProyectil") })
        {
            var entrada = sm.AddAnyStateTransition(par.Item1);
            entrada.AddCondition(AnimatorConditionMode.If, 0f, par.Item2);
            entrada.hasExitTime = false;
            entrada.duration = 0.03f;
            entrada.canTransitionToSelf = false;
            var salida = par.Item1.AddTransition(eIdle);
            salida.hasExitTime = true;
            salida.exitTime = 0.95f;
            salida.duration = 0.08f;
        }
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        Debug.Log("Murther.controller: plumilla y proyectiles conectados.");
    }

    // Mango marrón y cabeza dorada de la plumilla, pero con el trazo de la columna del nivel 1 y la plataforma del
    // nivel 2: copias de Columna.mat (mismo shader de tinta, trama y contorno) con otros colores.
    // La malla se parte en mango y cabeza al crearla en el juego: necesita poder leerse (Read/Write).
    static void HacerLegibleLaPlumilla()
    {
        var imp = AssetImporter.GetAtPath("Assets/Resources/Plumilla/Plumilla.obj") as ModelImporter;
        if (imp == null || imp.isReadable) return;
        imp.isReadable = true;
        imp.SaveAndReimport();
    }

    static void CrearMaterialesPlumilla()
    {
        const string origen = "Assets/Fondos/columna nivel 1/Columna.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(origen) == null) { Debug.LogError("Falta " + origen); return; }
        Hacer("Assets/Resources/Plumilla/PlumillaMango.mat", origen, new Color(0.36f, 0.22f, 0.14f), new Color(0.2f, 0.14f, 0.19f));
        Hacer("Assets/Resources/Plumilla/PlumillaCabeza.mat", origen, new Color(0.8f, 0.62f, 0.22f), new Color(0.42f, 0.3f, 0.2f));
    }

    static void Hacer(string destino, string origen, Color baseColor, Color sombra)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(destino);
        if (m == null)
        {
            AssetDatabase.CopyAsset(origen, destino);
            m = AssetDatabase.LoadAssetAtPath<Material>(destino);
        }
        m.SetColor("_BaseColor", baseColor);
        m.SetColor("_ColorSombra", sombra);
        EditorUtility.SetDirty(m);
    }

    static void Parametro(AnimatorController c, string nombre, AnimatorControllerParameterType tipo)
    {
        if (c.parameters.Any(p => p.name == nombre)) return;
        c.AddParameter(nombre, tipo);
    }

    static AnimatorState Estado(AnimatorStateMachine sm, string nombre)
    {
        var e = sm.states.FirstOrDefault(s => s.state.name == nombre);
        return e.state;
    }

    static AnimatorState Nuevo(AnimatorStateMachine sm, string nombre, Motion clip, float velocidad)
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
}
