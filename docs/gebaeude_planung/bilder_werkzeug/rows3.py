from rows import ROWS
def V(x,y,w,h,fl,fh,roof,rh=0,r=None,o=None,k=None,ke=False,**kw):
    d=dict(x=x,y=y,w=w,h=h,fl=fl,fh=fh,roof=roof,rh=rh,r=r or [],ke=ke)
    if o: d['o']=o
    if k: d['k']=k
    d.update(kw); return d
G={}
G['04']=dict(vols=[
 V(0,4,10,12,1,5.5,'gable',3.5,['Fahrzeughalle:120'],ax='y',name='Fahrzeughalle'),
 V(10,8,8,12,2,4,'hip',2.8,['Büro:16','Atemschutz:14','Teeküche:9','Umkleide/WC:18','Treppe:12'],['Schulung:36','Ruhe:20','Büro:12','Treppe:12'],['Technik:20','Archiv:24','Treppe:12'],ke=True,name='Wachtrakt',sign=True),
 V(11,4,4,4,4,4,'pyr',3.5,['Schlauchturm:16'],name='Schlauchturm'),
 V(18,2,8,10,1,4.5,'gable',2.2,['Waschhalle:40','Lager:20'],ax='x',name='Nebenhalle'),
 V(0,0,10,4,1,3.5,'shed',1.2,['Werkzeug:18','Werkstatt:22'],ax='x',name='Anbau'),
 V(18,13,2,3,2,4,'shed',1.2,['Treppe:6'],['Treppe:6'],ax='y',name='Treppenvorbau'),
 ],feats=[('canopy',0,16,10,2,4.8,'Vordach Tore'),('canopy',12,20,4,2,3.0,'Eingang'),('chimney',16,10,9,3.2),('dormer',11,0,2,1,8.8),('dormer',15,0,2,1,8.8),('equip',1,6,3,9,'LKW 1',0),('equip',5.5,6,3,9,'LKW 2',0)],
 doors=[('S',1,15,4,'gate'),('S',5,15,4,'gate'),('S',13,19,2,'door'),('S',20,11,4,'gate')])
G['05b']=dict(vols=[
 V(4,0,6,6,1,6.5,'hip',3,['Chor:36'],name='Chor'),
 V(10,0,4,5,1,4,'hip',1.8,['Sakristei:20'],name='Sakristei'),
 V(0,6,14,5,1,8,'gable',4.2,['Querhaus:70'],ax='x',name='Querhaus'),
 V(3,11,8,11,1,8,'gable',5,['Kirchenschiff:88'],ke=True,k=['Gruft:80','Technik:8'],ax='y',name='Langhaus'),
 V(0,11,3,11,1,4,'shed',1.6,['Seitenkapelle:33'],ax='y',name='Seitenschiff W'),
 V(11,11,3,11,1,4,'shed',1.6,['Seitenkapelle:33'],ax='y',name='Seitenschiff O'),
 V(4,22,6,4,1,15,'spire',9,['Turmhalle:24'],name='Turm',sign=True),
 V(10,22,2,2,1,10,'pyr',2.5,['Treppe:4'],name='Treppenturm'),
 ],feats=[('canopy',5,26,4,2,3.4,'Portal'),('equip',3.6,12.5,2.6,7.5,'Bänke',0),('equip',7.8,12.5,2.6,7.5,'Bänke',0),('chimney',12,2,4,2.5)],
 doors=[('S',6,25,2,'door')])
G['07']=dict(vols=[
 V(0,0,44,9,4,4,'flat',0,['Station:90','Zimmer:60','Treppe/Lift:16'],['Station:90','Stationszimmer:50','Treppe/Lift:16'],['Technik:100','Küche:90','Treppe/Lift:16'],ke=True,name='Rücken'),
 V(0,9,12,13,3,4,'hip',4,['Ambulanz:60','Röntgen:40','Apotheke:30','Treppe:12'],['Station:80','Zimmer:40','Treppe:12'],['Radiologie:80','Wäscherei:40','Treppe:12'],ke=True,name='Altbau'),
 V(32,9,12,11,5,4,'flat',0,['Notaufnahme:60','Aufnahme:40','Treppe/Lift:20','Labor:30'],['Station:90','Stationszimmer:40','Treppe/Lift:20'],['Pathologie:40','Lager:60','Treppe:20'],ke=True,name='Bettenhaus'),
 V(15,9,14,6,3,4,'gable',3.5,['Foyer/Anmeldung:50','Cafeteria:30','Treppe/Lift:16'],['Büro:40','Station:30','Treppe/Lift:16'],ax='y',name='Risalit',sign=True),
 V(19,15,6,3,1,4.5,'flat',0,['Windfang:18'],nowin=True,name='Foyer'),
 V(32,20,12,3,1,4,'shed',1.2,['Rettungsannahme:36'],ax='x',name='Notaufnahme'),
 ],feats=[('canopy',17,18,10,3,4.2,'Vordach Haupteingang'),('canopy',33,23,10,3,4.0,'Vorfahrt Rettung'),('roofbox',34,11,4,3,20,2.5),('roofbox',10,3,6,3,16,2.5),('chimney',3,12,13,5),('helipad',36,4,12)],
 doors=[('S',20,17,3,'glass'),('S',35,22,4,'gate'),('S',3,21,2,'door')])
