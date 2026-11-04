# Segunda vuelta de la interfaz — diseño

**Fecha:** 3 de noviembre de 2026
**Cierra:** nada del alcance vigente. Ver «Lo que esto le cuesta al calendario»
**Para:** `QT.8` (pruebas con usuarios), la obligación de atribución de las licencias, y que
la aplicación tenga principio y final

---

## El problema

El flujo del 19 de octubre le dio a la aplicación un recorrido: tutorial, menú, partida,
resultados. Funciona. Lo que quedó fuera se nota en cuanto alguien se pone el visor:

- **La aplicación empieza y termina en seco.** Abre directamente en el tutorial o en el menú, y
  `SALIR` llama a `Application.Quit()` en el mismo fotograma: el visor salta a la pantalla de
  Meta sin que nada haya dicho que la sesión acabó.
- **El tutorial nombra las cosas sin presentarlas.** «Sigue el pulso» usa una palabra del
  oficio, y «Suave, medio y fuerte» pide recorrer un eje que nunca se explicó. Quien no sabe
  qué es un pulso lee una consigna que no significa nada.
- **El menú tiene tres opciones y ninguna explica qué es esto.** El proyecto distribuye muestras
  bajo CC BY-SA 3.0 y CC BY 4.0, y la atribución vive en un `.txt` del repositorio, no en la
  aplicación que las reproduce.
- **No se puede tocar sin ser evaluado.** La única vía al kit es una canción con marcador.
- **«TOCAR» va siempre a la misma pista**, aunque hay cuatro importadas.
- **Los siete pads abarcan ±79°**, con los extremos casi de lado, mientras las cuatro pistas
  que existen piden dos piezas.

## Lo que ya estaba hecho y no se vio

Tres cosas de este diseño no hay que construirlas, solo encenderlas. Conviene decirlo antes
de la arquitectura, porque cambia el tamaño del trabajo:

| Lo que parecía faltar | Lo que ya existe |
|---|---|
| Lector de pieza y potencia para el tutorial | `HitReadout`: pieza, intensidad y velocidad de los últimos cinco golpes, hecho para la demostración del 21-sep |
| Más ejercicios | `01_Pulso_80`, `02_Rock_80`, `03_Rock_100`, `04_Rock_120`, importados como `Beatmap` en `Assets/Audio/Practica/`. Solo uno está cableado |
| Que un pad apagado no responda | `StickTracker` ya salta los inactivos; lo protege `PadActivoTests` |

Y un dato que cambia el diseño de la disposición: **las cuatro pistas usan dos piezas.**

| Pista | Notas | Piezas |
|---|---|---|
| Pulso básico, 80 BPM | 64 | Bombo 32 · Tarola 32 |
| Rock básico lento, 80 BPM | 160 | Bombo 96 · Tarola 64 |
| Rock básico medio, 100 BPM | 160 | Bombo 96 · Tarola 64 |
| Rock básico, 120 BPM | 160 | Bombo 96 · Tarola 64 |

Cinco de los siete pads están en escena sin que ninguna pista los pida nunca. El mínimo real
hoy es **dos**, no seis.

---

## Decisiones tomadas

### La cortinilla es un objeto, no un post-proceso

El fundido a negro va con una **esfera invertida hija de la cámara**, material unlit negro con
alfa, `ZWrite` apagado y `ZTest Always`. En URP, un post-proceso para esto cuesta un volumen y
un paso de render, y ninguno de los dos da negro puro; una esfera cuesta un `MeshRenderer` y
tapa los dos ojos por construcción.

No un cuadrado delante de la cara: a la distancia a la que haría falta ponerlo para cubrir el
campo de visión, los dos ojos lo ven con bordes distintos.

### El fundido es corto y el negro es largo

**0.5 s de fundido → 1.8 s de «Hasta la próxima» sobre negro → salir.** Total 2.3 s.

Un fundido lento en realidad virtual no se lee como una despedida, se lee como un cuelgue: la
imagen se apaga mientras el seguimiento de cabeza sigue respondiendo, y esa combinación es la
que tiene el visor cuando algo falla. Lo que puede durar es el negro con el texto, que ya no
es una transición sino una pantalla.

### El volcado va al principio de la despedida, no al final

