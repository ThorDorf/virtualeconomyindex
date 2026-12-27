// The game at /play/hitsuji/ and /play/sheep/: shear a sheep, and what is left becomes a New Year card.
//
// Everything is measured in units of the photo (the sheep stands between x 0 and 1000, its feet at y 1620). `wool` is a map with one
// cell for every five units: 255 is wool, 0 is shorn. WebGL draws the photo parts and the wool; a second canvas draws what falls.

const root = document.querySelector('[data-enhance="sheep-shearing"]');
const texts = JSON.parse(root.querySelector('[data-part="texts"]').textContent);
const part = name => root.querySelector(`[data-part="${name}"]`);
const canvas = part('sheep');
const falling = part('falling');
const pen = falling.getContext('2d');
const gl = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true });

const CELL = 5;
const MAP = { x: -120, y: -260, columns: 256, rows: 320 };
const GROUND = 1650;
const CLIPPER = 58;
const VIEW = { middle: 520, bottom: 1880, width: 1080, height: 2290 };
const CARD = { width: 1080, height: 1350, scale: 0.62, middle: 480, bottom: 1935 };
const SMALLEST_CUT = 40; // cells that must be gone before the button appears
const MOST_TUFTS = 170;
const PLACES = { body: [260, 170, 550, 1480], head: [190, 150, 450, 410], field: [-600, -700, 2300, 2550] };

const vertexShader = `#version 300 es
in vec2 corner; void main() { gl_Position = vec4(corner, 0., 1.); }`;

