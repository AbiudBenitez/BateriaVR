#!/usr/bin/env bash
# Conectar el visor por WiFi, instalar y leer logs sin cable.
#
# El modo TCP/IP se pierde al reiniciar el visor: entonces hay que volver a enchufar el cable
# una vez y correr `quest.sh wifi`. Mientras el visor no se reinicie, aguanta.
set -euo pipefail

export PATH="$PATH:/Applications/Unity/Hub/Editor/6000.5.10f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools"
# El identificador se LEE de ProjectSettings, no se escribe a mano: estaba puesto el de la
# plantilla de Unity y el proyecto ya usaba mx.uanl.fime.bateriavr, asi que pull apuntaba a una
# carpeta que no existe. Si alguien lo cambia otra vez, el script lo sigue.
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
PAQUETE=$(awk '/applicationIdentifier:/{f=1;next} f&&/Android:/{print $2;exit}' \
          "$RAIZ/ProjectSettings/ProjectSettings.asset")
[ -n "$PAQUETE" ] || PAQUETE="mx.uanl.fime.bateriavr"
APK="$RAIZ/Builds/bateria.apk"
CACHE="$HOME/.quest_ip"

uso() {
  cat <<'FIN'
  quest.sh wifi       conectar por WiFi (con el cable puesto la primera vez)
  quest.sh ip         mostrar la IP guardada y probar la conexión
  quest.sh install    instalar el APK
  quest.sh log        ultimas lineas del log de Unity
  quest.sh seguir     log en vivo (Ctrl-C para salir)
  quest.sh ritmo      logs filtrados al juego de ritmo
  quest.sh fps        bajar los volcados de FPS y dar veredicto
  quest.sh traza      ver por donde fue el flujo de la aplicacion
  quest.sh tutorial   borrar la marca de tutorial visto, para repetirlo
  quest.sh pull       bajar las mediciones del visor
  quest.sh capturas   bajar las capturas de pantalla del visor
  quest.sh uninstall  desinstalar la aplicacion del visor
  quest.sh off        olvidar la conexión inalámbrica
FIN
}

# LA SALIDA SE CAPTURA ANTES DE FILTRARLA, no se pasa por una tuberia.
#
# `adb devices | grep -q` es una carrera con pipefail puesto: grep -q cierra la tuberia en
# cuanto encuentra la linea, adb recibe SIGPIPE y la tuberia devuelve 141. Entonces esta
# funcion dice "no conectado" EXACTAMENTE cuando si lo esta. Con dos lineas de salida casi
# siempre gana adb, que es lo que hace que el defecto aparezca un dia de cada veinte y no se
# reproduzca al intentarlo. Es la misma carrera que ya se pago en pruebas.sh.
conectado() {
  local lista
  lista=$(adb devices 2>/dev/null || true)
  # CUENTA EL CABLE, NO SOLO EL WIFI. Esto solo buscaba ":5555.*device", asi que con el cable
  # puesto y el visor respondiendo, TODOS los comandos decian "Sin conexion" y se negaban a
  # correr. El cable es una conexion perfectamente buena: es la que se usa la primera vez y la
  # que queda cuando el visor se reinicia y pierde el modo inalambrico.
  printf '%s\n' "$lista" | grep -qE "^[^ 	]+[ 	]+device$"
}

reconectar() {
  conectado && return 0
  [ -f "$CACHE" ] || return 1
  adb connect "$(cat "$CACHE"):5555" >/dev/null 2>&1 || true
  conectado
}

