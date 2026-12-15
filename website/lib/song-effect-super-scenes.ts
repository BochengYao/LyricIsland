// Short visual clues for the four full-screen v4 scenes. These use the
// client's palettes, not desktop photo sheets, audio or lyric timing.
type Brush = CanvasRenderingContext2D;
type Scene = (ctx: Brush, w: number, h: number, seconds: number, colors: string[]) => void;

const cards: Scene = (ctx, w, h, t, [black, red, ivory]) => {
  const unit = Math.max(w / 10, h / 6);
  ctx.fillStyle = black;
  ctx.fillRect(0, 0, w, h);
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  ctx.font = unit * .52 + "px Georgia, serif";
  for (let row = 0; row * unit < h; row++) for (let col = 0; col * unit < w; col++) {
    const beat = t * 119.1 / 60 - (row + col) * .21;
    const flip = Math.cos(Math.PI * beat / 3);
    const light = (row + col + (flip < 0 ? 1 : 0)) % 2 === 0;
    ctx.save();
    ctx.translate((col + .5) * unit, (row + .5) * unit);
    ctx.scale(Math.min(1, Math.abs(flip) * 2), 1);
    ctx.fillStyle = light ? ivory : red;
    ctx.fillRect(-unit * .48, -unit * .48, unit * .96, unit * .96);
    ctx.fillStyle = light ? "#541728" : ivory;
    ctx.fillText(["♠", "♥", "♣", "♦"][(col + 3 * row) % 4], 0, 0);
    ctx.restore();
  }
};

// A light-table contact sheet: satin folds, studio lighting, and printed
// frame numbers. No faces or eye motifs in the website clue.
const editorial: Scene = (ctx, w, h, t, [ink, paper]) => {
  const page = ctx.createLinearGradient(0, 0, w, h);
  page.addColorStop(0, paper);
  page.addColorStop(1, "#d9d7d3");
  ctx.fillStyle = page;
  ctx.fillRect(0, 0, w, h);

  const unit = Math.min(w, h);
  const count = w >= h * 1.35 ? 3 : 2;
  const gap = unit * .024;
  const edge = unit * .065;
  const pw = (w - edge * 2 - gap * (count - 1)) / count;
  const ph = h * .67;
  const top = (h - ph) / 2;
  const plates = [
    { backdrop: "#dfddda", shadow: "#4a4847", middle: "#a7a4a0", highlight: "#faf8f4", sweep: -1 },
    { backdrop: "#c5c3bf", shadow: "#414141", middle: "#8d8b88", highlight: "#e9e8e5", sweep: 1 },
    { backdrop: "#e7e5e1", shadow: "#655f5b", middle: "#b2afaa", highlight: "#fcfbf8", sweep: -1 },
  ];

  for (let i = 0; i < count; i++) {
    const tone = plates[i];
    const left = edge + i * (pw + gap);
    const drift = Math.sin(t * .48 + i * .7) * .055;
    ctx.save();
    ctx.translate(left, top);
    ctx.beginPath(); ctx.rect(0, 0, pw, ph); ctx.clip();
    const studio = ctx.createLinearGradient(0, ph, pw, 0);
    studio.addColorStop(0, tone.backdrop);
    studio.addColorStop(1, "#f0eeea");
    ctx.fillStyle = studio;
    ctx.fillRect(0, 0, pw, ph);

    // Closely spaced long arcs read as fabric, not facial features.
    ctx.save();
    if (tone.sweep < 0) { ctx.translate(pw, 0); ctx.scale(-1, 1); }
    for (let j = 0; j < 7; j++) {
      const fold = -.45 + j * .154;
      const silk = ctx.createLinearGradient(pw * (fold + .08), ph * .39, pw * (fold + .33), ph * .65);
      silk.addColorStop(0, tone.shadow);
      silk.addColorStop(.45, tone.middle);
      silk.addColorStop(.69, tone.highlight);
      silk.addColorStop(1, tone.middle);
      ctx.fillStyle = silk;
      ctx.beginPath();
      ctx.moveTo(pw * (fold - .26), -ph * .08);
      ctx.bezierCurveTo(pw * (fold + .41 + drift), ph * .27, pw * (fold + .22 - drift), ph * .77, pw * (fold + .96), ph * 1.08);
      ctx.lineTo(pw * (fold + 1.21), ph * 1.08);
      ctx.bezierCurveTo(pw * (fold + .47 - drift), ph * .72, pw * (fold + .60 + drift), ph * .24, pw * (fold - .05), -ph * .08);
      ctx.closePath(); ctx.fill();
    }
    ctx.restore();
    ctx.restore();

    ctx.strokeStyle = "#8f8c86";
    ctx.lineWidth = Math.max(.5, unit * .0012);
    ctx.strokeRect(left, top, pw, ph);
    ctx.fillStyle = ink;
    ctx.textAlign = "left";
    ctx.textBaseline = "alphabetic";
    ctx.font = "italic " + Math.min(pw * .12, unit * .032) + "px Georgia, serif";
    ctx.fillText("0" + (i + 1), left, top + ph + gap * 1.65);
  }
};

