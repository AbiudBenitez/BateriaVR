#!/usr/bin/env bash
# Correr las pruebas EditMode sin abrir el editor, y dejar el proyecto como estaba.
#
# EXISTE POR DOS TRAMPAS QUE NO AVISAN.
#
# 1. Unity no puede estar abierto. Dos procesos sobre la misma carpeta Library se pisan, y el
#    sintoma no se parece a la causa: la corrida se cuelga, o falla con errores de compilacion
#    de clases que estan perfectas.
#
# 2. El batchmode sin XR se lleva las referencias de assets precargados de OpenXR de
#    ProjectSettings.asset. El proyecto sigue compilando y las pruebas siguen pasando: lo que
#    se rompe es el APK, y se descubre con el visor puesto. Este script restaura el archivo
#    siempre, pasen o fallen las pruebas.
#
# Uso:
#   scripts/pruebas.sh                 todas
#   scripts/pruebas.sh EstadoAppTests  solo esa clase
#   scripts/pruebas.sh Disposicion      todo lo que contenga esa cadena
set -euo pipefail

RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity"
AJUSTES="ProjectSettings/ProjectSettings.asset"
CANDADO="$RAIZ/.pruebas.lock"
ESPERA_MAXIMA=1800        # segundos esperando turno antes de rendirse

[ -x "$UNITY" ] || { echo "No encuentro Unity en $UNITY" >&2; exit 1; }

# El bash de macOS es el 3.2, donde expandir un array VACIO con set -u aborta con
# "FILTRO[@]: unbound variable". La forma ${a[@]+"${a[@]}"} expande solo si el array existe, y
# es la unica que funciona en 3.2 y en 5 a la vez. Sin eso, el camino CON filtro funcionaba y
# el de la suite completa -que es el que importa- se caia antes de arrancar Unity.
NOMBRE="${1:-}"
FILTRO=()
[ -n "$NOMBRE" ] && FILTRO=(-testFilter "$NOMBRE")

# Un XML y una bitacora por filtro. Con varios agentes en paralelo, un solo par de archivos
# haria que el segundo leyera el veredicto del primero.
SUFIJO=$(printf '%s' "${NOMBRE:-todas}" | tr -c 'A-Za-z0-9_.-' '_')
RESULTADOS="${TMPDIR:-/tmp}/bateria_pruebas_${SUFIJO}.xml"
BITACORA="${TMPDIR:-/tmp}/bateria_pruebas_${SUFIJO}.log"

# EL EDITOR ABIERTO SOBRE ESTA CARPETA ES UN NO ROTUNDO, pero otra corrida en batchmode solo
# hay que esperarla. Son dos situaciones distintas y antes se trataban igual: con tres agentes
# en paralelo, dos se llevaban "cierra Unity" cuando no habia ningun editor abierto, y el
# mensaje mandaba a hacer algo que no arreglaba nada.
#
# La salida se guarda ANTES de filtrar. Con `pgrep | grep -q`, grep sale al primer acierto y
# pgrep muere de SIGPIPE: pipefail deja el pipeline en 141, la condicion da falso y el script
# diria que Unity esta cerrado JUSTO cuando esta abierto, que es el unico caso que importa.
ABIERTOS=$(pgrep -lf "Unity.app/Contents/MacOS/Unity" || true)
INTERACTIVO=$(printf '%s\n' "$ABIERTOS" | grep -F -- "$RAIZ" | grep -v -- "-batchmode" || true)
if [ -n "$INTERACTIVO" ]; then
  echo "Unity tiene abierto este proyecto en el editor. Cierralo: dos procesos sobre la misma" >&2
  echo "Library se pisan, y el sintoma es una corrida colgada o errores de compilacion" >&2
  echo "inventados." >&2
  exit 1
fi

