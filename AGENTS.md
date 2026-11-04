# Instrucciones para agentes

Prototipo de batería en realidad virtual. Unity **6000.5.10f1**, URP, OpenXR 1.18, XRI 3.6.0,
Quest 3/3S standalone. La documentación de gestión vive en otro repositorio
(`vr-bateria-terapeutica`); aquí está solo el prototipo.

Lee también `README.md` y `docs/PENDIENTE.md`. Lo que sigue es lo que cuesta caro aprender
rompiéndolo.

---

## Lo que no se negocia

**1. `AudioSettings.dspTime` es el reloj.** Nunca `Time.time` ni `Time.deltaTime` para nada
musical: el tiempo de fotograma acumula deriva. Se lee **una vez por frame**.

**2. La canción se agenda, no se reproduce.** `PlayScheduled(dspTime + margen)`, y el reloj
musical arranca en ese mismo instante. `Play()` y anotar `dspTime` después deja un desfase
constante que no se nota al principio y es evidente al minuto dos.

**3. Cero asignaciones en el camino del golpe.** Todo lo que reserve memoria va en `Awake`.
`AddComponent`, `new`, interpolación de cadenas y LINQ están prohibidos desde que llega un
`DrumHit` hasta que suena. Un tirón del recolector cuesta fotogramas, y un fotograma es
latencia: la latencia es el riesgo dominante del proyecto.

**4. El rearme del pad es por posición, no por tiempo.** Semicorcheas a 160 BPM son 94 ms.

**5. Las ventanas de juicio van en milisegundos, nunca en beats.** `Perfect ±25 ms`,
`Good ±60 ms`. Una ventana en fracciones de pulso se encoge al subir el tempo, y la precisión
humana no escala con el BPM. El ±25 es el criterio Go/No-Go del acta: no se toca.

**6. `deviceVelocity` viene en espacio del `XR Origin`; `pad.Normal` está en mundo.** Convertir
con `xrOrigin.TransformVector()`. Mezclarlos solo falla cuando el jugador gira, que es cuando
nadie está mirando el log.

**7. El radio del pad del kit no se cambia.** `PadVisual` lo sincroniza con `DrumPad.Radius` y
`ArmDistance`: moverlo mueve el plano armado y obliga a remedir la latencia —la medida de éxito
4, la única ganada con margen— y encoger el blanco contamina la precisión de la medida 9. El
radio del pad **del menú** sí se puede cambiar: un botón no se cronometra ni se puntúa.

**8. `Debug.Log` no llega a logcat en el Quest**, ni en una build de diagnóstico. Está verificado
contra 293 líneas de log sin una sola entrada de Unity, y las excepciones comparten ese canal.
Para que algo se pueda leer desde el visor hay que usar `Traza.Anota(...)`, que escribe a archivo
y se recoge con `scripts/quest.sh pull`.

Corolario: **una excepción en una corutina del tutorial o del flujo es invisible.** Por eso los
cuerpos que pueden lanzar van envueltos en `try` con el error escrito a `Traza`, no a
`Debug.LogException`.

**9. Las referencias se validan en `Awake` con `LogError`.** Tres de los defectos más caros del
proyecto fueron campos vacíos que no se quejaron: el `Targets` del `DrumHitFanout`, el array de
pads con huecos, el beatmap sin cablear. Un componente nuevo con un `[SerializeField]`
obligatorio lo comprueba y dice **qué se rompería** si falta, no solo que falta.

**10. La lógica que se puede probar sin visor va en C# plano, fuera de `MonoBehaviour`.**
`HitJudge`, `SessionStats`, `TextoResultados`, `GuionTutorial`, `TempoMap`, `EstadoApp` y
`PlazoDeIntento` son todas clases sin escena, y por eso están probadas de verdad. Si una decisión
nueva se puede escribir como función, va en una clase así.

**11. Las transiciones de estado son datos, no `if` repartidos.** La tabla de `EstadoApp` se
prueba entera sin escena, se lee de un vistazo, y un estado olvidado se ve como un hueco.
Repartida en condicionales por varios componentes, el mismo olvido solo aparece cuando alguien
se queda encerrado en una pantalla durante una prueba con usuarios.

---

## Lo que un agente NO hace en este repositorio

**No edita escenas, prefabs ni assets.** Nada de `.unity`, `.prefab`, `.asset`, `.meta`. La
escena **se cablea por menú** (`Assets/Editor/Construir*.cs`, `Cablear*.cs`): cablear veinte
campos en el inspector es justo donde se cuelan los errores, y ya costó cinco sesiones de visor.
Un agente puede modificar el **código** de un cableador; pasarlo es trabajo humano dentro del
editor, en el orden que dice el README.

**No cambia `ProjectSettings/`.** Si una corrida de pruebas lo deja modificado, se restaura:
`scripts/pruebas.sh` ya lo hace.

**No importa paquetes del Asset Store.** Dos no están en el repositorio por licencia; el README
explica cómo reponerlos y es trabajo humano.