const fragmentShader = `#version 300 es
precision highp float;
uniform sampler2D woolMap, fieldPicture, bodyPicture, headPicture, woolPicture;
uniform vec2 canvasSize, viewOrigin, mapOrigin, mapSize;
uniform vec4 fieldPlace, bodyPlace, headPlace;
uniform float viewScale;
out vec4 color;
const vec3 light = normalize(vec3(-.35, -.75, .62));

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
  vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
vec4 piece(sampler2D picture, vec4 place, vec2 p, float blur) {
  vec2 uv = (p - place.xy) / place.zw;
  if (any(lessThan(uv, vec2(0))) || any(greaterThan(uv, vec2(1)))) return vec4(0);
  return textureLod(picture, uv, blur);
}
float wool(vec2 p, float blur) {
  vec2 uv = (p - mapOrigin) / mapSize;
  vec2 s = exp2(blur) * 5. / mapSize * .5;
  return (textureLod(woolMap, uv + s * vec2(.5, 1.), blur).r + textureLod(woolMap, uv + s * vec2(-1., .5), blur).r
    + textureLod(woolMap, uv + s * vec2(-.5, -1.), blur).r + textureLod(woolMap, uv + s * vec2(1., -.5), blur).r) * .25;
}
vec2 slope(vec2 p, float blur) {
  float e = exp2(blur) * 5.;
  return vec2(wool(p + vec2(e, 0), blur) - wool(p - vec2(e, 0), blur), wool(p + vec2(0, e), blur) - wool(p - vec2(0, e), blur));
}
// locks of wool: soft round bundles that lean on each other. xy: the way to the middle of the bundle, z: how far away it is
vec3 locks(vec2 p, float size) {
  p += (vec2(noise(p / size * .7), noise(p / size * .7 + 40.)) - .5) * size * 1.5;
  p += (vec2(noise(p / size * 2.6), noise(p / size * 2.6 + 90.)) - .5) * size * .45;
  vec2 g = p / size, i = floor(g), way = vec2(0); float sum = 0., near = 0.;
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
    vec2 o = vec2(x, y), c = o + vec2(hash(i + o), hash(i + o + 71.)) - fract(g);
    float k = exp(-7. * dot(c, c)); sum += k; way += c * k; near += dot(c, c) * k;
  }
  return vec3(way / sum, sqrt(near / sum));
}

void main() {
  vec2 p = viewOrigin + vec2(gl_FragCoord.x, canvasSize.y - gl_FragCoord.y) / viewScale;
  vec3 c = pow(textureLod(fieldPicture, (p - fieldPlace.xy) / fieldPlace.zw, 0.).rgb, vec3(2.2));
  // the shadow on the grass
  vec2 g = (p - vec2(545., 1600.)) / vec2(430., 75.);
  c *= 1. - .5 * exp(-dot(g, g) * 1.6);

  vec4 body = piece(bodyPicture, bodyPlace, p, 0.);
  vec3 skin = pow(body.rgb, vec3(2.2)) * (1. - .55 * wool(p + vec2(-10., -46.), 3.) * (1. - wool(p, 1.)));
  c = mix(c, skin, body.a);

  // wool: its edge follows the locks
  if (wool(p, 3.) > .004) {
  vec3 big = locks(p, 70.), small = locks(p + 300., 27.);
  vec3 photo = texture(woolPicture, p / 430.).rgb - .5;
  float detail = dot(photo, vec3(.33));
  vec2 out1 = -slope(p, 2.5);
  vec2 away = out1 / max(length(out1), .02);
  float strand = noise(vec2(dot(p, vec2(-away.y, away.x)) / 3.2, dot(p, away) / 26.));
  float curl = noise(p / vec2(3., 11.) + big.xy * 5.) * .6 + noise(p / vec2(9., 4.) + small.xy * 6.) * .4;
  float w = wool(p - away * ((small.z - .45) * 22. + (big.z - .45) * 14. - (strand - .5) * 26.), .6);
  float on = smoothstep(.3, .62, w + (strand - .5) * .35);
  if (on > 0.) {
    vec2 dome = slope(p, 5.6) * .95 + slope(p, 4.2) * .75 + slope(p, 2.6) * .5;
    vec3 n = normalize(vec3(-dome * 1.35 - big.xy * .75 - small.xy * .8 + (curl - .5) * vec2(.7, .35) + vec2(photo.r - photo.b, detail) * .6, 1.));
    float diffuse = max(dot(n, light), 0.);
    float deep = smoothstep(.3, .8, big.z) * .22 + smoothstep(.3, .8, small.z) * .20 + (.5 - curl) * .16;
    vec3 woolColor = mix(vec3(.86, .80, .70), vec3(.93, .90, .85), noise(p / 90.)) * (1. + detail * 1.5) * (1. - deep);
    vec3 lit = woolColor * (.26 + .88 * diffuse) * vec3(1., .985, .96);
    lit += vec3(.10, .12, .15) * max(-n.y, 0.);
    float inside = wool(p, 3.2);
    lit *= .74 + .30 * smoothstep(.25, .85, inside);
    // the head throws its shadow on the wool below it
    lit *= 1. - .5 * piece(headPicture, headPlace, p + vec2(-8., -46.), 4.5).a;
    c = mix(c, lit, on);
  }
  }
  vec4 head = piece(headPicture, headPlace, p, 0.);
  c = mix(c, pow(head.rgb, vec3(2.2)), smoothstep(.1, .95, head.a));
  color = vec4(pow(clamp(c, 0., 1.), vec3(1. / 2.2)), 1.);
}`;

let uniforms;
let game;
let view;
let clock = 0;
let drawingIsWaiting = false;
let solid; // cells that belong to the body or the head: wool holds on to them
let tufts = [];
const pictures = {};

function prepare() {
  const program = gl.createProgram();
  for (const [kind, source] of [[gl.VERTEX_SHADER, vertexShader], [gl.FRAGMENT_SHADER, fragmentShader]]) {
    const shader = gl.createShader(kind);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.bindAttribLocation(program, 0, 'corner');
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error([...gl.getAttachedShaders(program)].map(shader => gl.getShaderInfoLog(shader)).join());
  gl.useProgram(program);
  uniforms = new Proxy({}, { get: (known, name) => known[name] ??= gl.getUniformLocation(program, name) });
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0);
  gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  texture(0, gl.CLAMP_TO_EDGE);
  gl.uniform1i(uniforms.woolMap, 0);
  gl.uniform2f(uniforms.mapOrigin, MAP.x, MAP.y);
  gl.uniform2f(uniforms.mapSize, MAP.columns * CELL, MAP.rows * CELL);
}

