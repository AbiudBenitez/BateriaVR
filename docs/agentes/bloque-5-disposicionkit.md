Tarea acotada, y la que tiene geometria de verdad. Lee AGENTS.md antes de
empezar.

QUE HAY QUE HACER
Implementar los cuerpos de Assets/Scripts/Drum/DisposicionKit.cs. Las firmas,
las constantes y los comentarios que explican el por que ya estan; los cuatro
metodos lanzan NotImplementedException. Las doce pruebas que los piden ya estan
escritas en Assets/Tests/EditMode/DisposicionKitTests.cs y hoy fallan.

Es C# plano. Usa UnityEngine.Vector3 pero no abre escena ni es MonoBehaviour.

PARA QUE SIRVE
Las cuatro pistas de practica que existen piden DOS piezas -Bombo y Tarola- y el
kit pone siete pads en un arco de mas menos 79 grados, con los extremos casi de
lado. Esta clase decide donde va cada pieza segun cuantas pida la cancion, y es
la unica fuente de esa tabla: ConstruirKit la consumira en vez de tener su
propia copia. Dos copias de las mismas coordenadas se desincronizan.

LAS CUATRO IMPLEMENTACIONES

Completa()
  Las siete piezas, en este orden y con estos valores exactos. Son angulos
  medidos, no estimados: no los redondees ni los recalcules.

    pieza      grados  radio  altura
    Crash        -79    0.60   1.02
    HiHat        -47    0.60   1.06
    TomAlto      -39    0.50   0.76
    Tarola         0    0.50   0.76
    Bombo         39    0.50   0.76
    Platillo      47    0.60   1.06
    TomBajo       79    0.60   0.76

  El orden coincide con el array Orden que ya esta declarado, y tiene que seguir
  coincidiendo: hay una prueba que lo compara.

EnOrdenDelKit(piezas)
  Las piezas que le pasen, ordenadas segun Orden y sin repetir. Conserva solo
  una ocurrencia de cada una. Una pieza que no este en Orden lanza
  ArgumentException CON SU NOMBRE dentro del mensaje: descartarla en silencio
  dejaria una nota del beatmap sin pad al que viajar, y el sintoma -"una nota no
  llega"- no se pareceria a la causa. Una lista vacia devuelve un array vacio,
  sin reventar.

Para(piezas)
  Primero las normaliza con EnOrdenDelKit. Despues, segun cuantas queden:

  CON 4 O MENOS -MaximoEnUnaFila- una sola fila: todas al mismo radio
  -RadioEnUnaFila, 0.50- y a la misma altura -AlturaEnUnaFila, 0.76-, separadas
  PasoEnUnaFila -38 grados- y CENTRADAS EN EL FRENTE. O sea, para n piezas, la
  pieza i va a:

      grados = (i - (n - 1) / 2) * PasoEnUnaFila

  con i de 0 a n-1 y la division en coma flotante, no entera. Eso da:

      n = 1   ->   0
      n = 2   ->   -19, +19
      n = 3   ->   -38, 0, +38
      n = 4   ->   -57, -19, +19, +57

  CON 5 O MAS, las entradas de Completa() que correspondan, tal cual, con sus
  angulos, radios y alturas originales. No se recalcula nada. No se finge una
  mejora que no existe: con cinco en una fila el arco llega a mas menos 76
  grados y vuelve el problema de los extremos de lado.

  El resultado sale siempre en orden de Orden, que con estas reglas es tambien
  orden de angulo creciente -de izquierda a derecha-. Hay una prueba que lo
  exige para todas las n.

Centro(puesto)
  La misma cuenta que hacia ConstruirKit, con el XR Origin en (0,0,0):

      new Vector3(Mathf.Sin(rad) * radio, altura, Mathf.Cos(rad) * radio)

  donde rad = grados * Mathf.Deg2Rad. Un angulo positivo va a la DERECHA, y a
  cero grados el pad queda justo al frente.

POR QUE 38 GRADOS Y NO MENOS
La cuerda entre dos centros adyacentes a radio r con paso t grados es
2*r*sen(t/2). Hacen falta 0.320 m -el diametro del pad mas la holgura minima,
que es SeparacionMinima y ya esta calculada-. A 0.50 m, el paso minimo exacto es
37.33 grados; se usa 38 para no quedarse en el filo, y da 0.326 m.

NO cambies RadioDelPad. PadVisual lo sincroniza con ArmDistance: moverlo mueve
el plano armado y obliga a remedir la latencia, que es la medida de exito 4 y la
unica ganada con margen.

LA PRUEBA QUE IMPORTA
NingunParDePadsSeSolapaEnNingunaDisposicion barre n de 1 a 7 y comprueba que
ningun par de centros quede a menos de SeparacionMinima. Es el defecto que ya
ocurrio una vez en la escena -Tarola y Bombo a 8 cm, un golpe disparando dos
piezas- aplicado a las disposiciones que solo existen en memoria y que ninguna
prueba de escena puede ver. Si falla, el problema esta en tu formula de angulos,
no en la prueba.

LIMITES
- Edita SOLO Assets/Scripts/Drum/DisposicionKit.cs.
- NO modifiques ninguna prueba. Si una te parece equivocada, para y explica por
  que; no relajes la asercion.
- NO toques ConstruirKit.cs. La mudanza de su tabla es trabajo aparte: hay que
  llevarse los comentarios con ella y eso no es mecanico.
- NO toques escenas, prefabs, .meta, ProjectSettings ni ningun otro archivo. Hay
  otros dos agentes trabajando en paralelo sobre Fundido.cs y Lectura.cs: tocar
  algo fuera de tu archivo pisa su trabajo.
- NO cambies las firmas publicas ni las constantes.
- Conserva los comentarios que ya estan. Son el registro de por que cada angulo
  es el que es, y valen mas que el codigo.
- Comentarios en espanol CON acentos, como el resto de Assets/Scripts.

COMPUERTA
Termina cuando esto dice "Verde":

    scripts/pruebas.sh DisposicionKitTests

Unity no puede estar abierto; el script se niega si lo detecta. Cada corrida
tarda un par de minutos: es Unity arrancando en batchmode, no esta colgado.

NO corras la suite completa. Hoy tiene 31 pruebas en rojo a proposito, 19 de
ellas de los otros dos agentes.

Reporta al final cuantas de las doce pruebas de DisposicionKitTests pasan.
