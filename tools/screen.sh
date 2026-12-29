#!/bin/bash
# One private screen (own KWin, own Xwayland, virtual output) that all runs of this project share.   tools/screen.sh start|stop|env    then: eval "$(tools/screen.sh env)"
S="$HOME/idle8/work-dbf/screen"; mkdir -p "$S"/{config,data,cache,state}
case "${1:-env}" in
  start) [ -f "$S/env" ] && kill -0 "$(cat "$S/pid" 2>/dev/null)" 2>/dev/null && { echo "already up"; exit; }; rm -f "$S/env"
    printf '#!/bin/bash\n{ echo "export DISPLAY=$DISPLAY"; echo "export XAUTHORITY=$XAUTHORITY"; echo "export WAYLAND_DISPLAY=$WAYLAND_DISPLAY"; } > %q; exec sleep infinity\n' "$S/env" > "$S/hold.sh"; chmod +x "$S/hold.sh"
    export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/run/user/$(id -u)}"
    XDG_CONFIG_HOME="$S/config" XDG_DATA_HOME="$S/data" XDG_CACHE_HOME="$S/cache" XDG_STATE_HOME="$S/state" setsid nohup dbus-run-session -- kwin_wayland --virtual --no-lockscreen --xwayland --socket dbf-screen --width "${W:-1920}" --height "${H:-1080}" --exit-with-session "$S/hold.sh" > "$S/kwin.log" 2>&1 & echo $! > "$S/pid"
    for i in $(seq 50); do [ -s "$S/env" ] && break; sleep .2; done; cat "$S/env" 2>/dev/null || { echo "did not start"; tail -5 "$S/kwin.log"; exit 1; };;
  stop) kill -TERM -- -"$(cat "$S/pid")" 2>/dev/null; rm -f "$S/env" "$S/pid";;
  env) cat "$S/env" 2>/dev/null;;
esac
