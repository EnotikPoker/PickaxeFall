#!/usr/bin/env python3
"""Original village music, ambience and event cues. All generated audio is CC0."""
from pathlib import Path
import math,random,wave,struct,subprocess,os,json,hashlib
ROOT=Path(__file__).resolve().parents[1];RES=ROOT/'Assets/PickaxeFall/Resources/Audio';rate=22050
manifest=json.loads((ROOT/'Docs/AudioSources.json').read_text())
def save(path,seconds,synth):
 path.parent.mkdir(parents=True,exist_ok=True)
 rng=random.Random(9101)
 with wave.open(str(path),'wb') as out:
  out.setparams((1,2,rate,0,'NONE','not compressed'));buf=bytearray()
  for n in range(round(seconds*rate)):
   v=synth(n/rate,rng);buf.extend(struct.pack('<h',round(max(-.95,min(.95,v))*32767)))
   if len(buf)>=88200:out.writeframes(buf);buf.clear()
  out.writeframes(buf)
 rel=str(path.relative_to(ROOT));manifest[:]=[x for x in manifest if x['file']!=rel];manifest.append({'file':rel,'author':'PickaxeFall','license':'CC0-1.0','source':'Tools/GenerateVillageAudio.py','sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
def music(t,r):
 # Four quiet, resolved pentatonic phrases, written for a 64-second loop.
 notes=[261.626,329.628,391.995,440,523.251,440,391.995,329.628];value=0
 for offset in range(3):
  step=int(t/2)-offset;age=t-step*2
  if step>=0 and 0<=age<5:
   freq=notes[(step+step//8*2)%len(notes)];env=(1-math.exp(-age*12))*math.exp(-age*1.35)
   value+=.13*env*(math.sin(math.tau*freq*age)+.12*math.sin(math.tau*freq*2*age))
 chord=[130.813,164.814,146.832,174.614][int(t/16)%4]
 value+=.025*math.sin(math.tau*chord*t)*(math.sin(math.pi*(t%16)/16)**2)
 return value*min(1,t/1.5,(64-t)/1.5)
def ambience(t,r):
 wind=.025*(r.random()*2-1)*(.5+.5*math.sin(t*.7)**2);age=t%7.5
 bird=.035*math.sin(math.tau*(1800*age+260*age*age))*math.sin(math.pi*age/.2)**2 if age<.2 else 0
 return (wind+bird)*min(1,t,(30-t))
save(RES/'Music/Village.wav',64,music);save(RES/'Sfx/village-ambience/nature.wav',30,ambience)
patterns={'village-tap':([420],.055),'village-build':([155,220,165],.10),'village-complete':([392,494,587,784],.13),'village-upgrade':([330,440,554,660,880],.10),'village-worker':([330,494],.10),'village-harvest':([523,659,784],.075)}
for name,(notes,step) in patterns.items():
 def cue(t,r,notes=notes,step=step):
  value=0
  for i,f in enumerate(notes):
   age=t-i*step
   if 0<=age<.35:value+=.3*(1-math.exp(-age*120))*math.exp(-age*18)*(math.sin(math.tau*f*age)+.12*math.sin(math.tau*f*2*age))
  return value
 save(RES/f'Sfx/{name}/{name}.wav',(len(notes)-1)*step+.4,cue)
(ROOT/'Docs/AudioSources.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
print('Original CC0 village audio generated')
