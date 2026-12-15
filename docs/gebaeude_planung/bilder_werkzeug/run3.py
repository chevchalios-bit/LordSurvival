import sys; sys.path.insert(0,'.')
import gp3, rows3, os
os.makedirs('../bilder_v3',exist_ok=True)
for n in sys.argv[1:]:
    b=rows3.get(n); gp3.build3(b,f'../bilder_v3/{n}.png'); print(n,b['fp'])
