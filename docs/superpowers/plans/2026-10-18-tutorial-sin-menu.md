# Tutorial sin menú — plan de implementación

> **Para quien ejecute esto:** usa `superpowers:executing-plans` tarea por tarea. Los pasos
> llevan casilla (`- [ ]`) para ir marcando.

**Meta:** un tutorial que enseña a tocar por demostración, sin texto y sin menú, y que registra
cuántos intentos costó cada paso.

**Arquitectura:** la lógica vive en clases de C# plano —sin `MonoBehaviour`— igual que
`HitJudge`, `SessionStats` y `MusicalTime`, así que se prueba entera en EditMode sin escena ni
visor. Dos `MonoBehaviour` delgados la cablean: `Demostrador`, que empuja golpes sintéticos por
el fanout real, y `TutorialRunner`, que traduce `DrumHit` a la entrada que la lógica entiende.

**Herramientas:** Unity 6000.5.10f1 · NUnit (Unity Test Framework) · EditMode

**Spec:** `docs/superpowers/specs/2026-10-18-tutorial-sin-menu-design.md`

---

## Antes de empezar: el ensamblado

`Assets/Tests/EditMode/EditModeTests.asmdef` lleva `overrideReferences: true` y referencia
solo `Drum`. Código nuevo en una carpeta sin `.asmdef` cae en `Assembly-CSharp`, que las
pruebas **no ven**: salen doce `CS0246` diciendo que no existen clases que acabas de escribir.

Crea `Assets/Scripts/Tutorial/Tutorial.asmdef`:

```json
{
    "name": "Tutorial",
    "rootNamespace": "",
    "references": [
        "Drum",
        "Unity.XR.CoreUtils",
        "Unity.TextMeshPro"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "autoReferenced": true
}
```

Y añade `"Tutorial"` al array `references` de `EditModeTests.asmdef`.

Sin esto, la tarea 1 falla en el paso 4 con errores que parecen de código y son de
configuración, que es la peor combinación para quien no conoce el proyecto.

---

## Estructura de archivos

| Archivo | Responsabilidad |
|---|---|
| `Assets/Scripts/Tutorial/GolpeTutorial.cs` | El dato que un paso recibe: pieza, intensidad, veredicto |
| `Assets/Scripts/Tutorial/PasoTutorial.cs` | Clase base de un paso. Sin MonoBehaviour |
| `Assets/Scripts/Tutorial/PasoPrimerGolpe.cs` | `IT.1a` — cualquier golpe |
| `Assets/Scripts/Tutorial/PasoRecorrerKit.cs` | `IT.1b` — las seis piezas |
| `Assets/Scripts/Tutorial/PasoSeguirPulso.cs` | `IT.2` — 3 de 4 en Good o mejor |
| `Assets/Scripts/Tutorial/PasoIntensidades.cs` | `IT.3` — los tres niveles |
| `Assets/Scripts/Tutorial/GuionTutorial.cs` | Secuencia, intentos y la regla de los tres |
| `Assets/Scripts/Tutorial/RegistroTutorial.cs` | Vuelca el resultado a JSON |
| `Assets/Scripts/Tutorial/Demostrador.cs` | MonoBehaviour: golpes sintéticos por el fanout |
| `Assets/Scripts/Tutorial/TutorialRunner.cs` | MonoBehaviour: `DrumHitSink` que conduce todo |
| `Assets/Scripts/Drum/HapticSink.cs` | **Modificar:** ignorar los golpes que no vienen de una mano |
| `Assets/Editor/CablearTutorial.cs` | Menú que monta el tutorial en la escena |
| `Assets/Scripts/Tutorial/Tutorial.asmdef` | Ensamblado propio, que referencia `Drum` |
| `Assets/Tests/EditMode/TutorialPasosTests.cs` | Pruebas de los cuatro pasos |
| `Assets/Tests/EditMode/GuionTutorialTests.cs` | Pruebas de secuencia e intentos |

---

## Tarea 1: el dato que viaja y la clase base

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/GolpeTutorial.cs`
- Crear: `Assets/Scripts/Tutorial/PasoTutorial.cs`
- Crear: `Assets/Scripts/Tutorial/PasoPrimerGolpe.cs`
- Crear: `Assets/Tests/EditMode/TutorialPasosTests.cs`

- [ ] **Paso 1: escribir la prueba que falla**

Crea `Assets/Tests/EditMode/TutorialPasosTests.cs`:

```csharp
using NUnit.Framework;

/// Los pasos del tutorial son reglas sobre golpes: no saben de escena, de audio ni de visor,
/// y por eso se prueban sin nada de eso. Es la misma decisión que en HitJudge.
public class TutorialPasosTests
{
    static GolpeTutorial Golpe(string pieza = "Bombo",
                               int intensidad = HitIntensity.Medio,
                               HitJudge.Veredicto veredicto = HitJudge.Veredicto.Perfect)
        => new GolpeTutorial(pieza, intensidad, veredicto);

    [Test]
    public void PrimerGolpeEmpiezaIncompleto()
    {
        Assert.IsFalse(new PasoPrimerGolpe().Completo);
    }

    [Test]
    public void PrimerGolpeSeCompletaConCualquierGolpe()
    {
        var paso = new PasoPrimerGolpe();
        paso.Registrar(Golpe(pieza: "Tarola", intensidad: HitIntensity.Suave,
                             veredicto: HitJudge.Veredicto.Miss));
        Assert.IsTrue(paso.Completo, "Cualquier golpe debe bastar: el paso enseña que la punta "
                                     + "registra, no a acertar nada.");
    }

    [Test]
    public void ReiniciarDevuelveElPasoASuEstadoInicial()
    {
        var paso = new PasoPrimerGolpe();
        paso.Registrar(Golpe());
        paso.Reiniciar();
        Assert.IsFalse(paso.Completo);
    }
}
```

- [ ] **Paso 2: correr la prueba y comprobar que falla**

```bash
cd ~/Documents/code/Unity/BateriaVR
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t1.xml -logFile /tmp/t1.log
grep -a "error CS" /tmp/t1.log | head -3
```

Esperado: errores `CS0246` diciendo que no existen `GolpeTutorial`, `PasoPrimerGolpe`.

- [ ] **Paso 3: escribir el dato**

Crea `Assets/Scripts/Tutorial/GolpeTutorial.cs`:

```csharp
/// Lo que un paso del tutorial necesita saber de un golpe.
///
/// NO es un DrumHit. Un DrumHit arrastra DrumPad, Vector3 y XRNode, que obligarían a montar
/// una escena para probar una regla que es aritmética sobre tres valores. TutorialRunner hace
/// la traducción en el único sitio donde sí hay escena.
public readonly struct GolpeTutorial
{
    public readonly string Pieza;
    public readonly int Intensidad;             // HitIntensity.Suave / Medio / Fuerte
    public readonly HitJudge.Veredicto Veredicto;

    public GolpeTutorial(string pieza, int intensidad, HitJudge.Veredicto veredicto)
    {
        Pieza = pieza;
        Intensidad = intensidad;
        Veredicto = veredicto;
    }
}
```

Crea `Assets/Scripts/Tutorial/PasoTutorial.cs`:

```csharp
/// Una cosa que el tutorial enseña.
///
/// Separar Registrar de Completo es lo que permite que un paso pida un golpe, seis o tres
/// niveles distintos sin que el guion sepa de cuál se trata.
public abstract class PasoTutorial
{
    /// Clave de la actividad que cierra, para el registro.
    public abstract string Id { get; }

    /// Anota un golpe del usuario.
    public abstract void Registrar(in GolpeTutorial golpe);

    /// Si el paso ya está cumplido.
    public abstract bool Completo { get; }

    /// Vuelve al estado inicial. Se llama antes de cada intento.
    public abstract void Reiniciar();
}
```

Crea `Assets/Scripts/Tutorial/PasoPrimerGolpe.cs`:

```csharp
/// IT.1a — que la punta de la baqueta es lo que registra el golpe.
///
/// Cualquier golpe lo cumple, incluido uno flojo o fuera de tiempo. El paso no enseña a
/// acertar: enseña que golpear con la punta produce un efecto. Exigir precisión aquí mediría
/// algo que todavía no se ha explicado.
public sealed class PasoPrimerGolpe : PasoTutorial
{
    bool golpeado;

    public override string Id => "IT.1a";
    public override bool Completo => golpeado;
    public override void Registrar(in GolpeTutorial golpe) => golpeado = true;
    public override void Reiniciar() => golpeado = false;
}
```

- [ ] **Paso 4: correr la prueba y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t1.xml -logFile /tmp/t1.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t1.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`, y el total sube en 3 respecto a las 97 de ahora.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/TutorialPasosTests.cs
git commit -m "feat(tutorial): dato de golpe, clase base de paso y el primer golpe

