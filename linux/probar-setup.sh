#!/usr/bin/env bash
set -euo pipefail

aqui="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
casa="$(mktemp -d)"
trap 'rm -rf "$casa"' EXIT
mkdir -p "$casa/.claude"
original='{"model":"opus","statusLine":{"type":"command","command":"mi-barra"}}'
printf '%s' "$original" > "$casa/.claude/settings.json"

setup() {
    env -u CLAUDE_CONFIG_DIR -u CONVERSACIONES_DATOS -u XDG_DATA_HOME -u XDG_CONFIG_HOME -u XDG_BIN_HOME \
        HOME="$casa" PATH="$HOME/.dotnet:$PATH" bash "$aqui/setup.sh" "$@" 2>&1
}
verificar() { if eval "$2"; then echo "ok    $1"; else echo "FALLA $1"; exit 1; fi; }

mkdir -p "$casa/.local/bin"
printf '#!/bin/bash\ntouch "%s/viejo-ejecutado"\n' "$casa" > "$casa/.local/bin/conversaciones"
chmod +x "$casa/.local/bin/conversaciones"

setup --instalar > "$casa/instalar.txt"
verificar "no ejecuta el binario viejo"   '[ ! -e "$casa/viejo-ejecutado" ]'
estado="$(setup)"
verificar "instala el icono"              '[ -s "$casa/.local/share/icons/hicolor/256x256/apps/hilos-de-claudio.png" ]'
verificar "crea el autostart"             'grep -q "^Exec=$casa/.local/bin/conversaciones$" "$casa/.config/autostart/conversaciones.desktop"'
verificar "registra hooks y statusLine"   'grep -q vigilar "$casa/.claude/settings.json" && grep -q "luego .mi-barra" "$casa/.claude/settings.json"'
verificar "el estado los da por buenos"   'grep -q "ok.*guardado al 95%" <<<"$estado" && grep -q "ok.*arranque con la sesion" <<<"$estado"'

setup --desinstalar > /dev/null
verificar "devuelve el settings original" '[ "$(tr -d " \n" < "$casa/.claude/settings.json")" = "$original" ]'
verificar "saca icono, autostart y binario" '[ ! -e "$casa/.local/share/icons/hicolor/256x256/apps/hilos-de-claudio.png" ] && [ ! -e "$casa/.config/autostart/conversaciones.desktop" ] && [ ! -e "$casa/.local/bin/conversaciones" ]'