function texture(unit, wrap) {
  gl.activeTexture(gl.TEXTURE0 + unit);
  gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, wrap);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, wrap);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
}

async function loadPicture(unit, name, wrap) {
  const picture = new Image();
  picture.src = root.dataset[name];
  await picture.decode();
  pictures[name] = picture;
  texture(unit, wrap);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, picture);
  gl.generateMipmap(gl.TEXTURE_2D);
  gl.uniform1i(uniforms[`${name}Picture`], unit);
  if (PLACES[name]) gl.uniform4f(uniforms[`${name}Place`], ...PLACES[name]);
}

/** Which cells the body and the head cover: read once from the pictures. */
function findSolid() {
  const sketch = document.createElement('canvas');
  sketch.width = MAP.columns;
  sketch.height = MAP.rows;
  const sketchPen = sketch.getContext('2d');
  for (const name of ['body', 'head']) {
    const [x, y, width, height] = PLACES[name];
    sketchPen.drawImage(pictures[name], (x - MAP.x) / CELL, (y - MAP.y) / CELL, width / CELL, height / CELL);
  }
  const pixels = sketchPen.getImageData(0, 0, MAP.columns, MAP.rows).data;
  solid = new Uint8Array(MAP.columns * MAP.rows);
  for (let cell = 0; cell < solid.length; cell++) solid[cell] = pixels[cell * 4 + 3] > 200 ? 1 : 0;
}

/** Little heaps of wool that fall when it is cut: pieces of the sheep as it is drawn, with a ragged round edge. */
let tuftPictures = [];

function makeTufts() {
  tuftPictures = [];
  const size = 150;
  for (let index = 0; index < 7; index++) {
    const shape = document.createElement('canvas');
    shape.width = Math.ceil(size * view.scale);
    shape.height = shape.width;
    const shapePen = shape.getContext('2d');
    shapePen.scale(view.scale, view.scale);
    shapePen.fillStyle = '#fff';
    for (let lock = 0; lock < 46; lock++) {
      const angle = lock * 2.4 + index;
      const far = Math.sqrt(lock / 46) * 52;
      shapePen.beginPath();
      shapePen.ellipse(size / 2 + Math.cos(angle) * far * 1.1, size / 2 + Math.sin(angle) * far * 0.72, 11 + (lock * 7 + index) % 6, 9 + lock % 4, angle + 0.5, 0, 7);
      shapePen.fill();
    }
    shapePen.globalCompositeOperation = 'source-in';
    const fromX = 560 + index % 3 * 110;
    const fromY = 40 + (index / 3 | 0) * 170;
    shapePen.drawImage(canvas, (fromX - view.x) * view.scale, (fromY - view.y) * view.scale, size * view.scale, size * view.scale, 0, 0, size, size);
    shapePen.globalCompositeOperation = 'source-atop';
    const shade = shapePen.createLinearGradient(0, size * 0.25, 0, size * 0.85);
    shade.addColorStop(0, 'rgba(255,255,255,.12)');
    shade.addColorStop(1, 'rgba(70,60,50,.5)');
    shapePen.fillStyle = shade;
    shapePen.fillRect(0, 0, size, size);
    tuftPictures.push(shape);
  }
}

