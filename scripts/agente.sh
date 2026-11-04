#!/usr/bin/env bash
# Pasarle un bloque de trabajo a opencode, con las banderas correctas.
#
# EXISTE PORQUE LA LINEA A MANO SE PIERDE. El primer intento arranco la interfaz interactiva
# en vez del subcomando -el log decia args=[], o sea cero argumentos- y el segundo no llego a
# arrancar. Una linea de 200 caracteres con comillas anidadas y $(cat ...) dentro se corta al
# pegarla, y el sintoma -"no hizo nada"- no se parece a la causa.
#
# Uso:
#   scripts/agente.sh 0                              el encargo del bloque 0, modelo por omision
#   scripts/agente.sh 0 opencode-go/kimi-k3.1-pro    con otro modelo
#   scripts/agente.sh                                lista los encargos disponibles
set -euo pipefail

RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
OC="$HOME/.opencode/bin/opencode"
ENCARGOS="$RAIZ/docs/agentes"
MODELO_POR_OMISION="opencode-go/claude-haiku-5-5"

listar() {
  echo "Encargos en docs/agentes/:"
  for f in "$ENCARGOS"/bloque-*.md; do
    [ -e "$f" ] || { echo "  (ninguno)"; return; }
    n=$(basename "$f" .md); n=${n#bloque-}
    echo "  $n"
  done
}

[ $# -ge 1 ] || { listar; echo; echo "uso: scripts/agente.sh <bloque> [modelo]"; exit 1; }

BLOQUE="$1"
MODELO="${2:-$MODELO_POR_OMISION}"

[ -x "$OC" ] || { echo "No encuentro opencode en $OC" >&2; exit 1; }

# Se resuelve con glob para no tener que repetir el nombre completo del archivo.
ENCARGO=$(ls "$ENCARGOS"/bloque-"$BLOQUE"-*.md 2>/dev/null | head -1 || true)
if [ -z "$ENCARGO" ]; then
  echo "No hay encargo para el bloque '$BLOQUE'." >&2
  listar >&2
  exit 1
fi

# El encargo vacio es el fallo silencioso que hay que descartar: si $(cat ...) devuelve nada,
# opencode arranca y se queda sin tarea, y la sesion parece no haber existido.
PALABRAS=$(wc -w < "$ENCARGO" | tr -d ' ')
[ "$PALABRAS" -gt 20 ] || { echo "El encargo $ENCARGO tiene $PALABRAS palabras: esta vacio o truncado." >&2; exit 1; }

if pgrep -lf "Unity.app/Contents/MacOS/Unity" | grep -q -- "$RAIZ"; then
  echo "AVISO: Unity tiene abierto este proyecto. El agente no podra correr las pruebas"
  echo "       -scripts/pruebas.sh se niega- y va a dar vueltas sin compuerta. Cierralo."
  echo
fi

SUCIO=$(cd "$RAIZ" && git status --porcelain | wc -l | tr -d ' ')

cat <<FIN
Bloque   : $BLOQUE
Encargo  : ${ENCARGO#$RAIZ/}  ($PALABRAS palabras)
Modelo   : $MODELO
Proyecto : $RAIZ
Arbol    : $SUCIO archivos con cambios sin confirmar

FIN

cd "$RAIZ"
# --standalone: servidor propio, para no depender del servicio de fondo, que puede ser de otra
#   build y hacer fallar a run antes de crear la sesion.
# --print-logs: si se cae, que diga por que en vez de salir en silencio.
exec "$OC" run \
  --standalone \
  --auto \
  --print-logs --log-level warn \
  -m "$MODELO" \
  --title "bloque $BLOQUE" \
  "$(cat "$ENCARGO")"
