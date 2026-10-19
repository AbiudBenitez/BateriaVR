# Trabajo pendiente

Lo que está decidido pero no construido. Se anota aquí para que no dependa de que alguien se
acuerde.

---

## 1. Juego de ritmo con el kit nuevo

**Por qué.** El beatmap y las pistas de práctica se armaron con el kit anterior. Con las
muestras de Red Zeppelin y el orden por energía corregido, el resultado debería acercarse por
fin a cómo suena una batería de verdad.

**Qué hay que tocar.**

- Regenerar las pistas de práctica: `scripts/gen_practica.py` sintetiza el acompañamiento
  desde el kit, y el kit cambió. Las muestras nuevas son de 16 bits, no de 24: `decodificar()`
  ya lo soporta, pero hay que comprobarlo.
- Revisar `Beatmap` demo: se construyó para seis piezas y ahora hay siete.
- Decidir si el crash entra en los patrones.

**Ojo con el archivo de atribución:** si se recortan o normalizan las muestras, los WAV
derivados quedan bajo CC BY-SA y hay que declararlo.

---

## 2. Desincronización observada

**Síntoma.** En la última prueba en el visor la música y las notas parecían irse separando
con el tiempo.

**Qué descartar primero, en este orden.**

1. **Que el beatmap siga cuadrando con el kit.** Se reconstruyó el kit con siete piezas: si
   el beatmap nombra piezas que cambiaron de posición, las notas caen sobre el pad
   equivocado. Eso no es deriva, pero se parece.
2. **Que el BPM del beatmap coincida con el del reloj.** Ya pasó una vez: el reloj iba a 80 y
   el beatmap a 79.98, y el síntoma fue exactamente este.
3. **Deriva real del reloj.** `ClockProbe` la midió en 0.0 ms sostenidos durante 205 s. Si
   vuelve a aparecer, correrlo otra vez es la forma de saberlo con un número en vez de con
   una impresión.

**No empezar por el tercero.** Es el más caro de investigar y el que menos veces ha sido la
causa.

---

## 3. Forma de los pads

**Qué.** Los platillos —HiHat, Platillo, Crash— como discos finos y anchos, distintos de los
parches. Como en una batería electrónica, donde se distinguen de un vistazo.

**Por qué importa más de lo que parece.** Ahora los siete pads son iguales salvo por el
tamaño, y el jugador tiene que recordar cuál es cuál. Una forma distinta se reconoce sin
pensar, y eso es exactamente lo que la medida de éxito 6 pide: comprender sin instrucción.

**Cuidado.** `PadVisual` sincroniza la geometría con `DrumPad.Radius` y `ArmDistance`. Cambiar
la forma NO puede cambiar el plano armado ni el radio útil, o habría que remedir la latencia,
que es la medida 4 y la única ganada con margen.

**Decisión tomada:** va después del spec del flujo. Es mejora visual, y lo que bloquea el
cierre del proyecto es el flujo, las pruebas con usuarios y el informe.

---

## 4. Articulaciones con el mando

Cambiar de articulación con un botón: la tarola suena a rim click, el charles se abre.

**Las 55 muestras ya están importadas** en `Assets/Audio/Articulaciones/`: SideStick,
SnareEdge, HatSemi, HatSwish, HatPedal, RideBell, RideShank, TomEdge, FloorTomEdge, Splash y
ChinaCrash.

**Lo que falta pensar.**

- Qué botón. El gatillo ya lo usa el gesto del tutorial.
- Cómo se ve en qué modo estás. `DestelloPad` ya distingue por color según el origen del
  golpe; añadir un color por articulación cuesta poco.
- **Lo que de verdad decide:** el beatmap tiene que poder PEDIR una articulación y `HitJudge`
  evaluar si se usó la correcta. Sin eso es un adorno que no se puede puntuar ni enseñar.

**Decisión tomada:** se construye si sobra tiempo después de `QT.8`. Si no sobra, queda como
trabajo futuro documentado, que en un informe final vale más que una funcionalidad a medias.
