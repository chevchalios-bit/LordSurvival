#!/bin/bash
# kb.sh <ordner-res> <praefix> name... : Cloud-Spielbilder nacheinander, Marker /tmp/kb_<praefix>.fertig
O=$1; P=$2; shift 2; rm -f /tmp/kb_$P.fertig
cd /tmp/gs/game && timeout 900 xvfb-run -a -s "-screen 0 1280x720x24" godot --headless --path . --import > /tmp/gimport_$P.log 2>&1
for n in "$@"; do INHALT=$O/$n.glb D=/tmp/gs bash /tmp/ck/kurzbild.sh ${P}_$n > /dev/null 2>&1; echo "$n" >> /tmp/kb_$P.log; done
touch /tmp/kb_$P.fertig
