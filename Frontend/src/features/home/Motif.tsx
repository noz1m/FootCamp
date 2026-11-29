import { useId } from 'react';
import type { Theme } from '@/shared/theme/theme';

// Фоновые мотивы (DS, раздел 4). Декоративные: aria-hidden, без анимации, низкий контраст.
// Hex здесь разрешён — это единственное исключение из правила «только токены» (чек-лист 9).

const W = 1200;
const H = 600;

const svgProps = {
  className: 'motif',
  viewBox: `0 0 ${W} ${H}`,
  preserveAspectRatio: 'xMidYMid slice',
  'aria-hidden': true,
  focusable: false,
} as const;

function Football() {
  const id = useId();
  return (
    <svg {...svgProps}>
      <defs>
        <radialGradient id={`${id}-flood`} cx="100%" cy="0%" r="75%">
          <stop offset="0%" stopColor="#E9FF70" stopOpacity="0.32" />
          <stop offset="100%" stopColor="#E9FF70" stopOpacity="0" />
        </radialGradient>
      </defs>
      <rect width={W} height={H} fill="#06140C" />
      {Array.from({ length: Math.ceil(W / 150) }, (_, i) => (
        <rect key={i} x={i * 150} width="75" height={H} fill="#0A2416" />
      ))}
      <g fill="none" stroke="#1F5A38" strokeWidth="3">
        <rect x="60" y="40" width={W - 120} height={H - 80} />
        <line x1={W / 2} y1="40" x2={W / 2} y2={H - 40} />
        <circle cx={W / 2} cy={H / 2} r="90" />
        <rect x={W - 60 - 170} y={H / 2 - 150} width="170" height="300" />
        <rect x={W - 60 - 60} y={H / 2 - 70} width="60" height="140" />
        <rect x="60" y={H / 2 - 150} width="170" height="300" />
      </g>
      <rect width={W} height={H} fill={`url(#${id}-flood)`} />
    </svg>
  );
}

function Basketball() {
  const top = Math.round(H * 0.65);
  const seams = Array.from({ length: Math.ceil((H - top) / 22) }, (_, i) => top + 22 + i * 22);
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#0E0E0E" />
      <rect y={top} width={W} height={H - top} fill="#1A1410" />
      <g stroke="#2A1E15" strokeWidth="1.5">
        {seams.map((y) => (
          <line key={y} x1="0" y1={y} x2={W} y2={y} />
        ))}
        {seams.map((y, row) =>
          Array.from({ length: 10 }, (_, k) => {
            const x = ((k * 137 + row * 61) % W) + 20;
            return <line key={`${y}-${k}`} x1={x} y1={y - 22} x2={x} y2={y} />;
          }),
        )}
      </g>
      <g fill="none" stroke="#F26A1B" strokeWidth="4">
        <path d={`M ${W - 520} ${H} A 300 300 0 0 1 ${W - 20} ${H}`} />
        <rect x={W - 360} y={H - 200} width="180" height="200" />
        <path d={`M ${W - 360} ${H - 200} A 90 90 0 0 1 ${W - 180} ${H - 200}`} />
      </g>
      <g transform={`translate(${W - 250} 24)`}>
        <rect width="190" height="64" fill="#151515" />
        <text x="95" y="44" textAnchor="middle" fill="#FFB020" fontFamily="'Martian Mono', monospace" fontSize="30">
          24 : 00
        </text>
      </g>
    </svg>
  );
}

function TennisGrass() {
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#1F4B3A" />
      {Array.from({ length: Math.ceil(H / 80) }, (_, i) => (
        <rect key={i} y={i * 80 + 40} width={W} height="40" fill="#24533F" />
      ))}
      <TennisCourt stroke="#F5F0E3" opacity={0.45} />
      <rect width={W} height="8" fill="#4A2C6D" />
    </svg>
  );
}

function TennisClay() {
  // детерминированная «пыль»: редкие точки r2–3
  const dust = Array.from({ length: 90 }, (_, i) => ({
    x: (i * 397) % W,
    y: (i * 211 + (i % 7) * 37) % H,
    r: 2 + (i % 2),
  }));
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#B4492A" />
      <g fill="#A2412A">
        {dust.map((d, i) => (
          <circle key={i} cx={d.x} cy={d.y} r={d.r} />
        ))}
      </g>
      <TennisCourt stroke="#FAF6EF" opacity={1} />
    </svg>
  );
}

function TennisCourt({ stroke, opacity }: { stroke: string; opacity: number }) {
  // корт справа, по возможности вне зоны текста (низ-лево)
  return (
    <g fill="none" stroke={stroke} strokeWidth="3" opacity={opacity} transform="translate(760 100) scale(0.72)">
      <rect width="560" height="460" />
      <line x1="0" y1="55" x2="560" y2="55" />
      <line x1="0" y1="405" x2="560" y2="405" />
      <line x1="280" y1="55" x2="280" y2="405" />
      <line x1="130" y1="55" x2="130" y2="405" />
      <line x1="430" y1="55" x2="430" y2="405" />
      <line x1="130" y1="230" x2="430" y2="230" strokeDasharray="6 6" />
    </g>
  );
}

