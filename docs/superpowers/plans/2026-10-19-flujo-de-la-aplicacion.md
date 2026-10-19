# Flujo de la aplicación — plan de implementación

> **Para quien ejecute esto:** usa `superpowers:executing-plans` tarea por tarea. Los pasos
> llevan casilla (`- [ ]`).

**Meta:** que la aplicación tenga principio y final — tutorial, menú, partida y resultados —
sin cargar escenas y sin interacciones nuevas que enseñar.

**Arquitectura:** una máquina de estados dentro de una sola escena. La tabla de transiciones y
la redacción de resultados van en C# plano, sin `MonoBehaviour`, igual que `HitJudge`,
`SessionStats` y `GuionTutorial`: se prueban enteras en EditMode sin escena ni visor. El menú
reutiliza el camino del golpe que ya existe, así que no añade interacción.

**Herramientas:** Unity 6000.5.10f1 · NUnit (Unity Test Framework) · EditMode

**Spec:** `docs/superpowers/specs/2026-10-19-flujo-de-la-aplicacion-design.md`

---

## Antes de empezar: el ensamblado

`Assets/Tests/EditMode/EditModeTests.asmdef` lleva `overrideReferences: true`. Código nuevo en
una carpeta sin `.asmdef` cae en `Assembly-CSharp`, que las pruebas **no ven**: salen errores
`CS0246` que parecen de código y son de configuración. Ya pasó al construir el tutorial.

Crea `Assets/Scripts/Flujo/Flujo.asmdef`:

```json
{
    "name": "Flujo",
    "rootNamespace": "",
    "references": [
        "Drum",
        "Tutorial",
        "Unity.XR.CoreUtils",
        "Unity.TextMeshPro"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "autoReferenced": true
}
```

Y añade `"Flujo"` al array `references` de `EditModeTests.asmdef`.

---

## Estructura de archivos

| Archivo | Responsabilidad |
|---|---|
| `Assets/Scripts/Flujo/Flujo.asmdef` | Ensamblado propio, referencia `Drum` y `Tutorial` |
| `Assets/Scripts/Flujo/EstadoApp.cs` | Los estados y la tabla de transiciones. C# plano |
| `Assets/Scripts/Flujo/TextoResultados.cs` | Convierte números en frases. C# plano |
| `Assets/Scripts/Flujo/PadDeMenu.cs` | Marca un `DrumPad` como opción, con su acción |
| `Assets/Scripts/Flujo/MenuPads.cs` | `DrumHitSink`: golpe en un pad de menú → evento |
| `Assets/Scripts/Flujo/PanelResultados.cs` | Pinta el texto de resultados en la escena |
| `Assets/Scripts/Flujo/FlujoApp.cs` | Enciende y apaga grupos según el estado |
| `Assets/Scripts/Drum/StickTracker.cs` | **Modificar:** saltar los pads apagados |
| `Assets/Scripts/Drum/NoteSpawner.cs` | **Modificar:** exponer `Terminado` |
| `Assets/Editor/ConstruirMenu.cs` | Construye los tres pads de menú y los cablea |
| `Assets/Tests/EditMode/EstadoAppTests.cs` | Pruebas de la tabla de transiciones |
| `Assets/Tests/EditMode/TextoResultadosTests.cs` | Pruebas de la redacción |

---

## Tarea 1: un pad apagado no se detecta

**Archivos:**
- Modificar: `Assets/Scripts/Drum/StickTracker.cs`
- Crear: `Assets/Tests/EditMode/PadActivoTests.cs`

**Por qué va primero.** Todo el flujo depende de apagar los pads del menú mientras se juega y
el kit mientras se está en el menú. `StickTracker` recorre su array sin mirar si el pad está
activo, así que hoy apagarlos **no impediría golpearlos**: seguirían sonando, invisibles.

- [ ] **Paso 1: escribir la prueba que falla**

Crea `Assets/Tests/EditMode/PadActivoTests.cs`:

```csharp
using NUnit.Framework;
using UnityEngine;

/// Un pad apagado no puede responder a un golpe.
///
/// El flujo enciende y apaga grupos de pads —el kit durante el menu, el menu durante la
/// partida— y eso solo funciona si el detector respeta el apagado.
public class PadActivoTests
{
    GameObject go;

    [TearDown]
    public void Limpiar()
    {
        if (go != null) Object.DestroyImmediate(go);
    }

    [Test]
    public void UnPadApagadoNoSeEvalua()
    {
        go = new GameObject("Pad");
        var pad = go.AddComponent<DrumPad>();
        go.SetActive(false);

        Assert.IsFalse(StickTracker.PadActivo(pad),
                       "Un pad apagado tiene que quedar fuera: si no, el menu seguiria "
                       + "sonando durante la partida, invisible.");
    }

    [Test]
    public void UnPadEncendidoSiSeEvalua()
    {
        go = new GameObject("Pad");
        var pad = go.AddComponent<DrumPad>();

        Assert.IsTrue(StickTracker.PadActivo(pad));
    }

    [Test]
    public void UnPadNuloNoSeEvalua()
    {
        Assert.IsFalse(StickTracker.PadActivo(null),
                       "Un hueco en el array no puede reventar el bucle del golpe.");
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
cd ~/Documents/code/Unity/BateriaVR
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f1.xml -logFile /tmp/f1.log
grep -a "error CS" /tmp/f1.log | head -3
```

Esperado: `CS0117: 'StickTracker' does not contain a definition for 'PadActivo'`.

- [ ] **Paso 3: modificar `StickTracker`**

Añade el predicado como miembro público y úsalo en el bucle del golpe. Sustituye:

```csharp
        for (int i = 0; i < pads.Length; i++)
            Evaluate(pads[i], tipNow, vTip, dspNow);
```

por:

```csharp
        for (int i = 0; i < pads.Length; i++)
            if (PadActivo(pads[i]))
                Evaluate(pads[i], tipNow, vTip, dspNow);
```

Y añade, junto a los demás miembros públicos:

