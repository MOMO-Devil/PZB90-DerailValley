# Macht aus dem Rohbild das Shop-Symbol und den blauen Umriss fuer leere Plaetze.
import cv2,numpy as np
D='/home/claude/pzb/daten/'
a=cv2.imread('/tmp/symbol_roh.png',cv2.IMREAD_UNCHANGED); al=a[...,3]; ys,xs=np.where(al>8); a=a[ys.min():ys.max()+1,xs.min():xs.max()+1]
S=256; k=(S-20)/max(a.shape[:2]); a=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_AREA); o=np.zeros((S,S,4),np.uint8); y=(S-a.shape[0])//2;x=(S-a.shape[1])//2; o[y:y+a.shape[0],x:x+a.shape[1]]=a
f=o.copy(); f[...,:3]=np.clip(f[...,:3].astype(np.uint16)*13//10,0,255); cv2.imwrite(D+'symbol.png',f)
m=o[...,3]; g=cv2.Canny(cv2.cvtColor(o[...,:3],cv2.COLOR_BGR2GRAY),50,140); r=cv2.morphologyEx(m,cv2.MORPH_GRADIENT,np.ones((5,5),np.uint8))
q=np.zeros_like(o); q[...,:3]=(0xB3,0xA2,0x72); q[...,3]=np.maximum(np.maximum(m//5,r),(g*.6).astype(np.uint8)); cv2.imwrite(D+'symbol_leer.png',q)
