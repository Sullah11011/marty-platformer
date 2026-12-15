// Marty Platformer - HTML5 port of the Unity game (GameBuilder level + PlayerController/Enemy/QuestionBlock/Brick/GameManager).
(() => {
const cv = document.getElementById('game'), ctx = cv.getContext('2d');
const VW = 1280, VH = 720, ORTHO = 7, PPU = VH / (ORTHO * 2), HALF = VW / PPU / 2;
const LW = 150, LH = 16;
ctx.imageSmoothingEnabled = false;

// ------------------------------------------------------------------ input
const keys = new Set(), pressed = new Set();
cv.addEventListener('keydown', e => { const k = e.key.toLowerCase(); if (!keys.has(k)) pressed.add(k); keys.add(k); });
cv.addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
const any = (...k) => k.some(x => keys.has(x)), hit = (...k) => k.some(x => pressed.has(x));
const Input = {
  get h() { return (any('arrowright', 'd') ? 1 : 0) - (any('arrowleft', 'a') ? 1 : 0); },
  get run() { return any('shift', 'x'); },
  get jumpHeld() { return any(' ', 'w', 'arrowup', 'z'); },
  get jumpDown() { return hit(' ', 'w', 'arrowup', 'z'); },
  get confirm() { return hit('enter', 'r', ' '); },
};

// ------------------------------------------------------------------ sound (procedural chiptune, like SoundFx.cs)
let ac = null, musicNode = null;
function audio() { try { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); } catch (e) {} return ac; }
function tone(f, d, type = 'square', vol = .12, slide = 0, delay = 0) {
  const a = audio(); if (!a) return;
  const o = a.createOscillator(), g = a.createGain(), t = a.currentTime + delay;
  o.type = type; o.frequency.setValueAtTime(f, t); if (slide) o.frequency.exponentialRampToValueAtTime(slide, t + d);
  g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + d);
  o.connect(g).connect(a.destination); o.start(t); o.stop(t + d + .02);
}
const Sfx = {
  jump: () => tone(300, .18, 'square', .1, 700),
  coin: () => { tone(988, .07); tone(1319, .25, 'square', .1, 0, .07); },
  stomp: () => tone(220, .12, 'square', .14, 90),
  bump: () => tone(130, .1, 'triangle', .2, 80),
  brk: () => { tone(200, .2, 'sawtooth', .12, 60); tone(150, .2, 'square', .08, 50, .03); },
  power: () => [523, 659, 784, 1047, 784, 1047].forEach((f, i) => tone(f, .09, 'square', .1, 0, i * .07)),
  shrink: () => [784, 659, 523, 392].forEach((f, i) => tone(f, .09, 'square', .1, 0, i * .07)),
  die: () => [494, 466, 440, 415, 392, 330].forEach((f, i) => tone(f, .14, 'square', .1, 0, i * .12)),
  win: () => [523, 659, 784, 1047, 1319, 1568].forEach((f, i) => tone(f, .16, 'square', .1, 0, i * .11)),
  over: () => [392, 330, 262, 196].forEach((f, i) => tone(f, .25, 'triangle', .15, 0, i * .22)),
};
const MELODY = [659, 659, 0, 659, 0, 523, 659, 0, 784, 0, 0, 0, 392, 0, 0, 0, 523, 0, 392, 0, 330, 0, 440, 0, 494, 0, 466, 440, 0, 392, 659, 784];
let musicStep = 0, musicTimer = 0, musicOn = false;
function musicTick(dt) {
  if (!musicOn || !ac) return;
  musicTimer -= dt;
  if (musicTimer <= 0) { musicTimer += .14; const f = MELODY[musicStep++ % MELODY.length]; if (f) tone(f, .12, 'square', .035); if (musicStep % 4 === 0) tone(f ? f / 4 : 110, .12, 'triangle', .05); }
}

