using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Control remoto hecho con Arduino Nano (Arduino/ControlMurther/ControlMurther.ino). Busca solo el puerto COM del
// Nano, lee sus mensajes "M,x,y,botones" y los convierte en un control de juego virtual, así que el juego y los
// menús lo usan como cualquier otro control. Se crea solo al arrancar: no hay que ponerlo en ninguna escena.
// Funciona en Windows (editor y juego exportado).
public class ControlArduino : MonoBehaviour
{
    // Número de cada botón en el mensaje (el mismo orden que en el programa del Arduino).
    const int X = 1, Y = 2, B = 4, A = 8, Pausa = 16, Palanca = 32, GatilloIzq = 64, GatilloDer = 128;

    const float TiempoCarga = 0.6f;           // segundos manteniendo X para el ataque cargado

    public static bool Conectado { get; private set; }

    float inicioX = -1f;                      // desde cuándo está apretado X
    bool yAntes, yAereo;                      // si el toque actual de Y fue un ataque aéreo
    MurtherController murther;

    readonly object candado = new object();
    int ejeX, ejeY, botones, pulsados;        // "pulsados" guarda los toques más cortos que un cuadro
    volatile bool conectado, cerrar;
    Thread hilo;
    Gamepad control;
    GamepadState anterior;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        var go = new GameObject("Control Arduino");
        DontDestroyOnLoad(go);
        go.AddComponent<ControlArduino>();
    }

    void Start()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        hilo = new Thread(Escuchar) { IsBackground = true, Name = "Control Arduino" };
        hilo.Start();
