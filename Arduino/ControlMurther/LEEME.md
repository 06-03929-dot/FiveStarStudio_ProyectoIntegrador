# Control remoto de Murther in the Limbo (Arduino Nano)

## Conexiones

Cada botón va entre su pin y **GND** (no necesita resistencias).

| Parte (mirando el control de frente) | Pin del Nano | En el juego |
|---|---|---|
| Joystick VRx / VRy | A0 / A1 | Desplazamiento y menús |
| Joystick +5V / GND | 5V / GND | |
| Joystick SW (apretar la palanca) | D7 | Dash |
| X (izquierda, negro) | D4 | Ataque ligero; mantenerlo: ataque cargado (necesita 200 % de daño) |
| Y (arriba, blanco) | D5 | Puño proyectil; en el aire con la plumilla: ataque aéreo |
| B (derecha, negro) | D6 | Recargar vida; en menús: volver |
| A (abajo, blanco) | D8 | Saltar y salto doble; en menús: aceptar |
| Centro, arriba | D3 | Encender / apagar el control |
| Centro, en medio | D2 | Pausa; también salta las animaciones |
| Gatillos (opcionales) | D9 / D10 | Ataque cargado / dash |

Cada botón tiene dos cables: uno va a su pin y el otro a **GND**. Todos los GND se pueden unir en una fila de la
protoboard y de ahí a un pin GND del Nano. Los colores no importan.

Si faltan pines GND, **D11 y D12** también sirven como GND para un botón (por ejemplo, pausa entre D2 y D12, y
encender entre D3 y D11). Lo mismo hacen **A2 y A3** (dash entre D10 y A2; ataque cargado entre D9 y A3). Úsalos solo para cables de botón, nunca para el joystick ni para 5V.

Como en el teclado, el dash, el puño proyectil, la recarga de vida y el ataque cargado son del nivel 2 en adelante.

## Cargar el programa

1. Abre `ControlMurther.ino` en el Arduino IDE.
2. Herramientas > Placa: **Arduino Nano**. Procesador: **ATmega328P**. Si falla al subir, elige
   **ATmega328P (Old Bootloader)**.
3. Elige el puerto COM del Nano y pulsa **Subir**. Si no aparece ningún puerto con un Nano genérico, instala el
   controlador **CH340**.
4. Para comprobarlo, abre el Monitor Serie a **115200**: verás líneas como `M,0,0,0`. Al mover
   la palanca o apretar botones, los números cambian.
5. **Cierra el Monitor Serie** antes de jugar: solo un programa puede usar el puerto.

## Jugar

Conecta el Nano por USB con la palanca suelta, abre el juego y espera unos segundos. El control empieza encendido;
el botón de **encender** lo apaga y lo vuelve a prender. El juego encuentra el puerto solo (Windows).

Si la palanca se mueve al revés, cambia `INVERTIR_X` o `INVERTIR_Y` en el programa y vuelve a subirlo.