`TutorialRunner` y `Traza` escriben en `OnApplicationQuit`. Retrasar el `Quit()` 2.3 s mete
2.3 s en los que Android puede matar el proceso: el registro se perdería justo en la salida
limpia, que es la que más veces va a ocurrir en `QT.8`.

**`Saliendo` vuelca lo que haya en su primer fotograma** y después funde. El `Quit()` del final
ya no tiene nada que guardar.

### La bienvenida no dice «bienvenido»

Dice el nombre, dos segundos. Si dijera «bienvenido», el tutorial lo repetiría tres segundos
después en su primera frase, y la primera impresión de la aplicación sería que se trabó.

### El tutorial separa la explicación de la consigna

El rótulo actual es corto a propósito —está escrito en `TutorialRunner`: «tres o cuatro
palabras; no explican el juego, enmarcan qué hacer con lo que se acaba de ver»— y el plazo de
intento son 8 s contados desde que acaba la demostración. Una frase larga **durante** el intento
se come el plazo leyendo.

Así que la copia pasa a tener dos niveles:

- **Presentación:** la frase explicativa. Se muestra en la pausa que ya existe entre pasos,
  antes de la demostración, cuando el reloj del intento todavía no corre.
- **Consigna:** las tres o cuatro palabras que se quedan en pantalla mientras el usuario
  intenta. Es la que ya existe.

| | Presentación (en la pausa) | Consigna (durante el intento) |
|---|---|---|
| Apertura | «Bienvenido a nuestra batería virtual. Vamos con los primeros pasos.» | — |
| 1 de 4 | «La punta de la baqueta es lo que cuenta. Mira y repite.» | Toca la pieza |
| 2 de 4 | «Ahora conoce el kit: toca todas las piezas, en el orden que quieras.» | Toca todas las piezas |
| 3 de 4 | «Suena un ritmo constante. Intenta seguirlo con la baqueta.» | Sigue el ritmo |
| 4 de 4 | «Puedes golpear con tres fuerzas distintas: suave, medio y fuerte. Prueba cada una.» | Suave, medio y fuerte |
| Cierre | «¡Bien hecho! Bueno, comencemos.» | — |

**La palabra «pulso» sale del texto visible** y se queda en `PasoSeguirPulso`, en `IT.2` y en
los documentos, que es donde es término técnico y no instrucción a alguien que acaba de
ponerse un visor.

### La pausa se calcula con el texto, no se fija

Hoy es 1.5 s para todos los pasos. Una frase de doce palabras no se lee en 1.5 s.

```
segundos = max(1.5, palabras × 0.35)
```

0.35 s por palabra son ~170 palabras por minuto, que es lectura silenciosa normal con margen
para la peor resolución de texto del visor. Es una función pura y se prueba sin escena.

### El paso de las intensidades enseña el eje entero antes de pedirlo

Dos añadidos, los dos con piezas que ya existen:

1. **`HitReadout` encendido debajo del rótulo**, solo durante el paso 4. Es lo que convierte
   «suave, medio y fuerte» en algo observable: el usuario ve qué pieza registró y con qué
   potencia, golpe a golpe.
2. **Marcador de los tres niveles**: `suave ✓ · medio ✓ · fuerte —`. `PasoIntensidades` ya tiene
   `SiguienteQueFalta` y `Progreso`; falta exponer el conjunto de logrados para pintarlo.

La demostración sigue insistiendo solo en el nivel que falta, que es lo que ya hace. Eso no
cambia: repetir los logrados alarga el paso sin enseñar nada.

### El radio del pad del menú baja a 0.12 m; el del kit no se toca

Cinco opciones no caben a ±35° sin repetir el problema del kit. Con el pad de menú a 0.12 m:

| | Hoy | Propuesto |
|---|---|---|
| Opciones | 3 | 5 |
| Radio del pad | 0.15 m | **0.12 m** |
| Separación exigida | 0.320 m | 0.260 m |
| Paso angular | 35° | 28° |
| Cuerda entre adyacentes | 0.331 m | **0.266 m** |
| Holgura sobre el mínimo | 1.1 cm | 2.6 cm |
| Arco | ±35° | ±56° |