La logica del tutorial va en C# plano, sin MonoBehaviour, igual que HitJudge y SessionStats:
asi se prueba entera en EditMode sin escena ni visor.

GolpeTutorial no es un DrumHit. Un DrumHit arrastra DrumPad, Vector3 y XRNode, que obligarian
a montar una escena para probar una regla que es aritmetica sobre tres valores.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 2: recorrer el kit (`IT.1b`)

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/PasoRecorrerKit.cs`
- Modificar: `Assets/Tests/EditMode/TutorialPasosTests.cs`

- [ ] **Paso 1: escribir las pruebas que fallan**

Añade dentro de la clase `TutorialPasosTests`:

```csharp
    static readonly string[] SeisPiezas =
        { "Bombo", "Tarola", "Tom1", "Tom2", "HiHat", "Ride" };

    [Test]
    public void RecorrerKitSeCompletaConLasSeisPiezasEnCualquierOrden()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        foreach (var p in new[] { "Ride", "Bombo", "HiHat", "Tom2", "Tarola", "Tom1" })
        {
            Assert.IsFalse(paso.Completo, "No puede estar completo antes de las seis.");
            paso.Registrar(Golpe(pieza: p));
        }
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void RecorrerKitNoDaPorBuenoRepetirLaMismaPieza()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        for (int i = 0; i < 20; i++) paso.Registrar(Golpe(pieza: "Bombo"));
        Assert.IsFalse(paso.Completo, "El paso pide cobertura del kit, no repeticion.");
    }

    [Test]
    public void RecorrerKitIgnoraUnaPiezaQueNoEsDelKit()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        foreach (var p in SeisPiezas) paso.Registrar(Golpe(pieza: p));
        paso.Registrar(Golpe(pieza: "Cencerro"));
        Assert.IsTrue(paso.Completo, "Una pieza desconocida no puede descompletar el paso.");
    }

    [Test]
    public void RecorrerKitCuentaLoQueFalta()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        paso.Registrar(Golpe(pieza: "Bombo"));
        paso.Registrar(Golpe(pieza: "Tarola"));
        Assert.AreEqual(4, paso.Faltan, "Hace falta para que la demostracion insista solo en "
                                        + "las piezas que el usuario no ha tocado.");
    }
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t2.xml -logFile /tmp/t2.log
grep -a "error CS" /tmp/t2.log | head -3
```

Esperado: `CS0246: The type or namespace name 'PasoRecorrerKit' could not be found`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/PasoRecorrerKit.cs`:

```csharp
using System.Collections.Generic;
using System.Linq;

/// IT.1b — dónde está cada pieza del kit.
///
/// Acepta cualquier orden. Imponer uno obligaría al usuario a recordar una secuencia, que es
/// memoria y no comprensión espacial: lo que el paso enseña es dónde están las piezas.
public sealed class PasoRecorrerKit : PasoTutorial
{
    readonly string[] piezas;
    readonly HashSet<string> tocadas = new HashSet<string>();

    public PasoRecorrerKit(string[] piezasDelKit)
    {
        piezas = piezasDelKit ?? new string[0];
    }

    public override string Id => "IT.1b";
    public override bool Completo => tocadas.Count >= piezas.Length && piezas.Length > 0;

    /// Cuántas piezas quedan. La demostración lo usa para insistir solo en esas.
    public int Faltan => piezas.Length - tocadas.Count;

    /// Las piezas que aún no se han tocado, en el orden del kit.
    public string[] Pendientes => piezas.Where(p => !tocadas.Contains(p)).ToArray();

    public override void Registrar(in GolpeTutorial golpe)
    {
        // Una pieza que no es del kit se ignora en silencio: no completa ni descompleta.
        // Puede venir de un pad de prueba o de un kit distinto, y en ninguno de los dos casos
        // significa que el usuario haya aprendido o desaprendido algo.
        if (System.Array.IndexOf(piezas, golpe.Pieza) >= 0)
            tocadas.Add(golpe.Pieza);
    }

    public override void Reiniciar() => tocadas.Clear();
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t2.xml -logFile /tmp/t2.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t2.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/TutorialPasosTests.cs
git commit -m "feat(tutorial): paso de recorrer el kit

Acepta cualquier orden: imponer uno obligaria a recordar una secuencia, que es memoria y no
comprension espacial. Repetir una pieza no cuenta dos veces, y una pieza ajena al kit se
ignora sin completar ni descompletar.

Pendientes expone lo que falta para que la demostracion insista solo en esas piezas.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 3: seguir el pulso (`IT.2`)

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/PasoSeguirPulso.cs`
- Modificar: `Assets/Tests/EditMode/TutorialPasosTests.cs`

- [ ] **Paso 1: escribir las pruebas que fallan**

Añade dentro de `TutorialPasosTests`:

```csharp
    [Test]
    public void SeguirPulsoSeCompletaConTresDeCuatroBuenos()
    {
        var paso = new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3);
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Perfect));
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Good));
        Assert.IsFalse(paso.Completo);
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Perfect));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void SeguirPulsoCuentaGoodComoAcierto()
    {
        var paso = new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3);
        for (int i = 0; i < 3; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Good));
        Assert.IsTrue(paso.Completo, "Good tiene que bastar: exigir Perfect mediria reflejos "
                                     + "despues de tres segundos de experiencia total.");
    }

    [Test]
    public void SeguirPulsoNoCuentaLosMiss()
    {
        var paso = new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3);
        for (int i = 0; i < 10; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        Assert.IsFalse(paso.Completo);
    }

    [Test]
    public void SeguirPulsoSeCierraAlAgotarseLasNotas()
    {
        var paso = new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3);
        for (int i = 0; i < 4; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        Assert.IsTrue(paso.NotasAgotadas, "Sin esto el intento esperaria los 8 segundos "
                                          + "enteros aunque ya no queden notas que golpear.");
        Assert.IsFalse(paso.Completo);
    }
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t3.xml -logFile /tmp/t3.log
grep -a "error CS" /tmp/t3.log | head -3
```

Esperado: `CS0246` sobre `PasoSeguirPulso`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/PasoSeguirPulso.cs`:

```csharp
/// IT.2 — seguir el pulso.
///
/// Pide tres aciertos de cuatro notas, y cuenta Good como acierto. La cuarta nota llega cuando
/// el usuario lleva tres segundos de experiencia total: exigir Perfect ahí mide reflejos, no
/// comprensión. Tres de cuatro demuestra que entendió qué se le pide, que es lo que enseña.
public sealed class PasoSeguirPulso : PasoTutorial
{
    readonly int notas;
    readonly int aciertosNecesarios;
    int registrados;
    int aciertos;

    public PasoSeguirPulso(int notas, int aciertosNecesarios)
    {
        this.notas = notas;
        this.aciertosNecesarios = aciertosNecesarios;
    }

    public override string Id => "IT.2";
    public override bool Completo => aciertos >= aciertosNecesarios;

    /// Si ya no quedan notas por golpear. El conductor lo usa para cerrar el intento sin
    /// esperar el plazo entero: quedarse ocho segundos mirando una pista que ya terminó no
    /// enseña nada y alarga el tutorial sin motivo.
    public bool NotasAgotadas => registrados >= notas;

    public override void Registrar(in GolpeTutorial golpe)
    {
        registrados++;
        if (golpe.Veredicto != HitJudge.Veredicto.Miss) aciertos++;
    }

    public override void Reiniciar()
    {
        registrados = 0;
        aciertos = 0;
    }
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t3.xml -logFile /tmp/t3.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t3.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/TutorialPasosTests.cs
git commit -m "feat(tutorial): paso de seguir el pulso

Tres aciertos de cuatro notas, con Good contando como acierto. La cuarta nota llega cuando el
usuario lleva tres segundos de experiencia total: exigir Perfect ahi mide reflejos, no
comprension.

NotasAgotadas deja cerrar el intento sin esperar el plazo entero. Quedarse ocho segundos
mirando una pista que ya termino no ensena nada.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 4: las tres intensidades (`IT.3`)

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/PasoIntensidades.cs`
- Modificar: `Assets/Tests/EditMode/TutorialPasosTests.cs`

- [ ] **Paso 1: escribir las pruebas que fallan**

Añade dentro de `TutorialPasosTests`:

```csharp
    [Test]
    public void IntensidadesExigeLosTresNiveles()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        paso.Registrar(Golpe(intensidad: HitIntensity.Medio));
        Assert.IsFalse(paso.Completo);
        paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void IntensidadesNoSeApruebaRepitiendoElMismoNivel()
    {
        var paso = new PasoIntensidades();
        for (int i = 0; i < 20; i++) paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        Assert.IsFalse(paso.Completo, "Golpear fuerte veinte veces no demuestra que se "
                                      + "controle la intensidad.");
    }

