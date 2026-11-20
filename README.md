# Batería VR — prototipo

Simulación de batería en realidad virtual pensada como apoyo a la **regulación
emocional**: tocar y desahogarse. Proyecto de *Administración de Proyectos de
Software*, UANL FIME, Equipo A.

> El equipo retiró el marco de **rehabilitación motriz** antes del corte de medio
> curso —sin terapeuta ni medidas clínicas no se puede sostener— y se quedó con el
> emocional. El nombre del repositorio de gestión (`vr-bateria-terapeutica`) y ocho
> documentos todavía dicen lo contrario: es deuda documental anotada, no un cambio
> nuevo.

La documentación de gestión vive en **otro repositorio**:
`vr-bateria-terapeutica`. Aquí está solo el prototipo.

Este README es la **referencia rápida** para quien ya trabaja en el repo. Para
quien llega de cero están los dos manuales, en el repo de gestión:

| | |
|---|---|
| `entregables/14_Manual_Tecnico.docx` | Instalar, compilar, **modificar**, **desinstalar**, depurar, licencias y problemas conocidos |
| `entregables/15_Manual_Usuario.docx` | Para el participante de las pruebas: cómo se usa |

Los dos se generan con script desde los datos de ESTE repo, así que no se
desfasan solos. Si cambias la versión de Unity, un comando del menú, el orden de
los constructores o los rótulos de los pads, corre allá:

```sh
python3 scripts/manual_datos.py --refrescar
python3 scripts/gen_manual_tecnico.py
python3 scripts/gen_manual_usuario.py
```

| | |
|---|---|
| Unity | **6000.5.10f1** (no otra: el proyecto trae su `ProjectSettings`) |
| Pipeline | URP · OpenXR 1.18 · XRI 3.6.0 |
| Visor | Meta Quest 3 / 3S, standalone. **Quest Link no se usa**: ninguna máquina del equipo tiene GPU compatible |
| Build | Android · IL2CPP · ARM64 · Vulkan |
| Escena | `Assets/Scenes/Cap04_Pad.unity` |

## Después de clonar: faltan dos paquetes, y es a propósito

Dos paquetes del Asset Store **no están en el repositorio** porque su licencia
(Standard Unity Asset Store EULA) permite usarlos dentro de una aplicación pero
**no redistribuir los archivos originales**. Sin ellos la escena abre con
referencias perdidas en el entorno: el bosque no aparece.

Para reponerlos, con la misma cuenta que tenga los paquetes:

1. **Fantasy Forest Environment — Free Sample**, paquete `35361`.
   Importar y pasar el menú `Batería → Entorno → Convertir bosque a URP`.
2. **Low Poly Trees and Vegetation Pack**, paquete `265300`.
   Importar y **borrar la carpeta `Demo`**.

El código que los adapta sí está versionado —`FollajeURP.shader`,
`ConvertirBosqueAURP.cs`, `ConstruirBosque.cs`—: es obra propia, no del paquete.

Lo demás viene completo. El kit de batería (AVL Drumkits Red Zeppelin, CC BY-SA
3.0), la música, las pistas de práctica y el entorno propio están en el
repositorio, con su atribución en `Assets/Entorno/ATRIBUCION.txt`.

## Reconstruir la escena

Los componentes de la escena **se cablean por menú, no a mano**: cablear veinte
campos en el inspector es justo donde se cuelan los errores, y ya costó cinco
sesiones de visor. Si algo aparece desconectado, el orden importa:

```
Batería → Cablear juego de ritmo     crea el panel del marcador
Batería → Construir kit de 7 piezas  recablea TODO consumidor de pads
Batería → Montar tutorial            se ancla al panel del marcador
Batería → Construir menú             quita el andamio que el tutorial deja
```

`Construir kit` barre la escena y rellena cualquier campo `DrumPad[] pads`, así
que no hay que acordarse de qué componentes usan los pads.

## Pruebas

**370 métodos de prueba** en 39 archivos, más 3 parametrizadas que generan un
caso por escena, así que el corredor reporta más de 370. Son la red que evita
gastar sesiones de visor en defectos de cableado, así que **córrelas antes de
compilar**:

```sh
# Unity NO puede estar abierto al mismo tiempo
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform EditMode -projectpath "$PWD" \
  -testResults /tmp/res.xml -logFile /tmp/tests.log
```

**Batchmode sin XR se lleva las referencias de assets precargados de OpenXR** de
`ProjectSettings/ProjectSettings.asset`. Esto era una tarea manual —«revisa
después y revierte con git»— y tenía dos problemas: hay que acordarse, y cuando
te acuerdas el APK ya se compiló. El 18-nov costó dos builds y un rato de dudar
si el APK servía.

`BuildAPK` ya lo maneja: las anota antes, las repone después haya ido bien o mal,
y **se niega a compilar si al empezar ya faltaban**. Si te pasa con una corrida
de PRUEBAS, que no pasa por ahí, sigue siendo:

```sh
git checkout -- ProjectSettings/ProjectSettings.asset
```

## Compilar e instalar en el visor

```sh
# desde el editor:  Batería → Compilar APK
# o sin abrirlo:
Unity -batchmode -quit -projectpath "$PWD" -executeMethod BuildAPK.DesdeLinea

./scripts/quest.sh wifi       # una vez, con cable: activa el modo inalámbrico
./scripts/quest.sh install    # instala Builds/bateria.apk
./scripts/quest.sh pull       # recoge métricas y trazas del visor
./scripts/quest.sh capturas   # baja las capturas de pantalla al repo de gestión
./scripts/quest.sh uninstall  # desinstala, pidiendo confirmación
```

**El APK no está en el árbol del repositorio** (`Builds/` está ignorado): son 65 MB
de binario que cambian en cada compilación. El compilado sí está publicado como
release, de donde se baja sin Unity ni clonar nada:

    https://github.com/AbiudBenitez/BateriaVR/releases/tag/v0.1.0

    shasum -a 256 bateria.apk   # 66b601854a5ad3053134ac75238294a3d0a62b35ba57201ebd3531c4f457effb
    adb install -r bateria.apk

El release va marcado como previo mientras `QB.2` —probar la build en el visor—
siga abierta, y su tag es la `bundleVersion` del APK con una `v` delante: un tag
que no coincida con lo que el binario dice de sí mismo no se arregla renombrándolo,
hay que recompilar. La sección 5.1 del manual técnico lo desarrolla.

El modo inalámbrico se pierde al reiniciar el visor; hay que repetir `wifi`.

## Dos cosas del código que no se negocian

**`AudioSettings.dspTime` es el reloj.** Nunca `Time.time` ni `Time.deltaTime`:
el tiempo de fotograma acumula deriva. Y la canción **se agenda**, con
`PlayScheduled(dspTime + margen)`, nunca `Play()`.

**Cero asignaciones en el camino del golpe.** Todo lo que reserve memoria va en
`Awake`. Un tirón del recolector de basura cuesta fotogramas, y un fotograma es
latencia — y la latencia es el riesgo dominante del proyecto.

## Depurar en el visor

**`Debug.Log` no llega a logcat en el Quest**, ni en una build de diagnóstico;
está verificado contra 293 líneas de log sin una sola entrada de Unity, y las
excepciones comparten ese canal. Usa `Traza.Anota(...)`, que escribe a un archivo
y se recoge con `quest.sh pull`.