// ------------------------------------------------------------------ pixel art (same palette and rows as GameBuilder.cs)
const Pal = { R: [216, 40, 40], S: [255, 206, 160], B: [110, 60, 20], D: [130, 70, 25], U: [40, 70, 220], Y: [255, 220, 40], W: [255, 255, 255], K: [20, 20, 20], T: [245, 210, 150], G: [60, 190, 60], g: [25, 110, 40], A: [190, 190, 200], O: [230, 130, 30], L: [190, 110, 50] };
const HeroRows = ['................', '....RRRRRR......', '...RRRRRRRRR....', '...DDDSSKS......', '..DSDSSSKSSS....', '..DSDDSSSKSSS...', '...DDSSSSKKKK...', '......SSSSSS....', '...RRURRRRRR....', '..RRRURRURRR....', '..RRRUUUUUURRR..', '..SSUUYUUYUUSS..', '..SSSUUUUUUSSS..', '....UUUUUUUU....', '...BBBB..BBBB...', '..BBBBB..BBBBB..'];
const EnemyRows = ['................', '................', '......DDDD......', '....DDDDDDDD....', '...DDDDDDDDDD...', '..DDDDDDDDDDDD..', '..DDWWDDDDWWDD..', '.DDDWKDDDDKWDDD.', '.DDDDDDDDDDDDDD.', '..DDDDDDDDDDDD..', '....TTTTTTTT....', '....TTTTTTTT....', '...TTTTTTTTTT...', '...BBBB..BBBB...', '..BBBBB..BBBBB..', '................'];
const MushRows = ['................', '................', '......RRRR......', '....RRRRRRRR....', '...RRWWRRRRWWR..', '..RRWWWRRRRWWWR.', '..RWWWWRRRRWWWWR', '..RRWWWRRRRWWWRR', '.RRRRRRRRRRRRRR.', '....TTTTTTTT....', '....TTKTTTTKTT..', '....TTKTTTTKTT..', '....TTTTTTTTTT..', '.....TTTTTTTT...', '................', '................'];
const FlagRows = ['......YYY.......', '..GGGGGAA.......', '..GGGGGAA.......', '...GGGGAA.......', '....GGGAA.......', '.....GGAA.......'].concat(Array(10).fill('.......AA.......'));
const PoleRows = Array(16).fill('.......AA.......');
const QMask = ['.KKK.', 'K...K', '....K', '..KK.', '..K..', '.....', '..K..'];
function proc(w, h, f) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'), img = x.createImageData(w, h);
  for (let yy = 0; yy < h; yy++) for (let xx = 0; xx < w; xx++) { const col = f(xx, yy); if (!col) continue; const i = (yy * w + xx) * 4; img.data[i] = col[0]; img.data[i + 1] = col[1]; img.data[i + 2] = col[2]; img.data[i + 3] = 255; }
  x.putImageData(img, 0, 0); return c;
}
const rows = (r, over = {}) => proc(r[0].length, r.length, (x, y) => over[r[y][x]] || Pal[r[y][x]]);
const HERO_PAL = { R: [20, 160, 150], U: [230, 120, 30], Y: [255, 240, 120] };   // Marty: teal cap and shirt, orange overalls
const MUSH_PAL = { R: [60, 120, 230] };                                          // blue power-up mushroom
const dirt = (x, y) => ((x * 7 + y * 13) % 11 === 0) ? [120, 65, 25] : [170, 100, 40];
const circ = (x, y, cx, cy, r) => (x - cx) ** 2 + (y - cy) ** 2 <= r * r;
const SP = {
  hero: rows(HeroRows, HERO_PAL),
  heroWalk: rows(HeroRows.map((r, i) => i === 14 ? '....BBBB..BBB...' : i === 15 ? '...BBBBB...BBBB.' : r), HERO_PAL),
  heroJump: rows(HeroRows.map((r, i) => i === 14 ? '...BBBB...BBBB..' : i === 15 ? '..BBBB.....BBBB.' : r), HERO_PAL),
  enemy: rows(EnemyRows), mush: rows(MushRows, MUSH_PAL), flag: rows(FlagRows), pole: rows(PoleRows),
  grass: proc(16, 16, (x, y) => y === 0 ? [120, 225, 90] : y < 3 ? [60, 170, 50] : dirt(x, y)),
  dirt: proc(16, 16, dirt),
  brick: proc(16, 16, (x, y) => ((y % 4 === 3) || ((x + ((Math.floor(y / 4) % 2 === 0) ? 0 : 4)) % 8 === 0)) ? [90, 40, 20] : [200, 90, 40]),
  question: proc(16, 16, (x, y) => {
    if (x === 0 || x === 15 || y === 0 || y === 15) return [120, 60, 10];
    if ((x === 2 || x === 13) && (y === 2 || y === 13)) return [150, 90, 20];
    const mx = x - 5, my = y - 4; if (mx >= 0 && mx < 5 && my >= 0 && my < 7 && QMask[my][mx] === 'K') return [110, 50, 0];
    return y === 1 ? [255, 235, 130] : [250, 190, 30];
  }),
  used: proc(16, 16, (x, y) => (x === 0 || x === 15 || y === 0 || y === 15) ? [70, 40, 20] : ((x === 2 || x === 13) && (y === 2 || y === 13)) ? [100, 60, 30] : [140, 90, 50]),
  hard: proc(16, 16, (x, y) => (x < 2 || y < 2) ? [205, 200, 190] : (x > 13 || y > 13) ? [90, 85, 80] : [150, 140, 130]),
  pipe: proc(16, 16, (x, y) => (x === 0 || x === 15 || y === 0 || y === 15) ? [10, 70, 20] : (x >= 3 && x <= 4) ? [140, 230, 140] : (x >= 11 && x <= 13) ? [20, 120, 40] : [40, 170, 60]),
  coin: proc(16, 16, (x, y) => { const dx = (x - 7.5) / 4.2, dy = (y - 7.5) / 6.8, d = dx * dx + dy * dy; if (d > 1) return null; if (d > .7) return [200, 130, 0]; return Math.abs(x - 7.5) < 1.2 ? [255, 245, 160] : [255, 200, 20]; }),
  debris: proc(8, 8, (x, y) => (x === 0 || y === 0 || x === 7 || y === 7) ? [90, 40, 20] : [200, 90, 40]),
  cloud: proc(48, 24, (x, y) => { const yb = 23 - y; const inside = circ(x, yb, 12, 8, 8) || circ(x, yb, 24, 12, 11) || circ(x, yb, 37, 8, 8) || (yb <= 8 && x >= 8 && x <= 40); return inside ? (yb < 3 ? [215, 230, 250] : [255, 255, 255]) : null; }),
};