    [Test]
    public void IntensidadesAceptaLosNivelesEnCualquierOrden()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        paso.Registrar(Golpe(intensidad: HitIntensity.Medio));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void IntensidadesDiceCualFalta()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        Assert.AreEqual(HitIntensity.Medio, paso.SiguienteQueFalta,
                        "La demostracion tiene que poder pedir el nivel concreto que falta.");
    }
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t4.xml -logFile /tmp/t4.log
grep -a "error CS" /tmp/t4.log | head -3
```

Esperado: `CS0246` sobre `PasoIntensidades`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/PasoIntensidades.cs`:

```csharp
using System.Collections.Generic;

/// IT.3 — que la fuerza del golpe cambia el sonido.
///
/// Exige los tres niveles. Golpear fuerte veinte veces no demuestra control de intensidad:
/// demuestra que se puede golpear fuerte. El paso enseña el EJE, y un eje no se recorre
/// quedándose en un extremo.
///
/// La clasificación la hace HitIntensity.From, la misma que durante el juego. Si el tutorial
/// usara su propio umbral, alguien podría aprobar aquí y luego no conseguir un golpe fuerte
/// jugando.
public sealed class PasoIntensidades : PasoTutorial
{
    static readonly int[] Niveles =
        { HitIntensity.Suave, HitIntensity.Medio, HitIntensity.Fuerte };

    readonly HashSet<int> logrados = new HashSet<int>();

    public override string Id => "IT.3";
    public override bool Completo => logrados.Count >= Niveles.Length;

    /// El nivel que falta, en orden de suave a fuerte. Devuelve 0 si no falta ninguno.
    public int SiguienteQueFalta
    {
        get
        {
            foreach (var n in Niveles)
                if (!logrados.Contains(n)) return n;
            return 0;
        }
    }

    public override void Registrar(in GolpeTutorial golpe)
    {
        if (System.Array.IndexOf(Niveles, golpe.Intensidad) >= 0)
            logrados.Add(golpe.Intensidad);
    }

    public override void Reiniciar() => logrados.Clear();
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t4.xml -logFile /tmp/t4.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t4.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Con esto los cuatro pasos están probados: 97 + 16 = 113.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/TutorialPasosTests.cs
git commit -m "feat(tutorial): paso de las tres intensidades

Exige los tres niveles. Golpear fuerte veinte veces no demuestra control de intensidad:
demuestra que se puede golpear fuerte. El paso ensena el EJE, y un eje no se recorre
quedandose en un extremo.

SiguienteQueFalta deja que la demostracion pida el nivel concreto que el usuario no ha
conseguido todavia.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 5: el guion — secuencia, intentos y la regla de los tres

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/GuionTutorial.cs`
- Crear: `Assets/Tests/EditMode/GuionTutorialTests.cs`

- [ ] **Paso 1: escribir las pruebas que fallan**

Crea `Assets/Tests/EditMode/GuionTutorialTests.cs`:

```csharp
using NUnit.Framework;

/// El guion conduce la secuencia y cuenta los intentos. No sabe de pads ni de audio: recibe
/// golpes ya traducidos y avisos de que venció el plazo.
public class GuionTutorialTests
{
    /// Paso de mentira, para probar el guion sin arrastrar las reglas de los pasos reales.
    sealed class PasoFalso : PasoTutorial
    {
        readonly string id;
        public PasoFalso(string id) { this.id = id; }
        public bool Listo;
        public override string Id => id;
        public override bool Completo => Listo;
        public override void Registrar(in GolpeTutorial golpe) { }
        public override void Reiniciar() { Listo = false; }
    }

    static GolpeTutorial Golpe()
        => new GolpeTutorial("Bombo", HitIntensity.Medio, HitJudge.Veredicto.Perfect);

    [Test]
    public void ArrancaEnElPrimerPaso()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a, new PasoFalso("B") });
        Assert.AreSame(a, guion.PasoActual);
        Assert.IsFalse(guion.Terminado);
    }

    [Test]
    public void AlCompletarseUnPasoAvanzaAlSiguiente()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });
        a.Listo = true;
        guion.Registrar(Golpe());
        Assert.AreSame(b, guion.PasoActual);
    }

    [Test]
    public void AlCompletarseElUltimoPasoTermina()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a });
        a.Listo = true;
        guion.Registrar(Golpe());
        Assert.IsTrue(guion.Terminado);
    }

    [Test]
    public void TresPlazosVencidosAvanzanIgual()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });
        guion.VencioElPlazo();
        Assert.AreSame(a, guion.PasoActual, "Al primer fallo se vuelve a demostrar.");
        guion.VencioElPlazo();
        Assert.AreSame(a, guion.PasoActual);
        guion.VencioElPlazo();
        Assert.AreSame(b, guion.PasoActual,
                       "Al tercero avanza igual: un tutorial que bloquea convierte una prueba "
                       + "con usuarios en una sesion de frustracion.");
    }

    [Test]
    public void GolpearMalNoConsumeIntentos()
    {
        var guion = new GuionTutorial(new PasoTutorial[] { new PasoFalso("A") });
        for (int i = 0; i < 50; i++) guion.Registrar(Golpe());
        Assert.AreEqual(1, guion.IntentoActual,
                        "Solo el reloj gasta intentos. Probar cosas es como se aprende en "
                        + "realidad virtual, y penalizar la exploracion ensena a no explorar.");
    }

    [Test]
    public void CadaIntentoReiniciaElPaso()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a, new PasoFalso("B") });
        a.Listo = true;
        guion.VencioElPlazo();
        Assert.IsFalse(a.Listo, "Sin reiniciar, el progreso a medias del intento anterior "
                                + "contaria para el siguiente.");
    }

    [Test]
    public void ElResultadoRegistraIntentosYSiSeLogro()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });

        guion.VencioElPlazo();          // intento 1 de A falla
        a.Listo = true;
        guion.Registrar(Golpe());       // A se logra en el intento 2

        guion.VencioElPlazo();
        guion.VencioElPlazo();
        guion.VencioElPlazo();          // B agota los tres

        var r = guion.Resultados;
        Assert.AreEqual(2, r.Length);
        Assert.AreEqual("A", r[0].Id);
        Assert.AreEqual(2, r[0].Intentos);
        Assert.IsTrue(r[0].Logrado);
        Assert.AreEqual("B", r[1].Id);
        Assert.AreEqual(3, r[1].Intentos);
        Assert.IsFalse(r[1].Logrado);
    }

    [Test]
    public void UnGuionVacioEstaTerminadoDesdeElPrincipio()
    {
        var guion = new GuionTutorial(new PasoTutorial[0]);
        Assert.IsTrue(guion.Terminado);
        Assert.IsNull(guion.PasoActual);
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t5.xml -logFile /tmp/t5.log
grep -a "error CS" /tmp/t5.log | head -3
```

Esperado: `CS0246` sobre `GuionTutorial`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/GuionTutorial.cs`:

```csharp
using System.Collections.Generic;

/// Conduce la secuencia de pasos y cuenta los intentos.
///
/// No sabe de pads, de audio ni de escena: recibe golpes ya traducidos y avisos de que venció
/// el plazo. Por eso se prueba entero sin montar nada.
public sealed class GuionTutorial
{
    /// Lo que costó un paso. Es la evidencia de la medida de éxito 6.
    public struct Resultado
    {
        public string Id;
        public int Intentos;
        public bool Logrado;
    }

    readonly PasoTutorial[] pasos;
    readonly int intentosMaximos;
    readonly List<Resultado> resultados = new List<Resultado>();

    int indice;
    int intento = 1;

    public GuionTutorial(PasoTutorial[] pasos, int intentosMaximos = 3)
    {
        this.pasos = pasos ?? new PasoTutorial[0];
        this.intentosMaximos = intentosMaximos < 1 ? 1 : intentosMaximos;
    }

    public PasoTutorial PasoActual => Terminado ? null : pasos[indice];
    public bool Terminado => indice >= pasos.Length;

    /// Qué intento del paso actual se está jugando, empezando en 1.
    public int IntentoActual => intento;

    public Resultado[] Resultados => resultados.ToArray();