function startGame() {
  const wool = new Uint8Array(MAP.columns * MAP.rows);
  for (let row = 0; row < MAP.rows; row++) {
    for (let column = 0; column < MAP.columns; column++) {
      const x = MAP.x + (column + 0.5) * CELL - 520;
      const y = MAP.y + (row + 0.5) * CELL - 520;
      const angle = Math.atan2(y, x);
      const lumps = 1 + 0.018 * Math.sin(angle * 9 + 1) + 0.014 * Math.sin(angle * 16 + 2) + 0.01 * Math.sin(angle * 27);
      const reach = (Math.abs(x / 505) ** 2.25 + Math.abs(y / (y < 0 ? 625 : 645)) ** 2.25) ** (1 / 2.25);
      wool[row * MAP.columns + column] = reach < lumps ? 255 : 0;
    }
  }
  game = { wool, gone: 0, owed: 0, isOver: false, mapIsDirty: true, islandsAt: 0 };
  tufts = [];
  root.dataset.state = 'ready';
  part('done').hidden = true;
  delete root.dataset.saving;
  fitCanvas();
  drawSheep(view);
  game.drawn = view;
  makeTufts();
}

function fitCanvas() {
  const width = root.clientWidth;
  const height = root.clientHeight;
  const density = Math.min(window.devicePixelRatio || 1, 2, Math.sqrt(2.2e6 / (width * height)));
  for (const target of [canvas, falling]) {
    target.width = Math.round(width * density);
    target.height = Math.round(height * density);
  }
  const scale = Math.min(canvas.width / VIEW.width, canvas.height / VIEW.height);
  view = { scale, density, x: VIEW.middle - canvas.width / 2 / scale, y: VIEW.bottom - canvas.height / scale };
  requestDrawing();
}

// Shearing -------------------------------------------------------------------------------------------------------------------
function cut(fromX, fromY, toX, toY) {
  const { wool } = game;
  const left = Math.max(0, Math.floor((Math.min(fromX, toX) - CLIPPER - MAP.x) / CELL));
  const right = Math.min(MAP.columns - 1, Math.ceil((Math.max(fromX, toX) + CLIPPER - MAP.x) / CELL));
  const top = Math.max(0, Math.floor((Math.min(fromY, toY) - CLIPPER - MAP.y) / CELL));
  const bottom = Math.min(MAP.rows - 1, Math.ceil((Math.max(fromY, toY) + CLIPPER - MAP.y) / CELL));
  const wayX = toX - fromX;
  const wayY = toY - fromY;
  const length = wayX * wayX + wayY * wayY || 1;
  let gone = 0;
  for (let row = top; row <= bottom; row++) {
    for (let column = left; column <= right; column++) {
      const cell = row * MAP.columns + column;
      if (!wool[cell]) continue;
      const x = MAP.x + (column + 0.5) * CELL;
      const y = MAP.y + (row + 0.5) * CELL;
      const along = Math.min(1, Math.max(0, ((x - fromX) * wayX + (y - fromY) * wayY) / length));
      if (Math.hypot(x - fromX - wayX * along, y - fromY - wayY * along) > CLIPPER) continue;
      wool[cell] = 0;
      gone++;
    }
  }
  if (!gone) return 0;
  game.gone += gone;
  game.owed += gone;
  game.mapIsDirty = true;
  markChanged(Math.min(fromX, toX) - CLIPPER, Math.min(fromY, toY) - CLIPPER, Math.max(fromX, toX) + CLIPPER, Math.max(fromY, toY) + CLIPPER);
  while (game.owed > 95) {
    game.owed -= 95;
    drop(toX + (Math.random() - 0.5) * CLIPPER, toY + (Math.random() - 0.5) * CLIPPER, tuftPictures[Math.random() * tuftPictures.length | 0], 115 + Math.random() * 60);
  }
  if (clock - game.islandsAt > 90) dropIslands();
  requestDrawing();
  return gone;
}

