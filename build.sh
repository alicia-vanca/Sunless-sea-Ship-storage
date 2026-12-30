#!/bin/sh
# Biên dịch plugin: build.sh [thư mục game]
set -e
cd "$(dirname "$0")"
G="${1:-D:/Personal/Steam/steamapps/common/SunlessSea}"; M="$G/Sunless Sea_Data/Managed"
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
mkdir -p build
set --
for n in netstandard UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule Sunless.Game Failbetter.Core; do set -- "$@" "-r:$(cygpath -w "$M/$n.dll")"; done
for n in BepInEx 0Harmony; do set -- "$@" "-r:$(cygpath -w "$G/BepInEx/core/$n.dll")"; done
"$CSC" -nologo -target:library -optimize+ -codepage:65001 -out:build\\ShipStorage.dll "$@" src\\*.cs
echo "Built build/ShipStorage.dll"
"$CSC" -nologo -codepage:65001 -out:build\\StoreTests.exe src\\Store.cs tests\\StoreTests.cs
./build/StoreTests.exe >/dev/null && echo "Store tests: passed"
