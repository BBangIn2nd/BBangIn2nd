#!/bin/bash
# Compile check of Assembly-CSharp (runtime) and Assembly-CSharp-Editor against Unity 6000.3 reference DLLs.
cd /home/claude/work
CSC="dotnet /usr/lib/dotnet/sdk/8.0.131/Roslyn/bincore/csc.dll"
REFS=""
for f in /home/claude/refs/*.dll; do
  case "$(basename $f)" in
    UnityEditor*|Unity.TextMeshPro.Editor.dll|Unity.RenderPipelines.Universal.Editor.dll|Unity.RenderPipelines.Core.Editor.dll|Assembly-CSharp-Editor*) ;;
    *) REFS="$REFS -r:$f";;
  esac
done
EREFS=""
for f in /home/claude/refs/UnityEditor*.dll /home/claude/refs/Unity.TextMeshPro.Editor.dll /home/claude/refs/Unity.RenderPipelines.Universal.Editor.dll /home/claude/refs/Unity.RenderPipelines.Core.Editor.dll; do EREFS="$EREFS -r:$f"; done
find Assets -name "*.cs" -not -path "*/Editor/*" -not -path "Assets/Plugins/*" > /tmp/rt_files.txt
find Assets -name "*.cs" -path "*/Editor/*" -not -path "Assets/Plugins/*" > /tmp/ed_files.txt
DEF_RT=$(cat /home/claude/defines_rt.txt)
DEF_ED=$(cat /home/claude/defines_ed.txt)
mkdir -p /tmp/out
$CSC -nologo -noconfig -nostdlib -target:library -langversion:9.0 -nowarn:0169,0649,0414,0618,0067,0168,0219,CS8632 -define:"$DEF_RT" $REFS $EREFS -out:/tmp/out/Assembly-CSharp.dll @/tmp/rt_files.txt 2>&1 | grep -E "error|warning CS0162" | sort -u | head -${1:-60}
echo "RT exit: ${PIPESTATUS[0]}"
if [ -f /tmp/out/Assembly-CSharp.dll ]; then
$CSC -nologo -noconfig -nostdlib -target:library -langversion:9.0 -nowarn:0169,0649,0414,0618,0067,0168,0219,CS8632 -define:"$DEF_ED" $REFS $EREFS -r:/tmp/out/Assembly-CSharp.dll -out:/tmp/out/Assembly-CSharp-Editor.dll @/tmp/ed_files.txt 2>&1 | grep -E "error" | sort -u | head -${1:-60}
echo "ED exit: ${PIPESTATUS[0]}"
fi

# Player build check (no UNITY_EDITOR, no editor assemblies)
DEF_PL=$(echo "$DEF_RT" | tr ';' '\n' | grep -v '^UNITY_EDITOR' | paste -sd';')
$CSC -nologo -noconfig -nostdlib -target:library -langversion:9.0 -nowarn:0169,0649,0414,0618,0067,0168,0219,CS8632 -define:"$DEF_PL" $REFS -out:/tmp/out/Player.dll @/tmp/rt_files.txt 2>&1 | grep -E "error" | sort -u | head -${1:-60}
echo "PLAYER exit: ${PIPESTATUS[0]}"