El radio del pad **del kit** es intocable: `PadVisual` lo sincroniza con `DrumPad.Radius` y
`ArmDistance`, cambiarlo mueve el plano armado y obligaría a remedir la latencia —la medida de
éxito 4, la única ganada con margen— y encoger el blanco contamina la precisión de la medida 9.
Está anotado en `docs/PENDIENTE.md` §3.

El del menú no mide nada: un botón no se cronometra ni se puntúa. Bajarlo cuesta cero y de paso
hace que el menú se distinga del kit de un vistazo, que es lo contrario del defecto que ya
ocurrió una vez —tres piezas del kit con la palabra `SALIR` escrita encima.

El arco crece 21° y el alcance máximo desde el hombro contrario crece unos 3 cm. Es el precio,
y es pequeño porque lo que aleja un pad es el radio, no el ángulo.

**Disposición del menú**, de izquierda a derecha:

| Pad | Acción | Ángulo | Radio | Altura |
|---|---|---|---|---|
| TUTORIAL | `PedirTutorial` | −56° | 0.55 m | 0.95 m |
| INFO | `PedirInfo` | −28° | 0.55 m | 0.95 m |
| TOCAR | `PedirTocar` | 0° | 0.55 m | 0.95 m |
| LIBRE | `PedirLibre` | +28° | 0.55 m | 0.95 m |
| SALIR | `PedirSalir` | +56° | 0.55 m | 0.95 m |

### El pad de salida del modo libre se llama MENÚ, no SALIR

Dos pads con la misma palabra y distinto efecto —uno cierra la aplicación, el otro vuelve al
menú— es el defecto que este proyecto ya pagó: *«le di a salir y me salió el de tocar»*. La
pantalla de resultados ya resolvió esto llamándolo **MENÚ**, y esa palabra se reusa.

### El pad de MENÚ del modo libre cuelga de la raíz del kit

Es la decisión menos obvia del documento y la que más protege.

`KitLayoutTests.NingunParDePadsSeSolapa` agrupa los pads **por `transform.root`** y compara solo
dentro de cada grupo, porque el menú y el kit nunca están encendidos a la vez. El modo libre
rompe esa premisa: es el primer estado donde un `PadDeMenu` **coexiste con el kit**.

Colgándolo de la raíz del kit, la prueba que ya existe lo compara contra las siete piezas sin
tocarla. Colgándolo de la raíz del menú, se quedaría sin comprobar y el solape aparecería en el
visor.

| | Ángulo | Radio | Altura | Distancia al pad más cercano |
|---|---|---|---|---|
| MENÚ (libre) | +105° | 0.60 m | 1.02 m | **0.375 m** a TomBajo, sobre los 0.320 exigidos |

Está pasado el TomBajo, fuera del arco de golpeo: no se puede pulsar por accidente en pleno
redoble, que es lo único que de verdad importa en una salida. La elevación desde los ojos a
1.55 m es −41.4°, la misma que el crash, así que queda dentro del campo de visión al girar.

A +100° la distancia baja a 0.340 m y la holgura a 2 mm sobre el mínimo. A +112° sube a 0.429 m
pero el pad queda más atrás de lo necesario. 105° es el punto donde hay 5.5 cm de holgura y el
pad sigue al alcance de la mano derecha sin girar el torso.

### El kit se deriva de la canción

El beatmap declara sus piezas. El kit activo pasa a ser **las piezas que la canción pide**, con
los demás pads apagados y los que quedan recolocados para usar el arco que se liberó.

Con una sola altura y radio 0.50 m, la cuerda mínima de 0.320 m exige un paso de 37.33°; se usa
38°:

| Piezas | Ángulos | Radio | Altura | Cuerda | Arco | Recorrido vertical |
|---|---|---|---|---|---|---|
| 2 | ±19° | 0.50 m | 0.76 m | 0.326 m | ±19° | **0°** |
| 3 | 0°, ±38° | 0.50 m | 0.76 m | 0.326 m | ±38° | **0°** |
| 4 | ±19°, ±57° | 0.50 m | 0.76 m | 0.326 m | ±57° | **0°** |
| 5 o más | la tabla de siete piezas, con los no usados apagados | | | | ±79° | 18.4° |

Hasta cuatro piezas el kit entero cabe al frente con **cero** recorrido vertical. Según el
propio comentario de `ConstruirKit`, el recorrido vertical era el problema real: «la disposición
anterior abarcaba 43 grados de elevación: con la mirada en la tarola, el crash quedaba 37 grados
por encima y en la práctica no se veía».