```csharp
    /// Si un pad puede responder a un golpe ahora mismo.
    ///
    /// El flujo de la aplicación enciende y apaga grupos de pads: el kit durante el menú, el
    /// menú durante la partida. Sin esta comprobación, el bucle del golpe recorría el array
    /// entero y un pad apagado seguía sonando, invisible y sin explicación posible.
    public static bool PadActivo(DrumPad pad)
        => pad != null && pad.gameObject.activeInHierarchy;
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f1.xml -logFile /tmp/f1.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/f1.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`, total 137 + 3 = 140.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Drum/StickTracker.cs Assets/Tests/EditMode/PadActivoTests.cs
git commit -m "fix(golpe): un pad apagado ya no se detecta

El bucle del golpe recorria el array entero sin mirar si el pad estaba activo. El flujo de la
aplicacion enciende y apaga grupos -el kit durante el menu, el menu durante la partida- y sin
esta comprobacion un pad apagado seguia sonando, invisible y sin explicacion posible.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 2: la prueba de solape compara pads que nunca coexisten

**Archivos:**
- Modificar: `Assets/Tests/EditMode/KitLayoutTests.cs`

**Por qué.** `NingunParDePadsSeSolapa` compara TODOS los pads de la escena contra todos. Con el
menú dentro, eso falla: `SALIR` queda a 0.091 m de `Platillo` y `TUTORIAL` a 0.091 m de
`HiHat`.

**Y no es un defecto de la disposición.** El menú y el kit nunca están activos a la vez: el
flujo apaga uno cuando enciende el otro, en el mismo fotograma. Dos pads que no pueden recibir
el mismo golpe no pueden solaparse en ningún sentido que importe.

El criterio correcto es comparar dentro de cada grupo: kit contra kit, menú contra menú.
Mantener el criterio viejo obligaría a colocar el menú en un hueco libre del espacio, que es
retorcer la disposición para satisfacer una prueba en vez de al revés.

- [ ] **Paso 1: ver qué hace hoy**

```bash
cd ~/Documents/code/Unity/BateriaVR
sed -n '/NingunParDePadsSeSolapa/,/^    }/p' Assets/Tests/EditMode/KitLayoutTests.cs
```

- [ ] **Paso 2: sustituir la prueba**

En `Assets/Tests/EditMode/KitLayoutTests.cs`, reemplaza el cuerpo de
`NingunParDePadsSeSolapa` por:

```csharp
    [Test]
    public void NingunParDePadsSeSolapa()
    {
        if (pads.Length < 2) Assert.Ignore("Hace falta más de un pad para que haya solapes.");

        // SE COMPARA DENTRO DE CADA GRUPO, no todos contra todos.
        //
        // El flujo enciende y apaga grupos enteros: el kit durante la partida, el menú durante
        // el menú, y nunca los dos a la vez. Dos pads que no pueden recibir el mismo golpe no
        // se solapan en ningún sentido que importe, y exigirlo obligaría a colocar el menú en
        // un hueco libre del espacio: retorcer la disposición para satisfacer la prueba en vez
        // de al revés.
        var grupos = pads.GroupBy(p => p.transform.root);

        foreach (var grupo in grupos)
        {
            var g = grupo.ToArray();
            for (int i = 0; i < g.Length; i++)
                for (int j = i + 1; j < g.Length; j++)
                {
                    float d = Vector3.Distance(g[i].Center, g[j].Center);
                    float necesita = g[i].Radius + g[j].Radius;
                    Assert.GreaterOrEqual(d, necesita,
                        $"'{g[i].name}' y '{g[j].name}' están a {d:F3} m y necesitan " +
                        $"{necesita:F3}: un golpe en la zona común dispararía los dos.");
                }
        }
    }
```

Si falta el `using System.Linq;` al principio del archivo, añádelo.

- [ ] **Paso 3: correr y comprobar que sigue en verde**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f2b.xml -logFile /tmp/f2b.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/f2b.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. El kit actual sigue sin solapes dentro de su grupo.

- [ ] **Paso 4: commit**

```bash
git add Assets/Tests/EditMode/KitLayoutTests.cs
git commit -m "fix(pruebas): el solape se comprueba dentro de cada grupo de pads

Comparaba todos los pads de la escena contra todos, y con el menu dentro eso falla: SALIR
queda a 0.091 m de Platillo y TUTORIAL a 0.091 de HiHat.

No es un defecto de la disposicion. El flujo enciende y apaga grupos enteros y nunca los dos a
la vez: dos pads que no pueden recibir el mismo golpe no se solapan en ningun sentido que
importe. Mantener el criterio viejo obligaria a colocar el menu en un hueco libre del espacio,
que es retorcer la disposicion para satisfacer una prueba en vez de al reves.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 3: `NoteSpawner` dice cuándo acabó la canción

**Archivos:**
- Modificar: `Assets/Scripts/Drum/NoteSpawner.cs`

**Por qué.** La sesión termina con la música, no con un temporizador. Sin este dato habría que
adivinar la duración, que es justo lo que el spec descartó.

No lleva prueba de EditMode: depende del reloj de audio y del estado interno del spawner, y
comprobarlo de verdad necesita una partida. La tarea 9 lo verifica en el visor.

- [ ] **Paso 1: añadir la propiedad**

En `Assets/Scripts/Drum/NoteSpawner.cs`, junto a `Pendientes`:

```csharp
    [SerializeField, Tooltip("Segundos de cola tras la última nota antes de dar la canción " +
                             "por terminada. Sin ella, los resultados saltan encima del " +
                             "último golpe y no da tiempo ni a oírlo.")]
    float colaSegundos = 2.5f;

    /// Si ya no queda nada que tocar.
    ///
    /// Es la última nota más una cola, no un temporizador: cortar por reloj dejaría la música
    /// a medias y el jugador sentiría que algo falló, no que acabó.
    public bool Terminado
    {
        get
        {
            if (pendientes == null || pendientes.Length == 0) return false;
            if (reloj == null || !reloj.Corriendo) return false;

            double ultima = pendientes[pendientes.Length - 1].tiempo;
            return AudioSettings.dspTime > ultima + colaSegundos;
        }
    }
```

- [ ] **Paso 2: comprobar que `MusicalClock` expone `Corriendo`**

```bash
grep -n "Corriendo" Assets/Scripts/Drum/MusicalClock.cs
```

Si no existe, añádelo a `MusicalClock`:

```csharp
    /// Si el reloj ya arrancó. Antes de Comenzar() cualquier lectura carece de sentido.
    public bool Corriendo => comenzado;
```

y declara el campo si falta, poniéndolo a `true` dentro de `Comenzar()` y a `false` en
`Detener()`:

```csharp
    bool comenzado;