# TURNO. Unity en batchmode no puede correr dos veces sobre la misma Library, asi que las
# corridas se serializan aunque los agentes trabajen en paralelo. mkdir es atomico: o lo crea
# este proceso o ya existe.
liberar_candado() { [ -n "${MIO:-}" ] && rm -rf "$CANDADO"; }
MIO=""
esperado=0
while ! mkdir "$CANDADO" 2>/dev/null; do
  duenyo=$(cat "$CANDADO/pid" 2>/dev/null || true)
  # Candado huerfano: el proceso que lo tomo ya no existe -se mato la corrida a media, o el
  # agente se rindio-. Sin esto, una corrida interrumpida bloquea el proyecto hasta que
  # alguien borre el directorio a mano, y nadie sabe que hay que hacerlo.
  if [ -n "$duenyo" ] && ! kill -0 "$duenyo" 2>/dev/null; then
    echo "Candado huerfano del proceso $duenyo; lo quito."
    rm -rf "$CANDADO"
    continue
  fi
  if [ "$esperado" -ge "$ESPERA_MAXIMA" ]; then
    echo "Llevo $ESPERA_MAXIMA s esperando turno (corrida del proceso ${duenyo:-?})." >&2
    echo "Si estas seguro de que no corre nada: rm -rf $CANDADO" >&2
    exit 1
  fi
  [ "$((esperado % 60))" -eq 0 ] && \
    echo "Otra corrida tiene el turno (proceso ${duenyo:-?}); espero. ${esperado}s"
  sleep 5
  esperado=$((esperado + 5))
done
MIO=1
echo $$ > "$CANDADO/pid"
[ -n "$NOMBRE" ] && echo "$NOMBRE" > "$CANDADO/filtro"
trap liberar_candado EXIT

# Guardar el estado del archivo ANTES, para saber despues si el batchmode lo toco.
cd "$RAIZ"
SUCIO_ANTES=0
git diff --quiet -- "$AJUSTES" 2>/dev/null || SUCIO_ANTES=1

# SE RESTAURA DESDE UNA COPIA, NO DESDE GIT.
#
# Antes esto hacia `git checkout -- ProjectSettings.asset`, o sea confiaba en que lo que hay en
# HEAD esta bien. Y el dia que un commit guarda el archivo YA pelado -paso: d0f00ac perdio dos de
# las tres referencias de OpenXR en un `git add -A` hecho despues de una corrida-, el guardian
# empieza a "restaurar" la version mala en cada corrida. De proteger pasa a propagar, y en
# silencio: el proyecto compila, las pruebas pasan y el APK arranca en negro.
#
# Con una copia tomada antes de arrancar Unity, el archivo vuelve a lo que habia, este bien o mal
# en git. Y lo que hay en git lo comprueba BuildAPK antes de compilar, que es donde el defecto
# muerde de verdad.
COPIA_AJUSTES="${TMPDIR:-/tmp}/bateria_ajustes_$$.asset"
cp "$AJUSTES" "$COPIA_AJUSTES" 2>/dev/null || true

# Lo que se diga aqui se imprime AL FINAL, despues del veredicto de las pruebas: un aviso que
# sale antes de 300 lineas de salida de Unity no lo lee nadie. Este se perdio asi una vez.
NOTA_AJUSTES=""

restaurar() {
  if [ -f "$COPIA_AJUSTES" ] && ! cmp -s "$COPIA_AJUSTES" "$AJUSTES"; then
    cp "$COPIA_AJUSTES" "$AJUSTES"
    NOTA_AJUSTES="Restaurado $AJUSTES: el batchmode se llevo las referencias de OpenXR."
  fi
  rm -f "$COPIA_AJUSTES"

  # Y SE AVISA SI EL ARCHIVO DIFIERE DE GIT, lo haya tocado esta corrida o no.
  #
  # El guardian de arriba cubre lo que pela el batchmode, pero no es el unico que lo pela: el
  # EDITOR INTERACTIVO tambien quita las referencias de XR segun que plataforma tenga activa, y
  # eso ocurre fuera de este script. Paso dos veces, y la segunda despues de arreglar el
  # guardian: el proyecto se queda sin las referencias de OpenXR y nadie se entera hasta que el
  # APK arranca en negro.
  #
  # No se arregla desde aqui -el archivo es de Unity y puede haber cambios legitimos dentro-,
  # pero decirlo cuesta tres lineas y la respuesta casi siempre es la de abajo.
  if ! git diff --quiet -- "$AJUSTES" 2>/dev/null; then
    echo "OJO: $AJUSTES difiere de git. Mira el diff antes de compilar; si faltan las"
    echo "     referencias de XR: git checkout -- $AJUSTES"
  fi

  [ -n "$NOTA_AJUSTES" ] && echo "$NOTA_AJUSTES"
  return 0
}
# UN SOLO trap PARA LAS DOS COSAS. `trap` no acumula: declarar un segundo manejador para EXIT
# sustituye al primero, asi que `trap restaurar EXIT` a secas se habria llevado por delante la
# liberacion del candado y el proyecto habria quedado bloqueado tras la primera corrida.
trap 'restaurar; liberar_candado' EXIT