**De cinco piezas en adelante se conserva la disposición de siete.** No se finge una mejora que
no existe: con cinco pads en una fila el arco llega a ±76° y vuelve el problema de los extremos
de lado. Y hasta cuatro cubre el 100 % del contenido que hay.

**El orden nunca cambia, solo se comprimen los ángulos.** De izquierda a derecha el kit es
Crash, HiHat, TomAlto, Tarola, Bombo, Platillo, TomBajo, y cualquier subconjunto respeta ese
orden. Si el bombo apareciera a la izquierda en una canción y a la derecha en otra, cada pista
pediría reaprender el kit.

### La tabla de disposiciones se muda al ensamblado de runtime

Hoy `Disposicion` es una tabla `static` dentro de `ConstruirKit`, que es código de Editor: el
runtime no puede leerla. Si la recolocación por canción trae su propia copia, las dos tablas se
desincronizan, y ese es exactamente el defecto que costó cinco semanas de presupuesto
desalineado en el otro repositorio: **la misma cifra escrita en dos sitios.**

La tabla y la función que coloca un pad se mudan a `Assets/Scripts/Drum/DisposicionKit.cs`, C#
plano sin escena, y **`ConstruirKit` la consume**. Los comentarios que explican por qué cada
ángulo es el que es viajan con la tabla: son la mitad de su valor.

### La recolocación ocurre al entrar en `Tocando`, nunca a mitad de canción

`DrumPad` deriva `Center` y `Normal` del transform, y `StickTracker` arma el plano por posición.
Mover un pad mientras hay notas en el aire dejaría notas viajando hacia donde el pad ya no está,
y golpes juzgados contra un plano que se movió entre el gesto y el impacto.

### El selector de canción reusa la fila del menú

`TOCAR` deja de arrancar la pista y lleva a un estado `Seleccion`: un pad por pista con su
título y su BPM, más un pad `MENÚ`. Cuatro pistas y la salida son cinco pads, que es justo la
fila que ya se diseñó arriba.

Más de cinco pistas pediría paginación. No hace falta todavía, y se anota.

### `PadDeMenu` gana un dato

Cuatro pads de selección piden lo mismo —`PedirCancion`— con distinta pista. Hoy un `PadDeMenu`
solo lleva una acción de un enum, así que no hay dónde decir cuál.

```csharp
public sealed class PadDeMenu : MonoBehaviour
{
    public EstadoApp.Evento Accion => accion;
    public int Dato => dato;          // índice de pista; 0 en las opciones que no lo usan
    public string Etiqueta => etiqueta;
}
```

Y el evento de `MenuPads` pasa a `event Action<EstadoApp.Evento, int>`.

No un componente nuevo por tipo de pad: el `DrumHitSink` del menú ya resuelve el antirrebote,
el filtro por mano y la traducción a acción, y duplicarlo para añadir un entero sería dos
caminos que hay que mantener iguales.

`FlujoApp` guarda el índice de la última pista elegida, porque `PedirOtraVez` desde resultados
no lleva dato: repite la que se acaba de tocar. Sin esa memoria, «OTRA VEZ» tocaría siempre la
primera del catálogo, y el síntoma —«le di a otra vez y me puso otra canción»— no se parecería
a la causa.

---

## La máquina de estados

```csharp
public enum Estado { Bienvenida, Tutorial, Menu, Info, Seleccion, Libre,
                     Tocando, Resultados, Saliendo }
```

| Desde | Evento | Hasta |
|---|---|---|
| (arranque) | — | `Bienvenida` |
| `Bienvenida` | `PedirTutorial` | `Tutorial` |
| `Bienvenida` | `PedirMenu` | `Menu` |
| `Tutorial` | `TutorialTerminado` | `Menu` |
| `Menu` | `PedirTutorial` | `Tutorial` |
| `Menu` | `PedirInfo` | `Info` |
| `Menu` | `PedirTocar` | `Seleccion` |
| `Menu` | `PedirLibre` | `Libre` |
| `Menu` | `PedirSalir` | `Saliendo` |
| `Info` | `PedirMenu` | `Menu` |
| `Seleccion` | `PedirCancion` | `Tocando` |
| `Seleccion` | `PedirMenu` | `Menu` |
| `Libre` | `PedirMenu` | `Menu` |
| `Tocando` | `CancionTerminada` | `Resultados` |
| `Resultados` | `PedirOtraVez` | `Tocando` |
| `Resultados` | `PedirMenu` | `Menu` |
| `Saliendo` | — | terminal |