```

- [ ] **Paso 3: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f2.xml -logFile /tmp/f2.log
grep -ac "error CS" /tmp/f2.log
```

Esperado: `0`.

- [ ] **Paso 4: commit**

```bash
git add Assets/Scripts/Drum/NoteSpawner.cs Assets/Scripts/Drum/MusicalClock.cs
git commit -m "feat(ritmo): el spawner dice cuando acabo la cancion

Es la ultima nota mas una cola de 2.5 s, no un temporizador: cortar por reloj dejaria la
musica a medias y el jugador sentiria que algo fallo, no que acabo. La cola existe para que
los resultados no salten encima del ultimo golpe.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 4: la tabla de transiciones

**Archivos:**
- Crear: `Assets/Scripts/Flujo/Flujo.asmdef`
- Modificar: `Assets/Tests/EditMode/EditModeTests.asmdef`
- Crear: `Assets/Scripts/Flujo/EstadoApp.cs`
- Crear: `Assets/Tests/EditMode/EstadoAppTests.cs`

- [ ] **Paso 1: crear el ensamblado**

Crea `Assets/Scripts/Flujo/Flujo.asmdef` con el JSON de la sección «Antes de empezar», y añade
`"Flujo"` al array `references` de `Assets/Tests/EditMode/EditModeTests.asmdef`.

- [ ] **Paso 2: escribir las pruebas que fallan**

Crea `Assets/Tests/EditMode/EstadoAppTests.cs`:

```csharp
using NUnit.Framework;

/// La tabla de transiciones. Es aritmetica sobre dos enums: no sabe de escena ni de visor.
public class EstadoAppTests
{
    [Test]
    public void DelMenuSeVaAJugar()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirTocar));
    }

    [Test]
    public void DelMenuSeVuelveAlTutorial()
    {
        Assert.AreEqual(EstadoApp.Estado.Tutorial,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirTutorial));
    }

    [Test]
    public void ElTutorialTerminaEnElMenu()
    {
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Tutorial, EstadoApp.Evento.TutorialTerminado));
    }

    [Test]
    public void LaCancionTerminaEnLosResultados()
    {
        Assert.AreEqual(EstadoApp.Estado.Resultados,
            EstadoApp.Siguiente(EstadoApp.Estado.Tocando, EstadoApp.Evento.CancionTerminada));
    }

    [Test]
    public void DesdeLosResultadosSePuedeRepetirOVolver()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Resultados, EstadoApp.Evento.PedirOtraVez));
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Resultados, EstadoApp.Evento.PedirMenu));
    }

    [Test]
    public void NoSeSaleDeLaPartidaAlMenu()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Tocando, EstadoApp.Evento.PedirMenu),
            "Salirse a mitad daria una sesion incompleta que ensuciaria los datos de QT.8. "
            + "Quien tenga que parar se quita el visor: OnApplicationPause ya vuelca.");
    }

    [Test]
    public void UnEventoQueNoAplicaDejaElEstadoComoEstaba()
    {
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.CancionTerminada),
            "Un evento fuera de lugar no puede mover el flujo: asi es como alguien acaba en "
            + "una pantalla desde la que no hay salida.");
    }

    [Test]
    public void ElArranqueDependeDeSiElTutorialSeVio()
    {
        Assert.AreEqual(EstadoApp.Estado.Tutorial, EstadoApp.Arranque(tutorialVisto: false));
        Assert.AreEqual(EstadoApp.Estado.Menu, EstadoApp.Arranque(tutorialVisto: true));
    }

    [Test]
    public void CadaEstadoTieneAlMenosUnaSalida()
    {
        foreach (EstadoApp.Estado e in System.Enum.GetValues(typeof(EstadoApp.Estado)))
        {
            if (e == EstadoApp.Estado.Saliendo) continue;   // es terminal a proposito
            bool sale = false;
            foreach (EstadoApp.Evento v in System.Enum.GetValues(typeof(EstadoApp.Evento)))
                if (EstadoApp.Siguiente(e, v) != e) { sale = true; break; }
            Assert.IsTrue(sale, $"Del estado {e} no se sale por ningun evento: quien llegue "
                                + "ahi se queda encerrado.");
        }
    }
}
```

- [ ] **Paso 3: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f3.xml -logFile /tmp/f3.log
grep -a "error CS" /tmp/f3.log | head -3
```

Esperado: `CS0246` sobre `EstadoApp`.

- [ ] **Paso 4: escribir la implementación**

Crea `Assets/Scripts/Flujo/EstadoApp.cs`:

```csharp
/// Los estados de la aplicación y las reglas para pasar de uno a otro.
///
/// LAS TRANSICIONES SON DATOS, NO CONDICIONALES REPARTIDOS. Una tabla se prueba entera sin
/// escena, se lee de un vistazo, y un estado olvidado se ve como un hueco. Repartida en
/// `if` por varios componentes, el mismo olvido solo aparece cuando alguien se queda
/// encerrado en una pantalla durante una prueba con usuarios.
public static class EstadoApp
{
    public enum Estado { Tutorial, Menu, Tocando, Resultados, Saliendo }

    public enum Evento
    {
        TutorialTerminado,
        PedirTutorial,
        PedirTocar,
        PedirSalir,
        CancionTerminada,
        PedirOtraVez,
        PedirMenu,
    }

    /// El estado inicial. Es la única regla que depende de algo externo.
    public static Estado Arranque(bool tutorialVisto)
        => tutorialVisto ? Estado.Menu : Estado.Tutorial;

    /// A dónde lleva un evento desde un estado. Si el evento no aplica, devuelve el mismo
    /// estado: un evento fuera de lugar no puede mover el flujo.
    public static Estado Siguiente(Estado actual, Evento evento)
    {
        switch (actual)
        {
            case Estado.Tutorial:
                return evento == Evento.TutorialTerminado ? Estado.Menu : actual;

            case Estado.Menu:
                switch (evento)
                {
                    case Evento.PedirTutorial: return Estado.Tutorial;
                    case Evento.PedirTocar:    return Estado.Tocando;
                    case Evento.PedirSalir:    return Estado.Saliendo;
                    default:                   return actual;
                }

            case Estado.Tocando:
                // NO hay salida al menú a mitad de canción. Una sesión incompleta ensuciaría
                // los datos de QT.8, donde lo que se compara entre participantes es la misma
                // pista tocada entera.
                return evento == Evento.CancionTerminada ? Estado.Resultados : actual;

            case Estado.Resultados:
                switch (evento)
                {
                    case Evento.PedirOtraVez: return Estado.Tocando;
                    case Evento.PedirMenu:    return Estado.Menu;
                    default:                  return actual;
                }

            default:
                return actual;      // Saliendo es terminal
        }
    }
}
```

