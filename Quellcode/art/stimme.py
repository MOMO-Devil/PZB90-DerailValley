# Erzeugt die beiden Ansagen. Stimme: Piper "thorsten high" (Datensatz Thorsten-Voice von Thorsten Mueller, CC0).
# Danach art/stimme_klang.py (Fassung 4) fuer den Klang des Fuehrerstandslautsprechers.
# Seit 0.4.1 zum Schluss mit einem Limiter auf -14 dBFS im Mittel angehoben, Spitzen bei -0,5 dBFS.
import wave
from piper import PiperVoice, SynthesisConfig
v=PiperVoice.load('vits-piper-de_DE-thorsten-high/de_DE-thorsten-high.onnx')
for n,s in(('zug','[[ tsˈuːkbəʔˌaɪnflʊsʊŋ ]]!'),('zwang','[[ tsvˈaŋsbrˌɛmzə ]]!')):
    with wave.open(f'g_high_{n}_0_1.0.wav','wb') as w: v.synthesize_wav(s,w,syn_config=SynthesisConfig(length_scale=1.0,noise_scale=.35,noise_w_scale=.3))
