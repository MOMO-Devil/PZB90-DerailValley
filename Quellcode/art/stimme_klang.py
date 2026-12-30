import soundfile as sf,numpy as np,wave,itertools
from scipy.signal import butter,sosfiltfilt
def los(ein,aus,hp,lp,pr,verd):
    x,sr=sf.read(ein,dtype='float64'); e=np.convolve(np.abs(x),np.ones(200)/200,'same'); i=np.where(e>.006)[0]; x=x[max(0,i[0]-900):i[-1]+1500]
    x=sosfiltfilt(butter(1,hp,'high',fs=sr,output='sos'),x)
    if lp: x=sosfiltfilt(butter(2,lp,'low',fs=sr,output='sos'),x)
    if pr: x=x+pr*sosfiltfilt(butter(1,(1800,5200),'band',fs=sr,output='sos'),x)
    if verd:
        h=np.sqrt(np.convolve(x*x,np.ones(880)/880,'same'))+1e-4; g=np.minimum(2.0,(.16/h)**verd); x=x*np.convolve(g,np.ones(880)/880,'same')
    x=.92*x/np.abs(x).max(); n=int(.01*sr); x[:n]*=np.linspace(0,1,n); m=int(.04*sr); x[-m:]*=np.linspace(1,0,m)
    with wave.open(aus,'wb') as w: w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes((x*32000).astype('<i2').tobytes())
for k,(hp,lp,pr,v) in enumerate([(180,0,0,0),(180,0,.25,0),(220,8000,.25,.2),(220,7500,.3,.3),(260,7000,.3,.25)]):
    los('g_high_zug_0_1.0.wav',f'h_zug_{k}.wav',hp,lp,pr,v); los('g_high_zwang_0_1.0.wav',f'h_zwang_{k}.wav',hp,lp,pr,v)
