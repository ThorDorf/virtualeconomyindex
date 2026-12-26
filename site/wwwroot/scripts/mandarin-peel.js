// The game at /play/mikan/ and /play/mandarin/: roll a mandarin over the table and its peel stays behind as a drawing.
//
// The mandarin rolls without slipping, so every piece of skin lands where that piece touched the table, once. Two maps hold the
// state: `peeledAt` (octahedral map of the skin: at which travelled distance a piece left the fruit) and `table` (one pixel per
// point of the table: covered, distance to the stem, travelled distance). WebGL only draws them.

const root = document.querySelector('[data-enhance="mandarin-peel"]');
const texts = JSON.parse(root.querySelector('[data-part="texts"]').textContent);
const canvas = root.querySelector('canvas');
const part = name => root.querySelector(`[data-part="${name}"]`);

const SKIN_MAP_SIZE = 256;
const HALF_WIDTH = 0.4; // half the width of the strip, in radii
const STEP = 1.2; // longest roll between two stamps, in pixels
const NEVER = -1;
const SMALLEST_DRAWING = 0.03; // share of the skin that makes the button appear
const FULLY_PEELED = 0.985;
const PICTURE = { width: 1080, height: 1350 };

const vertexShader = `#version 300 es
in vec2 corner; void main() { gl_Position = vec4(corner, 0., 1.); }`;

const sharedShader = `#version 300 es
precision highp float;
uniform sampler2D tableMap, skinMap, woodPicture, poreNormals, tablePicture;
uniform vec2 canvasSize, tableSize, viewOrigin, fruit;
uniform float viewScale, radius, fruitSize;
uniform mat3 turn;
out vec4 color;

const vec3 light = normalize(vec3(-.55, -.62, .85));

float hash(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
  vec3 i = floor(x), f = fract(x); f = f * f * (3. - 2. * f);
  return mix(mix(mix(hash(i), hash(i + vec3(1,0,0)), f.x), mix(hash(i + vec3(0,1,0)), hash(i + vec3(1,1,0)), f.x), f.y),
    mix(mix(hash(i + vec3(0,0,1)), hash(i + vec3(1,0,1)), f.x), mix(hash(i + vec3(0,1,1)), hash(i + vec3(1,1,1)), f.x), f.y), f.z);
}

vec2 skinPlace(vec3 q) {
  q /= abs(q.x) + abs(q.y) + abs(q.z);
  vec2 e = q.z >= 0. ? q.xy : (1. - abs(q.yx)) * vec2(q.x >= 0. ? 1. : -1., q.y >= 0. ? 1. : -1.);
  return e * .5 + .5;
}
float bareAt(vec3 q) { return texture(skinMap, skinPlace(normalize(q))).r; }
float bare(vec3 q, float spread) {
  vec3 u = normalize(cross(q, abs(q.z) < .9 ? vec3(0,0,1) : vec3(1,0,0))), v = cross(q, u);
  float sum = bareAt(q) * 2.;
  for (int i = 0; i < 8; i++) { float a = float(i) * .7854; sum += bareAt(q + (u * cos(a) + v * sin(a)) * spread); }
  return sum / 10.;
}

vec3 skinColor(float tint, float mottle) {
  vec3 c = mix(vec3(.93, .27, .006), vec3(.98, .38, .012), tint);
  return c * (.93 + .12 * mottle);
}
vec3 stemMark(vec3 c, float d, float angle, float size) {
  float star = size * (.62 + .38 * pow(abs(cos(angle * 2.5)), 1.6));
  c = mix(c, vec3(.42, .36, .03), smoothstep(size * 2.3, size * .7, d) * .45);
  c = mix(c, vec3(.17, .26, .05) * (.8 + .5 * noise(vec3(angle * 3., d * 80., 1.))), smoothstep(star + .012, star - .012, d));
  return mix(c, vec3(.40, .31, .14), smoothstep(.034, .022, d));
}

vec4 tableAt(vec2 p) {
  vec2 uv = p / tableSize;
  return any(lessThan(uv, vec2(0))) || any(greaterThan(uv, vec2(1))) ? vec4(0) : texture(tableMap, uv);
}
float covered(vec2 p, float spread) {
  float sum = tableAt(p).r;
  for (int i = 0; i < 12; i++) { float a = float(i) * 2.4; sum += tableAt(p + vec2(cos(a), sin(a)) * spread * sqrt((float(i) + 1.) / 12.)).r; }
  return sum / 13.;
}

vec3 tableTop(vec2 p) {
  float size = radius * 13.;
  vec3 wood = pow(texture(woodPicture, p / size).rgb, vec3(2.2));
  wood = mix(wood, vec3(dot(wood, vec3(.3, .6, .1))), .35) * .62;
  return wood;
}

vec3 peelAndTable(vec2 p) {
  float unit = radius / 60.;
  vec3 c = tableTop(p);
  // soft light of the room
  c *= 1.15 - .35 * length((p - tableSize * vec2(.35, .3)) / max(tableSize.x, tableSize.y));

  float ragged = (noise(vec3(p / unit * .22, 3.)) - .5) * .22 + (noise(vec3(p / unit * .7, 9.)) - .5) * .12;
  float edge = covered(p, 2.2 * unit) + ragged * .7;
  float shade = covered(p + light.xy * 4.2 * unit, 3.2 * unit);
  float far = covered(p + light.xy * 7. * unit, 6. * unit);
  c *= 1. - .62 * smoothstep(.1, .9, shade) - .22 * far;

  float on = smoothstep(.42, .56, edge);
  if (on > 0.) {
    vec4 here = tableAt(p);
    here.gba /= max(here.r, .01);
    float e = 2.2 * unit;
    vec2 slope = vec2(covered(p + vec2(e, 0), e) - covered(p - vec2(e, 0), e), covered(p + vec2(0, e), e) - covered(p - vec2(0, e), e));
    vec2 wave = vec2(noise(vec3(p / unit * .045, 1.)) - .5, noise(vec3(p / unit * .045, 5.)) - .5);
    vec3 pores = texture(poreNormals, p / unit / 95.).rgb * 2. - 1.;
    vec3 n = normalize(vec3(-slope * 1.25 + wave * .75 + pores.xy * vec2(1, -1) * .85, 1.));
    float pit = noise(vec3(p / unit * .75, 2.));
    vec3 skin = skinColor(noise(vec3(p / unit * .03, 7.)), noise(vec3(p / unit * .2, 4.))) * (.86 + .2 * pit);
    if (here.g > 0.) skin = stemMark(skin, (1. - here.g) * .5, here.a * 6.2832, .1);
    float diffuse = max(dot(n, light), 0.);
    vec3 h = normalize(light + vec3(0, 0, 1));
    vec3 lit = skin * (.24 + 1.02 * diffuse) + vec3(1., .9, .75) * pow(max(dot(n, h), 0.), 42.) * .3;
    // a later piece that lies over this one throws a shadow and shows its rim
    vec4 beside = tableAt(p + light.xy * 3.2 * unit);
    if (beside.r > .5 && here.r > .5) lit *= 1. - .5 * smoothstep(.05, .08, beside.b / beside.r - here.b);
    // the pale inside shows at the torn rim
    float rim = smoothstep(.74, .5, edge);
    lit = mix(lit, vec3(.95, .78, .50) * (.5 + .62 * diffuse), rim * .85);
    c = mix(c, lit, on);
  }
  return c;
}

vec2 place() { return viewOrigin + vec2(gl_FragCoord.x, canvasSize.y - gl_FragCoord.y) / viewScale; }`;

