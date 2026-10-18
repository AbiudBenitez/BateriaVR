# Tutorial sin menú — diseño

**Fecha:** 18 de octubre de 2026
**Cierra:** `IT.1` · `IT.2` · `IT.3` · `IT.4`
**No depende de:** `II.2` (menú principal) ni `II.3` (botones con el control)

---

## El problema

Las pruebas con usuarios (`QT.8`) son el cuello de la cadena que cierra el proyecto:

```
tutorial  ->  pruebas con usuarios  ->  resultados  ->  informe final
```

Hoy no hay tutorial. Un participante se pone el visor y no sabe qué hacer. Tampoco hay menú,
y construirlo primero metería `II.2` e `II.3` por delante de la cadena crítica.

El tutorial no necesita menú: puede arrancar solo la primera vez y repetirse con un gesto.

## La restricción que decide el diseño

La carta sponsor, medida de éxito 6:

> **Interacción intuitiva.** Un usuario sin experiencia previa comprende el uso **sin
> instrucción escrita**.

Un tutorial de paneles de texto cerraría `IT.1`–`IT.4` y **contradiría la medida 6**. Así que
el tutorial enseña **por demostración**: el sistema toca, el usuario copia.

No es solo cumplir la letra. En realidad virtual se aprende haciendo: leer un panel obliga a
dejar de mirar lo que se va a tocar, que es justo lo contrario de lo que el tutorial quiere.

---

## Arquitectura

Tres piezas, cada una con una responsabilidad.

### `PasoTutorial` (abstracta)

Una cosa que enseñar.

```csharp
public abstract class PasoTutorial : MonoBehaviour
{
    /// Lo que el sistema hace para mostrar qué se espera.
    public abstract void Demostrar(Demostrador demo);

    /// Si este golpe cumple lo que el paso pedía.
    public abstract bool Satisfecho(in DrumHit hit);

    /// Si el paso está completo. Permite pasos de varios golpes.
    public abstract bool Completo { get; }

    /// Vuelve al estado inicial antes de cada intento.
    public abstract void Reiniciar();
}
```

Separar `Satisfecho` de `Completo` es lo que permite que un paso pida un golpe (IT.1a), seis
(IT.1b) o tres niveles distintos (IT.3) sin que el conductor sepa de cuál se trata.

### `TutorialRunner` (es un `DrumHitSink`)

Conduce la secuencia. **Se enchufa al flujo de golpes que ya existe en vez de duplicarlo:**
mientras está activo recibe los golpes, y al terminar se aparta.

```csharp
public sealed class TutorialRunner : DrumHitSink
{
    public override void Handle(in DrumHit hit) { ... }
    public bool Activo { get; }
    public event System.Action Terminado;
}
```

### `Demostrador`

Produce la demostración empujando **golpes sintéticos por el camino real**.

```csharp
public sealed class Demostrador : MonoBehaviour
{
    public void Golpear(DrumPad pad, int intensidad);
    public System.Collections.IEnumerator Secuencia(DrumPad[] pads, float separacion, int intensidad);
}
```

---

## El mecanismo central: el golpe sintético

La demostración **no dibuja nada propio ni reproduce sonidos por su cuenta**. Construye un
`DrumHit` y lo pasa por `DrumHitFanout.Handle`, que es el mismo camino que recorre un golpe
del jugador.

```csharp
var demo = new DrumHit(pad, velocidad, AudioSettings.dspTime + Margen,
                       pad.Center, XRNode.Head, intensidad);
fanout.Handle(demo);
```

Tres consecuencias, y las tres importan:

1. **Suena, se ilumina y responde exactamente igual que al jugar.** Lo que el usuario aprende
   *es* lo que va a hacer, no una aproximación.

2. **La demostración no puede desincronizarse del juego.** No hay copia que mantener: si
   cambia el sonido o el aspecto de un pad, la demostración cambia con él. Un tutorial que
   enseña algo que el juego ya no hace es peor que no tener tutorial.