function drop(x, y, picture, size, height = size) {
  tufts.push({ x, y, picture, size, height, speedX: (Math.random() - 0.5) * 260, speedY: -120 - Math.random() * 160, turn: Math.random() * 6, spin: (Math.random() - 0.5) * 5, floor: GROUND - 40 + Math.random() * 95, lies: false });
  if (tufts.length > MOST_TUFTS) tufts.splice(tufts.findIndex(tuft => tuft.lies), 1);
}

/** Wool that no longer holds on to the sheep falls down in one piece. */
function dropIslands() {
  game.islandsAt = clock;
  const { wool } = game;
  const { columns, rows } = MAP;
  const seen = new Uint8Array(wool.length);
  const stack = [];
  for (let cell = 0; cell < wool.length; cell++) if (wool[cell] && solid[cell]) { seen[cell] = 1; stack.push(cell); }
  const spread = list => {
    for (const cell of [stack.pop()]) {
      const column = cell % columns;
      if (column > 0) visit(cell - 1, list);
      if (column < columns - 1) visit(cell + 1, list);
      if (cell >= columns) visit(cell - columns, list);
      if (cell < columns * (rows - 1)) visit(cell + columns, list);
    }
  };
  const visit = (cell, list) => {
    if (!wool[cell] || seen[cell]) return;
    seen[cell] = 1;
    stack.push(cell);
    list?.push(cell);
  };
  while (stack.length) spread(null);
  for (let start = 0; start < wool.length; start++) {
    if (!wool[start] || seen[start]) continue;
    const island = [start];
    seen[start] = 1;
    stack.push(start);
    while (stack.length) spread(island);
    if (island.length > 30) dropIsland(island);
    for (const cell of island) wool[cell] = 0;
    game.gone += island.length;
    game.mapIsDirty = true;
  }
}

function dropIsland(cells) {
  let left = MAP.columns, right = 0, top = MAP.rows, bottom = 0;
  for (const cell of cells) {
    left = Math.min(left, cell % MAP.columns);
    right = Math.max(right, cell % MAP.columns);
    top = Math.min(top, cell / MAP.columns | 0);
    bottom = Math.max(bottom, cell / MAP.columns | 0);
  }
  const x = MAP.x + left * CELL - 20;
  const y = MAP.y + top * CELL - 20;
  const width = (right - left + 1) * CELL + 40;
  const height = (bottom - top + 1) * CELL + 40;
  markChanged(x, y, x + width, y + height);
  // cut the piece out of the picture as it stands on the screen now
  const shape = document.createElement('canvas');
  shape.width = Math.ceil(width * view.scale);
  shape.height = Math.ceil(height * view.scale);
  const shapePen = shape.getContext('2d');
  shapePen.filter = `blur(${2 * view.scale}px)`;
  shapePen.fillStyle = '#fff';
  for (const cell of cells) {
    shapePen.beginPath();
    shapePen.arc((MAP.x + (cell % MAP.columns + 0.5) * CELL - x) * view.scale, (MAP.y + ((cell / MAP.columns | 0) + 0.5) * CELL - y) * view.scale, CELL * view.scale, 0, 7);
    shapePen.fill();
  }
  shapePen.filter = 'none';
  shapePen.globalCompositeOperation = 'source-in';
  shapePen.drawImage(canvas, (view.x - x) * view.scale, (view.y - y) * view.scale);
  drop(x + width / 2, y + height / 2, shape, width, height);
  // a tall piece tips over while it falls
  const tips = height > width * 1.3;
  const way = x + width / 2 < VIEW.middle ? -1 : 1;
  Object.assign(tufts[tufts.length - 1], {
    turn: 0, spin: tips ? way * 2.6 : way * 0.25, rest: tips ? way * Math.PI / 2 : null, speedX: way * 60, speedY: 0,
    floor: GROUND + 25 - Math.min(width, height) * 0.35,
  });
}

