#!/bin/sh
# Builds the Drover version.dll shim (x64) with MinGW-w64.
cd "$(dirname "$0")"
gcc -O2 -s -shared -o version.dll shim.c version.def -Wall -Wextra -Wno-cast-function-type -static-libgcc