// The table with the peel on it: slow to draw, so it is kept as a picture and only the changed part is drawn again.
const tableShader = `${sharedShader}
void main() { color = vec4(sqrt(clamp(peelAndTable(place()), 0., 1.)), 1.); }`;

const fruitShader = `${sharedShader}
void main() {
  vec2 p = place();
  vec3 c = texelFetch(tablePicture, ivec2(gl_FragCoord.xy), 0).rgb;
  c *= c;

  // shadow of the fruit
  vec2 away = p - fruit;
  float contact = length(away) / fruitSize;
  vec2 thrown = (away - vec2(.42, .48) * fruitSize) / fruitSize;
  c *= 1. - .62 * smoothstep(1.28, .55, length(thrown));
  c *= 1. - .55 * smoothstep(1.25, .8, contact);

  vec2 s = away / fruitSize;
  float r = length(s);
  float soft = 1.2 / (fruitSize * viewScale);
  if (r < 1. + soft) {
    vec3 n = vec3(s, sqrt(max(0., 1. - r * r)));
    vec3 q = n * turn;
    float b = bare(q, .022) + (noise(q * 11.) - .5) * .22;
    float skinOn = 1. - smoothstep(.42, .54, b + smoothstep(.6, .3, n.z) * smoothstep(.1, .4, bare(q, .28)));

    // the flesh, a little smaller than the skin
    const float inner = .925;
    float fleshOn = smoothstep(inner + soft, inner - soft, r);
    if (fleshOn > 0. && skinOn < 1.) {
      vec3 m = vec3(s / inner, sqrt(max(0., 1. - r * r / inner / inner)));
      vec3 k = m * turn;
      float around = atan(k.y, k.x), wide = length(k.xy);
      float cell = around / 6.2832 * 10. + .12 * sin(around * 3.);
      float across = abs(fract(cell) - .5) * 2.;
      float gap = (1. - across) * wide * .314;
      vec3 bulge = vec3(-sin(around), cos(around), 0.) * sign(fract(cell) - .5) * pow(across, 5.) * .75;
      vec3 m2 = normalize(m + turn * bulge);
      float threads = smoothstep(.16, .0, abs(noise(k * vec3(6., 6., 2.) + noise(k * 9.) * .6) - .5)) * .2
        + smoothstep(.05, .0, gap) * (.4 + .4 * noise(k * 14.)) + smoothstep(.34, .06, wide) * .75;
      vec3 flesh = mix(vec3(.95, .30, .012), vec3(1., .43, .05), noise(k * 7.));
      flesh = mix(flesh, vec3(1., .80, .52), clamp(threads, 0., .85));
      float diffuse = max(dot(m2, light), 0.);
      vec3 lit = flesh * (.34 + .88 * diffuse) + vec3(.35, .11, .0) * pow(1. - m.z, 2.) * .5;
      lit += vec3(1., .95, .85) * pow(max(dot(m2, normalize(light + vec3(0, 0, 1))), 0.), 40.) * .22;
      lit *= 1. - .42 * smoothstep(.95, .45, bare(q, .10)); // shadow under the rim of the skin
      c = mix(c, lit, fleshOn);
    }

    vec3 a = abs(q); a /= a.x + a.y + a.z;
    vec3 pores = (texture(poreNormals, q.yz * .63).rgb * a.x + texture(poreNormals, q.xz * .63).rgb * a.y + texture(poreNormals, q.xy * .63).rgb * a.z) * 2. - 1.;
    vec3 u = normalize(vec3(1., 0., -n.x / max(n.z, .2))), v = cross(n, u);
    float dimple = smoothstep(.2, .0, length(q.xy));
    vec3 n2 = normalize(n + (u * pores.x + v * pores.y) * .55 + turn * vec3(q.xy, 0.) * -dimple * 1.6);
    float pit = noise(q * 46.);
    vec3 skin = skinColor(noise(q * 1.8 + 3.), noise(q * 12.)) * (.86 + .2 * pit);
    if (q.z > .8) skin = stemMark(skin, acos(min(q.z, 1.)), atan(q.y, q.x), .1);
    else if (q.z < -.9) skin = mix(skin, vec3(.55, .34, .08), smoothstep(.06, .03, length(q.xy)));
    float diffuse = max(dot(n2, light), 0.);
    vec3 lit = skin * (.17 + 1.06 * diffuse);
    lit += skin * vec3(1., .45, .2) * pow(1. - n.z, 2.5) * .35; // light back from the table
    float gloss = pow(max(dot(n2, normalize(light + vec3(0, 0, 1))), 0.), 34.);
    lit += vec3(1., .93, .82) * gloss * .5;
    float rim = smoothstep(.2, .42, b);
    lit = mix(lit, vec3(.97, .82, .56) * (.4 + .7 * diffuse), rim * .9);
    c = mix(c, lit, skinOn * smoothstep(1. + soft, 1. - soft, r));
  }
  color = vec4(pow(clamp(c, 0., 1.), vec3(1. / 2.2)), 1.);
}`;