// ------------------------------------------------------------------ level map (identical to GameBuilder.BuildMap)
function buildMap() {
  const m = []; for (let x = 0; x < LW; x++) { m[x] = []; for (let y = 0; y < LH; y++) m[x][y] = ' '; }
  const pits = [[38, 40], [72, 75], [108, 110]];
  for (let x = 0; x < LW; x++) if (!pits.some(p => x >= p[0] && x <= p[1])) { m[x][0] = '#'; m[x][1] = '#'; }
  const put = (x, y, c) => { if (x >= 0 && x < LW && y >= 0 && y < LH && m[x][y] === ' ') m[x][y] = c; };
  m[12][4] = '?'; m[18][4] = 'B'; m[19][4] = '?'; m[20][4] = 'B'; m[21][4] = 'M'; m[22][4] = 'B'; m[20][7] = '?';
  for (let x = 58; x <= 64; x++) m[x][4] = x === 60 ? '?' : 'B';
  for (let x = 61; x <= 65; x++) m[x][7] = 'B'; m[63][7] = 'M';
  m[73][4] = 'B'; m[74][4] = 'B';
  for (let x = 100; x <= 104; x++) m[x][4] = x % 2 === 0 ? '?' : 'B'; m[102][4] = 'M';
  for (let x = 114; x <= 120; x++) m[x][4] = x === 117 ? '?' : 'B';
  const pipe = (x, h) => { for (let i = 0; i < 2; i++) for (let y = 2; y < 2 + h; y++) m[x + i][y] = 'P'; };
  pipe(30, 2); pipe(52, 3); pipe(88, 2); pipe(96, 3);
  for (let i = 0; i < 6; i++) for (let j = 0; j <= i; j++) m[128 + i][2 + j] = 'S';
  for (let y = 2; y <= 9; y++) m[140][y] = 'F'; m[140][10] = 'T';
  [26, 35, 45, 58, 66, 80, 84, 93, 101, 118, 122].forEach(x => put(x, 2, 'e'));
  for (let x = 8; x <= 11; x++) put(x, 2, 'c');
  for (let x = 18; x <= 22; x++) put(x, 5, 'c');
  put(38, 5, 'c'); put(39, 6, 'c'); put(40, 5, 'c');
  for (let x = 61; x <= 65; x++) put(x, 8, 'c');
  put(72, 6, 'c'); put(73, 7, 'c'); put(74, 7, 'c'); put(75, 6, 'c');
  for (let x = 100; x <= 104; x++) put(x, 5, 'c');
  put(108, 5, 'c'); put(109, 6, 'c'); put(110, 5, 'c');
  for (let x = 114; x <= 120; x++) put(x, 5, 'c');
  for (let i = 0; i < 4; i++) put(123 + i, 2, 'c');
  m[3][2] = '@';
  return m;
}
const SOLID = new Set(['#', 'S', 'P', 'B', '?', 'M', 'U']);   // U = used block
const CLOUDS = [[10, 11], [35, 12], [58, 10.5], [85, 11.5], [112, 10.5], [138, 12], [22, 9.5], [98, 9.8]];

