#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
cat MDMFixToolClone.exe.part00 MDMFixToolClone.exe.part01 > MDMFixToolClone.exe
chmod +x MDMFixToolClone.exe MDMFixToolLinux
echo "MDMFixToolClone.exe reassembled."
sha256sum -c SHA256SUMS
echo "5a046fe5d371693fc138b2036791a289a8bd506c9af33d8656060d9d2a0c6f90  MDMFixToolClone.exe" | sha256sum -c -
