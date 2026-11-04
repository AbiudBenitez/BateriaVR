Tarea acotada. Lee AGENTS.md antes de empezar.

QUE HAY QUE HACER
Completar la tabla de transiciones de Assets/Scripts/Flujo/EstadoApp.cs. Los
estados y eventos nuevos ya estan en los dos enums; lo que falta son las ramas
del switch de Siguiente(). Las pruebas que las piden ya estan escritas en
Assets/Tests/EditMode/EstadoAppTests.cs y hoy fallan seis.

La tabla completa, que es la verdad de esta tarea:

  Bienvenida  + PedirTutorial     -> Tutorial
  Bienvenida  + PedirMenu         -> Menu
  Tutorial    + TutorialTerminado -> Menu          (ya esta)
  Menu        + PedirTutorial     -> Tutorial      (ya esta)
  Menu        + PedirInfo         -> Info
  Menu        + PedirTocar        -> Seleccion     (hoy va a Tocando: cambia)
  Menu        + PedirLibre        -> Libre
  Menu        + PedirSalir        -> Saliendo      (ya esta)
  Info        + PedirMenu         -> Menu
  Seleccion   + PedirCancion      -> Tocando
  Seleccion   + PedirMenu         -> Menu
  Libre       + PedirMenu         -> Menu
  Tocando     + CancionTerminada  -> Resultados    (ya esta)
  Resultados  + PedirOtraVez      -> Tocando       (ya esta)
  Resultados  + PedirMenu         -> Menu          (ya esta)
  Saliendo                        -> terminal

Cualquier otra combinacion devuelve el estado actual sin cambiarlo: un evento
fuera de lugar no puede mover el flujo.

COMENTARIOS QUE HAY QUE ESCRIBIR
Este repositorio documenta el POR QUE, no el QUE. Tres razones que tienen que
quedar escritas junto a la rama que las aplica, porque sin ellas alguien las
deshace:

  - Bienvenida sale por DOS eventos y no por uno. La regla que decide -si el
    tutorial ya se vio- es la unica del sistema que depende de algo externo a
    la tabla y vive aislada en Arranque(bool). Un evento "Listo" unico
    obligaria a meter ese bool dentro de Siguiente, y la tabla dejaria de ser
    datos.
  - Tocando no tiene salida al menu NI a modo libre. Una sesion incompleta
    ensuciaria los datos de QT.8, donde lo que se compara entre participantes
    es la misma pista tocada entera. Modo libre es la via legitima para tocar
    sin ser medido, pero se elige antes, no a mitad.
  - Menu + PedirTocar ya no arranca la pista: lleva al selector. Antes habia
    una sola pista importada y ahora hay cuatro.

LIMITES
- Edita SOLO Assets/Scripts/Flujo/EstadoApp.cs.
- NO modifiques ninguna prueba. Si una prueba te parece equivocada, para y
  explica por que; no relajes la asercion.
- NO toques escenas, prefabs, .meta, ProjectSettings ni ningun otro archivo.
- NO anadas estados ni eventos nuevos a los enums.
- Codigo y comentarios en espanol SIN acentos, que es la convencion del repo.

COMPUERTA
Terminas cuando esto dice "Verde":

    scripts/pruebas.sh EstadoAppTests

Unity no puede estar abierto; el script se niega si lo detecta. Corre tambien
la suite completa al final -scripts/pruebas.sh- y confirma que no rompiste
nada de las otras 210. Cada corrida tarda un par de minutos: es Unity
arrancando en batchmode, no esta colgado.

Reporta al final: cuantas pruebas pasan, y si la suite completa quedo verde.
