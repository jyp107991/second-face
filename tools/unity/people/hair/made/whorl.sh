#!/bin/bash
# whorl.sh <finished fbx> <out fbx> [json]: closes the hole at the crown of loose hair in a finished model (whorl.py); the pictures stay as they are
set -e; L=$(cd "$(dirname "$0")" && pwd); PYTHON=${PYTHON:-python3}; BLENDER=${BLENDER:-blender}; f=$1; o=$2; j=${3:-{\}}; [ "$(realpath "$f")" != "$(realpath -m "$o")" ]; t=$(mktemp -d); trap 'find "$t" -delete' EXIT
"$BLENDER" -b --factory-startup --python "$L/lay_in.py" -- take "$f" "$t/hair.npz" 2>&1 | grep -E "^LAYIN|Error"
"$PYTHON" -I "$L/whorl.py" "$t/hair.npz" "$t/new.npz" "$j"
"$BLENDER" -b --factory-startup --python "$L/lay_in.py" -- put "$f" "$t/new.npz" "$o" 2>&1 | grep -E "^LAYIN|Error"