**`Bienvenida` sale por dos eventos distintos y no por uno solo.** La regla que decide —si el
tutorial ya se vio— es la única del sistema que depende de algo externo a la tabla, y hoy vive
aislada en `EstadoApp.Arranque(bool)`. `FlujoApp` sigue llamando a esa función cuando la
cortinilla se abre, y dispara `PedirTutorial` o `PedirMenu` según lo que devuelva. Un evento
`Listo` único obligaría a meter el `bool` dentro de `Siguiente`, y la tabla dejaría de ser datos.

**Sigue sin haber salida de `Tocando` al menú.** Una sesión incompleta ensuciaría los datos de
`QT.8`, donde lo que se compara entre participantes es la misma pista tocada entera. El modo
libre es ahora la vía legítima para tocar sin ser medido, que es lo que esa prohibición dejaba
sin cubrir.

## Qué se enciende en cada estado

| Estado | Kit | Pads de menú | MENÚ libre | Notas | Rótulo | Resultados | Panel INFO | Cortinilla | `HitReadout` |
|---|---|---|---|---|---|---|---|---|---|
| `Bienvenida` | no | no | no | no | sí, el nombre | no | no | se abre | no |
| `Tutorial` | sí, las 7 | no | no | no | sí | no | no | no | solo en el paso 4 |
| `Menu` | no | sí, 5 | no | no | no | no | no | no | no |
| `Info` | no | sí, 1: MENÚ | no | no | no | no | sí | no | no |
| `Seleccion` | no | sí, 4 + MENÚ | no | no | no | no | no | no | no |
| `Libre` | sí, las 7 | no | sí | no | no | no | no | no | sí |
| `Tocando` | solo las de la canción | no | no | sí | no | no | no | no | no |
| `Resultados` | no | sí, 2 | no | no | no | sí | no | no | no |
| `Saliendo` | no | no | no | no | sí, la despedida | no | no | se cierra | no |

`Info`, `Seleccion` y `Resultados` reasignan los pads de la fila con `PadDeMenu.Reasignar`, que
ya existe y ya cambia el rótulo además de la acción —el defecto de no cambiarlo también está
corregido y comentado.

---

## Arquitectura

| Archivo | Responsabilidad |
|---|---|
| `Assets/Scripts/Flujo/EstadoApp.cs` | **Modificar:** cuatro estados y tres eventos nuevos |
| `Assets/Scripts/Flujo/FlujoApp.cs` | **Modificar:** los estados nuevos y la recolocación al entrar en `Tocando` |
| `Assets/Scripts/Flujo/PadDeMenu.cs` | **Modificar:** el campo `dato` |
| `Assets/Scripts/Flujo/MenuPads.cs` | **Modificar:** el evento lleva el dato |
| `Assets/Scripts/Flujo/Cortinilla.cs` | **Nuevo:** la esfera negra y su calendario |
| `Assets/Scripts/Flujo/Fundido.cs` | **Nuevo:** C# plano. `Alfa(t)` y en qué instante entra el texto |
| `Assets/Scripts/Flujo/PanelInfo.cs` | **Nuevo:** compone el texto de la pantalla de información |
| `Assets/Scripts/Flujo/Catalogo.cs` | **Nuevo:** `ScriptableObject` con las pistas disponibles, en orden |
| `Assets/Scripts/Drum/DisposicionKit.cs` | **Nuevo:** la tabla de ángulos por número de piezas. C# plano |
| `Assets/Scripts/Drum/Beatmap.cs` | **Modificar:** `PiezasUsadas()`, en orden del kit |
| `Assets/Scripts/Drum/NoteSpawner.cs` | **Modificar:** aceptar el beatmap desde fuera, en vez de uno fijo en el inspector |
| `Assets/Scripts/Tutorial/TutorialRunner.cs` | **Modificar:** `PresentacionDe`, la pausa calculada, el lector en el paso 4 |
| `Assets/Scripts/Tutorial/Lectura.cs` | **Nuevo:** C# plano. Segundos de lectura de una frase |
| `Assets/Scripts/Tutorial/PasoIntensidades.cs` | **Modificar:** exponer los niveles logrados |
| `Assets/Scripts/Tutorial/RegistroTutorial.cs` | **Modificar:** marcar la versión de la copia en el volcado |
| `Assets/Editor/ConstruirMenu.cs` | **Modificar:** cinco opciones, radio 0.12, y el pad MENÚ del modo libre bajo la raíz del kit |
| `Assets/Editor/ConstruirKit.cs` | **Modificar:** consume `DisposicionKit` en vez de su tabla propia |
| `Assets/Editor/ImportarPractica.cs` | **Modificar:** además de crear los `Beatmap`, rellena el catálogo |

