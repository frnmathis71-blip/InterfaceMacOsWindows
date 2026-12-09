#!/usr/bin/env bash
# Compile toute la solution (y compris l'appli WPF, ciblable depuis Linux) puis lance tous les tests.
set -uo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Verger.slnx -c Release -warnaserror -v q -nologo || exit 1
dotnet test Verger.slnx -c Release --no-build --logger "console;verbosity=normal" > /tmp/verger-tests.log 2>&1
status=$?
grep -E '^\s+(Passed|Failed|Skipped) |Error Message|Assert\.|Total tests|^\s+(Passed|Failed|Skipped):|Test Run' /tmp/verger-tests.log
exit $status