- [ ] **Paso 5: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f3.xml -logFile /tmp/f3.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/f3.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`, total 140 + 9 = 149.

- [ ] **Paso 6: commit**

```bash
git add Assets/Scripts/Flujo Assets/Tests/EditMode/EstadoAppTests.cs \
        Assets/Tests/EditMode/EditModeTests.asmdef
git commit -m "feat(flujo): tabla de transiciones de la aplicacion

Las transiciones son DATOS, no condicionales repartidos. Una tabla se prueba entera sin
escena, se lee de un vistazo, y un estado olvidado se ve como un hueco; repartida en if por
varios componentes, el mismo olvido solo aparece cuando alguien se queda encerrado en una
pantalla durante una prueba con usuarios.

NO HAY SALIDA DE LA PARTIDA AL MENU. Salirse a mitad daria una sesion incompleta que
ensuciaria los datos de QT.8, donde lo que se compara entre participantes es la misma pista
tocada entera. Quien tenga que parar se quita el visor: OnApplicationPause ya vuelca.

Hay una prueba que recorre todos los estados comprobando que de cada uno se sale por algun
evento, con Saliendo exceptuado por ser terminal.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 5: los resultados en palabras

**Archivos:**
- Crear: `Assets/Scripts/Flujo/TextoResultados.cs`
- Crear: `Assets/Tests/EditMode/TextoResultadosTests.cs`

- [ ] **Paso 1: escribir las pruebas que fallan**

Crea `Assets/Tests/EditMode/TextoResultadosTests.cs`:

```csharp
using NUnit.Framework;

/// La redaccion de los resultados. Convierte numeros en frases, que es lo unico que le dice
/// algo a alguien que nunca ha tocado.
public class TextoResultadosTests
{
    [Test]
    public void CadaUmbralDePrecisionTieneSuFrase()
    {
        Assert.AreEqual("excelente", TextoResultados.Precision(12.0));
        Assert.AreEqual("bien",      TextoResultados.Precision(31.0));
        Assert.AreEqual("regular",   TextoResultados.Precision(55.0));
        Assert.AreEqual("cuesta seguir", TextoResultados.Precision(90.0));
    }

    [Test]
    public void LosBordesCaenDelLadoBueno()
    {
        Assert.AreEqual("excelente", TextoResultados.Precision(20.0));
        Assert.AreEqual("bien",      TextoResultados.Precision(40.0));
        Assert.AreEqual("regular",   TextoResultados.Precision(70.0));
    }

    [Test]
    public void LaConstanciaUsaPalabrasDISTINTAS()
    {
        // Los dos ejes miden cosas distintas: se puede ir 30 ms atrasado todo el rato y tener
        // un pulso perfectamente estable. Si compartieran vocabulario, nadie notaria que el
        // panel esta describiendo dos veces lo mismo.
        Assert.AreEqual("muy estable", TextoResultados.Constancia(12.0));
        Assert.AreEqual("estable",     TextoResultados.Constancia(31.0));
        Assert.AreEqual("irregular",   TextoResultados.Constancia(55.0));
        Assert.AreEqual("muy irregular", TextoResultados.Constancia(90.0));

        Assert.AreNotEqual(TextoResultados.Precision(12.0), TextoResultados.Constancia(12.0));
        Assert.AreNotEqual(TextoResultados.Precision(90.0), TextoResultados.Constancia(90.0));
    }

    [Test]
    public void ElEncabezadoDiceAciertosSobreTotal()
    {
        Assert.AreEqual("Acertaste 38 de 44 notas", TextoResultados.Aciertos(38, 44));
    }

    [Test]
    public void SinNotasNoSeInventaUnPorcentaje()
    {
        Assert.AreEqual("No hubo notas que tocar", TextoResultados.Aciertos(0, 0),
                        "Dividir entre cero daria NaN y el panel mostraria basura.");
    }

    [Test]
    public void UnValorImposibleNoRevienta()
    {
        Assert.IsNotEmpty(TextoResultados.Precision(double.NaN));
        Assert.IsNotEmpty(TextoResultados.Constancia(double.NaN),
                          "Un NaN llega cuando no hubo golpes suficientes para la desviacion. "
                          + "El panel tiene que decir algo, no quedarse en blanco.");
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f4.xml -logFile /tmp/f4.log
grep -a "error CS" /tmp/f4.log | head -3
```

Esperado: `CS0246` sobre `TextoResultados`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Flujo/TextoResultados.cs`:

```csharp
/// Convierte las métricas de una sesión en frases.
///
/// Un número suelto no le dice nada a alguien que nunca ha tocado: «±31 ms» no se interpreta
/// sin referencia. El archivo JSON lleva los datos crudos para el informe; esto lleva la
/// lectura para el jugador. Sin la segunda, la métrica existe pero no le sirve a quien la
/// generó.
public static class TextoResultados
{
    /// Qué tan pegado al patrón se tocó.
    public static string Precision(double desviacionMs)
    {
        if (double.IsNaN(desviacionMs)) return "sin datos";
        if (desviacionMs <= 20.0) return "excelente";
        if (desviacionMs <= 40.0) return "bien";
        if (desviacionMs <= 70.0) return "regular";
        return "cuesta seguir";
    }

    /// Qué tan parejo fue el pulso propio.
    ///
    /// VOCABULARIO DISTINTO al de la precisión, a propósito. Son dos ejes independientes: se
    /// puede ir treinta milisegundos atrasado todo el rato y tener un pulso perfectamente
    /// estable. Compartir palabras haría que el panel pareciera repetir lo mismo dos veces.
    public static string Constancia(double desviacionMs)
    {
        if (double.IsNaN(desviacionMs)) return "sin datos";
        if (desviacionMs <= 20.0) return "muy estable";
        if (desviacionMs <= 40.0) return "estable";
        if (desviacionMs <= 70.0) return "irregular";
        return "muy irregular";
    }