La lógica que se puede probar sin visor va en clases de C# plano, igual que `HitJudge`,
`SessionStats`, `TextoResultados` y `GuionTutorial`. En este diseño eso es `Fundido`, `Lectura`,
`DisposicionKit` y la tabla de `EstadoApp`: las cuatro decisiones que de otro modo solo se
podrían comprobar poniéndose el visor.

## El `Beatmap` deja de estar clavado en el inspector

`NoteSpawner` tiene hoy `[SerializeField] Beatmap beatmap`. Con selector hay que poder decirle
cuál antes de `Comenzar()`.

**La derivación del kit elimina un defecto por construcción:** hoy una nota cuya pieza no tiene
pad no tiene destino. Si los pads activos son exactamente las piezas que la canción pide, ese
caso no puede existir.

### El catálogo es un asset, no un barrido

`Catalogo` es un `ScriptableObject` con un array de `Beatmap` en orden. **No puede escanear el
proyecto en runtime**: `AssetDatabase` solo existe en el Editor, y `Resources` mete las cuatro
pistas —más de 28 MB de WAV— en la carga inicial de la aplicación.

Lo rellena `Batería/Importar pistas de práctica`, que ya crea los assets de `Beatmap` desde los
JSON de `gen_practica.py`. Añadir la pista al catálogo en el mismo paso es lo que impide que una
pista exista en disco y no aparezca en el menú, que es el fallo silencioso de tener dos listas.

Es también la misma regla de toda la escena: **se cablea por menú, no a mano.**

Que cada beatmap nombre piezas que el kit conoce lo comprueba una prueba de EditMode, que sí
puede recorrer el proyecto entero. Una pista con una pieza desconocida rompe la compilación de
las pruebas antes de llegar al visor, en vez de desaparecer del selector en silencio.

## La pantalla de información

Es la obligación de la licencia, no un adorno. Contenido, en este orden:

1. Qué es: simulación de batería en realidad virtual con enfoque terapéutico.
2. Quién: equipo, materia, UANL FIME.
3. Para qué sirve: coordinación óculo-manual y rango de alcance, con el kit graduable.
4. **Atribuciones:** AVL Drumkits Red Zeppelin (CC BY-SA 3.0), Dustyroom (CC BY 4.0), la música
   y los paquetes de entorno con su licencia.

**Hay dos archivos de atribución, no uno:** `Assets/Entorno/ATRIBUCION.txt` y
`Assets/Audio/Musica/ATRIBUCION.txt`. El panel toma un **array** de `TextAsset` y los concatena,
y una prueba de EditMode recorre el proyecto buscando `ATRIBUCION.txt` y exige que todos estén
referenciados. Así, el día que entre un paquete nuevo con su atribución, la prueba lo pide en vez
de que la pantalla quede incompleta sin que nadie lo note.

Texto en TMP en espacio de mundo, a ~1.2 m, con un ancho que no pase de unos 60 caracteres por
línea. Si no cabe, se parte en dos páginas antes que encogerse: texto pequeño en un visor no se
lee, se adivina.

**El texto de la atribución se lee del archivo, no se copia al panel.** Copiado serían dos
listas de licencias que alguien tendría que recordar mantener iguales, y la que está mal es
justo la que incumple.