// Drawing --------------------------------------------------------------------------------------------------------------------
function requestDrawing() {
  if (drawingIsWaiting) return;
  drawingIsWaiting = true;
  requestAnimationFrame(now => {
    drawingIsWaiting = false;
    const seconds = Math.min(0.04, Math.max(0.001, (now - clock) / 1000));
    clock = now;
    if (game.isOver) return;
    if (game.mapIsDirty || !game.drawn || game.drawn !== view) drawSheep(view, game.drawn === view);
    game.drawn = view;
    if (moveTufts(seconds)) requestDrawing();
    drawTufts(pen, view, true);
  });
}

/** Draws everything, or only the part around the last cuts. */
function drawSheep({ x, y, scale }, onlyChanged = false) {
  if (game.mapIsDirty) {
    gl.activeTexture(gl.TEXTURE0);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, MAP.columns, MAP.rows, 0, gl.RED, gl.UNSIGNED_BYTE, game.wool);
    gl.generateMipmap(gl.TEXTURE_2D);
    game.mapIsDirty = false;
  }
  gl.viewport(0, 0, canvas.width, canvas.height);
  gl.uniform2f(uniforms.canvasSize, canvas.width, canvas.height);
  gl.uniform2f(uniforms.viewOrigin, x, y);
  gl.uniform1f(uniforms.viewScale, scale);
  const { changed } = game;
  game.changed = null;
  if (onlyChanged && changed) {
    gl.enable(gl.SCISSOR_TEST);
    gl.scissor(Math.floor((changed.left - x) * scale), Math.floor(canvas.height - (changed.bottom - y) * scale), Math.ceil((changed.right - changed.left) * scale), Math.ceil((changed.bottom - changed.top) * scale));
  }
  gl.drawArrays(gl.TRIANGLES, 0, 3);
  gl.disable(gl.SCISSOR_TEST);
}

function markChanged(left, top, right, bottom) {
  const reach = 210; // how far the light on the wool feels a cut
  const { changed } = game;
  game.changed = {
    left: Math.min(left - reach, changed?.left ?? Infinity), top: Math.min(top - reach, changed?.top ?? Infinity),
    right: Math.max(right + reach, changed?.right ?? -Infinity), bottom: Math.max(bottom + reach, changed?.bottom ?? -Infinity),
  };
}

function moveTufts(seconds) {
  let isMoving = false;
  for (const tuft of tufts) {
    if (tuft.lies) continue;
    isMoving = true;
    tuft.speedY += 2600 * seconds;
    tuft.speedX *= 1 - 1.4 * seconds;
    tuft.speedY *= 1 - 0.9 * seconds;
    tuft.x += tuft.speedX * seconds;
    tuft.y += tuft.speedY * seconds;
    tuft.turn += tuft.spin * seconds;
    if (tuft.y >= tuft.floor) {
      tuft.y = tuft.floor;
      if (tuft.rest) tuft.turn = tuft.rest;
      tuft.lies = true;
    }
  }
  return isMoving;
}

function drawTufts(target, { x, y, scale }, isCleared) {
  target.setTransform(1, 0, 0, 1, 0, 0);
  if (isCleared) target.clearRect(0, 0, target.canvas.width, target.canvas.height);
  for (const tuft of [...tufts].sort((one, other) => (other.lies - one.lies) || one.floor - other.floor)) {
    target.setTransform(scale, 0, 0, scale, (tuft.x - x) * scale, (tuft.y - y) * scale);
    if (tuft.lies) {
      target.fillStyle = 'rgba(10,30,10,.16)';
      target.beginPath();
      target.ellipse(4, tuft.height * 0.24, tuft.size * 0.4, tuft.height * 0.14, 0, 0, 7);
      target.fill();
    }
    target.rotate(tuft.turn);
    target.drawImage(tuft.picture, -tuft.size / 2, -tuft.height / 2, tuft.size, tuft.height);
  }
  target.setTransform(1, 0, 0, 1, 0, 0);
}

// Sound: the hum of the clippers, lower while they cut ------------------------------------------------------------------------
let sound;