    public static string Aciertos(int acertadas, int totales)
        => totales <= 0
           ? "No hubo notas que tocar"
           : $"Acertaste {acertadas} de {totales} notas";
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f4.xml -logFile /tmp/f4.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/f4.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`, total 149 + 6 = 155.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Flujo/TextoResultados.cs \
        Assets/Tests/EditMode/TextoResultadosTests.cs
git commit -m "feat(flujo): los resultados dichos en palabras

Un numero suelto no le dice nada a alguien que nunca ha tocado: 31 ms no se interpreta sin
referencia. El JSON lleva los datos crudos para el informe; esto lleva la lectura para el
jugador, que es la otra mitad de la medida de exito 9.

LOS DOS EJES USAN VOCABULARIO DISTINTO a proposito. Precision y constancia miden cosas
independientes -se puede ir 30 ms atrasado todo el rato y tener un pulso perfectamente
estable- y compartir palabras haria que el panel pareciera repetir lo mismo. Hay una prueba
que lo verifica comparando las dos salidas.

Un NaN llega cuando no hubo golpes suficientes para la desviacion. El panel dice "sin datos"
en vez de quedarse en blanco.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 6: los pads de menú

**Archivos:**
- Crear: `Assets/Scripts/Flujo/PadDeMenu.cs`
- Crear: `Assets/Scripts/Flujo/MenuPads.cs`

No llevan prueba de EditMode: son el puente entre el golpe y el flujo, y lo que hacen solo se
comprueba con pads reales en una escena. La lógica que sí se puede probar —la tabla— está en
la tarea 4.

- [ ] **Paso 1: escribir `PadDeMenu`**

Crea `Assets/Scripts/Flujo/PadDeMenu.cs`:

```csharp
using UnityEngine;

/// Marca un DrumPad como opción de menú.
///
/// El pad es un DrumPad normal: lo detecta el mismo StickTracker, suena por el mismo DrumVoice
/// y se ilumina con el mismo DestelloPad. No hay interacción nueva que aprender ni que
/// enseñar, y el jugador ya sabe hacerlo desde el primer segundo del tutorial.
[RequireComponent(typeof(DrumPad))]
public sealed class PadDeMenu : MonoBehaviour
{
    [SerializeField, Tooltip("Qué pide este pad al golpearlo.")]
    EstadoApp.Evento accion = EstadoApp.Evento.PedirTocar;

    [SerializeField, Tooltip("Lo que se lee sobre el pad.")]
    string etiqueta = "TOCAR";

    public EstadoApp.Evento Accion => accion;
    public string Etiqueta => etiqueta;
}
```

- [ ] **Paso 2: escribir `MenuPads`**

Crea `Assets/Scripts/Flujo/MenuPads.cs`:

```csharp
using UnityEngine;

/// Traduce un golpe en un pad de menú al evento que pide.
///
/// Es un DrumHitSink: se engancha al flujo de golpes que ya existe en vez de duplicarlo.
public sealed class MenuPads : DrumHitSink
{
    [SerializeField, Tooltip("Segundos de espera tras una opción antes de aceptar otra. Un " +
                             "rebote de la baqueta sobre el mismo pad son dos golpes, y el " +
                             "segundo llegaría cuando el estado ya cambió.")]
    float antirrebote = 0.6f;

    float proximoAceptado;

    public event System.Action<EstadoApp.Evento> Pedido;

    public override void Handle(in DrumHit hit)
    {
        if (hit.Pad == null) return;

        // Las demostraciones del tutorial no eligen opciones de menú. Es la misma regla que
        // ya siguen el conductor del tutorial, el marcador y la sonda de latencia: todo
        // destino que MIDA o DECIDA filtra por mano.
        if (!HapticSink.VieneDeUnaMano(hit.Hand)) return;

        var opcion = hit.Pad.GetComponent<PadDeMenu>();
        if (opcion == null) return;

        if (Time.unscaledTime < proximoAceptado) return;
        proximoAceptado = Time.unscaledTime + antirrebote;

        Debug.Log($"[MenuPads] {opcion.Etiqueta} -> {opcion.Accion}", this);
        Pedido?.Invoke(opcion.Accion);
    }
}
```

- [ ] **Paso 3: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f5.xml -logFile /tmp/f5.log
grep -ac "error CS" /tmp/f5.log
```

Esperado: `0`.

- [ ] **Paso 4: commit**

```bash
git add Assets/Scripts/Flujo/PadDeMenu.cs Assets/Scripts/Flujo/MenuPads.cs
git commit -m "feat(flujo): los pads de menu

El pad de menu es un DrumPad normal: lo detecta el mismo StickTracker, suena por el mismo
DrumVoice y se ilumina con el mismo DestelloPad. No hay interaccion nueva que aprender ni que
ensenar, y el jugador ya sabe hacerlo desde el primer segundo del tutorial.

MenuPads filtra por mano, como el conductor del tutorial, el marcador y la sonda de latencia:
todo destino que mida o DECIDA descarta los golpes sinteticos. Una demostracion no puede
elegir una opcion de menu.

El antirrebote existe porque un rebote de la baqueta sobre el mismo pad son dos golpes, y el
segundo llegaria cuando el estado ya cambio.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 7: el panel de resultados

**Archivos:**
- Crear: `Assets/Scripts/Flujo/PanelResultados.cs`

- [ ] **Paso 1: escribirlo**

Crea `Assets/Scripts/Flujo/PanelResultados.cs`:

```csharp
using TMPro;
using UnityEngine;

/// Pinta los resultados de la sesión.
///
/// El texto lo redacta TextoResultados, que es C# plano y está probado. Aquí solo se compone
/// y se coloca: así la redacción se puede verificar sin escena y este componente se queda sin
/// nada que pueda fallar en silencio.
public sealed class PanelResultados : MonoBehaviour
{
    [SerializeField, Tooltip("Dónde aparece. Se ancla al kit, no a la cámara: un panel pegado " +
                             "a la vista estorba en cuanto el jugador mira a otro lado.")]
    Transform ancla;

    [SerializeField] float altura = 0.75f;

    [SerializeField, Tooltip("Cuerpo renderizado de la letra. El Indicador de pad está en " +
                             "0.200 y se validó en el visor como cómodo de leer.")]
    float tamano = 0.22f;

    [SerializeField] Color color = new Color(0.92f, 0.96f, 1.00f);