3. **`Hand = XRNode.Head` marca que no viene de una mano.** `HapticSink` lo usa para no
   vibrar: si vibrara durante la demostración, el usuario sentiría que ha golpeado él y la
   demostración dejaría de distinguirse de su propio turno.

El margen sobre `dspTime` existe porque la voz se agenda, no se dispara: es la misma regla que
el resto del proyecto, `PlayScheduled` y nunca `Play`.

---

## Los cuatro pasos

| Paso | Qué enseña | Demostración | Completo cuando |
|---|---|---|---|
| `IT.1a` | La punta es lo que registra | La punta brilla, un pad se ilumina y suena | Un golpe cualquiera |
| `IT.1b` | Dónde está cada pieza | Los seis pads en orden, 0.6 s de separación | Golpea los seis, en cualquier orden |
| `IT.2` | Seguir el pulso | Cuatro anillos cayendo a 60 BPM sobre el bombo | 3 de 4 en Good o mejor |
| `IT.3` | La intensidad | El mismo pad suena suave, medio y fuerte | Produce los tres niveles |

### Por qué 60 BPM

Es el tempo al que desciende el protocolo de sesión que describe el acta. El tutorial enseña
en el tempo objetivo, no en uno inventado para la ocasión.

Además es lento: a 60 BPM un pulso dura un segundo entero, y alguien que nunca ha tocado tiene
tiempo de ver venir el anillo.

### Por qué `IT.2` pide 3 de 4 y no 4 de 4

La cuarta nota llega cuando el usuario lleva tres segundos de experiencia total. Exigir
perfección ahí mide reflejos, no comprensión. Tres de cuatro demuestra que entendió qué se le
pide, que es lo que el paso enseña.

### Cómo se juzga el pulso: por eco

La demostración toca cuatro golpes separados un segundo y **anota el instante de cada uno**.
Se espera al usuario un compás después, en esos mismos instantes desplazados cuatro segundos.
`EcoRitmico` empareja cada golpe con el instante **más cercano que quede libre** y lo juzga con
`HitJudge`, con las mismas ventanas que el juego.

Sin esto, `PasoSeguirPulso` —que cuenta como acierto todo lo que no sea `Miss`— aprobaría con
tres golpes cualesquiera y dejaría de medir ritmo.

Los instantes van en **tiempo DSP**, el mismo reloj de `DrumHit.ImpactDsp`. Mezclar relojes
aquí metería justo la incertidumbre que el hito Go/No-Go de latencia vino a eliminar.

### Por qué `IT.3` verifica con `HitIntensity.From`

Es la misma función que clasifica los golpes durante el juego. Si el tutorial usara su propio
umbral, alguien podría aprobar el paso y luego no conseguir un golpe fuerte jugando.

---

## Qué pasa cuando falla

```
intento 1  no lo consigue  ->  demuestra otra vez
intento 2  no lo consigue  ->  demuestra otra vez
intento 3  no lo consigue  ->  avanza igual
```

**Un tutorial que bloquea convierte una prueba con usuarios en una sesión de frustración.**
Para `QT.8` hace falta que la gente llegue al juego; alguien atascado en el paso dos no
produce ningún dato útil y se lleva una mala impresión del proyecto.

Un intento dura **8 segundos contados desde que acaba la demostración**, y ese plazo **no se
reinicia al golpear**. Si al vencer el paso no está completo, cuenta como intento fallido.

Que el plazo corra pase lo que pase es deliberado. Si se reiniciara con cada golpe, alguien que
no ha entendido y va machacando pads equivocados no agotaría nunca los tres intentos y se
quedaría atrapado — precisamente lo que la regla de los tres intentos viene a impedir.

El reverso también importa: **golpear mal no resta intentos**. Solo el reloj los gasta. Probar
cosas es cómo se aprende en realidad virtual, y penalizar la exploración enseñaría a no
explorar.

---

## Cuándo aparece, sin menú

**Primera vez.** `PlayerPrefs.GetInt("tutorial_visto", 0)`. Al terminar se marca.