function startSound() {
  if (!sound) {
    const Context = window.AudioContext || window.webkitAudioContext;
    if (!Context) return;
    const context = new Context();
    const motor = context.createOscillator();
    motor.type = 'sawtooth';
    motor.frequency.value = 118;
    const filter = context.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 900;
    const volume = context.createGain();
    volume.gain.value = 0;
    motor.connect(filter).connect(volume).connect(context.destination);
    motor.start();
    sound = { context, motor, filter, volume };
  }
  sound.volume.gain.setTargetAtTime(0.045, sound.context.currentTime, 0.03);
}

function changeSound(isCutting) {
  sound?.motor.frequency.setTargetAtTime(isCutting ? 92 : 118, sound.context.currentTime, 0.04);
  sound?.filter.frequency.setTargetAtTime(isCutting ? 1700 : 900, sound.context.currentTime, 0.04);
}

const stopSound = () => sound?.volume.gain.setTargetAtTime(0, sound.context.currentTime, 0.04);

// Hands ----------------------------------------------------------------------------------------------------------------------
let finger = null;
const placeOf = event => {
  const box = canvas.getBoundingClientRect();
  return { x: view.x + (event.clientX - box.left) * view.density / view.scale, y: view.y + (event.clientY - box.top) * view.density / view.scale };
};

function shear(event) {
  const place = placeOf(event);
  const gone = cut(finger.x, finger.y, place.x, place.y);
  Object.assign(finger, place);
  changeSound(gone > 0);
  if (gone) root.dataset.state = 'shearing';
  if (game.gone > SMALLEST_CUT) part('done').hidden = false;
}

canvas.addEventListener('pointerdown', event => {
  if (game.isOver || finger) return;
  canvas.setPointerCapture(event.pointerId);
  finger = { id: event.pointerId, ...placeOf(event) };
  startSound();
  shear(event);
});
canvas.addEventListener('pointermove', event => {
  if (finger?.id === event.pointerId && !game.isOver) shear(event);
});
for (const name of ['pointerup', 'pointercancel']) {
  canvas.addEventListener(name, event => {
    if (finger?.id !== event.pointerId) return;
    finger = null;
    stopSound();
    dropIslands();
    requestDrawing();
  });
}
root.addEventListener('touchmove', event => { if (event.target === canvas) event.preventDefault(); }, { passive: false });
window.addEventListener('resize', () => { if (game && !game.isOver) fitCanvas(); });

// The end: a New Year card ----------------------------------------------------------------------------------------------------
let photo;
let wish;
let wishesLeft = [];
let pictureFile;

function finish() {
  if (game.isOver) return;
  finger = null;
  stopSound();
  dropIslands();
  game.isOver = true;
  for (const tuft of tufts) { tuft.y = tuft.floor; tuft.turn = tuft.rest ?? tuft.turn; tuft.lies = true; }
  canvas.width = CARD.width;
  canvas.height = CARD.height;
  const card = { scale: CARD.scale, x: CARD.middle - CARD.width / 2 / CARD.scale, y: CARD.bottom - CARD.height / CARD.scale };
  drawSheep(card);
  photo = document.createElement('canvas');
  photo.width = CARD.width;
  photo.height = CARD.height;
  const photoPen = photo.getContext('2d');
  photoPen.drawImage(canvas, 0, 0);
  drawTufts(photoPen, card, false);
  suggestWish();
  root.dataset.state = 'finished';
}

function suggestWish() {
  if (wishesLeft.length === 0) wishesLeft = [...texts.wishes].sort(() => Math.random() - 0.5);
  part('wish').value = wishesLeft.pop();
  write();
}