const gl = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true });

const programs = {};
const textures = [];
let uniforms;
let game;
let tableFrame;
let drawingIsWaiting = false;

function compile(name, fragmentSource) {
  const program = gl.createProgram();
  for (const [kind, source] of [[gl.VERTEX_SHADER, vertexShader], [gl.FRAGMENT_SHADER, fragmentSource]]) {
    const shader = gl.createShader(kind);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.bindAttribLocation(program, 0, 'corner');
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
  programs[name] = {
    program,
    uniforms: new Proxy({}, { get: (known, uniform) => known[uniform] ??= gl.getUniformLocation(program, uniform) }),
  };
  use(name);
  ['tableMap', 'skinMap', 'woodPicture', 'poreNormals', 'tablePicture'].forEach((map, unit) => gl.uniform1i(uniforms[map], unit));
}

function use(name) {
  gl.useProgram(programs[name].program);
  uniforms = programs[name].uniforms;
}

function prepare() {
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0);
  gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  compile('table', tableShader);
  compile('fruit', fruitShader);
}

function texture(unit, wrap, filter = gl.LINEAR) {
  gl.activeTexture(gl.TEXTURE0 + unit);
  textures[unit] ??= gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D, textures[unit]);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, wrap);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, wrap);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, filter);
}

async function loadPicture(unit, address) {
  const picture = new Image();
  picture.src = address;
  await picture.decode();
  texture(unit, gl.REPEAT, gl.LINEAR_MIPMAP_LINEAR);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, picture);
  gl.generateMipmap(gl.TEXTURE_2D);
}

