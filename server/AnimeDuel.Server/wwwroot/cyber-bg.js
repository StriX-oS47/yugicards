// Animated backdrop for the Cyber Dragon theme: a procedural neon circuit board drawn by one fragment shader,
// plus drifting light motes. Runs only while that theme is on screen, at ~30 fps, and stops when the tab is hidden.
import * as THREE from '/vendor/three.module.min.js';

const THEME = 'cyber_dragon';
let state = null; // { renderer, scene, camera, mat, points, raf, canvas }

const frag = `
precision highp float;
uniform float t; uniform vec2 res; uniform float cx;
float h(vec2 p){ return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float line(float d, float w){ return smoothstep(w, 0.0, abs(d)); }
void main(){
  vec2 uv = gl_FragCoord.xy / res; float asp = res.x / res.y;
  vec2 p = vec2((uv.x - cx) * asp, uv.y - .5);
  vec3 col = mix(vec3(.005,.02,.06), vec3(.01,.07,.15), smoothstep(1.1, 0., length(p)));
  // faint hex panel grid
  vec2 g = p * 9.0; vec2 r = vec2(1., 1.7320508); vec2 hh = r * .5;
  vec2 a = mod(g, r) - hh, b = mod(g - hh, r) - hh;
  vec2 gv = dot(a,a) < dot(b,b) ? a : b;
  float hex = max(dot(abs(gv), normalize(vec2(1., 1.7320508))), abs(gv.x));
  col += vec3(.02,.12,.24) * smoothstep(.46, .5, hex) * .6;
  // orthogonal circuit traces with travelling pulses
  vec2 cell = floor(p * 14.0 + 40.0); vec2 f = fract(p * 14.0 + 40.0);
  float rnd = h(cell);
  float horiz = step(.5, rnd);
  float trace = horiz > .5 ? line(f.y - .5, .03) : line(f.x - .5, .03);
  trace *= step(.6, h(cell + 7.3));
  float pulse = smoothstep(.0, .12, fract(t * .18 + h(cell + 2.1) * 4.0)) * smoothstep(.45, .12, fract(t * .18 + h(cell + 2.1) * 4.0));
  col += vec3(.1,.55,1.) * trace * (.25 + 1.1 * pulse);
  // bright vertical centre beam with halo, horizontal hairline, and a targeting ring
  float beam = line(p.x, .0035) + .35 * smoothstep(.07, 0., abs(p.x));
  col += vec3(.15,.7,1.) * beam * smoothstep(.62, .1, abs(p.y)) * .9;
  col += vec3(.1,.6,1.) * line(p.y, .0035) * smoothstep(.9, 0., abs(p.x)) * .5;
  float rr = length(p);
  col += vec3(.15,.7,1.) * (line(rr - .09, .004) + line(rr - .14, .003) * .6) * .7;
  float ang = atan(p.y, p.x); col += vec3(.2,.8,1.) * line(rr - .115, .02) * step(.8, fract(ang * 3.0 + t * .15)) * .5;
  // slow scan sweep
  float sweep = smoothstep(.06, 0., abs(uv.y - fract(t * .07))) * .12;
  col += vec3(.1,.5,1.) * sweep;
  // glowing rim
  float rim = smoothstep(.0, .12, min(min(uv.x, 1.-uv.x), min(uv.y, 1.-uv.y)));
  col += vec3(.05,.35,.75) * (1. - rim) * .55;
  gl_FragColor = vec4(col, 1.);
}`;

function start() {
  if (state) return;
  const panel = document.getElementById('duelPanel');
  if (!panel) return;
  let canvas = document.getElementById('cyberBg');
  if (!canvas) { canvas = document.createElement('canvas'); canvas.id = 'cyberBg'; panel.prepend(canvas); }
  let renderer;
  try { renderer = new THREE.WebGLRenderer({ canvas, antialias: false, alpha: false, powerPreference: 'low-power' }); }
  catch { return; } // no WebGL: the CSS fallback colour stays
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.5));
  const scene = new THREE.Scene();
  const camera = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);
  const mat = new THREE.ShaderMaterial({ uniforms: { t: { value: 0 }, res: { value: new THREE.Vector2(1, 1) }, cx: { value: .5 } }, fragmentShader: frag, vertexShader: 'void main(){gl_Position=vec4(position.xy,0.,1.);}', depthTest: false });
  scene.add(new THREE.Mesh(new THREE.PlaneGeometry(2, 2), mat));
  // drifting light motes
  const N = 70, pos = new Float32Array(N * 3), seed = new Float32Array(N);
  for (let i = 0; i < N; i++) { pos[i * 3] = Math.random() * 2 - 1; pos[i * 3 + 1] = Math.random() * 2 - 1; seed[i] = Math.random(); }
  const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  const points = new THREE.Points(geo, new THREE.PointsMaterial({ color: 0x6fe6ff, size: 3, sizeAttenuation: false, transparent: true, opacity: .8, depthTest: false, blending: THREE.AdditiveBlending }));
  scene.add(points);
  state = { renderer, scene, camera, mat, points, pos, seed, canvas, raf: 0, last: 0 };
  resize();
  state.raf = requestAnimationFrame(loop);
}

function resize() {
  if (!state) return;
  const w = state.canvas.clientWidth || innerWidth, h = state.canvas.clientHeight || innerHeight;
  state.renderer.setSize(w, h, false);
  const pr = state.renderer.getPixelRatio();
  state.mat.uniforms.res.value.set(w * pr, h * pr);
}

function loop(now) {
  if (!state) return;
  state.raf = requestAnimationFrame(loop);
  if (document.hidden || now - state.last < 33) return;
  state.last = now;
  const t = now / 1000;
  state.mat.uniforms.t.value = t;
  if ((state.n = (state.n || 0) + 1) % 20 === 1) { const z = document.getElementById('zones'), c = state.canvas.getBoundingClientRect(); if (z && c.width) { const r = z.getBoundingClientRect(); if (r.width) state.mat.uniforms.cx.value = (r.left + r.width / 2 - c.left) / c.width; } }
  const { pos, seed } = state;
  for (let i = 0; i < seed.length; i++) {
    pos[i * 3 + 1] += 0.0012 + seed[i] * 0.002;
    pos[i * 3] += Math.sin(t * .6 + seed[i] * 20) * 0.0007;
    if (pos[i * 3 + 1] > 1.05) { pos[i * 3 + 1] = -1.05; pos[i * 3] = Math.random() * 2 - 1; }
  }
  state.points.geometry.attributes.position.needsUpdate = true;
  state.renderer.render(state.scene, state.camera);
  window.__cyberFrames = (window.__cyberFrames || 0) + 1;
}

function stop() {
  if (!state) return;
  cancelAnimationFrame(state.raf);
  state.renderer.dispose();
  state.points.geometry.dispose();
  state = null;
}

function sync() { document.body.dataset.theme === THEME ? start() : stop(); }
new MutationObserver(sync).observe(document.body, { attributes: true, attributeFilter: ['data-theme'] });
addEventListener('resize', resize);
sync();