function write() {
  wish = part('wish').value.trim();
  const picture = document.createElement('canvas');
  picture.width = CARD.width;
  picture.height = CARD.height;
  const ink = picture.getContext('2d');
  ink.drawImage(photo, 0, 0);
  const shade = ink.createLinearGradient(0, CARD.height - 330, 0, CARD.height);
  shade.addColorStop(0, 'rgba(8,30,12,0)');
  shade.addColorStop(1, 'rgba(8,30,12,.72)');
  ink.fillStyle = shade;
  ink.fillRect(0, CARD.height - 330, CARD.width, 330);
  const serif = '"Hiragino Mincho ProN", "Yu Mincho", "Noto Serif CJK JP", "Noto Serif JP", Georgia, serif';
  ink.fillStyle = '#fff';
  ink.shadowColor = 'rgba(0,20,0,.45)';
  ink.shadowBlur = 14;
  ink.textAlign = 'center';
  if (texts.isVertical) {
    ink.font = `700 142px ${serif}`;
    [...texts.greeting].forEach((letter, index) => ink.fillText(letter, 970, 190 + index * 156));
    ink.font = `600 38px ${serif}`;
    [...texts.date].forEach((letter, index) => ink.fillText(letter, 862, 118 + index * 45));
  } else {
    ink.font = `600 38px ${serif}`;
    ink.fillText(`${texts.greeting}  ${texts.date}`, CARD.width / 2, CARD.height - 82);
  }
  let size = 74;
  do { size -= 2; ink.font = `700 ${size}px ${serif}`; } while (ink.measureText(wish).width > CARD.width - 110 && size > 26);
  ink.fillText(wish, CARD.width / 2, CARD.height - (texts.isVertical ? 92 : 146));
  ink.shadowBlur = 6;
  ink.font = '500 22px -apple-system, "Helvetica Neue", Arial, sans-serif';
  ink.fillStyle = 'rgba(255,255,255,.8)';
  ink.fillText('virtualeconomyindex.com', CARD.width / 2, CARD.height - 32);
  // the content security policy allows data addresses for pictures, not blob addresses
  const image = part('picture');
  image.src = picture.toDataURL('image/jpeg', 0.9);
  image.alt = wish;
  picture.toBlob(blob => { pictureFile = new File([blob], 'hitsuji.jpg', { type: 'image/jpeg' }); }, 'image/jpeg', 0.9);
}

const shareText = () => texts.share.replace('{wish}', wish);
const address = root.dataset.address;

function save() {
  const link = document.createElement('a');
  link.href = part('picture').src;
  link.download = 'hitsuji.jpg';
  link.click();
}

part('done').addEventListener('click', finish);
part('again').addEventListener('click', startGame);
part('suggest').addEventListener('click', suggestWish);
part('wish').addEventListener('input', write);
part('wish').addEventListener('keydown', event => { if (event.key === 'Enter') event.target.blur(); });
part('save').addEventListener('click', save);
part('share').addEventListener('click', async () => {
  const content = { files: [pictureFile], text: `${shareText()}\n${address}` };
  const isTouched = matchMedia('(pointer: coarse)').matches;
  if (isTouched && navigator.canShare?.(content)) {
    try {
      await navigator.share(content);
      return;
    } catch (error) {
      if (error.name === 'AbortError') return;
    }
  }
  // no sharing of files here: the text goes to X, and the picture is saved, on a phone by hand
  root.dataset.saving = 'true';
  if (!isTouched) save();
  window.open(`https://x.com/intent/post?text=${encodeURIComponent(shareText())}&url=${encodeURIComponent(address)}`, '_blank', 'noopener');
});

if (gl) {
  prepare();
  await Promise.all([
    loadPicture(1, 'field', gl.MIRRORED_REPEAT), loadPicture(2, 'body', gl.CLAMP_TO_EDGE),
    loadPicture(3, 'head', gl.CLAMP_TO_EDGE), loadPicture(4, 'wool', gl.REPEAT),
  ]);
  findSolid();
  startGame();
} else {
  root.dataset.state = 'impossible';
  part('impossible').hidden = false;
}