G['01']=dict(vols=[
 V(3,3,12,6,1,4,'shed',1.6,['Verkauf:50','Kasse/Café:16','WC:6'],ax='x',name='Shop',sign=True),
 V(3,9,6,5,1,3.6,'gable',2.2,['Café:30'],ax='y',name='Café-Flügel'),
 V(9,9,4,3,1,3.4,'flat',0,['Windfang:10'],name='Windfang'),
 V(15,3,4,6,1,3.5,'hip',1.6,['Lager/Büro:24'],name='Lager'),
 V(22,2,5,10,1,4.5,'gable',2.2,['Waschhalle:50'],ax='y',name='Waschhalle'),
 ],feats=[('canopy',0,16,20,8,5.2,'Tankdach / 4 Zapfinseln'),('equip',3,19.4,4.5,1.2,'Zapfinsel 1',0),('equip',12,19.4,4.5,1.2,'Zapfinsel 2',0),('roofbox',6,4,3,2,5.3,1.0),('mast',23,14)],
 doors=[('S',10,11,2,'glass'),('S',23,11,3,'gate'),('S',4,13,2,'door')])
G['10']=dict(vols=[
 V(0,4,20,14,1,5,'saw',1.5,['Verkaufshalle:230','Kasse/Eingang:30','Pfandraum:12'],ke=True,k=['Lager:150','Technik:40'],name='Verkaufshalle'),
 V(0,4,8,6,1,3.5,'hip',1.6,['Büro:20','Sozialraum:16','WC:6'],z=1,zh=5,name='Büro-Aufbau'),
 V(6,18,8,3,1,7.5,'flat',0,['Eingangshalle:24'],nowin=True,name='Portal',sign=True),
 V(20,8,10,10,1,4.5,'gable',2.2,['Getränkemarkt:70','Leergut:30'],ax='x',name='Getränkemarkt'),
 V(20,0,9,8,1,6.5,'gable',2.4,['Wareneingang:30','Lager:42'],ax='y',name='Anlieferung'),
 V(30,12,5,6,1,3.5,'flat',0,['Kühlraum:20','Technik:10'],name='Kühlanbau'),
 V(15,18,4,2,1,2.6,'shed',0.8,['Wagenhalle:8'],ax='x',nowin=True,name='Wagenhalle'),
 ],feats=[('canopy',4,21,12,2,3.6,'Vordach'),('roofbox',12,6,3,3,6.5,1.2),('equip',2,8,1,8,'Regal',0),('equip',5,8,1,8,'Regal',0),('equip',8,8,1,8,'Regal',0),('equip',11,8,1,8,'Regal',0),('equip',14,8,1,8,'Kühlregal',0),('roofbox',31,13,3,3,3.5,1.2),('mast',32,20)],
 doors=[('S',8,20,4,'glass')])
G['06']=dict(vols=[
 V(0,0,10,11,1,5,'gable',2.6,['Werkhalle:110'],ax='y',name='Werkhalle'),
 V(10,3,5,8,2,3,'hip',1.8,['Büro:16','Teilelager:14','WC:6'],['Pausenraum:24','Archiv:16'],ke=False,name='Büro',sign=True),
 V(10,0,5,3,1,3,'shed',1,['Altteile:15'],ax='x',name='Anbau'),
 ],feats=[('canopy',0,11,10,3,4.2,'Vordach Rolltor'),('chimney',7,2,7.0,2.5),('mast',15,11),
  ('equip',1.5,2,2.8,5.2,'Hebebühne 1\n+ Auto',0),('equip',5.7,2,2.8,5.2,'Hebebühne 2\n+ Auto',0),('equip',1,0.2,8,0.8,'Reifenregal',0),('equip',9,2,0.9,4,'Werkbank',0)],
 doors=[('S',3,10,4,'gate'),('S',12,10,2,'door')])
Z={'04':[('asphalt',-1,16,11,8),('asphalt',17,12,11,12),('pave',11,20,6,4),('gravel',-3,-3,34,3),('gravel',-3,0,3,16)],
 '05b':[('pave',-2,22,18,8),('gravel',14,0,3,26),('gravel',-2,0,2,22)],
 '07':[('asphalt',44,0,10,26),('asphalt',12,15,20,10),('asphalt',-16,9,16,16),('gravel',-4,-3,52,3),('pave',14,21,16,5)],
 '01':[('asphalt',-3,13,27,11),('asphalt',20,10,9,12),('pave',8,12,6,3)],
 '10':[('asphalt',29,0,10,10),('asphalt',35,10,5,14),('gravel',-5,-3,45,3),('pave',3,20,14,3)],
 '06':[('asphalt',-6,14,28,8),('gravel',15,0,10,11),('gravel',-8,0,8,14)]}
DROP={'04':['Schlauchturm'],'07':['Heli-Pad','Bettenhaus'],'01':['Waschhalle','Vordach+Zapfsäulen'],'10':[],'06':[],'05b':[]}
LOT={'01':(40,34),'04':(40,30),'10':(46,34),'06':(30,24),'07':(80,60),'05b':(50,48)}
def get(n):
    b=dict([r for r in ROWS if r['n']==n][0]); g=dict(G[n]); b.update(g)
    b['lot']=LOT.get(n,b['lot']); b['zones']=Z.get(n,[]); b['noequip']=True
    b['extras']=[e for e in b['extras'] if not any(e[0].startswith(d) for d in DROP.get(n,[]))]; return b