    /// Se dispara al cambiar de paso o al terminar. El conductor lo usa para demostrar.
    public event System.Action<PasoTutorial> PasoCambiado;

    public void Registrar(in GolpeTutorial golpe)
    {
        if (Terminado) return;

        pasos[indice].Registrar(golpe);

        // Golpear mal NO gasta intentos: solo el reloj los gasta.
        if (pasos[indice].Completo) Cerrar(logrado: true);
    }

    /// Venció el plazo del intento sin que el paso se completara.
    public void VencioElPlazo()
    {
        if (Terminado) return;

        if (intento >= intentosMaximos)
        {
            Cerrar(logrado: false);
            return;
        }

        intento++;
        // Reiniciar es imprescindible: sin ello, el progreso a medias del intento anterior
        // contaría para el siguiente y el conteo dejaría de medir nada.
        pasos[indice].Reiniciar();
        PasoCambiado?.Invoke(pasos[indice]);
    }

    void Cerrar(bool logrado)
    {
        resultados.Add(new Resultado
        {
            Id = pasos[indice].Id,
            Intentos = intento,
            Logrado = logrado,
        });

        indice++;
        intento = 1;
        if (!Terminado) pasos[indice].Reiniciar();
        PasoCambiado?.Invoke(Terminado ? null : pasos[indice]);
    }
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t5.xml -logFile /tmp/t5.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t5.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Total 113 + 8 = 121.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/GuionTutorialTests.cs
git commit -m "feat(tutorial): guion con secuencia, intentos y la regla de los tres

Tres plazos vencidos avanzan igual: un tutorial que bloquea convierte una prueba con usuarios
en una sesion de frustracion, y alguien atascado en el paso dos no produce ningun dato util.

GOLPEAR MAL NO CONSUME INTENTOS. Solo el reloj los gasta. Probar cosas es como se aprende en
realidad virtual, y penalizar la exploracion ensena a no explorar.

Cada intento reinicia el paso: sin eso, el progreso a medias del intento anterior contaria
para el siguiente y el conteo dejaria de medir nada.

Resultados lleva intentos y si se logro, que es la evidencia de la medida de exito 6.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 6: el eco rítmico — que `IT.2` mida ritmo de verdad

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/EcoRitmico.cs`
- Crear: `Assets/Tests/EditMode/EcoRitmicoTests.cs`

**Por qué existe esta tarea.** `PasoSeguirPulso` cuenta como acierto todo lo que no sea `Miss`,
así que depende por completo de que alguien le pase un veredicto real. Sin esta pieza, el
conductor pasaría siempre `Perfect` y el paso dejaría de medir ritmo: mediría que el usuario
golpeó tres veces.

La idea es un eco: la demostración toca cuatro golpes separados un segundo, y se espera que el
usuario los repita un compás después, en los mismos instantes desplazados.

- [ ] **Paso 1: escribir las pruebas que fallan**

Crea `Assets/Tests/EditMode/EcoRitmicoTests.cs`:

```csharp
using NUnit.Framework;

/// El eco juzga un golpe contra los instantes en que se le esperaba. Es aritmetica sobre
/// numeros: no sabe de audio ni de escena.
public class EcoRitmicoTests
{
    static EcoRitmico Eco() => new EcoRitmico(new[] { 10.0, 11.0, 12.0, 13.0 },
                                              ventanaPerfectMs: 25.0, ventanaGoodMs: 60.0);

    [Test]
    public void EnElInstanteExactoEsPerfect()
    {
        Assert.AreEqual(HitJudge.Veredicto.Perfect, Eco().Juzgar(11.0));
    }

    [Test]
    public void ElegirElInstanteMasCercanoYNoElPrimero()
    {
        // 12.010 esta a 10 ms del tercer golpe y a mas de un segundo del primero.
        Assert.AreEqual(HitJudge.Veredicto.Perfect, Eco().Juzgar(12.010),
                        "Juzgar siempre contra el primero daria Miss a un golpe perfecto.");
    }

    [Test]
    public void FueraDeLaVentanaAnchaEsMiss()
    {
        Assert.AreEqual(HitJudge.Veredicto.Miss, Eco().Juzgar(11.500));
    }

    [Test]
    public void AdelantarseTambienCuenta()
    {
        Assert.AreEqual(HitJudge.Veredicto.Good, Eco().Juzgar(10.960),
                        "Los jugadores se adelantan sistematicamente. Una ventana que solo "
                        + "perdonara el retraso castigaria el error humano mas comun.");
    }

    [Test]
    public void CadaInstanteSeConsumeUnaSolaVez()
    {
        var eco = Eco();
        Assert.AreEqual(HitJudge.Veredicto.Perfect, eco.Juzgar(11.0));
        Assert.AreEqual(HitJudge.Veredicto.Miss, eco.Juzgar(11.0),
                        "Sin consumir, golpear cuatro veces seguidas sobre una sola nota "
                        + "aprobaria el paso entero.");
    }