// Skin map -------------------------------------------------------------------------------------------------------------------
const skinWeights = (() => {
  const weights = new Float32Array(SKIN_MAP_SIZE * SKIN_MAP_SIZE);
  let sum = 0;
  for (let row = 0; row < SKIN_MAP_SIZE; row++) {
    for (let column = 0; column < SKIN_MAP_SIZE; column++) {
      const x = (column + 0.5) / SKIN_MAP_SIZE * 2 - 1;
      const y = (row + 0.5) / SKIN_MAP_SIZE * 2 - 1;
      const z = 1 - Math.abs(x) - Math.abs(y);
      const fold = Math.max(-z, 0);
      const weight = Math.hypot(Math.abs(x) - fold, Math.abs(y) - fold, z) ** -3;
      weights[row * SKIN_MAP_SIZE + column] = weight;
      sum += weight;
    }
  }
  return weights.map(weight => weight / sum);
})();

function skinCell(x, y, z) {
  const sum = Math.abs(x) + Math.abs(y) + Math.abs(z);
  let u = x / sum;
  let v = y / sum;
  if (z < 0) {
    const folded = (1 - Math.abs(v)) * (u >= 0 ? 1 : -1);
    v = (1 - Math.abs(u)) * (v >= 0 ? 1 : -1);
    u = folded;
  }
  const column = Math.min(SKIN_MAP_SIZE - 1, (u * 0.5 + 0.5) * SKIN_MAP_SIZE | 0);
  const row = Math.min(SKIN_MAP_SIZE - 1, (v * 0.5 + 0.5) * SKIN_MAP_SIZE | 0);
  return row * SKIN_MAP_SIZE + column;
}

// The game -------------------------------------------------------------------------------------------------------------------
function startGame() {
  const width = root.clientWidth;
  const height = root.clientHeight;
  const radius = Math.sqrt(width * height) * 0.118;
  const scale = Math.min(Math.max(window.devicePixelRatio || 1, 1.5), 2, Math.sqrt(4e6 / (width * height)));
  const columns = Math.round(width * scale);
  const rows = Math.round(height * scale);
  game = {
    width, height, radius, scale, columns, rows,
    x: width / 2, y: height * 0.47,
    // the stem looks at the player, a little to the upper left
    turn: rotation(rotation([1, 0, 0, 0, 1, 0, 0, 0, 1], 0, 1, 0, -0.35), 1, 0, 0, 0.42),
    table: new Uint8Array(columns * rows * 4),
    peeledAt: new Float32Array(SKIN_MAP_SIZE * SKIN_MAP_SIZE).fill(NEVER),
    bare: new Uint8Array(SKIN_MAP_SIZE * SKIN_MAP_SIZE),
    travelled: 0, share: 0, startedAt: 0, seconds: 0, fruitSize: radius, isOver: false, dirty: null, skinIsDirty: true,
    seed: Math.random() * 1000,
  };
  gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  texture(0, gl.CLAMP_TO_EDGE);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, columns, rows, 0, gl.RGBA, gl.UNSIGNED_BYTE, game.table);
  texture(1, gl.CLAMP_TO_EDGE);
  root.dataset.state = 'ready';
  delete root.dataset.saving;
  part('left').textContent = '100';
  part('done').hidden = true;
  fitCanvas();
}

function fitCanvas() {
  const density = Math.min(window.devicePixelRatio || 1, 2, Math.sqrt(3.2e6 / (root.clientWidth * root.clientHeight)));
  canvas.width = Math.round(root.clientWidth * density);
  canvas.height = Math.round(root.clientHeight * density);
  requestDrawing();
}

