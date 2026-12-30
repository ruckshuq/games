"""Builds the website in docs/ from hub.json and games/*/game.json.   python build.py
The first game in hub.json gets the big spot on the front page. Adding a game: make games/<name>/ with a game.json and an img folder, add <name> to "order" in hub.json, run this."""
import html,json,pathlib,shutil
R=pathlib.Path(__file__).resolve().parent; D=R/'docs'; e=lambda s:html.escape(str(s),quote=True)
hub=json.loads((R/'hub.json').read_text(encoding='utf-8')); G=[(s,json.loads((R/'games'/s/'game.json').read_text(encoding='utf-8'))) for s in hub['order']]
extra={p.parent.name for p in (R/'games').glob('*/game.json')}-set(hub['order']); assert not extra,f'not listed in hub.json: {extra}'
def img(slug,i,pre,**a):
    from_=R/'games'/slug/'img'/i['img']; assert from_.exists(),from_
    b=from_.read_bytes(); assert b[8:12]==b'WEBP',f'{from_.name}: pictures should be .webp'
    if b[12:16]==b'VP8X': w,h=1+int.from_bytes(b[24:27],'little'),1+int.from_bytes(b[27:30],'little')
    elif b[12:16]==b'VP8L': n=int.from_bytes(b[21:25],'little'); w,h=(n&16383)+1,(n>>14&16383)+1
    else: w,h=int.from_bytes(b[26:28],'little')&16383,int.from_bytes(b[28:30],'little')&16383
    return f'<img src="{pre}img/{e(i["img"])}" width="{w}" height="{h}" alt="{e(i["alt"])}"'+''.join(f' {k}="{v}"' for k,v in a.items())+'>'
def page(title,desc,url,body,pre,style='',card=None):
    og=f'<meta property="og:image" content="{e(card)}">\n<meta name="twitter:card" content="summary_large_image">\n' if card else ''
    return f'''<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{e(title)}</title>
<meta name="description" content="{e(desc)}">
<meta property="og:title" content="{e(title)}">
<meta property="og:description" content="{e(desc)}">
<meta property="og:url" content="{e(url)}">
{og}<link rel="icon" type="image/svg+xml" href="{pre}icon.svg">
<link rel="stylesheet" href="{pre}style.css">
<script src="{pre}glass.js" defer></script>
</head>
<body{style}>
<canvas id="liquid" aria-hidden="true"></canvas>
{body}
</body>
</html>
'''
css=lambda g:' style="'+';'.join(f'--{k}:{e(v)}' for k,v in g['colors'].items())+'"'
def nav(pre,here=None): return f'<nav class="top glass lens"><a href="{pre or "./"}"'+('' if here else ' aria-current="page"')+'>All games</a>'+''.join(f'<a href="{pre}{s}/"'+(' aria-current="page"' if s==here else '')+f'>{e(x["name"])}</a>' for s,x in G)+'</nav>'
morph=lambda s:f'view-transition-name:shot-{s}'   # the picture glides from the front page to its game page
def hero(slug,g,pre,tag,more=''):
    d=g['download']; pic=img(slug,g['hero'],pre,fetchpriority='high',style=morph(slug))
    return f'<div class="shot{" glass tilt" if g.get("frame") else ""}">{pic}</div><div class="panel glass lens"><p class="kind">{e(g["kind"])}</p><{tag}>{e(g["name"])}</{tag}><p class="tag">{e(g["tagline"])}</p><p class="do"><a class="get" href="{e(d["url"])}">{e(d["label"])}</a>{more}</p><p class="small">{e(d["note"])}</p></div>'
def game(slug,g):
    d=g['download']; b=[nav('../',slug)]
    b.append(f'<header class="hero{" framed" if g.get("frame") else ""}">{hero(slug,g,"","h1")}</header>\n<main>')
    b.append('<section class="about"><div>'+''.join(f'<p>{e(p)}</p>' for p in g['about'])+'</div>'+(f'<p class="warn glass"><b>{e(g.get("warn_title","Before you play:"))}</b> {e(g["warn"])}</p>' if g.get('warn') else '')+'</section>')
    for s in g.get('sections',[]):
        b.append(f'<section><h2>{e(s["title"])}</h2><div class="{e(s["layout"])}">'+''.join(f'<figure class="glass">{img(slug,i,"",loading="lazy")}<figcaption><h3>{e(i["title"])}</h3><p>{e(i["text"])}</p></figcaption></figure>' for i in s['items'])+'</div></section>')
    b.append('<section class="split" id="install"><div class="glass"><h2>Install</h2><ol>'+''.join(f'<li>{e(x)}</li>' for x in g['steps'])+f'</ol><a class="get" href="{e(d["url"])}">{e(d["label"])}</a></div><div class="glass"><h2>You need</h2><ul>'+''.join(f'<li>{e(x)}</li>' for x in g['needs'])+'</ul></div></section>')
    b.append('<section class="split"><div class="glass"><h2>'+e(g.get('controls_title','Controls'))+'</h2><table>'+''.join(f'<tr><th scope="row">{e(k)}</th><td>{e(v)}</td></tr>' for k,v in g['controls'])+'</table></div><div class="glass"><h2>If you get stuck</h2>'+''.join(f'<details><summary>{e(q)}</summary><p>{e(a)}</p></details>' for q,a in g['help'])+(('<h2 class="more">More</h2><ul>'+''.join(f'<li><a href="{e(u)}">{e(t)}</a></li>' for t,u in g['links'])+'</ul>') if g.get('links') else '')+'</div></section>')
    b.append(f'</main>\n<footer><p>{g["credits"]}</p><p><a href="{e(hub["repo"])}">Source on GitHub</a></p></footer>')
    return page(g['name'],g['tagline'],hub['url']+slug+'/','\n'.join(b),'../',css(g),f'{hub["url"]}{slug}/img/{g["hero"]["img"]}')
if D.exists(): shutil.rmtree(D)
D.mkdir(); (D/'.nojekyll').write_text(''); shutil.copy(R/'site/style.css',D); shutil.copy(R/'site/icon.svg',D); shutil.copy(R/'site/glass.js',D)
for s,g in G: (D/s).mkdir(); shutil.copytree(R/'games'/s/'img',D/s/'img'); (D/s/'index.html').write_text(game(s,g),encoding='utf-8',newline='\n')
first,fg=G[0]; more=f'<a class="see" href="{first}/">See more</a>'
slots=''.join(f'<li class="glass"{css(g)}><a href="{s}/">{img(s,g["hero"],s+"/",loading="lazy",style=morph(s))}<span class="txt"><small>{e(g["kind"])}</small><b>{e(g["name"])}</b><span>{e(g["tagline"])}</span></span></a></li>' for s,g in G[1:])
(D/'index.html').write_text(page(hub['title'],hub['intro'],hub['url'],f'{nav("")}\n<header class="hubtop"><h1>{e(hub["title"])}</h1><p>{e(hub["intro"])}</p></header>\n<main class="hub"><section class="first{" framed" if fg.get("frame") else ""}"{css(fg)}>{hero(first,fg,first+"/","h2",more)}</section><ul>{slots}</ul></main>\n<footer><p><a href="{e(hub["repo"])}">Everything here is on GitHub</a></p></footer>','',' class="home"',f'{hub["url"]}{first}/img/{fg["hero"]["img"]}'),encoding='utf-8',newline='\n')
print('built',len(G),'game pages')