    [Test]
    public void SinInstantesTodoEsMiss()
    {
        var eco = new EcoRitmico(new double[0], 25.0, 60.0);
        Assert.AreEqual(HitJudge.Veredicto.Miss, eco.Juzgar(11.0));
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
cd ~/Documents/code/Unity/BateriaVR
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t6.xml -logFile /tmp/t6.log
grep -a "error CS" /tmp/t6.log | head -3
```

Esperado: `CS0246` sobre `EcoRitmico`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/EcoRitmico.cs`:

```csharp
/// Juzga un golpe contra los instantes en que se le esperaba.
///
/// Existe porque PasoSeguirPulso cuenta como acierto todo lo que no sea Miss: sin alguien que
/// produzca veredictos reales, el paso mediria que el usuario golpeo tres veces, no que
/// siguiera el pulso.
///
/// Los instantes van en tiempo DSP, el mismo reloj en el que viene DrumHit.ImpactDsp. Mezclar
/// relojes aqui meteria justo la incertidumbre que el hito Go/No-Go de latencia vino a
/// eliminar.
public sealed class EcoRitmico
{
    readonly double[] esperados;
    readonly bool[] usados;
    readonly double ventanaPerfectMs;
    readonly double ventanaGoodMs;

    public EcoRitmico(double[] instantesEsperados, double ventanaPerfectMs, double ventanaGoodMs)
    {
        esperados = instantesEsperados ?? new double[0];
        usados = new bool[esperados.Length];
        this.ventanaPerfectMs = ventanaPerfectMs;
        this.ventanaGoodMs = ventanaGoodMs;
    }

    /// Veredicto del golpe, consumiendo el instante que empareja.
    public HitJudge.Veredicto Juzgar(double instanteDsp)
    {
        int mejor = -1;
        double mejorDesfase = 0.0;

        for (int i = 0; i < esperados.Length; i++)
        {
            if (usados[i]) continue;
            double d = (instanteDsp - esperados[i]) * 1000.0;
            if (mejor < 0 || System.Math.Abs(d) < System.Math.Abs(mejorDesfase))
            {
                mejor = i;
                mejorDesfase = d;
            }
        }

        if (mejor < 0) return HitJudge.Veredicto.Miss;

        var v = HitJudge.Juzgar(mejorDesfase, ventanaPerfectMs, ventanaGoodMs);

        // El instante se consume solo si acertó. Un Miss no lo gasta: el usuario puede haber
        // golpeado a destiempo entre dos notas y todavía tener opción a las dos. Golpear
        // cuatro veces sobre una sola nota tampoco aprueba el paso, porque esos sí aciertan
        // y sí consumen.
        if (v != HitJudge.Veredicto.Miss) usados[mejor] = true;
        return v;
    }
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t6.xml -logFile /tmp/t6.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t6.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Total 121 + 6 = 127.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial/EcoRitmico.cs Assets/Tests/EditMode/EcoRitmicoTests.cs
git commit -m "feat(tutorial): eco ritmico para que IT.2 mida ritmo de verdad

PasoSeguirPulso cuenta como acierto todo lo que no sea Miss, asi que depende de que alguien le
pase veredictos reales. Sin esta pieza el conductor pasaria siempre Perfect y el paso mediria
que el usuario golpeo tres veces, no que siguiera el pulso.

Empareja con el instante MAS CERCANO, no con el primero: juzgar siempre contra el primero
daria Miss a un golpe perfecto sobre la tercera nota.

Cada instante se consume una sola vez. Sin eso, golpear cuatro veces seguidas sobre una sola
nota aprobaria el paso entero.

Los instantes van en tiempo DSP, el mismo reloj de DrumHit.ImpactDsp: mezclar relojes aqui
meteria justo la incertidumbre que el hito Go/No-Go de latencia vino a eliminar.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 7: el plazo del intento

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/PlazoDeIntento.cs`
- Crear: `Assets/Tests/EditMode/PlazoDeIntentoTests.cs`

**Por qué existe esta tarea.** El spec exige una prueba de que **el plazo no se reinicia al
golpear**, y si el reloj vive dentro de una corrutina no hay forma de probarlo en EditMode.
Sacarlo a una clase que recibe el tiempo transcurrido lo vuelve comprobable sin visor.

- [ ] **Paso 1: escribir las pruebas que fallan**

Crea `Assets/Tests/EditMode/PlazoDeIntentoTests.cs`:

```csharp
using NUnit.Framework;

/// El plazo de un intento. Recibe el tiempo transcurrido en vez de leer el reloj, que es lo
/// que lo hace comprobable sin visor.
public class PlazoDeIntentoTests
{
    [Test]
    public void NoVenceAntesDeTiempo()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(7.9f);
        Assert.IsFalse(plazo.Vencido);
    }

    [Test]
    public void VenceAlCumplirse()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(8f);
        Assert.IsTrue(plazo.Vencido);
    }

    [Test]
    public void GolpearNoLoReinicia()
    {
        var plazo = new PlazoDeIntento(8f);
        for (int i = 0; i < 16; i++)
        {
            plazo.Avanzar(0.5f);
            plazo.Golpe();          // el usuario machaca pads equivocados
        }
        Assert.IsTrue(plazo.Vencido,
                      "Si golpear reiniciara el plazo, quien no ha entendido y va machacando "
                      + "no agotaria nunca los tres intentos y se quedaria atrapado, que es "
                      + "justo lo que la regla de los tres viene a impedir.");
    }

    [Test]
    public void ReiniciarLoDevuelveAlPrincipio()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(8f);
        plazo.Reiniciar();
        Assert.IsFalse(plazo.Vencido);
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t7.xml -logFile /tmp/t7.log
grep -a "error CS" /tmp/t7.log | head -3
```

Esperado: `CS0246` sobre `PlazoDeIntento`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/PlazoDeIntento.cs`:

```csharp
/// El reloj de un intento del tutorial.
///
/// Recibe el tiempo transcurrido en vez de leerlo del motor. Es lo que permite probar sin
/// visor la regla que mas importa aqui: que GOLPEAR NO REINICIA EL PLAZO.
///
/// Golpe() existe aunque no haga nada con el reloj. Tenerlo explicito deja constancia de que
/// la decision fue deliberada y no un olvido: quien lea esto ve que los golpes llegan y que a
/// proposito no tocan el plazo.
public sealed class PlazoDeIntento
{
    readonly float duracion;
    float transcurrido;

    public PlazoDeIntento(float duracionSegundos)
    {
        duracion = duracionSegundos;
    }

    public bool Vencido => transcurrido >= duracion;

    public void Avanzar(float deltaSegundos) => transcurrido += deltaSegundos;

    /// El usuario golpeo. NO reinicia el plazo, a proposito.
    public void Golpe() { }

    public void Reiniciar() => transcurrido = 0f;
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t7.xml -logFile /tmp/t7.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t7.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Total 127 + 4 = 131.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial/PlazoDeIntento.cs Assets/Tests/EditMode/PlazoDeIntentoTests.cs
git commit -m "feat(tutorial): plazo del intento, comprobable sin visor

El spec exige una prueba de que el plazo NO se reinicia al golpear, y un reloj dentro de una
corrutina no se puede probar en EditMode. Sacarlo a una clase que recibe el tiempo transcurrido
lo vuelve comprobable.

Golpe() existe aunque no haga nada con el reloj: tenerlo explicito deja constancia de que la
decision fue deliberada y no un olvido.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 8: el háptico no debe vibrar en las demostraciones

**Archivos:**
- Modificar: `Assets/Scripts/Drum/HapticSink.cs`
- Crear: `Assets/Tests/EditMode/HapticSinkTests.cs`

- [ ] **Paso 1: escribir la prueba que falla**

Crea `Assets/Tests/EditMode/HapticSinkTests.cs`:

```csharp
using NUnit.Framework;
using UnityEngine.XR;

/// El háptico solo puede responder a golpes que vengan de una mano.
public class HapticSinkTests
{
    [Test]
    public void LasManosSiProducenHaptico()
    {
        Assert.IsTrue(HapticSink.VieneDeUnaMano(XRNode.LeftHand));
        Assert.IsTrue(HapticSink.VieneDeUnaMano(XRNode.RightHand));
    }

    [Test]
    public void LaCabezaNoProduceHaptico()
    {
        Assert.IsFalse(HapticSink.VieneDeUnaMano(XRNode.Head),
                       "Las demostraciones del tutorial se marcan con XRNode.Head. Si "
                       + "vibraran, el usuario sentiria que ha golpeado el y la demostracion "
                       + "dejaria de distinguirse de su propio turno.");
    }
}
```

- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t6.xml -logFile /tmp/t6.log
grep -a "error CS" /tmp/t6.log | head -3
```

Esperado: `CS0117: 'HapticSink' does not contain a definition for 'VieneDeUnaMano'`.

- [ ] **Paso 3: modificar `HapticSink`**

En `Assets/Scripts/Drum/HapticSink.cs`, sustituye el cuerpo de `Handle` y añade el predicado:

```csharp
    /// Si un golpe viene de una mano del jugador.
    ///
    /// Las demostraciones del tutorial se marcan con XRNode.Head precisamente para que este
    /// predicado las descarte: si el control vibrara durante una demostración, el usuario
    /// sentiría que ha golpeado él y la demostración dejaría de distinguirse de su turno.
    public static bool VieneDeUnaMano(XRNode nodo)
        => nodo == XRNode.LeftHand || nodo == XRNode.RightHand;

    public override void Handle(in DrumHit hit)
    {
        if (!VieneDeUnaMano(hit.Hand)) return;

        pending.Add(new Pending
        {
            Dsp       = hit.ImpactDsp,
            Amplitude = Mathf.Clamp01(hit.Velocity / velocityForFullAmplitude),
            Hand      = hit.Hand,
        });
    }
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t6.xml -logFile /tmp/t6.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t6.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Total 131 + 2 = 133.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Drum/HapticSink.cs Assets/Tests/EditMode/HapticSinkTests.cs
git commit -m "fix(haptico): ignorar los golpes que no vienen de una mano

Las demostraciones del tutorial son DrumHit sinteticos marcados con XRNode.Head. Sin este
filtro el control vibraria durante la demostracion, el usuario sentiria que ha golpeado el y
la demostracion dejaria de distinguirse de su propio turno.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 9: el registro en JSON

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/RegistroTutorial.cs`
- Modificar: `Assets/Tests/EditMode/GuionTutorialTests.cs`

- [ ] **Paso 1: escribir la prueba que falla**

Añade dentro de `GuionTutorialTests`:

```csharp
    [Test]
    public void ElRegistroLlevaCadaPasoConSusIntentos()
    {
        var resultados = new[]
        {
            new GuionTutorial.Resultado { Id = "IT.1a", Intentos = 1, Logrado = true },
            new GuionTutorial.Resultado { Id = "IT.3",  Intentos = 3, Logrado = false },
        };
        var v = RegistroTutorial.Construir(resultados, new[] { 6.4f, 37.9f }, completado: true);

        Assert.AreEqual(2, v.pasos.Length);
        Assert.AreEqual("IT.1a", v.pasos[0].id);
        Assert.AreEqual(1, v.pasos[0].intentos);
        Assert.AreEqual(6.4f, v.pasos[0].segundos, 0.001f);
        Assert.IsFalse(v.pasos[1].logrado);
        Assert.AreEqual(44.3f, v.segundosTotales, 0.001f,
                        "El total tiene que salir de la suma, no de un reloj aparte que "
                        + "podria discrepar de los tramos.");
    }

    [Test]
    public void ElRegistroToleraQueFaltenTiempos()
    {
        var resultados = new[]
        {
            new GuionTutorial.Resultado { Id = "IT.1a", Intentos = 1, Logrado = true },
        };
        var v = RegistroTutorial.Construir(resultados, new float[0], completado: false);
        Assert.AreEqual(1, v.pasos.Length);
        Assert.AreEqual(0f, v.pasos[0].segundos, 0.001f,
                        "Un tiempo que falta vale cero, no revienta: el registro no puede "
                        + "perderse entero porque falte un dato secundario.");
    }
```


- [ ] **Paso 2: correr y comprobar que falla**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t7.xml -logFile /tmp/t7.log
grep -a "error CS" /tmp/t7.log | head -3
```

Esperado: `CS0246` sobre `RegistroTutorial`.

- [ ] **Paso 3: escribir la implementación**

Crea `Assets/Scripts/Tutorial/RegistroTutorial.cs`:

```csharp
using System.IO;
using UnityEngine;

/// Vuelca lo que costó el tutorial. ES LA EVIDENCIA DE LA MEDIDA DE ÉXITO 6.
///
/// La carta sponsor pide que un usuario sin experiencia previa comprenda el uso sin
/// instrucción escrita. Si la mayoría de los participantes pasa cada paso a la primera, eso lo
/// demuestra; si un paso concreto cuesta tres intentos a todo el mundo, señala exactamente qué
/// no se entiende. Sin este archivo, la medida 6 se cerraría con una opinión.
public static class RegistroTutorial
{
    [System.Serializable]
    public struct PasoVolcado
    {
        public string id;
        public int intentos;
        public float segundos;
        public bool logrado;
    }

    [System.Serializable]
    public class Volcado
    {
        public bool completado;
        public float segundosTotales;
        public PasoVolcado[] pasos;
    }

    public static Volcado Construir(GuionTutorial.Resultado[] resultados,
                                    float[] segundosPorPaso,
                                    bool completado)
    {
        var pasos = new PasoVolcado[resultados.Length];
        float total = 0f;

        for (int i = 0; i < resultados.Length; i++)
        {
            // Un tiempo que falta vale cero en vez de reventar: el registro no puede perderse
            // entero porque falte un dato secundario.
            float s = (segundosPorPaso != null && i < segundosPorPaso.Length)
                      ? segundosPorPaso[i] : 0f;
            total += s;

            pasos[i] = new PasoVolcado
            {
                id = resultados[i].Id,
                intentos = resultados[i].Intentos,
                segundos = s,
                logrado = resultados[i].Logrado,
            };
        }

        return new Volcado
        {
            completado = completado,
            // El total sale de la suma, no de un reloj aparte que podría discrepar.
            segundosTotales = total,
            pasos = pasos,
        };
    }

    /// Escribe el volcado y devuelve la ruta. Devuelve null si no se pudo escribir.
    public static string Escribir(Volcado v)
    {
        try
        {
            string ruta = Path.Combine(Application.persistentDataPath,
                $"tutorial_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.WriteAllText(ruta, JsonUtility.ToJson(v, true));
            return ruta;
        }
        catch (IOException e)
        {
            Debug.LogError($"[RegistroTutorial] No pude escribir el registro: {e.Message}");
            return null;
        }
    }
}
```

- [ ] **Paso 4: correr y comprobar que pasa**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t7.xml -logFile /tmp/t7.log
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t7.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: `fallidas 0`. Total 133 + 2 = 135.

- [ ] **Paso 5: commit**

```bash
git add Assets/Scripts/Tutorial Assets/Tests/EditMode/GuionTutorialTests.cs
git commit -m "feat(tutorial): registro en JSON de intentos y tiempo por paso

Es la evidencia de la medida de exito 6. Si la mayoria de participantes pasa cada paso a la
primera, eso demuestra que se comprende sin instruccion escrita; si un paso cuesta tres
intentos a todos, senala exactamente que no se entiende. Sin este archivo, la medida 6 se
cerraria con una opinion.

El total sale de la suma de los tramos, no de un reloj aparte que podria discrepar. Un tiempo
que falta vale cero en vez de reventar: el registro no puede perderse entero porque falte un
dato secundario.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 10: el demostrador

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/Demostrador.cs`

No lleva pruebas de EditMode: su único trabajo es empujar un `DrumHit` por un `DrumHitFanout`
de la escena, y eso solo se comprueba de verdad con el visor puesto. La parte comprobable —que
el háptico lo ignore— ya quedó cubierta en la tarea 8.

- [ ] **Paso 1: escribir el demostrador**

Crea `Assets/Scripts/Tutorial/Demostrador.cs`:

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.XR;

/// Produce las demostraciones del tutorial.
///
/// NO dibuja ni suena por su cuenta: construye un DrumHit y lo pasa por el MISMO fanout que
/// recorre un golpe del jugador. Tres consecuencias, y las tres importan:
///
///   1. Suena, se ilumina y responde exactamente igual que al jugar, así que lo que el usuario
///      aprende ES lo que va a hacer.
///   2. La demostración no puede desincronizarse del juego, porque no hay copia que mantener.
///      Un tutorial que enseña algo que el juego ya no hace es peor que no tener tutorial.
///   3. Marcar XRNode.Head hace que HapticSink lo ignore. Si vibrara, el usuario sentiría que
///      ha golpeado él.
public sealed class Demostrador : MonoBehaviour
{
    [SerializeField, Tooltip("El fanout por el que viajan los golpes reales.")]
    DrumHitFanout fanout;

    [SerializeField, Tooltip("Margen sobre dspTime al agendar, en segundos. La voz se agenda, " +
                             "no se dispara: es la misma regla que el resto del proyecto.")]
    double margen = 0.05;

    [SerializeField, Tooltip("Velocidad en m/s de cada intensidad, de suave a fuerte. Tienen " +
                             "que caer a cada lado de los umbrales del pad o la demostración " +
                             "sonaría con una intensidad distinta de la que pretende enseñar.")]
    float[] velocidades = { 0.6f, 1.8f, 3.6f };

    void Awake()
    {
        if (fanout == null)
            Debug.LogError($"[Demostrador] '{name}' no tiene fanout: las demostraciones no " +
                           "sonarian ni se verian, y no habria ningun aviso al ocurrir.", this);
    }

    /// Un golpe demostrativo sobre un pad, con la intensidad pedida.
    ///
    /// Devuelve el instante DSP en que sonará. El paso del pulso lo necesita para saber
    /// cuándo esperar al usuario: sin ese dato tendría que suponerlo, y suponer el instante
    /// es justo lo que mete deriva en una medición de ritmo.
    public double Golpear(DrumPad pad, int intensidad)
    {
        if (fanout == null || pad == null) return 0.0;

        int i = Mathf.Clamp(intensidad - 1, 0, velocidades.Length - 1);
        float v = velocidades[i];

        double cuando = AudioSettings.dspTime + margen;
        var hit = new DrumHit(pad, v, cuando, pad.Center, XRNode.Head, intensidad);
        fanout.Handle(hit);
        return cuando;
    }

    /// Varios pads seguidos, con una separación en segundos entre golpes.
    public IEnumerator Secuencia(DrumPad[] pads, float separacion, int intensidad)
    {
        if (pads == null) yield break;

        foreach (var p in pads)
        {
            Golpear(p, intensidad);
            yield return new WaitForSeconds(separacion);
        }
    }
}
```

- [ ] **Paso 2: compilar**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t8.xml -logFile /tmp/t8.log
grep -ac "error CS" /tmp/t8.log
```

Esperado: `0`.

- [ ] **Paso 3: commit**

```bash
git add Assets/Scripts/Tutorial/Demostrador.cs
git commit -m "feat(tutorial): demostrador por golpes sinteticos

No dibuja ni suena por su cuenta: construye un DrumHit y lo pasa por el MISMO fanout que
recorre un golpe del jugador. Asi suena e ilumina exactamente igual que jugar, y no puede
desincronizarse del juego porque no hay copia que mantener.

XRNode.Head hace que HapticSink lo ignore: si vibrara, el usuario sentiria que ha golpeado el.

Las velocidades de cada intensidad son configurables porque tienen que caer a cada lado de los
umbrales del pad; si no, la demostracion sonaria con una intensidad distinta de la que
pretende ensenar.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 11: el conductor en escena

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/TutorialRunner.cs`

- [ ] **Paso 1: escribir el conductor**

Crea `Assets/Scripts/Tutorial/TutorialRunner.cs`:

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Conduce el tutorial dentro de la escena.
///
/// Es un DrumHitSink: se enchufa al flujo de golpes que ya existe en vez de duplicarlo.
/// Mientras está activo recibe los golpes del jugador; al terminar se aparta.
///
/// Traduce DrumHit a GolpeTutorial. Es el único sitio donde hay escena, y por eso el único que
/// necesita saber de pads.
public sealed class TutorialRunner : DrumHitSink
{
    [SerializeField] Demostrador demostrador;
    [SerializeField] DrumPad[] pads;

    [SerializeField, Tooltip("Ventanas de juicio para el paso del pulso, en milisegundos. " +
                             "Son las mismas que usa el juego: si el tutorial aprobara con " +
                             "una ventana mas ancha, alguien pasaria aqui y fallaria alli.")]
    double ventanaPerfectMs = 25.0, ventanaGoodMs = 60.0;

    [SerializeField, Tooltip("Pad sobre el que se enseña el pulso y la intensidad. El bombo " +
                             "es el más grande y el más fácil de acertar sin práctica.")]
    DrumPad padDeEnsayo;

    [SerializeField, Tooltip("Segundos que dura un intento, contados desde que acaba la " +
                             "demostración. NO se reinicia al golpear: si lo hiciera, quien " +
                             "machaca pads equivocados no agotaria nunca los tres intentos.")]
    float plazoDeIntento = 8f;

    [SerializeField, Tooltip("Separación entre golpes al demostrar el kit, en segundos.")]
    float separacionDemo = 0.6f;

    GuionTutorial guion;
    EcoRitmico eco;
    readonly List<float> segundosPorPaso = new List<float>();
    float inicioDelPaso;
    Coroutine enCurso;

    public bool Activo => guion != null && !guion.Terminado;
    public event System.Action Terminado;

    /// Arranca el tutorial. Lo llama quien decide que toca verlo.
    public void Comenzar()
    {
        var nombres = new string[pads.Length];
        for (int i = 0; i < pads.Length; i++) nombres[i] = pads[i].NombrePieza;

        guion = new GuionTutorial(new PasoTutorial[]
        {
            new PasoPrimerGolpe(),
            new PasoRecorrerKit(nombres),
            new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3),
            new PasoIntensidades(),
        });

        segundosPorPaso.Clear();
        guion.PasoCambiado += AlCambiarDePaso;
        AlCambiarDePaso(guion.PasoActual);
    }

    public override void Handle(in DrumHit hit)
    {
        if (!Activo) return;

        // El veredicto solo lo mira el paso del pulso, y ahi tiene que ser REAL: si siempre se
        // pasara Perfect, PasoSeguirPulso —que cuenta como acierto todo lo que no sea Miss—
        // aprobaria con tres golpes cualesquiera y dejaria de medir ritmo.
        var veredicto = eco != null
            ? eco.Juzgar(hit.ImpactDsp)
            : HitJudge.Veredicto.Perfect;

        guion.Registrar(new GolpeTutorial(hit.Pad.NombrePieza, hit.Intensidad, veredicto));
    }

    void AlCambiarDePaso(PasoTutorial paso)
    {
        if (enCurso != null) StopCoroutine(enCurso);

        if (paso == null)
        {
            Cerrar();
            return;
        }

        inicioDelPaso = Time.unscaledTime;
        enCurso = StartCoroutine(DemostrarYEsperar(paso));
    }

    IEnumerator DemostrarYEsperar(PasoTutorial paso)
    {
        yield return Demostrar(paso);

        // El plazo corre pase lo que pase. Que no se reinicie al golpear es deliberado: si se
        // reiniciara, alguien que no ha entendido y va machacando pads equivocados no agotaria
        // nunca los tres intentos y se quedaria atrapado.
        var plazo = new PlazoDeIntento(plazoDeIntento);
        while (!plazo.Vencido)
        {
            if (!Activo || guion.PasoActual != paso) yield break;   // lo completó
            if (paso is PasoSeguirPulso pulso && pulso.NotasAgotadas) break;
            plazo.Avanzar(Time.unscaledDeltaTime);
            yield return null;
        }

        if (Activo && guion.PasoActual == paso)
        {
            RegistrarTiempo();
            guion.VencioElPlazo();
        }
    }

    IEnumerator Demostrar(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:
                eco = null;      // fuera del paso del pulso no se juzga el tiempo
                demostrador.Golpear(padDeEnsayo, HitIntensity.Medio);
                yield return new WaitForSeconds(1.0f);
                break;

            case PasoRecorrerKit kit:
                eco = null;
                // Insiste solo en las piezas que faltan: repetir las ya tocadas alarga la
                // demostración sin enseñar nada nuevo.
                var faltan = kit.Pendientes;
                var objetivo = new List<DrumPad>();
                foreach (var p in pads)
                    if (System.Array.IndexOf(faltan, p.NombrePieza) >= 0) objetivo.Add(p);
                yield return demostrador.Secuencia(objetivo.ToArray(), separacionDemo,
                                                   HitIntensity.Medio);
                break;

            case PasoSeguirPulso _:
            {
                // Cuatro golpes a 60 BPM: un segundo entre cada uno. Es el tempo al que
                // desciende el protocolo del acta, y es lento a propósito.
                //
                // Se ANOTA cuándo suena cada uno y se espera al usuario un compás después, en
                // los mismos instantes desplazados cuatro segundos. Es un eco: la demostración
                // marca el patrón y el usuario lo repite.
                const double Segundo = 1.0;
                const double Compas = 4.0;

                // Se anota el instante REAL que devuelve Golpear, no uno calculado: suponer
                // el instante metería en la medición de ritmo justo la deriva que la medición
                // busca.
                var esperados = new double[4];
                for (int i = 0; i < 4; i++)
                {
                    esperados[i] = demostrador.Golpear(padDeEnsayo, HitIntensity.Medio) + Compas;
                    yield return new WaitForSeconds((float)Segundo);
                }

                eco = new EcoRitmico(esperados, ventanaPerfectMs, ventanaGoodMs);
                break;
            }

            case PasoIntensidades intensidades:
                eco = null;
                int nivel = intensidades.SiguienteQueFalta;
                if (nivel == 0) nivel = HitIntensity.Suave;
                demostrador.Golpear(padDeEnsayo, nivel);
                yield return new WaitForSeconds(1.0f);
                break;
        }
    }

    void RegistrarTiempo() => segundosPorPaso.Add(Time.unscaledTime - inicioDelPaso);

    void Cerrar()
    {
        RegistrarTiempo();
        var v = RegistroTutorial.Construir(guion.Resultados, segundosPorPaso.ToArray(),
                                           completado: true);
        string ruta = RegistroTutorial.Escribir(v);
        Debug.Log($"[Tutorial] Terminado en {v.segundosTotales:F1} s -> {ruta}", this);

        PlayerPrefs.SetInt("tutorial_visto", 1);
        PlayerPrefs.Save();

        guion = null;
        Terminado?.Invoke();
    }
}
```

- [ ] **Paso 2: compilar y correr todas las pruebas**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t9.xml -logFile /tmp/t9.log
grep -a "error CS" /tmp/t9.log | head -3
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t9.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: cero errores, `fallidas 0`, total 135.

- [ ] **Paso 3: commit**

```bash
git add Assets/Scripts/Tutorial/TutorialRunner.cs
git commit -m "feat(tutorial): conductor en escena

Es un DrumHitSink: se enchufa al flujo de golpes que ya existe en vez de duplicarlo. Traduce
DrumHit a GolpeTutorial, y es el unico sitio que necesita saber de pads porque es el unico
donde hay escena.

EL PLAZO NO SE REINICIA AL GOLPEAR. Si lo hiciera, alguien que no ha entendido y va machacando
pads equivocados no agotaria nunca los tres intentos y se quedaria atrapado, que es justo lo
que la regla de los tres viene a impedir.

La demostracion del kit insiste solo en las piezas que faltan: repetir las ya tocadas alarga
sin ensenar nada nuevo.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 12: arranque sin menú y cableado

**Archivos:**
- Crear: `Assets/Scripts/Tutorial/ArranqueTutorial.cs`
- Crear: `Assets/Editor/CablearTutorial.cs`

- [ ] **Paso 1: escribir el arranque**

Crea `Assets/Scripts/Tutorial/ArranqueTutorial.cs`:

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.XR;

/// Decide si el tutorial se ve, sin necesidad de menú.
///
/// Dos vías:
///   · La primera vez que se abre la aplicación, automáticamente.
///   · Manteniendo el gatillo tres segundos durante el arranque, para repetirlo.
///
/// El gesto tiene aviso visible durante esos tres segundos, para que quien lo pulse sin querer
/// pueda soltar. Un gesto sin aviso es indistinguible de un fallo.
public sealed class ArranqueTutorial : MonoBehaviour
{
    const string Clave = "tutorial_visto";