case "${1:-}" in
  wifi)
    # La IP se lee del propio visor: escribirla a mano es cómo se acaba conectando a otra cosa.
    IP=$(adb shell ip route 2>/dev/null | awk '/wlan0/ {print $NF}' | tail -1)
    [ -n "$IP" ] || { echo "No pude leer la IP. ¿Está el cable puesto y el visor desbloqueado?"; exit 1; }
    echo "$IP" > "$CACHE"
    adb tcpip 5555 >/dev/null
    sleep 2
    adb connect "$IP:5555"
    echo "Listo. Ya puedes quitar el cable."
    ;;
  ip)
    echo "Paquete: $PAQUETE"
    [ -f "$CACHE" ] && echo "IP guardada: $(cat "$CACHE")" || echo "Sin IP guardada."
    reconectar && echo "conectado ✓" || echo "NO conectado. Enchufa el cable y corre: quest.sh wifi"
    ;;
  install)
    reconectar || { echo "Sin conexión. Corre: quest.sh wifi"; exit 1; }
    [ -f "$APK" ] || { echo "No existe $APK. Compila con 'Batería → Compilar APK'."; exit 1; }
    echo "Instalando $(du -h "$APK" | cut -f1)…"
    # -r reemplaza conservando datos. Si las firmas no cuadran, se desinstala y se reintenta.
    adb install -r "$APK" || { adb uninstall "$PAQUETE" || true; adb install "$APK"; }
    ;;
  log)
    # Volcado de una vez. La version anterior transmitia en continuo y parecia colgada.
    reconectar || { echo "Sin conexión."; exit 1; }
    adb logcat -d -s Unity:V | tail -60
    ;;
  seguir)
    reconectar || { echo "Sin conexión."; exit 1; }
    echo "  En vivo. Ctrl-C para salir."
    adb logcat -c && adb logcat -s Unity:V
    ;;

  ritmo)
    reconectar || { echo "Sin conexión."; exit 1; }
    adb logcat -c && adb logcat -s Unity:V | grep --line-buffered -E "MusicalClock|NoteSpawner|Scoreboard|ClockProbe|DrumHit"
    ;;
  tutorial)
    # Borra la marca de "tutorial ya visto" DENTRO DEL VISOR.
    #
    # La marca es un archivo y no un PlayerPref precisamente para esto: los PlayerPrefs de una
    # build de Android no se pueden borrar sin root, asi que al completarse el tutorial una vez
    # quedaba imposible volver a verlo.
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    MARCA="/sdcard/Android/data/$PAQUETE/files/tutorial_visto.txt"
    if adb shell "[ -f '$MARCA' ]" 2>/dev/null; then
      adb shell rm "$MARCA" && echo "  Marca borrada. La proxima ejecucion mostrara el tutorial."
    else
      echo "  No habia marca: el tutorial ya iba a salir solo."
    fi
    ;;

  traza)
    # Trae la traza del flujo. Existe porque adb logcat ha fallado o devuelto vacio la mayor
    # parte de esta sesion: el visor se duerme, pierde el modo inalambrico, o el bufer
    # circular se reescribe antes de poder leerlo. Un archivo sobrevive a todo eso.
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    mkdir -p "$RAIZ/mediciones"; cd "$RAIZ"
    adb pull "/sdcard/Android/data/$PAQUETE/files/" mediciones/ >/dev/null 2>&1
    # LA ULTIMA SE ELIGE POR NOMBRE, NO POR FECHA DEL ARCHIVO.
    #
    # `ls -t` ordena por mtime, y `adb pull` le pone a TODO lo que baja la hora de la descarga:
    # los archivos quedan con la misma fecha y el desempate cae en el orden alfabetico, que con
    # `head -1` da el MAS VIEJO. Asi es como este verbo ensenaba una traza de dos semanas antes
    # mientras la del dia estaba en la misma carpeta, ya descargada.
    #
    # El nombre lo escribe la aplicacion -traza_AAAAMMDD_HHMMSS.txt- y ordena cronologicamente
    # como texto. Es el unico dato de la fecha que el pull no puede estropear.
    ULTIMA=$(ls mediciones/**/traza_*.txt 2>/dev/null | sort | tail -1)
    if [ -n "$ULTIMA" ]; then
      # Y SE DICE DE CUANDO ES, leyendo la fecha del propio nombre. Una traza vieja tomada por
      # nueva manda a buscar un defecto que ya no existe, o a celebrar un arreglo sin probar.
      SELLO=$(basename "$ULTIMA" | sed 's/traza_//; s/\.txt//')
      echo "  $ULTIMA"
      echo "  escrita el ${SELLO:0:4}-${SELLO:4:2}-${SELLO:6:2} a las ${SELLO:9:2}:${SELLO:11:2}"
      echo; cat "$ULTIMA" | sed 's/^/  /'
    else echo "  No hay traza. Corre la app y cierrala con el boton de Meta."; fi
    ;;

  fps)
    # Trae los volcados de FpsProbe y los resume. El dato que decide es la fraccion de
    # fotogramas por encima de 13.9 ms: un promedio de 72 fps esconde las caidas, y en
    # realidad virtual lo que arruina la experiencia son justo las caidas.
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    mkdir -p "$RAIZ/mediciones"
    cd "$RAIZ"
    adb pull "/sdcard/Android/data/$PAQUETE/files/" mediciones/ 2>/dev/null
    python3 - <<'PYEOF'
import glob, json, os
f = sorted(glob.glob("mediciones/**/fps_*.json", recursive=True))
if not f:
    print("  No hay volcados. Corre la app un par de minutos y cierrala con el boton de Meta.")
    raise SystemExit
d = json.load(open(f[-1]))
print(f"  {os.path.basename(f[-1])}")
print(f"    fotogramas      {d['fotogramas']}")
print(f"    fps medio       {d['fpsMedio']:.1f}")
print(f"    mediana         {d['msMediana']:.1f} ms")
print(f"    p95             {d['msP95']:.1f} ms")
print(f"    p99             {d['msP99']:.1f} ms")
print(f"    peor            {d['msPeor']:.1f} ms")
frac = d['fraccionBajoObjetivo'] * 100
print(f"    umbral caida    {d.get('umbralDeCaidaMs', 20.8):.1f} ms  (vsync x1.5)")
if 'enVsync' in d:
    tot = d['fotogramas']
    print(f"    en vsync        {d['enVsync']}  ({100*d['enVsync']/tot:.1f} %)")
    print(f"    perdieron uno   {d['dosVsync']}")
    print(f"    tirones         {d['tresOMasVsync']}")
