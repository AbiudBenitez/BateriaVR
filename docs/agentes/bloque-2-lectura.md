Tarea acotada. Lee AGENTS.md antes de empezar.

QUE HAY QUE HACER
Implementar los cuerpos de Assets/Scripts/Tutorial/Lectura.cs. Las firmas y los
comentarios que explican el por que ya estan; los dos metodos lanzan
NotImplementedException. Las ocho pruebas que los piden ya estan escritas en
Assets/Tests/EditMode/LecturaTests.cs y hoy fallan.

Es C# plano, sin escena. Dos funciones sobre una cadena.

PARA QUE SIRVE
El tutorial muestra una frase en la pausa entre pasos y hoy la sostiene 1.5 s
fijos. Servia cuando el rotulo decia tres o cuatro palabras. La frase nueva que
explica el paso 4 son doce palabras, y en 1.5 s no se lee. Esta clase decide
cuanto se sostiene cada frase.

LAS REGLAS

Palabras(frase)
  Cuenta las palabras. Separa por CUALQUIER espacio en blanco, saltos de linea
  y tabuladores incluidos: el rotulo compone $"{n} de 4\n{frase}", asi que una
  frase con salto de linea es el caso normal y no el raro. Los espacios de mas
  no cuentan como palabras -partir por ' ' a secas devuelve entradas vacias y
  las cuenta-, y la puntuacion no inventa ninguna. Una frase nula, vacia o de
  solo espacios da 0.

Segundos(frase)
  max(MinimoSegundos, Palabras(frase) * SegundosPorPalabra)

  Las dos constantes ya estan declaradas: 1.5 s de minimo y 0.35 s por palabra.
  No las cambies. 0.35 s por palabra son unas 170 palabras por minuto, que es
  lectura silenciosa normal con margen para la peor resolucion de texto del
  visor. El minimo existe porque por debajo de segundo y medio una pausa deja de
  percibirse como pausa, y el tutorial "simplemente inicia": ya se reporto una
  vez.

  Una frase nula o vacia devuelve el minimo. No hay nada que leer, pero la pausa
  entre pasos sigue haciendo falta.

  Tres palabras son 1.05 s, por debajo del minimo. Esa es la consigna de casi
  todos los pasos, asi que el minimo es la mayoria de los casos y no el borde.

LIMITES
- Edita SOLO Assets/Scripts/Tutorial/Lectura.cs.
- NO modifiques ninguna prueba. Si una te parece equivocada, para y explica por
  que; no relajes la asercion.
- NO toques escenas, prefabs, .meta, ProjectSettings ni ningun otro archivo.
  Hay otros dos agentes trabajando en paralelo sobre Fundido.cs y
  DisposicionKit.cs: tocar algo fuera de tu archivo pisa su trabajo.
- NO cambies las firmas publicas ni las constantes.
- Conserva los comentarios que ya estan.
- Comentarios en espanol CON acentos, como el resto de Assets/Scripts.

COMPUERTA
Termina cuando esto dice "Verde":

    scripts/pruebas.sh LecturaTests

Unity no puede estar abierto; el script se niega si lo detecta. Cada corrida
tarda un par de minutos: es Unity arrancando en batchmode, no esta colgado.

NO corras la suite completa. Hoy tiene 31 pruebas en rojo a proposito, 23 de
ellas de los otros dos agentes.

Reporta al final cuantas de las ocho pruebas de LecturaTests pasan.