    [SerializeField] TutorialRunner tutorial;

    [SerializeField, Tooltip("Objeto con el aviso de que se esta pidiendo el tutorial. Se " +
                             "enciende mientras el gatillo esta pulsado.")]
    GameObject aviso;

    [SerializeField, Tooltip("Segundos que hay que mantener el gatillo para repetir el tutorial.")]
    float mantener = 3f;

    void Awake()
    {
        if (tutorial == null)
            Debug.LogError($"[ArranqueTutorial] '{name}' no tiene tutorial asignado: nadie " +
                           "veria nunca el tutorial y no habria aviso de por que.", this);
        if (aviso != null) aviso.SetActive(false);
    }

    IEnumerator Start()
    {
        if (tutorial == null) yield break;

        if (PlayerPrefs.GetInt(Clave, 0) == 0)
        {
            tutorial.Comenzar();
            yield break;
        }

        yield return EsperarElGesto();
    }

    IEnumerator EsperarElGesto()
    {
        float pulsado = 0f;
        float hasta = Time.unscaledTime + mantener + 1f;   // ventana para empezar a pulsar

        while (Time.unscaledTime < hasta)
        {
            bool gatillo = Gatillo();
            if (aviso != null) aviso.SetActive(gatillo);

            pulsado = gatillo ? pulsado + Time.unscaledDeltaTime : 0f;
            if (pulsado >= mantener)
            {
                if (aviso != null) aviso.SetActive(false);
                tutorial.Comenzar();
                yield break;
            }
            yield return null;
        }

        if (aviso != null) aviso.SetActive(false);
    }