/** Turns a rotation (row by row) by an angle about an axis of the table. */
function rotation(turn, x, y, z, angle) {
  const c = Math.cos(angle);
  const s = Math.sin(angle);
  const k = 1 - c;
  const m = [c + x * x * k, x * y * k - z * s, x * z * k + y * s, y * x * k + z * s, c + y * y * k, y * z * k - x * s, z * x * k - y * s, z * y * k + x * s, c + z * z * k];
  const result = new Array(9);
  for (let row = 0; row < 3; row++) {
    for (let column = 0; column < 3; column++) {
      result[row * 3 + column] = m[row * 3] * turn[column] + m[row * 3 + 1] * turn[3 + column] + m[row * 3 + 2] * turn[6 + column];
    }
  }
  return result;
}

function peel(cell) {
  if (game.peeledAt[cell] !== NEVER) return; // also when the cell lies outside the map
  game.peeledAt[cell] = game.travelled;
  game.bare[cell] = 255;
  game.share += skinWeights[cell];
  game.skinIsDirty = true;
}

function roll(byX, byY, isPeeling = true) {
  const { radius } = game;
  const margin = isPeeling ? radius * 0.55 : -radius * 4;
  const toX = Math.min(Math.max(game.x + byX, margin), root.clientWidth - margin);
  const toY = Math.min(Math.max(game.y + byY, margin), root.clientHeight - margin);
  const distance = Math.hypot(toX - game.x, toY - game.y);
  if (distance < 0.01) return 0;
  const directionX = (toX - game.x) / distance;
  const directionY = (toY - game.y) / distance;
  const before = game.share;
  const steps = Math.ceil(distance / STEP);
  const step = distance / steps;
  for (let index = 0; index < steps; index++) {
    game.x += directionX * step;
    game.y += directionY * step;
    game.turn = rotation(game.turn, -directionY, directionX, 0, step / radius);
    if (isPeeling) {
      game.travelled += step;
      stamp(step);
    }
  }
  requestDrawing();
  return game.share - before;
}

/**
 * Leaves the skin that touches the table now. The fruit is soft: it touches in a round patch, so new skin arrives at the edge of
 * that patch and only the ring at the edge is looked at. The first touch leaves the whole patch.
 */
function stamp(step) {
  const { radius, scale, columns, rows, turn, table, peeledAt, travelled } = game;
  const wobble = Math.sin(travelled / radius * 5.1 + game.seed) * 0.018 + Math.sin(travelled / radius * 12.7 + game.seed * 2) * 0.01;
  const half = (HALF_WIDTH + wobble) * radius;
  const hollow = travelled === step ? 0 : half - step - 2.5 / scale - radius * 0.012;
  const left = Math.max(0, Math.floor((game.x - half) * scale));
  const right = Math.min(columns - 1, Math.ceil((game.x + half) * scale));
  const top = Math.max(0, Math.floor((game.y - half) * scale));
  const bottom = Math.min(rows - 1, Math.ceil((game.y + half) * scale));
  const order = Math.min(255, 20 + travelled / radius * 9);
  const recent = radius * 0.12;
  for (let row = top; row <= bottom; row++) {
    const y = (row + 0.5) / scale - game.y;
    for (let column = left; column <= right; column++) {
      const x = (column + 0.5) / scale - game.x;
      const far = Math.hypot(x, y);
      if (far > half) continue;
      if (far < hollow) {
        if (x < 0) column = Math.max(column, Math.floor((game.x + Math.sqrt(hollow * hollow - y * y)) * scale) - 2);
        continue;
      }
      const side = far > 0 ? Math.sin(far / radius) / far : 0;
      const px = x * side;
      const py = y * side;
      const pz = -Math.cos(far / radius);
      const qx = turn[0] * px + turn[3] * py + turn[6] * pz;
      const qy = turn[1] * px + turn[4] * py + turn[7] * pz;
      const qz = turn[2] * px + turn[5] * py + turn[8] * pz;
      const cell = skinCell(qx, qy, qz);
      const leftAt = peeledAt[cell];
      if (leftAt !== NEVER && travelled - leftAt > recent) continue;
      peel(cell);
      // the neighbours go too, so that no crumbs stay on the fruit
      peel(cell - 1);
      peel(cell + 1);
      peel(cell - SKIN_MAP_SIZE);
      peel(cell + SKIN_MAP_SIZE);
      const place = (row * columns + column) * 4;
      table[place] = 255;
      table[place + 1] = Math.max(0, 255 * (1 - Math.acos(Math.min(1, qz)) / 0.5));
      table[place + 2] = order;
      table[place + 3] = (Math.atan2(qy, qx) / (2 * Math.PI) + 1) % 1 * 255;
    }
  }
  const dirty = game.dirty ??= { left, right, top, bottom };
  dirty.left = Math.min(dirty.left, left);
  dirty.right = Math.max(dirty.right, right);
  dirty.top = Math.min(dirty.top, top);
  dirty.bottom = Math.max(dirty.bottom, bottom);
}