    TMP_Text texto;

    void Awake()
    {
        var go = new GameObject("TextoResultados");
        go.transform.SetParent(transform, false);

        texto = go.AddComponent<TextMeshPro>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = tamano;
        texto.color = color;
        texto.textWrappingMode = TextWrappingModes.NoWrap;

        Mostrar(false);
    }

    void LateUpdate()
    {
        if (texto == null || !texto.gameObject.activeSelf) return;

        var cam = Camera.main;
        if (cam == null) return;

        // Gira solo en horizontal. Inclinarlo para seguir la cabeza lo deja torcido cuando el
        // jugador mira hacia abajo al kit, que es la mayor parte del tiempo.
        Vector3 d = texto.transform.position - cam.transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.0001f)
            texto.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
    }

    public void Mostrar(bool visible)
    {
        if (texto != null) texto.gameObject.SetActive(visible);
    }

    /// Compone y enseña el resultado de una sesión.
    public void Pintar(int acertadas, int totales, double precisionMs, double constanciaMs)
    {
        if (texto == null) return;

        Vector3 origen = ancla != null ? ancla.position : transform.position;
        texto.transform.position = origen + Vector3.up * altura;

        texto.text =
            $"{TextoResultados.Aciertos(acertadas, totales)}\n\n" +
            $"Precisión   ±{precisionMs:F0} ms   {TextoResultados.Precision(precisionMs)}\n" +
            $"Tu pulso    ±{constanciaMs:F0} ms   {TextoResultados.Constancia(constanciaMs)}";

        Mostrar(true);
    }
}
```

- [ ] **Paso 2: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f6.xml -logFile /tmp/f6.log
grep -ac "error CS" /tmp/f6.log
```

Esperado: `0`.

- [ ] **Paso 3: commit**

```bash
git add Assets/Scripts/Flujo/PanelResultados.cs
git commit -m "feat(flujo): panel de resultados

Solo compone y coloca: la redaccion la hace TextoResultados, que es C# plano y esta probado.
Asi lo que puede equivocarse se verifica sin escena y este componente se queda sin nada que
pueda fallar en silencio.

El panel se ancla al kit y no a la camara: pegado a la vista estorba en cuanto el jugador mira
a otro lado. Gira solo en horizontal, porque inclinarlo para seguir la cabeza lo deja torcido
cuando se mira hacia abajo al kit, que es la mayor parte del tiempo.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 8: el conductor del flujo

**Archivos:**
- Crear: `Assets/Scripts/Flujo/FlujoApp.cs`

- [ ] **Paso 1: escribirlo**

Crea `Assets/Scripts/Flujo/FlujoApp.cs`:

```csharp
using UnityEngine;

/// Conduce la aplicación: tutorial, menú, partida y resultados.
///
/// TODO OCURRE EN UNA SOLA ESCENA. Cargar una escena en realidad virtual tarda segundos, mete
/// un vacío negro de por medio y destruye el reloj de audio: el MusicalClock y las fuentes
/// agendadas se pierden con ella, y todo el juego de ritmo está construido sobre ese reloj.
/// Los estados encienden y apagan grupos de objetos.
///
/// Este es el ÚNICO componente que sabe en qué estado está la aplicación. Las reglas de
/// transición viven en EstadoApp, que se prueba sin escena.
public sealed class FlujoApp : MonoBehaviour
{
    [Header("Grupos que se encienden y apagan")]
    [SerializeField, Tooltip("Los pads del kit.")] GameObject kit;
    [SerializeField, Tooltip("Los pads del menú.")] GameObject menu;
    [SerializeField, Tooltip("Las notas que caen.")] GameObject notas;

    [Header("Piezas")]
    [SerializeField] TutorialRunner tutorial;
    [SerializeField] MenuPads menuPads;
    [SerializeField] NoteSpawner spawner;
    [SerializeField] Scoreboard marcador;
    [SerializeField] PanelResultados panel;

    EstadoApp.Estado estado;

    void Awake()
    {
        foreach (var (obj, nombre) in new[]
                 { ((Object)kit, "kit"), (menu, "menu"), (notas, "notas"),
                   (tutorial, "tutorial"), (menuPads, "menuPads"),
                   (spawner, "spawner"), (marcador, "marcador"), (panel, "panel") })
            if (obj == null)
                Debug.LogError($"[FlujoApp] '{name}' no tiene {nombre}: el flujo se quedaria " +
                               "a medias sin ningun aviso al ocurrir.", this);
    }

    void Start()
    {
        if (menuPads != null) menuPads.Pedido += AlPedir;
        if (tutorial != null) tutorial.Terminado += AlTerminarTutorial;

        bool visto = System.IO.File.Exists(ArranqueTutorial.RutaDeLaMarca);
        Entrar(EstadoApp.Arranque(visto));
    }

    void OnDestroy()
    {
        if (menuPads != null) menuPads.Pedido -= AlPedir;
        if (tutorial != null) tutorial.Terminado -= AlTerminarTutorial;
    }

    void Update()
    {
        if (estado != EstadoApp.Estado.Tocando) return;
        if (spawner != null && spawner.Terminado)
            Disparar(EstadoApp.Evento.CancionTerminada);
    }

    void AlPedir(EstadoApp.Evento evento) => Disparar(evento);
    void AlTerminarTutorial() => Disparar(EstadoApp.Evento.TutorialTerminado);

    void Disparar(EstadoApp.Evento evento)
    {
        var siguiente = EstadoApp.Siguiente(estado, evento);
        if (siguiente == estado) return;        // el evento no aplicaba
        Entrar(siguiente);
    }

    void Entrar(EstadoApp.Estado nuevo)
    {
        estado = nuevo;
        Debug.Log($"[FlujoApp] -> {estado}", this);

        if (kit != null)   kit.SetActive(estado == EstadoApp.Estado.Tutorial ||
                                         estado == EstadoApp.Estado.Tocando);
        if (menu != null)  menu.SetActive(estado == EstadoApp.Estado.Menu ||
                                          estado == EstadoApp.Estado.Resultados);
        if (notas != null) notas.SetActive(estado == EstadoApp.Estado.Tocando);
        if (panel != null) panel.Mostrar(false);

        switch (estado)
        {
            case EstadoApp.Estado.Tutorial:
                if (tutorial != null) tutorial.Comenzar();
                break;

            case EstadoApp.Estado.Tocando:
                if (marcador != null) marcador.Reiniciar();
                if (spawner != null) spawner.Comenzar();
                break;

            case EstadoApp.Estado.Resultados:
                MostrarResultados();
                break;

            case EstadoApp.Estado.Saliendo:
                Salir();
                break;
        }
    }