    static bool Gatillo()
    {
        foreach (var nodo in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            var d = InputDevices.GetDeviceAtXRNode(nodo);
            if (d.isValid && d.TryGetFeatureValue(CommonUsages.triggerButton, out bool v) && v)
                return true;
        }
        return false;
    }
}
```

- [ ] **Paso 2: escribir el cableador**

Crea `Assets/Editor/CablearTutorial.cs`:

```csharp
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Monta el tutorial en la escena y le conecta lo que necesita.
///
/// Se hace por menú porque son cuatro referencias que es fácil olvidar, y una de ellas —el
/// fanout del demostrador— falla en silencio si falta: las demostraciones no sonarian y nadie
/// sabria por que. Es la misma forma del defecto del array Targets vacio.
public static class CablearTutorial
{
    [MenuItem("Batería/Montar tutorial")]
    public static void Montar()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        var pads = raices.SelectMany(g => g.GetComponentsInChildren<DrumPad>(true)).ToArray();
        var fanout = raices.SelectMany(g => g.GetComponentsInChildren<DrumHitFanout>(true))
                           .FirstOrDefault();

        if (pads.Length == 0 || fanout == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "Falta el kit o el fanout en la escena. Abre la escena del kit antes de " +
                "montar el tutorial.", "Vale");
            return;
        }