// Drawing --------------------------------------------------------------------------------------------------------------------
function requestDrawing() {
  if (drawingIsWaiting) return;
  drawingIsWaiting = true;
  requestAnimationFrame(() => { drawingIsWaiting = false; draw(0, 0, canvas.width / root.clientWidth); });
}

function draw(originX, originY, viewScale) {
  let changed = null;
  if (game.dirty) {
    const { left, right, top, bottom } = game.dirty;
    gl.activeTexture(gl.TEXTURE0);
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, game.columns);
    gl.pixelStorei(gl.UNPACK_SKIP_PIXELS, left);
    gl.pixelStorei(gl.UNPACK_SKIP_ROWS, top);
    gl.texSubImage2D(gl.TEXTURE_2D, 0, left, top, right - left + 1, bottom - top + 1, gl.RGBA, gl.UNSIGNED_BYTE, game.table);
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, 0);
    gl.pixelStorei(gl.UNPACK_SKIP_PIXELS, 0);
    gl.pixelStorei(gl.UNPACK_SKIP_ROWS, 0);
    const reach = game.radius * 0.3;
    changed = {
      left: (left / game.scale - reach - originX) * viewScale, right: (right / game.scale + reach - originX) * viewScale,
      top: (top / game.scale - reach - originY) * viewScale, bottom: (bottom / game.scale + reach - originY) * viewScale,
    };
    game.dirty = null;
  }
  if (game.skinIsDirty) {
    gl.activeTexture(gl.TEXTURE1);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, SKIN_MAP_SIZE, SKIN_MAP_SIZE, 0, gl.RED, gl.UNSIGNED_BYTE, game.bare);
    game.skinIsDirty = false;
  }
  gl.viewport(0, 0, canvas.width, canvas.height);

  const view = [originX, originY, viewScale, canvas.width, canvas.height].join();
  if (view !== game.view) {
    game.view = view;
    texture(4, gl.CLAMP_TO_EDGE);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, canvas.width, canvas.height, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
    tableFrame ??= gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, tableFrame);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, textures[4], 0);
    changed = { left: 0, top: 0, right: canvas.width, bottom: canvas.height };
  }
  if (changed) {
    use('table');
    setView(originX, originY, viewScale);
    // the picture being drawn must not also be read
    gl.activeTexture(gl.TEXTURE4);
    gl.bindTexture(gl.TEXTURE_2D, null);
    gl.bindFramebuffer(gl.FRAMEBUFFER, tableFrame);
    gl.enable(gl.SCISSOR_TEST);
    gl.scissor(Math.floor(changed.left), Math.floor(canvas.height - changed.bottom),
      Math.ceil(changed.right - changed.left) + 1, Math.ceil(changed.bottom - changed.top) + 1);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    gl.disable(gl.SCISSOR_TEST);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.bindTexture(gl.TEXTURE_2D, textures[4]);
  }
  use('fruit');
  setView(originX, originY, viewScale);
  gl.uniform2f(uniforms.fruit, game.x, game.y);
  gl.uniformMatrix3fv(uniforms.turn, true, game.turn);
  gl.drawArrays(gl.TRIANGLES, 0, 3);
}

function setView(originX, originY, viewScale) {
  gl.uniform2f(uniforms.canvasSize, canvas.width, canvas.height);
  gl.uniform2f(uniforms.tableSize, game.width, game.height);
  gl.uniform2f(uniforms.viewOrigin, originX, originY);
  gl.uniform1f(uniforms.viewScale, viewScale);
  gl.uniform1f(uniforms.radius, game.radius);
  gl.uniform1f(uniforms.fruitSize, game.fruitSize);
}

// Sound: small tears of filtered noise, only while skin comes off ------------------------------------------------------------
let sound;

function startSound() {
  if (sound) return;
  const Context = window.AudioContext || window.webkitAudioContext;
  if (!Context) return;
  const context = new Context();
  const noise = context.createBuffer(1, context.sampleRate, context.sampleRate);
  const samples = noise.getChannelData(0);
  for (let index = 0; index < samples.length; index++) samples[index] = (Math.random() * 2 - 1) * (Math.random() < 0.04 ? 1 : 0.25);
  sound = { context, noise, next: 0 };
}

