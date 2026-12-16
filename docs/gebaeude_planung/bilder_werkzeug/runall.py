import sys,copy,traceback; sys.path.insert(0,'.')
import gp3,rows,auto3
import rows3
SIX=set(rows3.G.keys())
ok=[];bad=[]
sel=set(sys.argv[1:])
for r in rows.ROWS:
    n=r['n']
    if n in SIX or (sel and n not in sel): continue
    try:
        b=auto3.auto(copy.deepcopy(r)); gp3.build3(b,'../bilder_v3/%s.png'%n); ok.append(n)
    except Exception as e:
        bad.append((n,repr(e)[:90]))
print(len(ok),bad)