        var host = raices.FirstOrDefault(g => g.name == "Tutorial") ?? new GameObject("Tutorial");

        var demo = host.GetComponent<Demostrador>() ?? host.AddComponent<Demostrador>();
        var so = new SerializedObject(demo);
        so.FindProperty("fanout").objectReferenceValue = fanout;
        so.ApplyModifiedProperties();

        var runner = host.GetComponent<TutorialRunner>() ?? host.AddComponent<TutorialRunner>();
        var sr = new SerializedObject(runner);
        sr.FindProperty("demostrador").objectReferenceValue = demo;
        var arr = sr.FindProperty("pads");
        arr.arraySize = pads.Length;
        for (int i = 0; i < pads.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];

        // El bombo es el pad mas grande y el mas facil de acertar sin practica.
        var ensayo = pads.FirstOrDefault(p => p.NombrePieza.ToLower().Contains("bombo")) ?? pads[0];
        sr.FindProperty("padDeEnsayo").objectReferenceValue = ensayo;
        sr.ApplyModifiedProperties();

        var arranque = host.GetComponent<ArranqueTutorial>() ?? host.AddComponent<ArranqueTutorial>();
        var sa = new SerializedObject(arranque);
        sa.FindProperty("tutorial").objectReferenceValue = runner;
        sa.ApplyModifiedProperties();

        // El runner tiene que recibir los golpes: se anade al array Targets del fanout.
        var sf = new SerializedObject(fanout);
        var targets = sf.FindProperty("targets");
        bool ya = Enumerable.Range(0, targets.arraySize)
            .Any(i => targets.GetArrayElementAtIndex(i).objectReferenceValue == runner);
        if (!ya)
        {
            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = runner;
            sf.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = host;

        EditorUtility.DisplayDialog("Batería",
            $"Tutorial montado:\n\n  {pads.Length} pads conectados\n  " +
            $"pad de ensayo: {ensayo.NombrePieza}\n  runner anadido al fanout\n\n" +
            "Para volver a verlo despues de la primera vez, manten el gatillo tres segundos " +
            "al arrancar.", "Vale");
    }

    [MenuItem("Batería/Olvidar que el tutorial se vio")]
    public static void Olvidar()
    {
        PlayerPrefs.DeleteKey("tutorial_visto");
        PlayerPrefs.Save();
        Debug.Log("[Tutorial] Marcado como no visto. La proxima ejecucion lo mostrara.");
    }
}
```

- [ ] **Paso 3: compilar y correr todas las pruebas**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectPath "$PWD" \
  -testResults /tmp/t10.xml -logFile /tmp/t10.log
grep -a "error CS" /tmp/t10.log | head -3
python3 -c "
import xml.etree.ElementTree as ET
r=ET.parse('/tmp/t10.xml').getroot()
print(r.get('passed'),'/',r.get('total'),'fallidas',r.get('failed'))"
```

Esperado: cero errores, `fallidas 0`, total 135.

- [ ] **Paso 4: commit**

```bash
git add Assets/Scripts/Tutorial/ArranqueTutorial.cs Assets/Editor/CablearTutorial.cs
git commit -m "feat(tutorial): arranque sin menu y cableado por menu del editor

Dos vias para verlo: automatico la primera vez, o manteniendo el gatillo tres segundos al
arrancar. Ninguna necesita menu, asi que II.2 e II.3 dejan de bloquear la cadena critica.

El gesto lleva aviso visible mientras el gatillo esta pulsado: un gesto sin aviso es
indistinguible de un fallo, y quien lo pulse sin querer no sabria que puede soltar.

El cableador existe porque son cuatro referencias faciles de olvidar, y una de ellas -el
fanout del demostrador- falla en silencio si falta: las demostraciones no sonarian y nadie
sabria por que.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>"
```

---

## Tarea 13: probar en el visor y cerrar las actividades

- [ ] **Paso 1: montar y compilar**

En Unity, con `Cap04_Pad` abierta:

```
Batería → Montar tutorial
Batería → Olvidar que el tutorial se vio
Batería → Compilar APK
```

- [ ] **Paso 2: instalar y probar**

```bash
cd ~/Documents/code/Unity/BateriaVR
./scripts/quest.sh install
```

Con el visor puesto, recorrer el tutorial entero sin ayuda. Comprobar:

1. La demostración **no vibra** el control.
2. El pad suena y se ilumina igual que al tocarlo uno.
3. Los cuatro pasos avanzan.
4. Un paso fallado tres veces avanza igual.
5. Al terminar, el juego arranca.

- [ ] **Paso 3: recoger el registro**

```bash
adb pull "/sdcard/Android/data/$(awk '/applicationIdentifier:/{f=1;next} f&&/Android:/{print $2;exit}' ProjectSettings/ProjectSettings.asset)/files/" mediciones/
ls -t mediciones/**/tutorial_*.json | head -1 | xargs cat
```

Esperado: un JSON con los cuatro pasos, sus intentos y sus tiempos.

- [ ] **Paso 4: marcar las actividades**

En el repositorio de documentación:

```bash
cd ~/Documents/Claude/Projects/vr-bateria-terapeutica
```

Añade a `HECHAS` en `scripts/marcar_hechas.py` las cuatro entradas, con la fecha real y la
evidencia del registro recogido:

```python
    "IT.1": ("2026-10-XX",
             "Tutorial por demostracion: la punta registra el golpe y el recorrido del kit. "
             "Evidencia en entregables/mediciones/tutorial_*.json"),
    "IT.2": ("2026-10-XX",
             "Paso de seguir el pulso a 60 BPM, tres aciertos de cuatro notas"),
    "IT.3": ("2026-10-XX",
             "Paso de las tres intensidades, verificado con HitIntensity.From"),
    "IT.4": ("2026-10-XX",
             "Flujo completo de cuatro pasos con tres intentos cada uno, arranque automatico "
             "la primera vez y repeticion con el gatillo"),
```

Luego:

```bash
~/.pyenv/versions/redes/bin/python -I scripts/marcar_hechas.py
~/.pyenv/versions/redes/bin/python -I scripts/hitos.py --guardar
git add scripts entregables && git commit -m "chore(cronograma): cerrar IT.1 a IT.4"
```