#endif
    }

    // Interpreta un mensaje del Arduino. Devuelve false si la línea no es de este control.
    public bool Procesar(string linea)
    {
        var p = linea.Trim().Split(',');
        if (p.Length != 4 || p[0] != "M") return false;
        var c = CultureInfo.InvariantCulture;
        if (!int.TryParse(p[1], NumberStyles.Integer, c, out int x) || !int.TryParse(p[2], NumberStyles.Integer, c, out int y)
            || !int.TryParse(p[3], NumberStyles.Integer, c, out int b)) return false;
        lock (candado)
        {
            ejeX = Mathf.Clamp(x, -100, 100);
            ejeY = Mathf.Clamp(y, -100, 100);
            pulsados |= b & ~botones;
            botones = b;
        }
        conectado = true;
        return true;
    }

    void Update()
    {
        Conectado = conectado;
        if (!conectado)
        {
            if (control != null) { InputSystem.RemoveDevice(control); control = null; Debug.Log("Control Arduino desconectado"); }
            return;
        }
        if (control == null)
        {
            control = InputSystem.AddDevice<Gamepad>("ControlArduino");
            anterior = default;
            Debug.Log("Control Arduino conectado");
        }

        int x, y, b;
        lock (candado)
        {
            x = ejeX;
            y = ejeY;
            b = botones | pulsados;
            pulsados = 0;
        }

        if (murther == null) murther = FindFirstObjectByType<MurtherController>();
        bool enNivel = murther != null;

        // X: ataque ligero al tocarlo; si se mantiene, además sale el ataque cargado.
        if ((b & X) == 0) inicioX = -1f;
        else if (inicioX < 0f) inicioX = Time.unscaledTime;
        bool cargado = (b & GatilloIzq) != 0 || (inicioX >= 0f && Time.unscaledTime - inicioX >= TiempoCarga);

        // Y: en el aire y con la plumilla es el ataque aéreo (estocada hacia abajo); si no, el puño proyectil.
        bool yAhora = (b & Y) != 0;
        if (yAhora && !yAntes) yAereo = enNivel && !murther.EnSuelo && PlumillaEstado.Tiene;
        yAntes = yAhora;
        bool aereo = yAhora && yAereo;

        var estado = new GamepadState { leftStick = Vector2.ClampMagnitude(new Vector2(x, y) / 100f, 1f) };
        estado = estado.WithButton(GamepadButton.West, (b & X) != 0 || aereo);        // ataque ligero (J)
        estado = estado.WithButton(GamepadButton.LeftShoulder, cargado);              // ataque cargado (H)
        estado = estado.WithButton(GamepadButton.North, yAhora && !yAereo);           // puño proyectil (K)
        estado = estado.WithButton(GamepadButton.RightShoulder, (b & B) != 0);        // recargar vida (L)
        estado = estado.WithButton(GamepadButton.South, (b & A) != 0);                // saltar, salto doble / aceptar
        estado = estado.WithButton(GamepadButton.Start, (b & Pausa) != 0);            // pausa
        // Dash (M). Fuera de los niveles (o en pausa), B sirve para volver.
        bool volver = (b & B) != 0 && (!enNivel || PausaJuego.EnPausa);
        estado = estado.WithButton(GamepadButton.East, (b & (Palanca | GatilloDer)) != 0 || volver);
        estado = estado.WithButton(GamepadButton.DpadDown, y < -60 || aereo);         // palanca abajo

        // Solo se avisa cuando algo cambia, para no quitarle el turno al teclado o a otro control.
        if (estado.buttons == anterior.buttons && (estado.leftStick - anterior.leftStick).sqrMagnitude < 0.0004f) return;
        anterior = estado;
        InputSystem.QueueStateEvent(control, estado);
    }

    void OnDestroy()
    {
        cerrar = true;
        if (hilo != null) hilo.Join(600);
        if (control != null) InputSystem.RemoveDevice(control);
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    // ───────────── Puerto serie de Windows (sin cambiar la configuración del proyecto) ─────────────
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
    static extern IntPtr CreateFileA(string nombre, uint acceso, uint compartir, IntPtr seguridad, uint creacion, uint banderas, IntPtr plantilla);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool ReadFile(IntPtr h, byte[] datos, uint cuanto, out uint leidos, IntPtr sobre);
    [DllImport("kernel32.dll")] static extern bool GetCommState(IntPtr h, byte[] dcb);
    [DllImport("kernel32.dll")] static extern bool SetCommState(IntPtr h, byte[] dcb);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern bool BuildCommDCBA(string texto, byte[] dcb);
    [DllImport("kernel32.dll")] static extern bool SetCommTimeouts(IntPtr h, uint[] tiempos);

    // Recorre los puertos COM hasta encontrar el que manda mensajes del control; si se desconecta, vuelve a buscar.
    void Escuchar()
    {
        while (!cerrar)
        {
            for (int n = 1; n <= 40 && !cerrar; n++) LeerPuerto("\\\\.\\COM" + n);
            for (int i = 0; i < 20 && !cerrar; i++) Thread.Sleep(100);
        }
    }

    void LeerPuerto(string nombre)
    {
        var h = CreateFileA(nombre, 0x80000000 /* leer */, 0, IntPtr.Zero, 3 /* existente */, 0, IntPtr.Zero);
        if (h == new IntPtr(-1)) return;          // no existe o lo está usando otro programa
        try
        {
            var dcb = new byte[28];
            dcb[0] = 28;
            if (!GetCommState(h, dcb) || !BuildCommDCBA("baud=115200 parity=N data=8 stop=1 dtr=on rts=on", dcb) || !SetCommState(h, dcb)) return;
            // La lectura regresa en cuanto hay datos, o a los 100 ms si no llega nada.
            if (!SetCommTimeouts(h, new uint[] { uint.MaxValue, uint.MaxValue, 100, 0, 0 })) return;

            var datos = new byte[256];
            var linea = new StringBuilder();
            bool esElControl = false;
            var desdeUltimo = System.Diagnostics.Stopwatch.StartNew();
            // Al abrir el puerto el Nano se reinicia: se le dan unos segundos para empezar a hablar.
            while (!cerrar && desdeUltimo.ElapsedMilliseconds < (esElControl ? 2000 : 3500))
            {
                if (!ReadFile(h, datos, (uint)datos.Length, out uint leidos, IntPtr.Zero)) break;
                for (int i = 0; i < leidos; i++)
                {
                    char c = (char)datos[i];
                    if (c == '\n')
                    {
                        if (Procesar(linea.ToString())) { esElControl = true; desdeUltimo.Restart(); }
                        linea.Length = 0;
                    }
                    else if (linea.Length < 64) linea.Append(c);
                }
            }
            if (esElControl) conectado = false;
        }
        finally { CloseHandle(h); }
    }
#endif
}
