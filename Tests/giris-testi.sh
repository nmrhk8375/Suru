#!/bin/bash
set -eu
umask 077
base="$HOME/.local/share/suru-test"
ctl=/usr/lib/postgresql/16/bin/pg_ctl
if ! "$ctl" -D "$base/db" status >/dev/null; then
  "$ctl" -D "$base/db" -l "$base/log" -w start
fi
export SURU_DB="Host=127.0.0.1;Port=55432;Database=suru;Username=suru;Password=$(cat "$base/db-key")"
exec dotnet "$base/login.dll"
