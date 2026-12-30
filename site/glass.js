'use strict';
/* The liquid background, the light on the glass, and (in Chrome and Edge) real refraction at the glass edges.
   Without JavaScript or WebGL the page still works: style.css has a plain gradient and frosted glass. */
const still = matchMedia('(prefers-reduced-motion: reduce)');

// ---- Liquid: glossy folds in the page's own colours ----
(() => {
  const canvas = document.getElementById('liquid'), gl = canvas.getContext('webgl', { antialias: false, alpha: false });
  if (!gl) return;
  const code = `precision highp float; uniform vec2 size, mouse; uniform float time, dip; uniform vec3 bg, deep, accent;
  float fold(vec2 p){ float t = time * .055;
    p += .55 * sin(p.yx * 1.25 + vec2(t, -t * 1.3)); p += .34 * sin(p.yx * 2.3 + vec2(-t * 1.7, t + 2.));
    p += .16 * sin(p.yx * 4.1 + vec2(t * 2.1, 4. - t));
    vec2 m = p - mouse; return sin(p.x * 1.5 + p.y * 2.2) + dip * .5 * exp(-dot(m, m) * 3.); }
  void main(){
    vec2 p = (gl_FragCoord.xy * 2. - size) / min(size.x, size.y) * .8, e = vec2(.012, 0);
    float h = fold(p); vec3 n = normalize(vec3(h - fold(p + e), h - fold(p + e.yx), .021));
    float key = max(dot(n, normalize(vec3(-.45, .65, .62))), 0.), edge = pow(1. - n.z, 2.);
    vec3 c = mix(deep * .5, bg * .92, smoothstep(-1.1, 1.2, h) * .75 + key * .25);
    c += bg * edge * .32 + mix(bg, vec3(1), .5) * pow(key, 34.) * .3;                // gloss along the folds
    c = mix(c, accent, pow(max(dot(n, normalize(vec3(.8, -.45, .4))), 0.), 9.) * .3); // a rim of the accent colour
    float l = dot(c, vec3(.25, .65, .1)); if (l > .22) c *= (.22 + .09 * (1. - exp((.22 - l) / .09))) / l;   // keeps text readable
    gl_FragColor = vec4(c + (fract(sin(dot(gl_FragCoord.xy, vec2(12.9898, 78.233))) * 43758.5453) - .5) / 128., 1);
  }`;
  const program = gl.createProgram();
  for (const [type, source] of [[gl.VERTEX_SHADER, 'attribute vec2 a; void main(){ gl_Position = vec4(a, 0, 1); }'], [gl.FRAGMENT_SHADER, code]]) {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source); gl.compileShader(shader); gl.attachShader(program, shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) { console.warn(gl.getProgramInfoLog(program)); return; }
  gl.useProgram(program);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0); gl.bindAttribLocation(program, 0, 'a'); gl.vertexAttribPointer(gl.getAttribLocation(program, 'a'), 2, gl.FLOAT, false, 0, 0);
  const at = name => gl.getUniformLocation(program, name), u = Object.fromEntries(['size', 'mouse', 'time', 'dip'].map(n => [n, at(n)]));
  const style = getComputedStyle(document.body);
  for (const name of ['bg', 'deep', 'accent']) {
    const hex = parseInt(style.getPropertyValue('--' + name).trim().slice(1), 16);
    gl.uniform3f(at(name), (hex >> 16) / 255, (hex >> 8 & 255) / 255, (hex & 255) / 255);
  }
  let x = 0, y = 0, tx = 0, ty = 0, dip = 0, wanted = 0, last = -99, width = 0, height = 0;
  addEventListener('pointermove', e => {
    if (e.pointerType !== 'mouse') return;
    const s = Math.min(innerWidth, innerHeight);
    tx = (e.clientX * 2 - innerWidth) / s * .8; ty = (innerHeight - e.clientY * 2) / s * .8; wanted = 1;
  }, { passive: true });
  document.documentElement.addEventListener('pointerleave', () => { wanted = 0; });
  const offset = Math.random() * 400;
  const draw = now => {
    // Soft shapes, so half resolution is plenty.
    if (innerWidth !== width || Math.abs(innerHeight - height) > 120 || !height) {   // a phone's sliding address bar doesn't count
      width = innerWidth; height = innerHeight;
      canvas.width = Math.ceil(width / 2); canvas.height = Math.ceil(height / 2);
      gl.viewport(0, 0, canvas.width, canvas.height);
    }
    x += (tx - x) * .07; y += (ty - y) * .07; dip += (wanted - dip) * .05;
    gl.uniform2f(u.size, canvas.width, canvas.height); gl.uniform2f(u.mouse, x, y); gl.uniform1f(u.dip, dip); gl.uniform1f(u.time, offset + now / 1000);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  };
  const frame = now => {   // 30 a second is smooth for something this slow; browsers stop it in hidden tabs
    if (!still.matches) requestAnimationFrame(frame);
    if (now - last < 30) return;
    last = now; draw(now);
  };
  requestAnimationFrame(frame);
  still.addEventListener('change', () => requestAnimationFrame(frame));
  addEventListener('resize', () => { if (still.matches) requestAnimationFrame(draw); });
})();