**No regenera las muestras ni las pistas.** `gen_practica.py` vive en el otro repositorio. Si una
pista se recorta o se normaliza, los WAV derivados quedan bajo CC BY-SA y hay que declararlo.

**No borra ni reescribe comentarios que explican un *por qué*.** En este proyecto los comentarios
largos son el registro de defectos que costaron sesiones de visor; son la mitad del valor del
archivo. Si el código que explican se mueve, el comentario se mueve con él.

**No toca la atribución de licencias** más que para añadir. `Assets/Entorno/ATRIBUCION.txt` y
`Assets/Audio/Musica/ATRIBUCION.txt` son obligación legal, no documentación.

---

## Las pruebas son la compuerta

210 pruebas EditMode. Son la red que evita gastar sesiones de visor en defectos de cableado.

```sh
scripts/pruebas.sh                 # todas
scripts/pruebas.sh EstadoAppTests  # una clase
```

**Unity no puede estar abierto**: dos procesos sobre la misma `Library` se pisan y el síntoma es
una corrida colgada o errores de compilación inventados. El script se niega si lo detecta.

Una tarea se considera terminada cuando `scripts/pruebas.sh` dice **Verde**, no cuando el código
parece correcto.

### Las pruebas primero, pero los tipos antes

En Unity, una prueba que menciona un tipo que no existe **no falla: impide compilar el ensamblado
de pruebas**, y entonces fallan las 210 a la vez y el fallo deja de señalar nada.

Así que el orden es: primero las **firmas** del tipo nuevo (con `NotImplementedException`),
después las pruebas, después los cuerpos. Quien encarga la tarea entrega las firmas y las
pruebas ya escritas; el agente rellena los cuerpos hasta que la corrida esté verde.

**No se modifican las pruebas para que pasen.** Si una prueba parece equivocada, se dice por qué
y se para; no se relaja la aserción. Las pruebas de este repositorio existen porque el defecto
que cada una describe ya ocurrió.

---

## Convenciones

**Idioma.** Nombres de tipos, métodos, campos y archivos en **español**: `DrumPad` y `HitJudge`
son del dominio en inglés y se quedan, pero lo nuevo sigue a `FlujoApp`, `PadDeMenu`,
`PlazoDeIntento`, `RotuloTutorial`. Los comentarios, en español.

**Acentos.** Los comentarios del código **llevan acentos**, como el código que ya está: 587
líneas de comentario en `Assets/Scripts` los usan contra 470 que no. Lo que va **sin acentos** son
los **mensajes de commit**. Y **todo texto que lea un usuario lleva acentos**: rótulos, etiquetas
de pads, pantallas. Un rótulo que dice «movil» o «arbol» se ve en el visor.

En caso de duda, manda el estilo del archivo que se está editando, no esta tabla.

**Mensajes de commit.** Tipo en minúscula (`feat`, `fix`, `docs`, `chore`), ámbito entre
paréntesis cuando ayuda, asunto en español sin acentos. El cuerpo explica **por qué**, y cuando
corrige un defecto dice en qué se parecía el síntoma y en qué no se parecía a la causa. Ejemplos
en `git log`.

**Un archivo, una responsabilidad.** Si un archivo crece hasta no caber en la cabeza, es señal de
que hace dos cosas.

---

## Mapa rápido

| Carpeta | Qué hay |
|---|---|
| `Assets/Scripts/Drum/` | Golpe, audio, reloj musical, juego de ritmo, sondas de medición |
| `Assets/Scripts/Tutorial/` | Los cuatro pasos, el conductor y el registro |
| `Assets/Scripts/Flujo/` | Estados de la aplicación, menú, resultados |
| `Assets/Editor/` | Constructores y cableadores de escena. **Código sí, ejecución no** |
| `Assets/Tests/EditMode/` | Las 210 pruebas |
| `docs/superpowers/specs/` | Diseños aprobados. Se leen antes de implementar |
| `docs/superpowers/plans/` | Planes tarea por tarea |
| `docs/PENDIENTE.md` | Decidido y no construido |
| `scripts/` | `pruebas.sh`, `quest.sh` (visor), `escena.py` |

## Dónde está la verdad de cada cosa

Una cifra escrita en dos sitios se desincroniza, y en este proyecto ya pasó: el presupuesto del
acta decía una cosa y el costeo otra durante cinco semanas. Antes de escribir un número, se
busca de dónde sale:

| Dato | Única fuente |
|---|---|
| Disposición del kit, ángulos y radios | `ConstruirKit` hoy; `DisposicionKit` cuando se mude |
| Ventanas de juicio | `HitJudge` |
| Umbrales de intensidad | `HitIntensity` |
| Qué pistas existen | los `Beatmap` de `Assets/Audio/Practica/`, generados desde JSON |
| Identificador de la aplicación | `ProjectSettings.asset`, que `quest.sh` lee en vez de repetir |
| Atribuciones | los `ATRIBUCION.txt` |
