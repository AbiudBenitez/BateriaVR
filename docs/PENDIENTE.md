# Trabajo pendiente

Lo que está decidido pero no construido. Se anota aquí para que no dependa de que alguien se
acuerde.

**Actualizado el 10-nov-2026.** Lo que estaba en los puntos 1 y 2 de la versión anterior ya se
cerró; está resumido al final para que no se vuelva a investigar.

---

## 1. Probar en el visor el lote que no se ha probado

**Por qué va primero.** Hay arreglos escritos y verdes en pruebas que NADIE ha visto con el visor
puesto, y cada uno se arregló por lo que se vio en el visor la vez anterior. Mientras no se
prueben, no están hechos: están escritos.

De la ronda del 10 de noviembre solo se probó `INFO`, y ahí está el ejemplo: se leía bien y el
único defecto que quedaba —la fila de pads tapando el pie del texto— no lo habría encontrado
ninguna prueba, porque depende de la postura del jugador. Los otros cuatro puntos siguen sin
mirar.

**Hace falta un APK nuevo** — `Batería → Compilar APK de diagnóstico`, y después
`./scripts/quest.sh install`. El de disco es anterior a todo esto.

Qué mirar, en orden de probabilidad de que siga mal:

1. `TOCAR → ROCK → LENTO` y `RÁPIDO`: tienen que sonar a tempos distintos y las notas caer con
   el audio. Antes sonaba siempre la misma pista: nadie asignaba el clip del `AudioSource`.
2. El marcador al acabar una canción. Tenía el mismo defecto de sitio que INFO y nadie lo había
   reportado nunca, que es lo que lo hace peor: es donde se ve cuántas se acertaron.
3. `CONTRA` a cualquier velocidad: el clic cae ENTRE los golpes. Es el ejercicio nuevo y el que
   más duda hay de si se entiende sin explicación.
4. El tutorial con cuatro piezas, el rótulo en tres renglones, el aviso del pad MENÚ al entrar
   en modo libre, y la cortinilla tapando los dos ojos.
5. `INFO` otra vez, pero solo por el estorbo: **el texto ya se lee** —2.6 cm de letra, centrado
   delante de la mirada— y lo único que se reportó es que la fila de pads tapaba el pie del
   bloque. Ahora el panel se abre a la distancia que haga falta para despejarla (1.56 m con la
   atribución de hoy) en vez de a 1.2 m escritos a mano. Ver el punto 3.

**Si el build se niega diciendo que falta XR**, eso es la red nueva, no un fallo:
`git checkout -- ProjectSettings/ProjectSettings.asset` y otra vez. Las referencias de OpenXR se
han perdido **cuatro veces** —dos por el batchmode y dos al cerrar el editor interactivo— y un
APK sin ellas sale negro. Conviene mirar `git status` antes de compilar: el diff son exactamente
dos líneas borradas bajo `preloadedAssets`.

---

## 2. La medida 6 y el primer paso del tutorial

**Qué hay que decidir.** `segundosHastaPrimerGolpe` en IT.1a subió a 3.32 s cuando el máximo de
octubre era 2.72. La medida 6 pide comprender el uso «sin instrucción escrita», y el paso 1 ahora
presenta antes de pedir.

**Las dos opciones honestas:** revertir la presentación del paso 1 —la regla como está escrita—, o
tomar dos o tres corridas más antes de decidir, porque 3.32 es n=1 contra n=5. Lo que no vale es
dejarlo así sin decir nada: es la única medida de éxito con un dato que empeoró.

Y hay una comparación que ya es imposible para siempre: IT.2 no tiene dato de octubre.

---

## 3. Paginar INFO: cuándo deja de haber alternativa

**Ya no es una impresión, es un umbral.** La pantalla se lee —se probó— y el bloque cabe por
encima de los pads. Lo que hay que saber es cuándo deja de caber, porque la atribución **crece
cada vez que entra un paquete nuevo** y es obligación legal: no se puede recortar.

Dos límites tiran en sentidos opuestos, y los dos están en pruebas:

- **Por abajo**, el bloque no puede llegar a donde está la fila de pads del menú. Con 36 renglones
  mide 1.15 m de alto, y a 1.2 m del jugador su pie caía 31° bajo la mirada, justo donde la fila
  sube cuando el jugador baja la cabeza o da un paso atrás. Por eso ahora la distancia **se
  calcula** (`Mirador.DistanciaQueDespeja`): hoy sale 1.56 m.