function tear(share) {
  if (!sound || share <= 0 || sound.context.currentTime < sound.next) return;
  const { context, noise } = sound;
  const now = context.currentTime;
  sound.next = now + 0.028 + Math.random() * 0.03;
  const source = context.createBufferSource();
  source.buffer = noise;
  source.playbackRate.value = 0.6 + Math.random() * 0.8;
  const filter = context.createBiquadFilter();
  filter.type = 'bandpass';
  filter.frequency.value = 1100 + Math.random() * 1700;
  filter.Q.value = 0.8;
  const volume = context.createGain();
  volume.gain.setValueAtTime(Math.min(0.5, 0.12 + share * 40), now);
  volume.gain.exponentialRampToValueAtTime(0.001, now + 0.07 + Math.random() * 0.05);
  source.connect(filter).connect(volume).connect(context.destination);
  source.start(now, Math.random() * 0.8, 0.14);
}

// Hands ----------------------------------------------------------------------------------------------------------------------
let finger = null;

canvas.addEventListener('pointerdown', event => {
  if (game.isOver || finger) return;
  canvas.setPointerCapture(event.pointerId);
  finger = { id: event.pointerId, x: event.clientX, y: event.clientY };
  startSound();
});
canvas.addEventListener('pointermove', event => {
  if (!finger || event.pointerId !== finger.id || game.isOver) return;
  const share = roll(event.clientX - finger.x, event.clientY - finger.y);
  finger.x = event.clientX;
  finger.y = event.clientY;
  if (!game.startedAt && game.travelled > 4) {
    game.startedAt = performance.now();
    root.dataset.state = 'rolling';
  }
  tear(share);
  part('left').textContent = Math.max(0, Math.round((1 - game.share) * 100));
  if (game.share > SMALLEST_DRAWING) part('done').hidden = false;
  if (game.share >= FULLY_PEELED) finish();
});
for (const name of ['pointerup', 'pointercancel']) {
  canvas.addEventListener(name, event => { if (finger?.id === event.pointerId) finger = null; });
}
root.addEventListener('touchmove', event => { if (event.target === canvas) event.preventDefault(); }, { passive: false });
window.addEventListener('resize', () => {
  if (!game) return;
  if (game.travelled === 0) startGame(); else if (!game.isOver) fitCanvas();
});

// The end: the drawing becomes a work in a museum ------------------------------------------------------------------------------
function drawnArea() {
  const { table, columns, rows, scale } = game;
  let left = columns, right = 0, top = rows, bottom = 0;
  for (let row = 0; row < rows; row += 2) {
    for (let column = 0; column < columns; column += 2) {
      if (!table[(row * columns + column) * 4]) continue;
      if (column < left) left = column;
      if (column > right) right = column;
      if (row < top) top = row;
      if (row > bottom) bottom = row;
    }
  }
  return { left: left / scale, right: right / scale, top: top / scale, bottom: bottom / scale };
}

function finish() {
  if (game.isOver) return;
  game.isOver = true;
  finger = null;
  game.seconds = Math.max(1, Math.round((performance.now() - game.startedAt) / 1000));
  part('done').hidden = true;
  root.dataset.state = 'leaving';
  const began = performance.now();
  const directionX = game.x < game.width / 2 ? -1 : 1;
  let last = began;
  const away = now => {
    const speed = Math.min(1, (now - began) / 300) * game.radius * 0.016 * Math.min(now - last, 50);
    last = now;
    roll(directionX * speed, speed * 0.25, false);
    if (now - began < 700) requestAnimationFrame(away); else hang();
  };
  requestAnimationFrame(away);
}

let work;

function hang() {
  const area = drawnArea();
  const free = { width: PICTURE.width, height: PICTURE.height - 330 };
  const middleX = (area.left + area.right) / 2;
  const middleY = (area.top + area.bottom) / 2;
  const viewScale = Math.min((free.width - 190) / Math.max(area.right - area.left, game.radius * 2),
    (free.height - 170) / Math.max(area.bottom - area.top, game.radius * 2), 250 / game.radius);
  // the peeled fruit sits beside the sign, as the signature
  game.x = middleX + (PICTURE.width * 0.5 - 178) / viewScale;
  game.y = middleY + (PICTURE.height - 168 - free.height / 2 - 20) / viewScale;
  canvas.width = PICTURE.width;
  canvas.height = PICTURE.height;
  game.fruitSize = 112 / viewScale;
  draw(middleX - PICTURE.width / 2 / viewScale, middleY - (free.height / 2 + 20) / viewScale, viewScale);
  const table = document.createElement('canvas');
  table.width = PICTURE.width;
  table.height = PICTURE.height;
  table.getContext('2d').drawImage(canvas, 0, 0);
  work = { table, title: '', seconds: game.seconds };
  suggestTitle();
  root.dataset.state = 'finished';
}