// ------------------------------------------------------------------ persistent run stats (static in GameManager.cs)
let score = 0, coins = 0, lives = 3;
const G = 9.81;

// ------------------------------------------------------------------ level state
let map, player, enemies, mushrooms, coinsOnMap, effects, bumps, camX, timeLeft, levelOver, gameOver, waitingRestart, deathTimer, centerText, clearTimer;
function loadLevel() {
  map = buildMap(); enemies = []; mushrooms = []; coinsOnMap = []; effects = []; bumps = {};
  let start = { x: 3.5, y: 2.55 };
  for (let x = 0; x < LW; x++) for (let y = 0; y < LH; y++) {
    const c = map[x][y];
    if (c === 'e') { enemies.push({ x: x + .5, y: y + .5 + .07 - .05, w: .8, h: .8, vx: 0, vy: 0, dir: -1, active: false, dead: 0 }); map[x][y] = ' '; }
    else if (c === 'c') { coinsOnMap.push({ x: x + .5, y: y + .5, t: Math.random() * 6 }); map[x][y] = ' '; }
    else if (c === '@') { start = { x: x + .5, y: y + .55 }; map[x][y] = ' '; }
  }
  player = { x: start.x, y: start.y - .05, w: .65, h: .88, vx: 0, vy: 0, big: false, dead: false, grounded: false, coyote: 0, buffer: 0, invul: 0, anim: 0, walk: false, flip: false, locked: false, autoWalk: false, gscale: 3 };
  camX = 12; timeLeft = 300; levelOver = false; gameOver = false; waitingRestart = false; deathTimer = -1; centerText = ''; clearTimer = -1;
  musicOn = true;
}
loadLevel();

// ------------------------------------------------------------------ tile collision
const tileAt = (x, y) => (x < 0 || x >= LW || y < 0 || y >= LH) ? ' ' : map[x][y];
const solidAt = (x, y) => x < 0 || x >= LW ? true : SOLID.has(tileAt(x, y));
function moveBody(b, dt, onHead) {
  let hitWall = 0, landed = false;
  // X
  b.x += b.vx * dt;
  let y0 = Math.floor(b.y - b.h / 2 + .01), y1 = Math.floor(b.y + b.h / 2 - .01);
  if (b.vx > 0) { const tx = Math.floor(b.x + b.w / 2); for (let ty = y0; ty <= y1; ty++) if (solidAt(tx, ty)) { b.x = tx - b.w / 2 - .001; b.vx = 0; hitWall = 1; break; } }
  else if (b.vx < 0) { const tx = Math.floor(b.x - b.w / 2); for (let ty = y0; ty <= y1; ty++) if (solidAt(tx, ty)) { b.x = tx + 1 + b.w / 2 + .001; b.vx = 0; hitWall = -1; break; } }
  // Y
  b.y += b.vy * dt;
  const x0 = Math.floor(b.x - b.w / 2 + .01), x1 = Math.floor(b.x + b.w / 2 - .01);
  if (b.vy < 0) { const ty = Math.floor(b.y - b.h / 2); for (let tx = x0; tx <= x1; tx++) if (solidAt(tx, ty) && ty >= 0) { b.y = ty + 1 + b.h / 2; b.vy = 0; landed = true; break; } }
  else if (b.vy > 0) {
    const ty = Math.floor(b.y + b.h / 2);
    // pick the block most under the head (like a real collision would)
    let best = null, bestOv = 0;
    for (let tx = x0; tx <= x1; tx++) if (solidAt(tx, ty)) { const ov = Math.min(b.x + b.w / 2, tx + 1) - Math.max(b.x - b.w / 2, tx); if (ov > bestOv) { bestOv = ov; best = tx; } }
    if (best !== null) { b.y = ty - b.h / 2 - .001; b.vy = 0; if (onHead) onHead(best, ty); }
  }
  return { hitWall, landed };
}