Se lee como **`TextAsset` referenciado en el inspector**, no abriendo una ruta. Un `.txt` suelto
en `Assets/` no existe en el visor: la compilación solo incluye lo que algo referencia, así que
`File.ReadAllText` encontraría el archivo en la Mac y nada en el Quest —y el panel saldría vacío
precisamente en el único sitio donde la atribución tiene que verse. Referenciado, Unity lo mete
en la build: un `.txt` dentro de `Assets/` ya se importa como `TextAsset`, así que no hay que
convertir nada. Una prueba comprueba que la referencia no está vacía.

---

## La tensión con la medida de éxito 6, y cómo se resuelve con datos

La medida 6 de la carta sponsor dice: «un usuario sin experiencia comprende el uso **sin
instrucción escrita**». Este diseño añade instrucción escrita.

Hay dos lecturas defendibles —que la medida habla de un manual externo o de alguien explicando
al lado, o que la demostración sigue siendo la maestra y el texto solo la enmarca— y discutirlas
en el informe sin evidencia es perder la discusión.

No hace falta discutirlo. `RegistroTutorial` ya mide **segundos por paso** y **tiempo hasta el
primer golpe desde que acaba la demostración**, que es exactamente el número que empeora si el
texto estorba en vez de ayudar. El criterio queda escrito de antemano:

> Si el tiempo hasta el primer golpe sube en algún paso respecto de las corridas del 18 al 20 de
> octubre, la copia larga de ese paso se revierte.

**Para que esa comparación sea posible, el volcado tiene que decir qué copia se jugó.** Un campo
`copia` en el JSON. Sin él, las corridas nuevas y viejas se mezclan en la misma carpeta y la
comparación no se puede hacer después.

---

## Pruebas

En EditMode, sin visor:

| Prueba | Qué protege |
|---|---|
| Cada transición nueva de la tabla lleva al estado esperado | Un flujo roto deja al jugador encerrado en una pantalla |
| `Info`, `Libre` y `Seleccion` tienen salida al menú | Es la forma del encierro que de verdad ocurre |
| Un evento que no aplica no mueve el estado | Golpear `LIBRE` durante una canción no la abandona |
| Sigue sin haber transición de `Tocando` a `Menu` | Una sesión incompleta ensucia `QT.8` |
| `Bienvenida` sale al tutorial si no se ha visto, y al menú si sí | Es la única regla que depende de algo externo |
| `Fundido.Alfa` vale 0 al empezar, 1 al acabar el fundido, y no se pasa | Un fundido que no cierra deja la aplicación en gris |
| El texto de despedida entra con la pantalla ya negra | Leer un texto sobre la escena a medio apagar es peor que no ponerlo |
| `Lectura.Segundos` nunca baja de 1.5 s y crece con las palabras | Una frase larga con pausa corta no se alcanza a leer |
| `DisposicionKit`: para cada *n*, la cuerda entre adyacentes ≥ 0.320 m | Es el defecto que `KitLayoutTests` existe para atrapar, pero en disposiciones que solo existen en runtime |
| `DisposicionKit`: el orden izquierda-derecha es el mismo en todas las *n* | Si el bombo cambia de lado entre pistas, cada pista pide reaprender el kit |
| `ConstruirKit` y `DisposicionKit` dan la misma disposición de 7 | Impide que las dos tablas se separen |
| `Beatmap.PiezasUsadas` devuelve las piezas sin repetir y en orden del kit | De ahí sale qué pads se encienden |
| Cada `Beatmap` del proyecto nombra piezas que el kit conoce | Una nota sin pad no tiene destino |
| El catálogo no está vacío y cada pista tiene pista de audio y notas | Un pad de selección que no lleva a ninguna parte |
| Todo `ATRIBUCION.txt` del proyecto está referenciado por `PanelInfo` | Es el único requisito de este diseño que es legal y no de producto |
| `PedirOtraVez` repite la pista elegida, no la primera del catálogo | «Le di a otra vez y me puso otra canción» |
| El menú principal tiene exactamente cinco opciones, y ningún par pide lo mismo | Sustituye a `ElMenuTieneTresOpcionesDistintas` |
| Las opciones se distinguen por acción **y dato** | Cuatro pads de selección comparten acción a propósito |
| El pad `MENÚ` del modo libre cuelga de la raíz del kit | Es lo que hace que `KitLayoutTests` lo compare contra las siete piezas |
| Ningún par de pads se solapa dentro de su grupo | La prueba que ya existe, ahora con un `PadDeMenu` dentro del grupo del kit |
| Los pads del kit no llevan `PadDeMenu` | La que ya existe; el pad del modo libre queda fuera por el filtro, y es correcto |
| El volcado del tutorial lleva la marca de la copia | Sin ella, la comparación de la medida 6 es imposible después |