    void MostrarResultados()
    {
        if (panel == null || marcador == null) return;

        int acertadas = marcador.Perfect + marcador.Good;
        int totales = acertadas + marcador.Miss;
        panel.Pintar(acertadas, totales, marcador.PrecisionMs, marcador.ConstanciaMs);
    }

    static void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
```

- [ ] **Paso 2: añadir a `Scoreboard` lo que el panel necesita**

En `Assets/Scripts/Drum/Scoreboard.cs`, junto a `Perfect`, `Good` y `Miss`:

```csharp
    /// Desviación típica de los desfases, en milisegundos. NaN si no hay golpes suficientes.
    public double PrecisionMs => SessionStats.Calcular(desfases, n).desviacionMs;

    /// Desviación típica de los intervalos propios, en milisegundos.
    public double ConstanciaMs => SessionStats.ConstanciaPulsoMs(instantes, esperados, n);

    /// Vuelve a cero para una partida nueva.
    ///
    /// Sin esto, repetir desde los resultados acumularía la sesión anterior y la segunda
    /// partida arrastraría los aciertos de la primera.
    public void Reiniciar()
    {
        n = 0;
        perfect = 0;
        good = 0;
        miss = 0;
        volcados = 0;
    }
```

Si alguno de los campos `n`, `perfect`, `good`, `miss`, `volcados` o `esperados` tiene otro
nombre en el archivo, usa el que exista: lo que importa es que `Reiniciar()` deje el marcador
como recién creado.

- [ ] **Paso 3: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f7.xml -logFile /tmp/f7.log
grep -a "error CS" /tmp/f7.log | head -5
```

Esperado: cero errores.

- [ ] **Paso 4: commit**

```bash
git add Assets/Scripts/Flujo/FlujoApp.cs Assets/Scripts/Drum/Scoreboard.cs
git commit -m "feat(flujo): el conductor de la aplicacion

Tutorial, menu, partida y resultados en UNA sola escena. Cargar escena en realidad virtual
tarda segundos, mete un vacio negro y destruye el reloj de audio: el MusicalClock y las
fuentes agendadas se pierden con ella, y todo el juego de ritmo esta construido sobre ese
reloj.

Es el unico componente que sabe en que estado esta la aplicacion. Las reglas viven en
EstadoApp, que se prueba sin escena; aqui solo se encienden y apagan grupos.

Scoreboard gana Reiniciar(). Sin eso, repetir desde los resultados acumularia la sesion
anterior y la segunda partida arrastraria los aciertos de la primera.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 9: construir y cablear el menú

**Archivos:**
- Crear: `Assets/Editor/ConstruirMenu.cs`

- [ ] **Paso 1: escribir el constructor**

Crea `Assets/Editor/ConstruirMenu.cs`:

```csharp
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Construye los pads del menú y cablea el flujo.
///
/// La disposición NO está puesta a ojo. La separación entre centros se calcula igual que se
/// calculó la del crash: a 0.55 m y ±35° quedan 0.331 m entre adyacentes, sobre los 0.320 que
/// exige el radio del pad más la holgura mínima.
///
/// La primera versión del diseño ponía ±26° a 0.45 m, que da 0.202 m: los tres pads se
/// solapaban y un golpe en la zona común habría disparado dos acciones.
public static class ConstruirMenu
{
    const float Radio = 0.55f;
    const float Altura = 0.95f;
    const float Separacion = 35f;

    static readonly (string etiqueta, EstadoApp.Evento accion, float grados)[] Opciones =
    {
        ("TUTORIAL", EstadoApp.Evento.PedirTutorial, -Separacion),
        ("TOCAR",    EstadoApp.Evento.PedirTocar,     0f),
        ("SALIR",    EstadoApp.Evento.PedirSalir,     Separacion),
    };

    // En resultados se reutilizan dos de los tres pads, con otra etiqueta y otra acción.
    static readonly (string etiqueta, EstadoApp.Evento accion)[] EnResultados =
    {
        ("OTRA VEZ", EstadoApp.Evento.PedirOtraVez),
        ("MENÚ",     EstadoApp.Evento.PedirMenu),
    };

    [MenuItem("Batería/Construir menú")]
    public static void Construir()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        var fanout = raices.SelectMany(g => g.GetComponentsInChildren<DrumHitFanout>(true))
                           .FirstOrDefault();
        if (fanout == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No hay DrumHitFanout en la escena. Construye el kit antes que el menú.",
                "Vale");
            return;
        }

        var previo = raices.FirstOrDefault(g => g.name == "Menu");
        if (previo != null) Object.DestroyImmediate(previo);

        var raiz = new GameObject("Menu");
        var creados = new System.Collections.Generic.List<DrumPad>();

        foreach (var (etiqueta, accion, grados) in Opciones)
        {
            var go = new GameObject($"Pad{etiqueta.Replace(" ", "")}");
            go.transform.SetParent(raiz.transform, false);

            float a = grados * Mathf.Deg2Rad;
            go.transform.position = new Vector3(Mathf.Sin(a) * Radio, Altura, Mathf.Cos(a) * Radio);

            var pad = go.AddComponent<DrumPad>();
            var opcion = go.AddComponent<PadDeMenu>();

            var so = new SerializedObject(opcion);
            so.FindProperty("accion").enumValueIndex = (int)accion;
            so.FindProperty("etiqueta").stringValue = etiqueta;
            so.ApplyModifiedProperties();

            creados.Add(pad);
        }

        // MenuPads al fanout, para que reciba los golpes.
        var host = raices.FirstOrDefault(g => g.name == "Flujo") ?? new GameObject("Flujo");
        var menuPads = host.GetComponent<MenuPads>() ?? host.AddComponent<MenuPads>();

        var sf = new SerializedObject(fanout);
        var targets = sf.FindProperty("targets");
        bool ya = Enumerable.Range(0, targets.arraySize)
            .Any(i => targets.GetArrayElementAtIndex(i).objectReferenceValue == menuPads);
        if (!ya)
        {
            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = menuPads;
            sf.ApplyModifiedProperties();
        }