// ------------------------------------------------------------------ blocks
function hitBlock(tx, ty) {
  const c = map[tx][ty];
  if (c === '?' || c === 'M') {
    map[tx][ty] = 'U'; bumps[tx + ',' + ty] = 0;
    if (c === '?') { addCoin(); effects.push({ kind: 'coinpop', x: tx + .5, y: ty + .5, t: 0 }); }
    else { Sfx.bump(); mushrooms.push({ x: tx + .5, y: ty + .5, w: .8, h: .8, vx: 0, vy: 0, dir: 1, rise: 0, homeY: ty + .5 }); }
  } else if (c === 'B') {
    if (player.big) {
      score += 50; Sfx.brk(); map[tx][ty] = ' ';
      for (let i = 0; i < 4; i++) effects.push({ kind: 'debris', x: tx + .5 + (i % 2 ? .25 : -.25), y: ty + .5 + (i < 2 ? .25 : -.25), vx: (i % 2 ? 1 : -1) * (2 + i * .4), vy: i < 2 ? 9 : 6, rot: 0, t: 0 });
    } else { Sfx.bump(); bumps[tx + ',' + ty] = 0; }
    // enemies standing on a bumped block get knocked out
    for (const e of enemies) if (!e.dead && Math.abs(e.x - (tx + .5)) < .9 && Math.abs((e.y - e.h / 2) - (ty + 1)) < .15) squash(e);
  } else Sfx.bump();
}
function addCoin() { coins++; if (coins >= 100) { coins -= 100; lives++; } Sfx.coin(); }
function squash(e) { e.dead = .5; score += 100; Sfx.stomp(); }

// ------------------------------------------------------------------ player
function setBig(big) { if (player.big === big) return; player.big = big; const oldH = player.h; player.h = big ? .88 * 1.8 : .88; player.y += (player.h - oldH) / 2; }
function hurt() { if (player.dead || player.invul > 0 || player.locked) return; if (player.big) { setBig(false); player.invul = 2; Sfx.shrink(); } else die(); }
function die() { if (player.dead) return; player.dead = true; player.vx = 0; player.vy = 13; musicOn = false; Sfx.die(); if (!levelOver) deathTimer = 2.5; }

function updatePlayer(dt) {
  const p = player;
  if (p.dead) { p.vy -= G * p.gscale * dt; p.y += p.vy * dt; return; }
  let move = 0, run = false, held = false;
  if (!p.locked) { move = Input.h; run = Input.run; held = Input.jumpHeld; if (Input.jumpDown) p.buffer = .12; }
  else move = p.autoWalk ? .5 : 0;
  p.buffer -= dt;
  if (p.invul > 0) p.invul -= dt;
  if (move) p.flip = move < 0;
  // FixedUpdate equivalent
  p.coyote = p.grounded ? .1 : p.coyote - dt;
  const target = move * (run ? 9.5 : 6);
  const accel = p.grounded ? (Math.abs(target) > .01 ? 55 : 45) : 35;
  const dv = target - p.vx; p.vx += Math.sign(dv) * Math.min(Math.abs(dv), accel * dt);
  if (p.buffer > 0 && p.coyote > 0) { p.vy = 15.5; p.buffer = 0; p.coyote = 0; Sfx.jump(); }
  const gs = p.vy < 0 ? 3 * 1.5 : (p.vy > 0 && !held) ? 3 * 2.5 : 3;
  p.vy -= G * gs * dt;
  const r = moveBody(p, dt, hitBlock);
  p.grounded = r.landed;
  const left = camX - HALF + .5; if (p.x < left) { p.x = left; if (p.vx < 0) p.vx = 0; }
  if (p.y < -4) die();
  // animation
  if (!p.grounded) p.anim = -1; else if (Math.abs(p.vx) > .5) { p.anim += dt * (run ? 1.5 : 1); if (p.anim > .1) { p.anim = 0; p.walk = !p.walk; } } else { p.anim = 0; p.walk = false; }
  // goal flag at x = 140.5
  if (!levelOver && Math.abs(p.x - 140.5) < .4 + p.w / 2 && p.y < 11) {
    score += Math.max(100, Math.min(4000, Math.round((p.y - 1.5) * 500)));
    p.locked = true; p.autoWalk = true; levelComplete();
  }
}
function levelComplete() {
  levelOver = true; musicOn = false; Sfx.win();
  const bonus = Math.ceil(timeLeft) * 50; score += bonus;
  centerText = 'COURSE CLEAR!|Time bonus: ' + bonus + '|Press Enter to play again';
  clearTimer = 1.5;
}

