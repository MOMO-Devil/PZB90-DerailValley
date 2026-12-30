import re
SLOW=70; exp={}
for f in('/tmp/ch.txt','/tmp/de.txt','/tmp/dv.txt'):
    kind=None
    for l in open(f):
        m=re.match(r"^\s+-\s+(Signals|ShuntingSignals|DisplaySignals)",l)
        if m: kind=m.group(1)
        if 'ind:' in l: kind='ind'
        if 'distant:' in l and not l.strip().startswith('-'): kind='Signals'
        m=re.match(r"^\s{6,8}'([^']+)' (.*)$",l)
        if not m or kind!='Signals': continue
        i,rest=m.groups()
        ann=False
        if re.match(r'^\w+ STOP',rest): ann=False
        elif re.search(r"NextIds=\['(STOP_|N40|N60|N70|RESTRICTED|FB2|FB3)",rest) and 'RESERVED_SELF' not in rest: ann=True
        elif 'IsParentAspect' in rest: ann=True
        exp.setdefault(i,set()).add(ann)
for i,s in sorted(exp.items()): print(i,int(any(s)),sep='\t'); assert len(s)==1,(i,s)