// ---- Light: the bright spot on each glass rim follows the mouse ----
const panes = [...document.querySelectorAll('.glass')], seen = new Set();
const watch = new IntersectionObserver(list => { for (const i of list) i.isIntersecting ? seen.add(i.target) : seen.delete(i.target); });
panes.forEach(p => watch.observe(p));
let light = null;
addEventListener('pointermove', e => {
  if (e.pointerType !== 'mouse') return;
  if (!light) requestAnimationFrame(() => {
    const at = [...seen].map(p => [p, p.getBoundingClientRect()]);
    for (const [p, b] of at) { p.style.setProperty('--x', light.clientX - b.left + 'px'); p.style.setProperty('--y', light.clientY - b.top + 'px'); }
    const tilt = document.querySelector('.tilt');
    if (tilt && !still.matches) {
      tilt.style.setProperty('--ry', ((light.clientX / innerWidth - .5) * 7).toFixed(2) + 'deg');
      tilt.style.setProperty('--rx', ((.5 - light.clientY / innerHeight) * 5).toFixed(2) + 'deg');
    }
    light = null;
  });
  light = e;
}, { passive: true });

// ---- Refraction: a displacement map the size of each pane bends what's behind its edges. Only Chromium can do this ----
if (navigator.userAgentData && navigator.userAgentData.brands.some(b => b.brand === 'Chromium') && !matchMedia('(prefers-reduced-transparency: reduce)').matches) {
  const NS = 'http://www.w3.org/2000/svg', svg = document.createElementNS(NS, 'svg');
  svg.setAttribute('width', 0); svg.setAttribute('height', 0); svg.setAttribute('aria-hidden', 'true'); svg.style.position = 'absolute';
  document.body.append(svg);
  const bend = (pane, n) => {
    const w = Math.round(pane.offsetWidth), h = Math.round(pane.offsetHeight);
    if (!w || !h) return;
    const r = Math.min(parseFloat(getComputedStyle(pane).borderTopLeftRadius) || 0, w / 2, h / 2), rim = Math.min(26, h / 2.2), depth = Math.min(64, h);
    const map = document.createElement('canvas'), k = .5;                             // half size: it's smooth anyway
    map.width = Math.ceil(w * k); map.height = Math.ceil(h * k);
    const c = map.getContext('2d'), pixels = c.createImageData(map.width, map.height), d = pixels.data;
    for (let j = 0, i = 0; j < map.height; j++) for (let l = 0; l < map.width; l++, i += 4) {
      const px = (l + .5) / k - w / 2, py = (j + .5) / k - h / 2, qx = Math.abs(px) - w / 2 + r, qy = Math.abs(py) - h / 2 + r;
      const corner = Math.hypot(Math.max(qx, 0), Math.max(qy, 0)), inside = r - corner - Math.min(Math.max(qx, qy), 0);
      const slope = Math.max(0, 1 - inside / rim) ** 2;
      const nx = qx > 0 && qy > 0 ? qx / corner : qx > qy ? 1 : 0, ny = qx > 0 && qy > 0 ? qy / corner : qx > qy ? 0 : 1;
      d[i] = 128 - Math.sign(px) * nx * slope * 127; d[i + 1] = 128 - Math.sign(py) * ny * slope * 127; d[i + 3] = 255;
    }
    c.putImageData(pixels, 0, 0);
    // Red, green and blue bend by slightly different amounts, which gives the edge its faint colour fringe.
    const only = i => [0, 1, 2].map(row => [0, 1, 2, 3, 4].map(col => +(row === i && col === i)).join(' ')).join(' ') + ' 0 0 0 1 0';
    const id = 'lens' + n, old = document.getElementById(id), filter = document.createElementNS(NS, 'filter');
    if (old) old.remove();
    filter.id = id;
    for (const [key, value] of Object.entries({ x: 0, y: 0, width: w, height: h, filterUnits: 'userSpaceOnUse', primitiveUnits: 'userSpaceOnUse', 'color-interpolation-filters': 'sRGB' })) filter.setAttribute(key, value);
    filter.innerHTML = `<feImage href="${map.toDataURL()}" x="0" y="0" width="${w}" height="${h}" preserveAspectRatio="none" result="map"/>` +
      [1, .9, .8].map((s, i) => `<feDisplacementMap in="SourceGraphic" in2="map" scale="${depth * s}" xChannelSelector="R" yChannelSelector="G"/><feColorMatrix values="${only(i)}" result="c${i}"/>`).join('') +
      '<feBlend in="c0" in2="c1" mode="screen" result="rg"/><feBlend in="rg" in2="c2" mode="screen"/>';
    svg.append(filter);
    pane.style.backdropFilter = `blur(var(--blur)) url(#${id}) saturate(1.5)`;
  };
  document.querySelectorAll('.lens').forEach((pane, n) => {
    let timer;
    new ResizeObserver(() => { clearTimeout(timer); timer = setTimeout(bend, 60, pane, n); }).observe(pane);
  });
}
