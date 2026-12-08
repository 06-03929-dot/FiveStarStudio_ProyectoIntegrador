// Control remoto de "Murther in the Limbo" para Arduino Nano.
// El Nano manda por el cable USB (puerto serie) el estado del joystick y de los botones; el juego lo lee solo
// (Assets/Scripts/Flujo/ControlArduino.cs). No hace falta ninguna librería.
//
// Conexiones (cada botón va entre su pin y GND; no se necesitan resistencias):
//   Joystick: GND -> GND, +5V -> 5V, VRx -> A0, VRy -> A1, SW -> D7 (apretar la palanca = dash)
//   Cuatro botones de la derecha, mirando el control de frente:
//     D4 = X (izquierda, negro): ataque ligero. Manteniéndolo apretado: ataque cargado
//     D5 = Y (arriba, blanco):   puño proyectil; en el aire con la plumilla: ataque aéreo
//     D6 = B (derecha, negro):   recargar vida (en los menús: volver)
//     D8 = A (abajo, blanco):    saltar y salto doble (en los menús: aceptar)
//   Botones del centro:
//     D3 = el de arriba:  encender / apagar el control
//     D2 = el de en medio: pausa
//   Opcionales, solo si agregan gatillos (si no hay nada conectado, no pasa nada):
//     D9 = ataque cargado, D10 = dash
//   El LED del Nano (D13) queda encendido mientras el control está encendido.
//   Si faltan pines GND: D11 y D12 funcionan como GND para un botón (pausa: D2 y D12; encender: D3 y D11).
//   También A2 y A3 (dash: D10 y A2; ataque cargado: D9 y A3).

// El joystick del control está montado girado 90°: el cable VRy (A1) es el que mide izquierda y derecha,
// y VRx (A0) el que mide arriba y abajo.
const byte PIN_X = A1;               // izquierda / derecha
const byte PIN_Y = A0;               // arriba / abajo

const byte PIN_ENCENDER = 3;
const byte PIN_LED = 13;

// El orden de esta lista es el número de cada botón en el mensaje que lee el juego. No cambiar el orden.
const byte BOTONES[] = {
  4,   // 0: X
  5,   // 1: Y
  6,   // 2: B
  8,   // 3: A
  2,   // 4: pausa
  7,   // 5: apretar el joystick (dash)
  9,   // 6: gatillo izquierdo, opcional (ataque cargado)
  10   // 7: gatillo derecho, opcional (dash)
};
const byte TOTAL = sizeof(BOTONES);

// Si la palanca se mueve al revés, cambia a true el eje que corresponda.
const bool INVERTIR_X = false;
const bool INVERTIR_Y = false;

const int ZONA_MUERTA = 60;          // cuánto hay que mover la palanca (de 0 a 512) para que cuente
const unsigned long REBOTE_MS = 15;  // tiempo para ignorar el rebote de los botones
const unsigned long ENVIO_MS = 20;   // 50 mensajes por segundo

bool encendido = true;               // empieza encendido; el botón de encender lo apaga y lo prende
int centroX = 512;
int centroY = 512;

struct Boton {
  byte pin;
  bool estable;                      // true = apretado
  bool ultimo;
  unsigned long cambio;
};

Boton botones[TOTAL];
Boton botonEncender;
unsigned long ultimoEnvio = 0;

void preparar(Boton &b, byte pin) {
  b.pin = pin;
  b.estable = false;
  b.ultimo = false;
  b.cambio = 0;
  pinMode(pin, INPUT_PULLUP);
}

// Devuelve true solo en el momento en que el botón pasa a estar apretado.
bool leer(Boton &b) {
  bool ahora = digitalRead(b.pin) == LOW;
  if (ahora != b.ultimo) {
    b.ultimo = ahora;
    b.cambio = millis();
  }
  if (millis() - b.cambio >= REBOTE_MS && ahora != b.estable) {
    b.estable = ahora;
    return ahora;
  }
  return false;
}

// Toma como centro la posición de la palanca en reposo.
void calibrar() {
  long x = 0, y = 0;
  for (int i = 0; i < 20; i++) {
    x += analogRead(PIN_X);
    y += analogRead(PIN_Y);
    delay(3);
  }
  centroX = x / 20;
  centroY = y / 20;
}

// De la lectura 0..1023 a -100..100.
int eje(byte pin, int centro, bool invertir) {
  int v = analogRead(pin) - centro;
  if (abs(v) < ZONA_MUERTA) return 0;
  int recorrido = v > 0 ? 1023 - centro : centro;
  int porciento = (long)(abs(v) - ZONA_MUERTA) * 100 / max(1, recorrido - ZONA_MUERTA);
  porciento = constrain(porciento, 0, 100);
  if (v < 0) porciento = -porciento;
  return invertir ? -porciento : porciento;
}

void setup() {
  Serial.begin(115200);
  for (byte i = 0; i < TOTAL; i++) preparar(botones[i], BOTONES[i]);
  preparar(botonEncender, PIN_ENCENDER);
  pinMode(PIN_LED, OUTPUT);
  // D11 y D12 sirven como GND extra para botones (la placa no tiene GND para todos). Solo para cables de botón.
  pinMode(11, OUTPUT);
  digitalWrite(11, LOW);
  pinMode(12, OUTPUT);
  digitalWrite(12, LOW);
  // A2 (dash) y A3 (ataque cargado), igual: GND extra.
  pinMode(A2, OUTPUT);
  digitalWrite(A2, LOW);
  pinMode(A3, OUTPUT);
  digitalWrite(A3, LOW);
  calibrar();
}

void loop() {
  if (leer(botonEncender)) {
    encendido = !encendido;
    if (encendido) calibrar();       // al prender, la palanca debe estar suelta
  }
  digitalWrite(PIN_LED, encendido ? HIGH : LOW);

  for (byte i = 0; i < TOTAL; i++) leer(botones[i]);

  if (millis() - ultimoEnvio < ENVIO_MS) return;
  ultimoEnvio = millis();

  int x = 0, y = 0, mascara = 0;
  if (encendido) {
    x = eje(PIN_X, centroX, INVERTIR_X);
    y = eje(PIN_Y, centroY, INVERTIR_Y);
    for (byte i = 0; i < TOTAL; i++)
      if (botones[i].estable) mascara |= (1 << i);
  }

  // Mensaje: M,x,y,botones   (por ejemplo: M,100,0,8 = palanca a la derecha y saltando)
  Serial.print("M,");
  Serial.print(x);
  Serial.print(',');
  Serial.print(y);
  Serial.print(',');
  Serial.println(mascara);
}