let titlesLeft = [];

function suggestTitle() {
  if (titlesLeft.length === 0) titlesLeft = [...texts.titles].sort(() => Math.random() - 0.5);
  part('title').value = titlesLeft.pop();
  sign();
}

let pictureFile;

function sign() {
  const title = part('title').value.trim() || texts.untitled;
  work.title = title;
  const picture = document.createElement('canvas');
  picture.width = PICTURE.width;
  picture.height = PICTURE.height;
  const pen = picture.getContext('2d');
  pen.drawImage(work.table, 0, 0);
    const serif = '"Hiragino Mincho ProN", "Yu Mincho", "Noto Serif CJK JP", "Noto Serif JP", serif';
  const lines = [texts.material, texts.made.replace('{seconds}', work.seconds)];
  let size = 68;
  do { size -= 2; pen.font = `600 ${size}px ${serif}`; } while (pen.measureText(title).width > 560 && size > 24);
  const titleFont = pen.font;
  const lineFont = `400 30px ${serif}`;
  const titleWidth = pen.measureText(title).width;
  pen.font = lineFont;
  const width = Math.max(titleWidth, ...lines.map(line => pen.measureText(line).width)) + 92;
  const card = { x: 64, y: PICTURE.height - 318, width, height: 238 };
  pen.shadowColor = 'rgba(0,0,0,.55)';
  pen.shadowBlur = 26;
  pen.shadowOffsetX = 8;
  pen.shadowOffsetY = 12;
  pen.fillStyle = '#f7f4ee';
  pen.fillRect(card.x, card.y, card.width, card.height);
  pen.shadowColor = 'transparent';
  pen.fillStyle = '#1b1a18';
  pen.font = titleFont;
  pen.fillText(title, card.x + 46, card.y + 96);
  pen.fillStyle = '#5d5952';
  pen.font = lineFont;
  lines.forEach((line, index) => pen.fillText(line, card.x + 46, card.y + 152 + index * 44));
  pen.fillStyle = 'rgba(255,255,255,.72)';
  pen.font = '500 22px -apple-system, "Helvetica Neue", Arial, sans-serif';
  pen.fillText('virtualeconomyindex.com', card.x, PICTURE.height - 28);
  // the content security policy allows data addresses for pictures, not blob addresses
  const image = part('picture');
  image.src = picture.toDataURL('image/jpeg', 0.9);
  image.alt = title;
  picture.toBlob(blob => { pictureFile = new File([blob], 'mikan.jpg', { type: 'image/jpeg' }); }, 'image/jpeg', 0.9);
}

const shareText = () => texts.share.replace('{title}', work.title);
const address = root.dataset.address;

part('done').addEventListener('click', finish);
part('again').addEventListener('click', () => { startGame(); });
part('suggest').addEventListener('click', suggestTitle);
part('title').addEventListener('input', sign);
part('title').addEventListener('keydown', event => { if (event.key === 'Enter') event.target.blur(); });
part('share').addEventListener('click', async () => {
  const content = { files: [pictureFile], text: `${shareText()}\n${address}` };
  if (matchMedia('(pointer: coarse)').matches && navigator.canShare?.(content)) {
    try {
      await navigator.share(content);
      return;
    } catch (error) {
      if (error.name === 'AbortError') return;
    }
  }
  // no sharing of files here: the text goes to X, and the picture is saved, on a phone by hand
  root.dataset.saving = 'true';
  if (!matchMedia('(pointer: coarse)').matches) save();
  window.open(`https://x.com/intent/post?text=${encodeURIComponent(shareText())}&url=${encodeURIComponent(address)}`, '_blank', 'noopener');
});
function save() {
  const link = document.createElement('a');
  link.href = part('picture').src;
  link.download = 'mikan.jpg';
  link.click();
}

part('save').addEventListener('click', save);

if (gl) {
  prepare();
  await Promise.all([loadPicture(2, root.dataset.table), loadPicture(3, root.dataset.skin)]);
  startGame();
} else {
  root.dataset.state = 'impossible';
  part('impossible').hidden = false;
}