function Cs2() {
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#16191D" />
      <g stroke="#1D2126" strokeWidth="1">
        {Array.from({ length: W / 60 + 1 }, (_, i) => (
          <line key={`v${i}`} x1={i * 60} y1="0" x2={i * 60} y2={H} />
        ))}
        {Array.from({ length: H / 60 + 1 }, (_, i) => (
          <line key={`h${i}`} x1="0" y1={i * 60} x2={W} y2={i * 60} />
        ))}
      </g>
      <polygon points={`${W * 0.55},0 ${W},0 ${W},${H} ${W * 0.38},${H}`} fill="#1B1F24" />
      <g fill="none" stroke="#3A414A" strokeWidth="2">
        <path d="M 760 120 H 960 V 220 H 1080 V 420 H 900 V 340 H 780 Z" />
        <path d="M 780 340 V 480 H 640" />
        <path d="M 960 220 V 160 H 1040" />
        <rect x="860" y="250" width="70" height="50" />
      </g>
      <g>
        <circle cx="1000" cy="300" r="18" fill="none" stroke="#FF6A13" strokeWidth="2" />
        <circle cx="1000" cy="300" r="4" fill="#FF6A13" />
      </g>
      <g fill="none" stroke="#FF6A13" strokeWidth="2">
        <path d="M 700 90 V 70 H 720" />
        <path d={`M ${W - 40} 70 H ${W - 20} V 90`} />
        <path d={`M ${W - 20} ${H - 90} V ${H - 70} H ${W - 40}`} />
      </g>
      <text x="1012" y="350" fill="#8B939C" fontFamily="'Martian Mono', monospace" fontSize="13" letterSpacing="1.5">
        A SITE · 00:38
      </text>
    </svg>
  );
}

function Dota2() {
  const id = useId();
  const cx = 930;
  const cy = 300;
  const rhombus = (r: number) => `M ${cx} ${cy - r} L ${cx + r} ${cy} L ${cx} ${cy + r} L ${cx - r} ${cy} Z`;
  return (
    <svg {...svgProps}>
      <defs>
        <radialGradient id={`${id}-heat`} cx="100%" cy="100%" r="70%">
          <stop offset="0%" stopColor="#B3262E" stopOpacity="0.4" />
          <stop offset="100%" stopColor="#B3262E" stopOpacity="0" />
        </radialGradient>
        <linearGradient id={`${id}-metal`} x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stopColor="#E0A43A" />
          <stop offset="100%" stopColor="#6B4A1F" />
        </linearGradient>
      </defs>
      <rect width={W} height={H} fill="#14100E" />
      <rect width={W} height={H} fill={`url(#${id}-heat)`} />
      <g fill="none" stroke="#3A2C22" strokeWidth="2">
        <circle cx={cx} cy={cy} r="230" />
        <circle cx={cx} cy={cy} r="160" />
        <line x1={cx - 260} y1={cy} x2={cx + 260} y2={cy} />
        <line x1={cx} y1={cy - 260} x2={cx} y2={cy + 260} />
        <line x1={cx - 184} y1={cy - 184} x2={cx + 184} y2={cy + 184} />
        <line x1={cx - 184} y1={cy + 184} x2={cx + 184} y2={cy - 184} />
      </g>
      <g fill="none" stroke={`url(#${id}-metal)`} strokeWidth="2">
        <path d={rhombus(110)} />
        <path d={rhombus(60)} />
        <path d={`M ${W - 70} 40 H ${W - 30} V 80`} />
      </g>
    </svg>
  );
}

export function Motif({ theme }: { theme: Theme }) {
  switch (theme) {
    case 'football':
      return <Football />;
    case 'basketball':
      return <Basketball />;
    case 'tennis-grass':
      return <TennisGrass />;
    case 'tennis-clay':
      return <TennisClay />;
    case 'cs2':
      return <Cs2 />;
    case 'dota2':
      return <Dota2 />;
  }
}

/** Мотивы половин Gate (раздел 5) */
export function GateSportMotif() {
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#F6F5F1" />
      <g fill="none" stroke="#DAD8D0" strokeWidth="3">
        <rect x="80" y="40" width={W - 160} height={H - 80} />
        <line x1={W / 2} y1="40" x2={W / 2} y2={H - 40} />
        <circle cx={W / 2} cy={H / 2} r="90" />
        <rect x="80" y={H / 2 - 140} width="160" height="280" />
        <rect x={W - 240} y={H / 2 - 140} width="160" height="280" />
      </g>
    </svg>
  );
}

export function GateEsportsMotif() {
  return (
    <svg {...svgProps}>
      <rect width={W} height={H} fill="#0D0F11" />
      <g stroke="#1A1E22" strokeWidth="1">
        {Array.from({ length: W / 60 + 1 }, (_, i) => (
          <line key={`v${i}`} x1={i * 60} y1="0" x2={i * 60} y2={H} />
        ))}
        {Array.from({ length: H / 60 + 1 }, (_, i) => (
          <line key={`h${i}`} x1="0" y1={i * 60} x2={W} y2={i * 60} />
        ))}
      </g>
      <g fill="none" stroke="#FF6A13" strokeWidth="2">
        <path d="M 60 70 V 40 H 90" />
        <path d={`M ${W - 90} 40 H ${W - 60} V 70`} />
        <path d={`M ${W - 60} ${H - 70} V ${H - 40} H ${W - 90}`} />
        <path d={`M 90 ${H - 40} H 60 V ${H - 70}`} />
      </g>
    </svg>
  );
}
