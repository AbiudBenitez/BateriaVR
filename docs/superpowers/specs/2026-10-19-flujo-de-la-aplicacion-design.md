# Flujo de la aplicación — diseño

**Fecha:** 19 de octubre de 2026
**Cierra:** `II.2` · `II.3` · `II.6` · `IT.4`, y permite marcar `IT.1` `IT.2` `IT.3` `IR.1` `IR.2`
**Para:** `QT.8` (pruebas con usuarios) y la demostración del 21 de octubre

---

## El problema

El prototipo no tiene principio ni final. La escena arranca, corre el tutorial, suelta el
juego, y cuando la canción se acaba no pasa nada: el jugador se queda de pie en un claro con
una batería muda.

Eso impide las dos cosas que vienen ahora:

- **`QT.8` necesita sesiones comparables.** Si cada participante juega durante un rato
  distinto y termina cuando se aburre, las métricas no se pueden promediar entre ellos.
- **La demostración necesita un recorrido.** Enseñar una escena suelta no demuestra un
  producto; demuestra una pieza.

---

## Decisiones tomadas

### Una máquina de estados dentro de una sola escena

```
Tutorial  →  Menú  →  Tocando  →  Resultados  →  Menú
              ↑                                    │
              └────────────────────────────────────┘
```

**No se cargan escenas.** Cargar una escena en realidad virtual tarda segundos, mete un vacío
negro de por medio y, sobre todo, **destruye el reloj de audio**: `AudioSettings.dspTime` sigue
corriendo, pero el `MusicalClock` y las fuentes agendadas se pierden con la escena. Todo el
juego de ritmo está construido sobre ese reloj.

Los estados encienden y apagan grupos de objetos. `FlujoApp` es el único componente que sabe
en qué estado está la aplicación.

**`ArranqueDePrueba` desaparece.** Era el andamio para probar sin menús, su propio comentario
decía que se retiraba cuando hubiera flujo, y ese momento es ahora.

### El menú son pads de verdad

Tres `DrumPad` con rótulo: **TUTORIAL**, **TOCAR**, **SALIR**.

Los detecta el mismo `StickTracker`, suenan por el mismo `DrumVoice`, se iluminan con el mismo
`DestelloPad`. **No hay ninguna interacción nueva que aprender ni que enseñar**, y el jugador
ya sabe hacerlo desde el primer segundo del tutorial.

Es además lo que cierra `II.3` de verdad: el control interactúa con los botones, golpeándolos.

### La sesión termina cuando termina la música

La última nota del beatmap más una cola. **No un temporizador**: cortar por reloj deja la
música a medias y el jugador siente que algo falló, no que acabó.

### Los resultados se dicen en palabras

`SessionStats` ya calcula la precisión y la constancia. Lo que falta es interpretarlas: un
número suelto no le dice nada a alguien que nunca ha tocado.

---

## Arquitectura

| Archivo | Responsabilidad |
|---|---|
| `Assets/Scripts/Flujo/EstadoApp.cs` | El enum de estados y las reglas de transición. C# plano |
| `Assets/Scripts/Flujo/FlujoApp.cs` | MonoBehaviour: enciende y apaga grupos según el estado |
| `Assets/Scripts/Flujo/PadDeMenu.cs` | Marca un `DrumPad` como opción de menú, con su acción |
| `Assets/Scripts/Flujo/MenuPads.cs` | `DrumHitSink`: traduce un golpe en un pad de menú a una acción |
| `Assets/Scripts/Flujo/PanelResultados.cs` | Compone el texto de resultados desde un `SessionStats.Resumen` |
| `Assets/Scripts/Flujo/TextoResultados.cs` | C# plano: convierte números en frases. Probable sin escena |
| `Assets/Scripts/Drum/StickTracker.cs` | **Modificar:** saltar los pads cuyo objeto esté apagado |
| `Assets/Scripts/Drum/NoteSpawner.cs` | **Modificar:** exponer si ya no quedan notas |
| `Assets/Editor/ConstruirMenu.cs` | Construye los tres pads de menú y los cablea |

La lógica que se puede probar sin visor va en clases de C# plano, igual que `HitJudge`,
`SessionStats` y `GuionTutorial`.

---

## Dos defectos que hay que corregir antes

### `StickTracker` no mira si el pad está activo

Recorre su array entero sin comprobar `activeInHierarchy`. Apagar los pads del menú durante
el juego **no impediría golpearlos**: seguirían detectándose y sonando, invisibles.

Es una línea, y es correcto independientemente de este flujo: un pad apagado no debería
responder.

### La prueba de solape compara pads que nunca coexisten

`KitLayoutTests.NingunParDePadsSeSolapa` compara todos los pads de la escena contra todos. Con
el menú dentro eso falla: `SALIR` queda a 0.091 m de `Platillo` y `TUTORIAL` a 0.091 m de
`HiHat`.

**No es un defecto de la disposición.** El menú y el kit nunca están activos a la vez — el
flujo apaga uno al encender el otro, en el mismo fotograma. Dos pads que no pueden recibir el
mismo golpe no se solapan en ningún sentido que importe.

El criterio correcto es comparar **dentro de cada grupo**. Mantener el viejo obligaría a
colocar el menú en un hueco libre del espacio, que es retorcer la disposición para satisfacer
una prueba en vez de al revés.

### `NoteSpawner` no dice cuándo acabó

Tiene las notas y las pendientes, pero nada que responda «ya no queda ninguna». Sin eso, el
fin de sesión habría que adivinarlo por tiempo, que es justo lo que se decidió no hacer.

---

## La máquina de estados

```csharp
public enum EstadoApp { Tutorial, Menu, Tocando, Resultados, Saliendo }
```