- **Por arriba**, alejarlo encoge la letra. El techo es el ángulo del `Indicador` de pad golpeado,
  que es lo único validado con el visor puesto: con cuerpo 0.26 son **2.13 m**
  (`MedidaDeTexto.DistanciaMaximaLegible`).

Entre esos dos límites caben hasta **53 renglones**. Hoy van 36, o sea 17 de margen. Pasado eso ya
no hay número que valga y toca partir la pantalla en páginas y pasarlas con un pad: subir el
cuerpo la hace más legible y más alta a la vez, y alejarla más la encoge por debajo de lo
validado.

**La prueba que avisa** es `LaPantallaREALSeAbreLejosDeLosPadsYSinEncogerLaLetra`, en
`TextoInfoTests`: corre contra los `ATRIBUCION.txt` de verdad y cae con los números cuando se pase
el umbral. Paginar toca el flujo (`EstadoApp`), así que es trabajo de verdad y no un número en el
inspector.

---

## 4. Forma de los pads

**Qué.** Los platillos —HiHat, Platillo, Crash— como discos finos y anchos, distintos de los
parches. Como en una batería electrónica, donde se distinguen de un vistazo.

**Por qué importa más de lo que parece.** Ahora los siete pads son iguales salvo por el tamaño, y
el jugador tiene que recordar cuál es cuál. Una forma distinta se reconoce sin pensar, y eso es
exactamente lo que la medida de éxito 6 pide: comprender sin instrucción.

**Cuidado.** `PadVisual` sincroniza la geometría con `DrumPad.Radius` y `ArmDistance`. Cambiar la
forma NO puede cambiar el plano armado ni el radio útil, o habría que remedir la latencia, que es
la medida 4 y la única ganada con margen.

**Decisión tomada:** va después del flujo. Es mejora visual, y lo que bloquea el cierre del
proyecto son las pruebas con usuarios y el informe.

---

## 5. Articulaciones con el mando

Cambiar de articulación con un botón: la tarola suena a rim click, el charles se abre.

**Las 55 muestras ya están importadas** en `Assets/Audio/Articulaciones/`: SideStick, SnareEdge,
HatSemi, HatSwish, HatPedal, RideBell, RideShank, TomEdge, FloorTomEdge, Splash y ChinaCrash.

**Lo que falta pensar.**

- Qué botón. El gatillo ya lo usa el gesto del tutorial.
- Cómo se ve en qué modo estás. `DestelloPad` ya distingue por color según el origen del golpe.
- **Lo que de verdad decide:** el beatmap tiene que poder PEDIR una articulación y `HitJudge`
  evaluar si se usó la correcta. Sin eso es un adorno que no se puede puntuar ni enseñar.

**Decisión tomada:** se construye si sobra tiempo después de `QT.8`. Si no sobra, queda como
trabajo futuro documentado, que en un informe final vale más que una funcionalidad a medias.

---

## 6. Deuda que no es de código

- **El enfoque del proyecto.** El equipo retiró el marco de rehabilitación motriz y se quedó con
  el emocional, antes del corte de medio curso. Ocho documentos del repositorio de gestión siguen
  afirmando lo contrario —la carta sponsor con 41 menciones, el acta con 48— y su propio
  `CLAUDE.md` se contradice: lo anota como deuda en una sección y lo afirma en otra. En el
  prototipo ya está aplicado: la pantalla de INFO, el `README` y la cabecera de `DisposicionKit`.
  Queda la redacción de los ocho, que se hace en el otro repositorio.
- **Código muerto.** `ConstruirKit.cs`, alrededor de la línea 70: una comprobación de nulo
  duplicada que no se puede alcanzar.

---

## Cerrado, para que no se vuelva a investigar

**La desincronización entre la música y las notas.** Era la causa número 2 de las tres que estaban
anotadas: el reloj y el beatmap declaraban el tempo cada uno por su lado. Resultó peor de lo
previsto —**nadie asignaba nunca el clip del `AudioSource`**—, así que el selector cambiaba el
patrón de notas mientras seguía sonando la pista de la escena a su tempo. De ahí salió también
«todas las pistas suenan igual»: sonaba literalmente la misma. Ahora el beatmap es la única fuente
de pista, tempo y compás (`MusicalClock.Usar`), y a `ClockProbe` no hubo que volver.

**Las pistas de práctica con el kit nuevo.** Regeneradas: doce pistas, cuatro ritmos por tres
tempos, importadas con su catálogo. El crash y el ride **no entran** en los patrones: ninguna pista
los usa, y el acompañamiento es charles mientras el jugador toca bombo y tarola.
