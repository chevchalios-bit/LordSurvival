from rows import ROWS
def V(x,y,w,h,fl,fh,roof,rh=0,r=None,o=None,k=None,ke=False,**kw):
    d=dict(x=x,y=y,w=w,h=h,fl=fl,fh=fh,roof=roof,rh=rh,r=r or [],ke=ke); 
    if o: d['o']=o
    if k: d['k']=k
    d.update(kw); return d
G={}
G['04']=dict(vols=[
 V(0,4,14,10,1,5,'gable',2.5,['Fahrzeughalle:110'],ax='x',name='Fahrzeughalle',nowin=False),
 V(14,5,7,11,2,4,'hip',2.5,['Büro:16','Atemschutz:14','Teeküche:9','Umkleide/WC:18','Treppe:12'],['Schulung:36','Ruhe:20','Büro:12','Treppe:12'],['Technik:20','Archiv:24','Treppe:12'],ke=True,name='Wachtrakt',sign=True),
 V(15,1,4,4,4,4,'pyr',3.5,['Schlauchturm:16'],name='Schlauchturm'),
 V(0,0,9,4,1,3.5,'shed',1.2,['Werkzeug:18','Werkstatt:18'],sl='R',ax='x',name='Anbau'),
 ],feats=[('canopy',0,14,14,2,4.8,'Vordach Tore'),('canopy',16,16,4,2,3.0,'Eingang'),('erker',21,8,3,1,'E',[0,1]),('chimney',19,6,10,3)],
 doors=[('S',1,13,4,'gate'),('S',7,13,4,'gate'),('S',17,15,2,'door')])
G['05b']=dict(vols=[
 V(3,0,6,4,1,6,'hip',3,['Chor:24'],name='Chor'),
 V(2,4,8,14,1,8,'gable',5,['Altarraum:20','Kirchenschiff:92'],ke=True,k=['Gruft:100','Technik:12'],ax='y',name='Schiff'),
 V(0,6,2,10,1,4,'shed',1.5,['Seitenkapelle:20'],sl='L',ax='y',name='Seitenschiff W'),
 V(10,6,2,10,1,4,'shed',1.5,['Seitenkapelle:20'],sl='R',ax='y',name='Seitenschiff O'),
 V(9,1,3,5,1,4,'hip',1.5,['Sakristei:15'],name='Sakristei'),
 V(3,18,6,4,1,14,'spire',9,['Turmhalle:24'],name='Turm',sign=True),
 ],feats=[('canopy',4,22,4,2,3.2,'Portal'),('chimney',10,2,5,2.5)],
 doors=[('S',5,21,2,'door'),('E',11,10,2,'door')])
G['07']=dict(vols=[
 V(16,2,12,12,4,4,'flat',0,['Foyer/Anmeldung:60','Cafeteria:40','Treppe/Lift:16'],['Station:80','Stationszimmer:30','Treppe/Lift:16'],['Technik:60','Küche:50','Treppe:16'],ke=True,name='Mittelbau',sign=True),
 V(0,4,16,10,3,4,'flat',0,['Ambulanz:60','Röntgen:40','Apotheke:30','Treppe:12'],['Station:80','Zimmer:40','Treppe:12'],['Radiologie:80','Wäscherei:40','Treppe:12'],ke=True,name='Westflügel'),
 V(28,0,16,14,5,4,'flat',0,['Notaufnahme:60','Aufnahme:40','Treppe/Lift:20','Labor:30'],['Station:90','Stationszimmer:40','Treppe/Lift:20'],['Pathologie:40','Lager:60','Treppe:20'],ke=True,name='Bettenhaus'),
 V(19,14,6,2,1,5,'flat',0,['Windfang:12'],nowin=True,name='Foyer'),
 V(30,14,10,2,1,4,'flat',0,['Rettungsannahme:20'],name='Notaufnahme'),
 V(13,1,3,3,4,4,'flat',0,['Treppe:9'],name='Treppenhaus'),
 ],feats=[('canopy',15,16,12,3,4.5,'Vordach Haupteingang'),('canopy',29,16,12,3,4.2,'Vorfahrt Rettung'),('erker',6,14,4,1,'S',[0,1,2]),('roofbox',3,6,4,3,12,2.5),('roofbox',30,2,4,3,20,2.5),('chimney',2,5,12,6),('helipad',38,8,10)],
 doors=[('S',20,15,3,'glass'),('S',33,15,4,'gate'),('S',2,13,2,'door')])
G['01']=dict(vols=[
 V(3,3,9,7,1,4,'shed',1.4,['Verkauf:36','Kasse/Café:12','WC:6'],sl='L',ax='x',name='Shop',sign=True),
 V(12,3,4,5,1,3.5,'hip',1.5,['Lager/Büro:20'],name='Lager'),
 V(18,2,5,9,1,4.5,'gable',1.8,['Waschhalle:45'],ax='y',name='Waschhalle'),
 V(5,10,4,1,1,3.2,'flat',0,['Windfang:4'],name='Windfang'),
 ],feats=[('canopy',0,12,17,7,5.0,'Tankdach / 4 Zapfinseln'),('roofbox',5,4,3,2,4,1.0),('mast',18,9)],
 doors=[('S',6,10,2,'glass'),('S',19,10,3,'gate')])
G['10']=dict(vols=[
 V(0,4,20,14,1,5,'saw',1.5,['Verkaufshalle:230','Kasse/Eingang:30','Pfandraum:12'],ke=True,k=['Lager:150','Technik:40'],name='Verkaufshalle',sign=True),
 V(0,4,8,6,1,3.5,'flat',0,['Büro:20','Sozialraum:16','WC:6'],z=1,zh=5,name='Büro-Aufbau'),
 V(20,0,9,10,1,6.5,'gable',1.8,['Wareneingang:40','Lager:50'],ax='x',name='Anlieferung'),
 V(20,10,6,5,1,3.5,'flat',0,['Kühlraum:20','Technik:10'],name='Kühlanbau'),
 V(4,18,10,2,1,4,'flat',0,['Windfang/Wagenhalle:20'],nowin=True,name='Windfang'),
 ],feats=[('canopy',2,20,14,2,3.5,'Vordach / Wagenstellplatz'),('roofbox',22,11,3,3,3.5,1.2),('roofbox',12,6,3,3,5,1.2),('mast',27,9)],
 doors=[('S',7,19,4,'glass'),('S',26,9,3,'gate')])
G['06']=dict(vols=[
 V(0,0,8,9,1,5,'gable',2.5,['Werkhalle:56','Hebebühnen:16'],ax='y',name='Werkhalle'),
 V(8,3,4,6,1,3.5,'shed',1.2,['Büro:12','Teilelager:8','WC:4'],sl='R',ax='x',name='Büro',sign=True),
 V(8,0,4,3,1,3,'shed',1,['Altteile:12'],sl='R',ax='x',name='Anbau'),
 ],feats=[('canopy',8,9,4,2,3.0,'Vordach Büro'),('chimney',6,1,6.5,2.5),('mast',11,7)],
 doors=[('S',2,8,4,'gate'),('S',9,8,2,'door')])
DROP={'04':['Schlauchturm'],'07':['Heli-Pad','Bettenhaus'],'01':['Waschhalle','Vordach+Zapfsäulen'],'10':[],'06':[],'05b':[]}
def get(n):
    b=dict([r for r in ROWS if r['n']==n][0]); g=dict(G[n]); b.update(g)
    b['extras']=[e for e in b['extras'] if not any(e[0].startswith(d) for d in DROP.get(n,[]))]; return b