echo "Corriendo pruebas EditMode${NOMBRE:+ (filtro: $NOMBRE)}..."
set +e
"$UNITY" -batchmode -runTests -testPlatform EditMode \
         -projectPath "$RAIZ" \
         -testResults "$RESULTADOS" \
         -logFile "$BITACORA" \
         ${FILTRO[@]+"${FILTRO[@]}"}
CODIGO=$?
set -e

# El codigo de salida de Unity no distingue "fallaron pruebas" de "no pudo arrancar", asi que
# el veredicto se lee del XML. Sin XML no hubo corrida, y eso es un fallo distinto.
if [ ! -f "$RESULTADOS" ]; then
  echo "No se escribio $RESULTADOS: la corrida no llego a empezar. Codigo $CODIGO." >&2
  echo "Ultimas lineas de $BITACORA:" >&2
  tail -30 "$BITACORA" >&2 || true
  exit 1
fi

# UN SOLO awk, SIN TUBERIA. Con `sed ... | awk '...exit'`, awk cierra la tuberia al salir y
# sed muere de SIGPIPE: con pipefail el pipeline devuelve 141 y set -e aborta el script sin
# imprimir nada. Con un filtro no se veia -el XML de quince pruebas cabe antes de que awk
# salga-, y con la suite completa fallaba siempre. Era una carrera, no una condicion.
leer() {
  awk -v k="$1" '/<test-run/ {
    if (match($0, k"=\"[0-9]+\"")) { s = substr($0, RSTART, RLENGTH); gsub(/[^0-9]/, "", s); print s }
    exit
  }' "$RESULTADOS"
}

TOTAL=$(leer total); PASARON=$(leer passed); FALLARON=$(leer failed)
OMITIDAS=$(leer skipped)
: "${TOTAL:=0}" "${PASARON:=0}" "${FALLARON:=0}" "${OMITIDAS:=0}"

echo "$PASARON de $TOTAL pasaron, $FALLARON fallaron, $OMITIDAS omitidas."

if [ "$FALLARON" -gt 0 ]; then
  echo
  echo "Fallaron:"
  # El nombre y el mensaje de cada caso fallido, que es lo unico que hace falta para arreglarlo.
  #
  # SOLO DE LOS CASOS. Los nodos <test-suite> fallidos traen su propio <message> -"One or more
  # child tests had errors"- y sin filtrar aparecian tres veces encima del primer fallo real,
  # que es justo donde se mira primero.
  awk '
    /<test-case/ {
      caso = 0
      if ($0 ~ /result="Failed"/) {
        caso = 1; dicho = 0
        if (match($0, /name="[^"]*"/)) print "  - " substr($0, RSTART + 6, RLENGTH - 7)
      }
      next
    }
    /<test-suite/ { caso = 0; next }
    caso && !dicho && /<message>/ {
      sub(/.*<message>/, ""); sub(/<\/message>.*/, "")
      gsub(/<!\[CDATA\[|\]\]>/, ""); gsub(/&#xD;|&#xA;/, " ")
      gsub(/^[ \t]+|[ \t]+$/, "")
      if (length($0) > 1) { print "      " $0; dicho = 1 }
    }' "$RESULTADOS"
  echo
  echo "XML completo: $RESULTADOS"
  exit 1
fi

[ "$TOTAL" -gt 0 ] || { echo "Cero pruebas corridas: revisa el filtro." >&2; exit 1; }
echo "Verde."