// ------------------------------------------------------------------ enemies and mushrooms
function overlap(a, b) { return Math.abs(a.x - b.x) < (a.w + b.w) / 2 && Math.abs(a.y - b.y) < (a.h + b.h) / 2; }
function updateEnemies(dt) {
  for (const e of enemies) {
    if (e.dead) { e.dead -= dt; continue; }
    if (!e.active) { if (e.x < camX + HALF + 1) e.active = true; else continue; }
    e.vx = e.dir * 2; e.vy -= G * 3 * dt;
    const r = moveBody(e, dt); if (r.hitWall) e.dir = -r.hitWall;
    if (e.y < -8) e.gone = true;
    for (const o of enemies) if (o !== e && !o.dead && o.active && overlap(e, o)) { e.dir = o.x > e.x ? -1 : 1; }
    if (!player.dead && overlap(e, player)) {
      if (player.y - player.h / 2 > e.y - .05 && player.vy <= 0) { squash(e); player.vy = Input.jumpHeld ? 14 : 10; }
      else hurt();
    }
  }
  enemies = enemies.filter(e => !e.gone && !(e.dead && e.dead <= 0));
  for (const m of mushrooms) {
    if (m.rise < .5) { m.rise += dt; m.y = m.homeY + Math.min(1, m.rise / .5); continue; }
    m.vx = m.dir * 3; m.vy -= G * 3 * dt;
    const r = moveBody(m, dt); if (r.hitWall) m.dir = -r.hitWall;
    if (m.y < -8) m.gone = true;
    if (!player.dead && overlap(m, player)) { Sfx.power(); score += 1000; setBig(true); m.gone = true; }
  }
  mushrooms = mushrooms.filter(m => !m.gone);
  for (const c of coinsOnMap) { c.t += dt; if (!player.dead && Math.abs(c.x - player.x) < .35 + player.w / 2 && Math.abs(c.y - player.y) < .35 + player.h / 2) { c.gone = true; addCoin(); } }
  coinsOnMap = coinsOnMap.filter(c => !c.gone);
}

// ------------------------------------------------------------------ main update
function update(dt) {
  musicTick(dt);
  if (!levelOver && !gameOver && !player.dead) { timeLeft -= dt; if (timeLeft <= 0) { timeLeft = 0; die(); } }
  updatePlayer(dt);
  updateEnemies(dt);
  for (const k in bumps) { bumps[k] += dt; if (bumps[k] > .15) delete bumps[k]; }
  for (const f of effects) { f.t += dt; if (f.kind === 'debris') { f.vy -= 30 * dt; f.x += f.vx * dt; f.y += f.vy * dt; f.rot += Math.PI * 2 * dt; } }
  effects = effects.filter(f => f.t < (f.kind === 'debris' ? 1 : .45));
  // camera: forward only
  const desired = Math.min(Math.max(Math.max(camX, player.x), HALF), Math.max(HALF, LW - HALF));
  camX += (desired - camX) * (1 - Math.exp(-12 * dt));
  // death / restart flow
  if (deathTimer > 0) {
    deathTimer -= dt;
    if (deathTimer <= 0) { lives--; if (lives <= 0) { gameOver = true; centerText = 'GAME OVER||Press Enter to try again'; Sfx.over(); waitingRestart = true; } else loadLevel(); }
  }
  if (clearTimer > 0) { clearTimer -= dt; if (clearTimer <= 0) waitingRestart = true; }
  if (waitingRestart && Input.confirm) { if (gameOver || levelOver) { score = 0; coins = 0; lives = 3; } loadLevel(); }
  pressed.clear();
}