**Repetir.** Mantener el gatillo pulsado **tres segundos** durante el arranque. Un aviso
visible durante esos tres segundos dice que se está pidiendo el tutorial, para que quien lo
pulse sin querer pueda soltar.

No hace falta menú para ninguna de las dos cosas. `II.2` e `II.6` siguen haciendo falta para
la pantalla de resultados, pero dejan de bloquear la cadena crítica.

---

## El tutorial mide la medida 6

Cada paso registra **cuántos intentos costó** y **cuánto tardó**. El volcado va a
`tutorial_<fecha>.json`:

```json
{
  "completado": true,
  "segundosTotales": 94.2,
  "pasos": [
    { "id": "IT.1a", "intentos": 1, "segundos": 6.4,  "logrado": true },
    { "id": "IT.1b", "intentos": 2, "segundos": 31.8, "logrado": true },
    { "id": "IT.2",  "intentos": 1, "segundos": 18.1, "logrado": true },
    { "id": "IT.3",  "intentos": 3, "segundos": 37.9, "logrado": false }
  ]
}
```

Ese archivo **es la evidencia de la medida 6**. Si la mayoría de los participantes de `QT.8`
pasa cada paso a la primera, eso demuestra que se comprende sin instrucción escrita. Si un
paso concreto cuesta tres intentos a todo el mundo, señala exactamente qué no se entiende.

Es el mismo movimiento que `FpsProbe` y `SessionStats`: la cosa que se construye es también
el instrumento que la mide. Sin eso, la medida 6 se cerraría con una opinión.

---

## Desviación declarada respecto al nombre de `IT.1`

La actividad se llama **«Diseñar tutorial visual sobre cómo sujetar las baquetas»**, y en este
diseño **no se sujeta nada**: la punta de la baqueta es hija del control, así que las baquetas
van pegadas desde que arranca la aplicación. No hay gesto de agarre que enseñar.

El contenido que sí hace falta es **que la punta es lo que registra el golpe**, no el cuerpo
de la baqueta ni el control. Alguien que no lo sabe golpea de canto y no entiende por qué no
suena.

Se deja declarado en lugar de reinterpretar el nombre en silencio: el nombre de la actividad
viene de la lista original, que suponía un agarre que el diseño de entrada con controles
descartó.

---

## Pruebas

En EditMode, sin visor:

| Prueba | Qué protege |
|---|---|
| La secuencia avanza al completarse un paso | El conductor no se salta ni repite pasos |
| Tres intentos fallidos avanzan igual | Nadie se queda atascado |
| Golpear mal no consume intentos | Probar cosas es cómo se aprende; penalizarlo enseña a no explorar |
| El plazo de 8 s no se reinicia al golpear | Quien machaca pads equivocados agota los intentos y avanza |
| El eco empareja con el instante más cercano | Juzgar contra el primero daría Miss a un golpe perfecto sobre la tercera nota |
| Cada instante del eco se consume una vez | Golpear cuatro veces sobre una sola nota no puede aprobar el paso |
| `IT.1b` acepta los seis pads en cualquier orden | No se impone un orden que nadie dijo |
| `IT.1b` no da por bueno golpear dos veces el mismo pad | El paso pide cobertura, no repetición |
| `IT.3` exige los tres niveles | Golpear fuerte tres veces no aprueba el paso |
| El golpe sintético no dispara háptico | La demostración no se confunde con el turno propio |
| El registro cuenta intentos y tiempo por paso | Sin esto la medida 6 no tiene evidencia |

---

## Lo que este diseño no incluye

- **Menú principal** (`II.2`) y **botones con el control** (`II.3`). Siguen pendientes.
- **Pantalla de resultados** (`II.6`). Necesita menú.
- **Voz grabada.** Metería una dependencia de persona en la cadena crítica, que es justo lo
  que el riesgo R14 enseñó a evitar.
- **Traducción.** El tutorial no lleva texto, así que no hay nada que traducir. Es un efecto
  secundario de enseñar por demostración, no un objetivo.
