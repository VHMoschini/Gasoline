#!/bin/bash
# previa: ./run.sh <ids> [--pecas]
cd "$(dirname "$0")"; /d/PC/Blender/blender.exe -b --factory-startup --python-exit-code 1 --python gera.py -- "$(cygpath -m "$PWD")/out" "$@" 2>&1 | grep -E "CARRO|Error|line |error"