const clouds: Scene = (ctx, w, h, t, [blue, lilac, peach]) => {
  const sky = ctx.createLinearGradient(0, 0, 0, h);
  sky.addColorStop(0, blue); sky.addColorStop(.5, lilac); sky.addColorStop(.78, peach); sky.addColorStop(1, "#65587B");
  ctx.fillStyle = sky; ctx.fillRect(0, 0, w, h);
  // Offset translucent banks, backlit along their top edges.
  for (let i = 0; i < 3; i++) {
    ctx.save();
    ctx.translate(w * (.14 + i * .36 + .08 * Math.sin(t * .43 + i)), h * (.5 + .17 * Math.sin(i * 4 + t * .21)));
    ctx.scale(w / 400, h / 220);
    for (let n = 0; n < 7; n++) {
      const r = 23 + 22 * Math.sin(n * .46);
      const x = (n - 3) * 26;
      const y = 18 * Math.cos(n * 1.4 + i + t * .22);
      const glow = ctx.createRadialGradient(x, y - r * .42, 1, x, y, r);
      glow.addColorStop(0, "#fff0e8c0"); glow.addColorStop(.52, "#ffd4de99"); glow.addColorStop(1, "#ffd4de00");
      ctx.fillStyle = glow; ctx.fillRect(x-r, y-r, r*2, r*2);
    }
    ctx.restore();
  }
};

const pool: Scene = (ctx, w, h, t, [aqua, yellow, pink]) => {
  const water = ctx.createLinearGradient(0, 0, 0, h);
  water.addColorStop(0, aqua); water.addColorStop(1, "#38B9AD");
  ctx.fillStyle = water; ctx.fillRect(0, 0, w, h);
  ctx.strokeStyle = "#efffea88"; ctx.lineWidth = Math.max(1, h / 220);
  for (let i = 0; i < 12; i++) {
    ctx.beginPath();
    for (let n = 0; n <= 64; n++) ctx.lineTo(w * n / 64, h * ((i + .5) / 12 + .016 * Math.sin(t * 1.6 + n * .5 + i)));
    ctx.stroke();
  }
  const r = Math.min(w * .37, h * .58);
  const rainbow = ["#A991EC", "#6DD4F2", "#A5E793", yellow, "#FFAB73", pink];
  ctx.lineWidth = r * .106;
  rainbow.forEach((color, index) => {
    ctx.strokeStyle = color; ctx.beginPath();
    ctx.arc(w / 2, h * .78, r * (.46 + index * .1 + .018 * Math.sin(t * 2 + index * .35)), Math.PI, 2 * Math.PI);
    ctx.stroke();
  });
  // A pair of candy-striped pool floats, drifting in opposite directions.
  for (const i of [-1, 1]) {
    ctx.save();
    ctx.translate(w * (.5 + .32 * i + .028 * Math.sin(t + i)), h * (.52 - i * .26 + .04 * Math.cos(t + i)));
    ctx.rotate(i * t * .38);
    ctx.lineWidth = r * .092;
    for (let j = 0; j < 12; j++) {
      ctx.strokeStyle = j % 2 ? "#fff4dd" : "#fb517b";
      ctx.beginPath(); ctx.arc(0, 0, r * .17, Math.PI * j / 6, Math.PI * (j + 1.03) / 6); ctx.stroke();
    }
    ctx.restore();
  }
};

const scenes = new Map<string, Scene>([
  ["poker-face-chess", cards], ["vogue-projection", editorial],
  ["lover-clouds", clouds], ["calm-down-pool", pool],
]);

export function superSceneFor(effect: string) {
  return scenes.get(effect);
}