### Pruebas que hay que cambiar, no añadir

- **`EscenaCompletaTests.ElMenuTieneTresOpcionesDistintas`** afirma `AreEqual(3, opciones.Length)`
  y busca todos los `PadDeMenu` de la escena. Con cinco en el menú, cuatro de selección y uno en
  el modo libre, cuenta diez. Pasa a comprobar la **fila del menú principal**, por raíz, y la
  distinción por `(accion, dato)`.
- **`KitLayoutTests.NingunParDePadsSeSolapa`** no cambia, y es a propósito: lo que la mantiene
  correcta es dónde se cuelga el pad nuevo. Queda escrito aquí porque es una decisión de
  jerarquía que ningún compilador defiende.

---

## Lo que esto le cuesta al calendario

La red vigente tras el recorte del 18 de octubre: **25 actividades pendientes, 14 días hábiles,
fin el 11 de noviembre contra el 13 comprometido, 2 días de margen**, y 23 de las 25 son
aseguramiento de calidad y documentación.

Ninguno de estos bloques está en esa red. Se anota el orden y lo que cada uno compra, para que
el recorte, si hace falta, se haga por abajo y no a mitad de un bloque:

| # | Bloque | Qué compra | Riesgo si se queda fuera |
|---|---|---|---|
| 0 | `EstadoApp` y sus pruebas | Los otros cinco bloques lo tocan | Hacerlo cinco veces |
| 1 | Cortinilla: bienvenida y despedida | La aplicación tiene principio y final en `QT.8` | Bajo. Es lo más barato y lo más visible |
| 2 | Copia del tutorial y lector en el paso 4 | Empuja la medida 6, que es la que `QT.8` mide | Bajo, y reversible con el dato del registro |
| 3 | Menú de cinco, INFO y modo libre | Cumple la atribución de las licencias | **La atribución es obligación legal, no mejora** |
| 4 | Selector de canción | Cuatro pistas en vez de una, sin contenido nuevo | Medio |
| 5 | Disposición por canción | El kit cabe al frente, sin recorrido vertical | Medio |
| 6 | Ejercicios nuevos en `gen_practica.py` | Contenido. Vive en el otro repositorio | Alto: es el único bloque con trabajo fuera de este proyecto |

Los bloques 1, 2 y 3 son los que tienen una razón que no es «queda mejor». Del 4 al 6 son
funciones, y salen del margen de dos días o mueven el informe. **Esa decisión no la toma este
documento.**

---

## Lo que este diseño no incluye

- **Articulaciones con el mando.** `docs/PENDIENTE.md` §4, después de `QT.8`.
- **Platillos como discos finos.** `PENDIENTE.md` §3. Cambia `PadVisual` y roza el radio del
  pad, que es lo que no se toca.
- **Regenerar las pistas con el kit de siete piezas.** `PENDIENTE.md` §1. Es trabajo debido y es
  independiente: la derivación del kit funciona con las pistas actuales.
- **Paginación del selector.** Con cuatro pistas y cinco pads no hace falta.
- **Niveles de dificultad.** Un beatmap por pista.
- **Ajustes.** Nada que ajustar que no se haya medido.
- **Cambiar el radio del pad del kit.** Obligaría a remedir la latencia.
- **Guardar progreso entre sesiones.** Lo único que persiste sigue siendo la marca de tutorial
  visto, que es un archivo a propósito para poder borrarla con `adb` desde fuera del visor.

### Deuda que este trabajo no paga

`ArranqueDePrueba` sigue en la escena. El diseño del 19 de octubre dijo que desaparecía cuando
hubiera flujo, y hay flujo: `FlujoApp` arranca el spawner en `Tocando` y `TutorialRunner` ya no
necesitaría soltarle el turno. Se queda porque quitarlo toca el cableado del tutorial y el del
juego de ritmo a la vez, y este documento ya toca los dos por otras razones. Queda anotado para
que no dependa de que alguien se acuerde.