| Desde | Evento | Hasta |
|---|---|---|
| (arranque) | el tutorial no se ha visto nunca | `Tutorial` |
| (arranque) | ya se vio | `Menu` |
| `Tutorial` | termina o se interrumpe | `Menu` |
| `Menu` | golpe en TUTORIAL | `Tutorial` |
| `Menu` | golpe en TOCAR | `Tocando` |
| `Menu` | golpe en SALIR | `Saliendo` |
| `Tocando` | se acabaron las notas | `Resultados` |
| `Resultados` | golpe en OTRA VEZ | `Tocando` |
| `Resultados` | golpe en MENÚ | `Menu` |

**Las transiciones son datos, no `if` repartidos.** Una tabla se puede probar entera sin
escena y se lee de un vistazo; un estado olvidado se ve como un hueco en la tabla.

**No hay transición de `Tocando` a `Menu`.** Salirse a mitad de canción daría una sesión
incompleta que ensuciaría los datos de `QT.8`. Si alguien tiene que parar, se quita el visor:
`OnApplicationPause` ya vuelca lo que haya.

---

## Qué se enciende en cada estado

| Estado | Kit | Pads de menú | Notas | Rótulo | Resultados |
|---|---|---|---|---|---|
| `Tutorial` | sí | no | no | sí | no |
| `Menu` | **no** | sí | no | no | no |
| `Tocando` | sí | no | sí | no | no |
| `Resultados` | no | sí (dos) | no | no | sí |

**El kit se apaga en el menú.** Si no, golpear un tom durante el menú sonaría sin hacer nada,
y el jugador no sabría si el menú le está escuchando.

---

## Los pads de menú

Un `PadDeMenu` es un `DrumPad` normal con dos datos más: la etiqueta y la acción.

```csharp
public enum AccionMenu { Tutorial, Tocar, Salir, OtraVez, VolverAlMenu }

public sealed class PadDeMenu : MonoBehaviour
{
    public AccionMenu Accion => accion;
    public string Etiqueta => etiqueta;
}
```

Suenan con una pieza propia y discreta —un clic, no un tambor— para que se distingan del kit
sin necesidad de explicarlo.

**Disposición**, con el mismo criterio con el que se colocó el crash: la separación entre
centros se calcula, no se estima.

| Pad | Ángulo | Radio | Altura |
|---|---|---|---|
| TUTORIAL | −35° | 0.55 m | 0.95 m |
| TOCAR | 0° | 0.55 m | 0.95 m |
| SALIR | +35° | 0.55 m | 0.95 m |

Separación entre adyacentes: **0.331 m**, sobre los 0.320 m que exige el radio del pad más la
holgura mínima. Alcance máximo desde el hombro: 0.71 m.

La primera versión de esta tabla ponía ±26° a 0.45 m y afirmaba una separación de 0.40 m. La
real era **0.202 m**: los tres pads se solapaban y un golpe en la zona común habría disparado
dos acciones. Se escribió sin calcularla, que es exactamente el error que la prueba de solape
existe para atrapar — pero una prueba no corrige un diseño, solo avisa cuando ya se construyó.

---

## La pantalla de resultados

```
  Acertaste 38 de 44 notas

  Precisión     ±31 ms      bien
  Tu pulso      ±24 ms      muy estable

  [ OTRA VEZ ]        [ MENÚ ]
```

`TextoResultados` convierte números en frases. Los umbrales:

| Desviación típica | Precisión | Constancia |
|---|---|---|
| ≤ 20 ms | excelente | muy estable |
| ≤ 40 ms | bien | estable |
| ≤ 70 ms | regular | irregular |
| > 70 ms | cuesta seguir | muy irregular |

**Los dos ejes se describen por separado y con palabras distintas**, porque miden cosas
distintas: se puede ir treinta milisegundos atrasado todo el rato y tener un pulso
perfectamente estable. Ya hay una prueba que lo verifica en `SessionStatsTests`.

**Esto es media medida de éxito 9.** El archivo JSON lleva los datos crudos para el informe;
la pantalla lleva la interpretación para el jugador. Sin la segunda, la métrica existe pero no
le sirve a quien la generó.

---

## Pruebas

En EditMode, sin visor:

| Prueba | Qué protege |
|---|---|
| Cada transición de la tabla lleva al estado esperado | Un flujo roto deja al jugador encerrado |
| Un evento que no aplica al estado actual no hace nada | Golpear OTRA VEZ durante el juego no reinicia la canción |
| No hay transición de `Tocando` a `Menu` | Salirse a mitad ensuciaría los datos de `QT.8` |
| El arranque va al tutorial si no se ha visto, y al menú si sí | Es la única regla que depende de algo externo |
| `TextoResultados` elige la frase por cada umbral | Un veredicto equivocado es peor que ninguno |
| `TextoResultados` describe los dos ejes por separado | Impide que alguien los implemente iguales sin que se note |
| Los pads de menú no se solapan entre sí | Un golpe en la zona común dispararía dos acciones |
| El solape se mide dentro de cada grupo | Menú y kit comparten espacio y nunca coexisten |
| Un pad apagado no se detecta | Es el defecto de `StickTracker` descrito arriba |

---

## Lo que este diseño no incluye

- **Selección de canción.** Hay una sola pista.
- **Niveles de dificultad.** El beatmap es uno.
- **Ajustes.** Nada que ajustar que no se haya medido ya.
- **Rayo y gatillo.** Se descartó: es una interacción nueva que habría que enseñar, y el
  gatillo ya lo usa el gesto que repite el tutorial.
- **Articulaciones con el mando.** Está en `docs/PENDIENTE.md`, después de `QT.8`.