frac = d['fraccionBajoObjetivo'] * 100
print(f"    caidas reales   {frac:.2f} %  ({d['fotogramasBajoObjetivo']} fotogramas)")
print()
if frac < 1:    print(f"  VEREDICTO: pasa holgado. {frac:.2f} % de vsync perdidos.")
elif frac < 5:  print(f"  VEREDICTO: pasa. {frac:.2f} % de vsync perdidos, bajo el 5 % de criterio.")
elif frac < 15: print(f"  VEREDICTO: justo. {frac:.2f} %. Baja los arboles de 20 a 12 y repite.")
else:           print(f"  VEREDICTO: no pasa. {frac:.2f} %. Quita arboles y sombras.")
PYEOF
    ;;

  pull)
    reconectar || { echo "Sin conexión."; exit 1; }
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    mkdir -p "$RAIZ/mediciones"
    cd "$RAIZ"
    adb pull "/sdcard/Android/data/$PAQUETE/files/" ./mediciones/
    ;;
  capturas)
    # Baja las capturas que se toman DENTRO del visor al repo de gestion, que es donde se
    # generan los manuales.
    #
    # NO se usa `adb shell screencap`: en el Quest devuelve el buffer de un ojo con la
    # distorsion de lente aplicada, que no se parece a lo que el usuario ve. Las capturas
    # buenas son las del propio sistema -boton de Oculus + gatillo derecho-, que ya salen
    # rectificadas y en 16:9.
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    # EL DESTINO ES EL REPO DE GESTION, no este: las capturas son parte del manual de
    # usuario, que es un entregable de la materia. Si ese repo no esta donde se espera, las
    # deja aqui y lo dice, en vez de crear un arbol de carpetas en un sitio que nadie mira.
    DESTINO="${CAPTURAS_DESTINO:-}"
    if [ -z "$DESTINO" ]; then
      GESTION="$HOME/Documents/Claude/Projects/vr-bateria-terapeutica"
      if [ -d "$GESTION/entregables" ]; then
        DESTINO="$GESTION/entregables/capturas"
      else
        DESTINO="$RAIZ/Capturas"
        echo "  No encontre el repo de gestion en $GESTION."
        echo "  Las dejo en $DESTINO. Pasale la ruta con CAPTURAS_DESTINO si esta en otro sitio."
      fi
    fi
    mkdir -p "$DESTINO"
    ORIGEN="/sdcard/Oculus/Screenshots"
    CUANTAS=$(adb shell "ls -1 $ORIGEN 2>/dev/null | wc -l" | tr -d '\r' | tr -d ' ')
    if [ "${CUANTAS:-0}" = "0" ]; then
      echo "  No hay capturas en el visor."
      echo "  Para tomarlas: boton de Oculus + gatillo derecho, dentro de la aplicacion."
      exit 0
    fi
    echo "  Bajando $CUANTAS capturas a $DESTINO"
    adb pull "$ORIGEN/." "$DESTINO/" >/dev/null
    ls -1t "$DESTINO" | head -20
    echo
    echo "  Renombra cada una con el nombre que pide el manifiesto y regenera:"
    echo "    python3 scripts/capturas.py            # dice que nombre va en cada pantalla"
    echo "    python3 scripts/gen_manual_usuario.py"
    ;;

  uninstall)
    # DESINSTALAR BORRA LOS DATOS DE SESION DEL VISOR, y esos datos son la evidencia de QT.8.
    # Por eso pide confirmacion y dice antes que se va a perder: una sesion de pruebas con
    # usuarios no se puede repetir.
    reconectar || { echo "  Visor no conectado. Corre: ./scripts/quest.sh wifi"; exit 1; }
    adb shell pm list packages 2>/dev/null | grep -q "package:$PAQUETE" || {
      echo "  $PAQUETE no esta instalada en el visor."; exit 0; }

    DATOS="/sdcard/Android/data/$PAQUETE/files"
    N=$(adb shell "ls -1 $DATOS 2>/dev/null | wc -l" | tr -d '\r' | tr -d ' ')
    echo "  Vas a desinstalar: $PAQUETE"
    if [ "${N:-0}" != "0" ]; then
      echo "  SE BORRAN $N archivos de datos del visor: mediciones de sesion, trazas y la"
      echo "  marca de tutorial visto. Si no los has bajado, cancela y corre primero:"
      echo "      ./scripts/quest.sh pull"
    fi
    printf "  Escribe SI para continuar: "
    read -r RESPUESTA
    [ "$RESPUESTA" = "SI" ] || { echo "  Cancelado. Nada se borro."; exit 0; }
    adb uninstall "$PAQUETE"
    echo "  Desinstalada. Las capturas de /sdcard/Oculus/Screenshots NO se borran: esas son"
    echo "  del sistema y sobreviven a la desinstalacion."
    ;;

  off)
    adb disconnect >/dev/null 2>&1 || true
    rm -f "$CACHE"
    echo "Conexión inalámbrica olvidada."
    ;;
  *) uso ;;
esac