// ------------------------------------------------------------------ render
const sx = x => (x - camX) * PPU + VW / 2, sy = y => VH / 2 - (y - 7) * PPU;
function spr(img, x, y, w = 1, h = 1, flip = false, rot = 0) {
  ctx.save(); ctx.translate(sx(x), sy(y)); if (rot) ctx.rotate(rot); if (flip) ctx.scale(-1, 1);
  ctx.drawImage(img, -w * PPU / 2, -h * PPU / 2, w * PPU, h * PPU); ctx.restore();
}
function outlined(t, x, y, size, align) {
  ctx.font = `bold ${size}px "Courier New",monospace`; ctx.textAlign = align; ctx.lineWidth = 4; ctx.strokeStyle = '#000'; ctx.fillStyle = '#fff';
  ctx.strokeText(t, x, y); ctx.fillText(t, x, y);
}
function draw() {
  ctx.fillStyle = 'rgb(92,148,252)'; ctx.fillRect(0, 0, VW, VH);
  for (const [x, y] of CLOUDS) spr(SP.cloud, x, y, 3, 1.5);
  const x0 = Math.max(0, Math.floor(camX - HALF) - 1), x1 = Math.min(LW - 1, Math.ceil(camX + HALF) + 1);
  for (let x = x0; x <= x1; x++) for (let y = 0; y < LH; y++) {
    const c = map[x][y]; if (c === ' ') continue;
    const b = bumps[x + ',' + y], by = b !== undefined ? Math.sin(b / .15 * Math.PI) * .22 : 0;
    const img = c === '#' ? (SOLID.has(tileAt(x, y + 1)) ? SP.dirt : SP.grass)
      : c === 'S' ? SP.hard : c === 'P' ? SP.pipe : c === 'B' ? SP.brick : (c === '?' || c === 'M') ? SP.question : c === 'U' ? SP.used : c === 'F' ? SP.pole : c === 'T' ? SP.flag : null;
    if (img) spr(img, x + .5, y + .5 + by);
  }
  for (const c of coinsOnMap) spr(SP.coin, c.x, c.y + Math.sin(c.t * 4) * .06);
  for (const m of mushrooms) spr(SP.mush, m.x, m.y + .05);
  for (const e of enemies) { if (e.dead) spr(SP.enemy, e.x, e.y - .33, 1, .3); else spr(SP.enemy, e.x, e.y + .05); }
  for (const f of effects) { if (f.kind === 'debris') spr(SP.debris, f.x, f.y, .5, .5, false, f.rot); else spr(SP.coin, f.x, f.y + .5 + Math.sin(f.t / .45 * Math.PI) * 2.2); }
  const p = player;
  if (!(p.invul > 0 && Math.floor(performance.now() / 50) % 2)) {
    const img = p.dead || p.anim < 0 ? SP.heroJump : p.walk ? SP.heroWalk : SP.hero;
    spr(img, p.x, p.y + .05 * (p.big ? 1.8 : 1), 1, p.big ? 1.8 : 1, p.flip);
  }
  // HUD (same layout as GameManager.BuildHud)
  ctx.textBaseline = 'top';
  const cols = [['MARTY', String(score).padStart(6, '0'), .02, 'left'], ['COINS', 'x' + String(coins).padStart(2, '0'), .325, 'center'], ['WORLD', '1-1', .525, 'center'], ['TIME', String(Math.ceil(timeLeft)), .725, 'center'], ['LIVES', 'x' + lives, .98, 'right']];
  for (const [a, b, fx, al] of cols) { outlined(a, VW * fx, 15, 28, al); outlined(b, VW * fx, 48, 28, al); }
  if (centerText) {
    ctx.textBaseline = 'middle'; const lines = centerText.split('|');
    lines.forEach((l, i) => outlined(l, VW / 2, VH / 2 - 60 + i * 48, i === 0 ? 56 : 26, 'center'));
  }
}

let last = performance.now();
function frame(t) { const dt = Math.min(1 / 30, (t - last) / 1000); last = t; const steps = 2; for (let i = 0; i < steps; i++) update(dt / steps); draw(); requestAnimationFrame(frame); }
requestAnimationFrame(frame);
})();