        // Los pads del menú también los tiene que ver el StickTracker.
        foreach (var t in raices.SelectMany(g => g.GetComponentsInChildren<StickTracker>(true)))
        {
            var st = new SerializedObject(t);
            var arr = st.FindProperty("pads");
            int antes = arr.arraySize;
            arr.arraySize = antes + creados.Count;
            for (int i = 0; i < creados.Count; i++)
                arr.GetArrayElementAtIndex(antes + i).objectReferenceValue = creados[i];
            st.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = raiz;

        float sep = 2f * Radio * Mathf.Sin(Separacion * Mathf.Deg2Rad / 2f);
        EditorUtility.DisplayDialog("Batería",
            $"Menú construido:\n\n  {Opciones.Length} pads a {Radio:F2} m, ±{Separacion:F0}°\n" +
            $"  separación entre adyacentes: {sep:F3} m\n" +
            $"  MenuPads añadido al fanout\n  pads añadidos a los StickTracker\n\n" +
            "Falta arrastrar a mano los grupos y las piezas en el componente FlujoApp.", "Vale");
    }
}
```

- [ ] **Paso 2: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/f8.xml -logFile /tmp/f8.log
grep -a "error CS" /tmp/f8.log | head -5
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/f8.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: cero errores, `fallidas 0`, total 155.

- [ ] **Paso 3: commit**

```bash
git add Assets/Editor/ConstruirMenu.cs
git commit -m "feat(flujo): constructor del menu

La disposicion NO esta puesta a ojo: a 0.55 m y mas menos 35 grados quedan 0.331 m entre
adyacentes, sobre los 0.320 que exige el radio del pad mas la holgura minima. Es el mismo
criterio con el que se coloco el crash.

La primera version del diseno ponia mas menos 26 grados a 0.45 m, que da 0.202: los tres pads
se solapaban y un golpe en la zona comun habria disparado dos acciones.

El constructor anade MenuPads al fanout y los pads nuevos a los StickTracker, que son las dos
conexiones que fallan en silencio si se olvidan.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 10: montar en la escena, probar en el visor y marcar

- [ ] **Paso 1: montar**

En Unity, con `Cap04_Pad` abierta y en este orden:

```
Batería → Construir menú
```

Luego, en el inspector del objeto `Flujo`, añade el componente `FlujoApp` y arrastra:

| Campo | Qué arrastrar |
|---|---|
| `kit` | El objeto raíz de los pads del kit |
| `menu` | El objeto `Menu` que acaba de crearse |
| `notas` | El objeto que contiene las notas del spawner |
| `tutorial` | El `TutorialRunner` del objeto `Tutorial` |
| `menuPads` | El `MenuPads` del objeto `Flujo` |
| `spawner` | El `NoteSpawner` de la escena |
| `marcador` | El `Scoreboard` de la escena |
| `panel` | Un `PanelResultados` nuevo en el objeto `Flujo`, con `ancla` al Kit |

Y **quita el componente `ArranqueDePrueba`** de la escena: su trabajo lo hace ahora `FlujoApp`.

- [ ] **Paso 2: compilar e instalar**

```
Batería → Compilar APK
```

```bash
cd ~/Documents/code/Unity/BateriaVR
./scripts/quest.sh install
./scripts/quest.sh tutorial
```

- [ ] **Paso 3: recorrer el flujo entero**

Con el visor puesto, comprobar:

1. Arranca el tutorial, porque la marca se borró.
2. Al terminar el tutorial aparece el **menú**, con tres pads y sin kit.
3. Golpear **TOCAR** arranca la canción y los pads del menú desaparecen.
4. Golpear un pad donde estaba el menú **no hace nada**: es la tarea 1.
5. Al acabar la canción salen los **resultados**, con números y palabras.
6. **OTRA VEZ** reinicia la partida con el marcador a cero.
7. **MENÚ** vuelve al menú.

- [ ] **Paso 4: leer el log**

```bash
./scripts/quest.sh log | grep -E "FlujoApp|MenuPads"
```

Esperado: una línea `[FlujoApp] -> Estado` por cada transición, y una `[MenuPads]` por cada
opción golpeada.

- [ ] **Paso 5: marcar las actividades**

En el repositorio de documentación:

```bash
cd ~/Documents/Claude/Projects/vr-bateria-terapeutica
```

Añade a `HECHAS` en `scripts/marcar_hechas.py`, con la fecha real del día:

```python
    "II.2": ("2026-10-XX",
             "Menu principal con tres opciones, construido por Bateria -> Construir menu"),
    "II.3": ("2026-10-XX",
             "Interaccion con el controlador: los botones del menu son pads y se eligen "
             "golpeandolos con la baqueta, sin interaccion nueva que ensenar"),
    "II.6": ("2026-10-XX",
             "Pantalla de resultados con aciertos, precision y constancia, en numeros y en "
             "palabras"),
    "IT.1": ("2026-10-18",
             "Tutorial por demostracion: la punta registra el golpe y el recorrido del kit"),
    "IT.2": ("2026-10-18",
             "Paso de seguir el pulso a 60 BPM, tres aciertos de cuatro, juzgado con EcoRitmico"),
    "IT.3": ("2026-10-18",
             "Paso de las tres intensidades, verificado con HitIntensity.From"),
    "IT.4": ("2026-10-XX",
             "Flujo completo: arranca solo la primera vez, se repite con el gatillo, y al "
             "terminar entrega el turno al menu"),
    "IR.1": ("2026-10-19",
             "Legibilidad revisada midiendo el cuerpo renderizado de cada texto: Indicador "
             "0.200, JudgePopup bajado de 0.576, rotulo del tutorial subido de 0.045"),
    "IR.2": ("2026-10-19",
             "Tamano, distancia y posicion de paneles: el marcador anclado a los pads y no al "
             "objeto Kit, el panel de resultados al kit y girando solo en horizontal"),
```

Luego:

```bash
~/.pyenv/versions/redes/bin/python -I scripts/marcar_hechas.py
~/.pyenv/versions/redes/bin/python -I scripts/hitos.py --guardar
git add scripts entregables
git commit -m "chore(cronograma): cerrar las nueve de interfaz"
```

Esperado: el avance pasa de 121 a **130 de 158 (82 %)**.
