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
RESULTADOS="${TMPDIR:-/tmp}/bateria_pruebas.xml"
BITACORA="${TMPDIR:-/tmp}/bateria_pruebas.log"

[ -x "$UNITY" ] || { echo "No encuentro Unity en $UNITY" >&2; exit 1; }

# El editor abierto sobre ESTA carpeta. Se mira la linea de comandos del proceso, no solo que
# Unity exista: tener otro proyecto abierto no estorba.
if pgrep -lf "Unity.app/Contents/MacOS/Unity" | grep -q -- "$RAIZ"; then
  echo "Unity tiene abierto este proyecto. Cierralo: dos procesos sobre la misma Library se" >&2
  echo "pisan, y el sintoma es una corrida colgada o errores de compilacion inventados." >&2
  exit 1
fi

FILTRO=()
[ $# -gt 0 ] && FILTRO=(-testFilter "$1")

# Guardar el estado del archivo ANTES, para saber despues si el batchmode lo toco.
cd "$RAIZ"
SUCIO_ANTES=0
git diff --quiet -- "$AJUSTES" 2>/dev/null || SUCIO_ANTES=1

restaurar() {
  # Si ya estaba modificado antes de correr, no se toca: seria borrar trabajo de alguien.
  if [ "$SUCIO_ANTES" -eq 1 ]; then
    echo "Aviso: $AJUSTES ya estaba modificado antes de la corrida; no lo restauro."
    return
  fi
  if ! git diff --quiet -- "$AJUSTES" 2>/dev/null; then
    git checkout -- "$AJUSTES"
    echo "Restaurado $AJUSTES (el batchmode se llevo las referencias de OpenXR)."
  fi
}
trap restaurar EXIT

echo "Corriendo pruebas EditMode${1:+ (filtro: $1)}..."
set +e
"$UNITY" -batchmode -runTests -testPlatform EditMode \
         -projectPath "$RAIZ" \
         -testResults "$RESULTADOS" \
         -logFile "$BITACORA" \
         "${FILTRO[@]}"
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

leer() { sed -n '1,/<\/test-run>/p' "$RESULTADOS" | awk -v k="$1" '
  match($0, k"=\"[0-9]+\"") { s=substr($0, RSTART, RLENGTH); gsub(/[^0-9]/, "", s); print s; exit }'; }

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
