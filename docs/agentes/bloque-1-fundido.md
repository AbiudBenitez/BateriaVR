Tarea acotada. Lee AGENTS.md antes de empezar.

QUE HAY QUE HACER
Implementar los cuerpos de Assets/Scripts/Flujo/Fundido.cs. Las firmas y los
comentarios que explican el por que ya estan; todos los metodos lanzan
NotImplementedException. Las once pruebas que los piden ya estan escritas en
Assets/Tests/EditMode/FundidoTests.cs y hoy fallan.

Es C# plano, sin escena y sin MonoBehaviour. Decide el CUANDO de la cortinilla;
la esfera negra y el material los pondra otro componente despues.

LAS REGLAS, que es la verdad de esta tarea

Hay dos sentidos y los dos duran segundosDeFundido + segundosDeTexto:

  Cerrando (la despedida de la aplicacion)
    t en [0, fundido)            el negro ENTRA: alfa va de 0 a 1
    t en [fundido, Total]        alfa 1, y el texto se lee

  Abriendo (la bienvenida)
    t en [0, texto)              alfa 1, y el texto se lee
    t en [texto, Total]          el negro SALE: alfa va de 1 a 0

Alfa(t) devuelve la opacidad del negro: 0 transparente, 1 negro opaco. Fuera
del intervalo se queda en el extremo que corresponde, nunca sale de [0, 1], y
NUNCA RETROCEDE: cerrando solo sube, abriendo solo baja. Un alfa que va y viene
se ve como un parpadeo, y es el defecto tipico de calcular el fundido con un
seno o con un valor absoluto en vez de con una rampa.

TextoVisible(t) es true solo con la pantalla COMPLETAMENTE negra, en los dos
sentidos. Es el invariante que importa de esta clase: el texto compite con la
escena, y si aparece mientras todavia se ve el claro con la bateria, no se lee
ninguno de los dos. Hay una prueba que barre todo el intervalo comprobando que
donde hay texto, el alfa vale exactamente 1.

Termino(t) es true desde t >= Total, no antes. En la despedida es el momento de
cerrar la aplicacion: terminar antes de tiempo la cierra a media frase.

Total es la suma de las dos duraciones.

DOS CASOS BORDE QUE TIENEN PRUEBA

  - segundosDeFundido = 0 es una configuracion legitima -un corte seco- y es
    justo la que rompe una rampa escrita como t / segundosDeFundido. No puede
    dar NaN ni infinito en ningun t. Con fundido cero, el negro entra de golpe:
    Alfa(0) vale 1 y el texto ya se lee.
  - segundosDeTexto = 0 tambien vale, y Total pasa a ser solo el fundido.

LIMITES
- Edita SOLO Assets/Scripts/Flujo/Fundido.cs.
- NO modifiques ninguna prueba. Si una te parece equivocada, para y explica por
  que; no relajes la asercion.
- NO toques escenas, prefabs, .meta, ProjectSettings ni ningun otro archivo.
  Hay otros dos agentes trabajando en paralelo sobre Lectura.cs y
  DisposicionKit.cs: tocar algo fuera de tu archivo pisa su trabajo.
- NO cambies las firmas publicas ni las constantes.
- Conserva los comentarios que ya estan. En este repositorio explican defectos
  que costaron sesiones de visor y son la mitad del valor del archivo.
- Comentarios en espanol CON acentos, como el resto de Assets/Scripts.

COMPUERTA
Termina cuando esto dice "Verde":

    scripts/pruebas.sh FundidoTests

Unity no puede estar abierto; el script se niega si lo detecta. Cada corrida
tarda un par de minutos: es Unity arrancando en batchmode, no esta colgado.

NO corras la suite completa. Hoy tiene 31 pruebas en rojo a proposito, 20 de
ellas de los otros dos agentes, y verlas fallar no te dice nada de tu trabajo.

Reporta al final cuantas de las once pruebas de FundidoTests pasan.
