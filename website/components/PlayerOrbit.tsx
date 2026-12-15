"use client";

import { useEffect, useRef, useState } from "react";

type Props = {
  label: string;
  players: string[];
};

type OrbitGeometry = {
  compact: boolean;
  width: number;
  height: number;
  centerX: number;
  centerY: number;
  outerRadiusX: number;
  outerRadiusY: number;
  innerRadiusX: number;
  innerRadiusY: number;
};

type ArcSample = {
  angle: number;
  length: number;
};

const ORBIT_HEIGHT = 340;
const ORBIT_CENTER_Y = 260;
const ORBIT_DURATION_MS = 36_000;
const COMPACT_ORBIT_DURATION_MS = 31_000;
const SAMPLE_COUNT = 720;

const initialGeometry: OrbitGeometry = {
  compact: false,
  width: 1000,
  height: ORBIT_HEIGHT,
  centerX: 500,
  centerY: ORBIT_CENTER_Y,
  outerRadiusX: 390,
  outerRadiusY: 220,
  innerRadiusX: 280,
  innerRadiusY: 160
};

function buildArcSamples(radiusX: number, radiusY: number) {
  const samples: ArcSample[] = [{ angle: Math.PI, length: 0 }];
  let totalLength = 0;
  let previousX = -radiusX;
  let previousY = 0;

  for (let index = 1; index <= SAMPLE_COUNT; index += 1) {
    const angle = Math.PI + (Math.PI * 2 * index) / SAMPLE_COUNT;
    const x = radiusX * Math.cos(angle);
    const y = radiusY * Math.sin(angle);
    totalLength += Math.hypot(x - previousX, y - previousY);
    samples.push({ angle, length: totalLength });
    previousX = x;
    previousY = y;
  }

  return { samples, totalLength };
}

function pointAtProgress(geometry: OrbitGeometry, samples: ArcSample[], totalLength: number, progress: number) {
  const targetLength = progress * totalLength;
  let low = 0;
  let high = samples.length - 1;

  while (low < high) {
    const middle = Math.floor((low + high) / 2);
    if (samples[middle].length < targetLength) {
      low = middle + 1;
    } else {
      high = middle;
    }
  }

  const upper = samples[low];
  const lower = samples[Math.max(0, low - 1)];
  const span = upper.length - lower.length;
  const ratio = span > 0 ? (targetLength - lower.length) / span : 0;
  const angle = lower.angle + (upper.angle - lower.angle) * ratio;

  return {
    x: geometry.centerX + geometry.outerRadiusX * Math.cos(angle),
    y: geometry.centerY + geometry.outerRadiusY * Math.sin(angle)
  };
}

export function PlayerOrbit({ label, players }: Props) {
  const orbitPlayers = players.slice(0, -1);
  const centerPlayer = players.at(-1);
  const shellRef = useRef<HTMLDivElement>(null);
  const pillRefs = useRef<Array<HTMLSpanElement | null>>([]);
  const geometryRef = useRef(initialGeometry);
  const [geometry, setGeometry] = useState(initialGeometry);

  useEffect(() => {
    const shell = shellRef.current;
    if (!shell || orbitPlayers.length === 0) {
      return;
    }

    const motionQuery = window.matchMedia("(prefers-reduced-motion: no-preference)");
    const desktopQuery = window.matchMedia("(min-width: 1024px)");
    let animationFrame = 0;
    let startedAt = window.performance.now();
    let compactSpacing = 0;
    let arc = buildArcSamples(initialGeometry.outerRadiusX, initialGeometry.outerRadiusY);

    const measure = () => {
      const pills = pillRefs.current.filter((pill): pill is HTMLSpanElement => Boolean(pill));
      const compact = !desktopQuery.matches;
      const width = shell.clientWidth;
      const height = compact ? shell.clientHeight : Math.max(ORBIT_HEIGHT, shell.clientHeight);
      const halfWidth = Math.max(compact ? 0 : 72, ...pills.map((pill) => pill.offsetWidth / 2));
      const halfHeight = Math.max(compact ? 0 : 26, ...pills.map((pill) => pill.offsetHeight / 2));
      const centerY = compact ? height : Math.max(ORBIT_CENTER_Y, height - 80);
      const nextGeometry: OrbitGeometry = {
        compact,
        width,
        height,
        centerX: width / 2,
        centerY,
        outerRadiusX: compact ? Math.max(0, width / 2 - halfWidth - 4) : Math.max(width * 0.28, width / 2 - halfWidth - 14),
        outerRadiusY: centerY - halfHeight - (compact ? 4 : 12),
        innerRadiusX: 0,
        innerRadiusY: 0
      };
      nextGeometry.innerRadiusX = Math.max(nextGeometry.outerRadiusX - 110, nextGeometry.outerRadiusX * 0.7);
      nextGeometry.innerRadiusY = Math.max(nextGeometry.outerRadiusY - 60, nextGeometry.outerRadiusY * 0.68);
      geometryRef.current = nextGeometry;
      arc = buildArcSamples(nextGeometry.outerRadiusX, nextGeometry.outerRadiusY);
      // Fit up to five labels on the upper arc, reserving room for the widest pill at turns.
      const minGap = Math.hypot(halfWidth * 2, halfHeight * 2) + 6;
      compactSpacing = Math.min(1 / orbitPlayers.length, Math.max(1 / 10, minGap / arc.totalLength));
      setGeometry(nextGeometry);
    };

    const clearInlineMotion = () => {
      pillRefs.current.forEach((pill) => {
        pill?.style.removeProperty("transform");
        pill?.style.removeProperty("opacity");
      });
    };

    const animate = (time: number) => {
      if (!motionQuery.matches) {
        clearInlineMotion();
        return;
      }

      const currentGeometry = geometryRef.current;
      const playerCount = orbitPlayers.length;
      const spacing = currentGeometry.compact ? compactSpacing : 1 / (playerCount * 2);
      const duration = currentGeometry.compact ? COMPACT_ORBIT_DURATION_MS : ORBIT_DURATION_MS;
      // Recycle mobile labels just outside the visible arc, keeping their speed independent of spacing.
      const cycle = currentGeometry.compact ? spacing * playerCount : 1;
      const elapsedProgress = (time - startedAt) / duration;

      pillRefs.current.forEach((pill, index) => {
        if (!pill || (currentGeometry.compact && index >= playerCount)) {
          return;
        }

        const progress = (elapsedProgress + index * spacing) % cycle;
        const point = pointAtProgress(currentGeometry, arc.samples, arc.totalLength, progress);
        const depth = point.y - currentGeometry.centerY;
        // Fade before the bottom edge on mobile so no label gets cut in half.
        const opacity = currentGeometry.compact
          ? Math.min(1, Math.max(0, (-depth - 22) / 14))
          : Math.max(0, 1 - Math.max(0, depth) / 42);

        pill.style.transform = `translate3d(${point.x}px, ${point.y}px, 0) translate(-50%, -50%)`;
        pill.style.opacity = opacity.toFixed(3);
      });

      animationFrame = window.requestAnimationFrame(animate);
    };

    const restartMotion = () => {
      window.cancelAnimationFrame(animationFrame);
      startedAt = window.performance.now();
      shell.toggleAttribute("data-orbit-motion", motionQuery.matches);
      measure();
      if (motionQuery.matches) {
        animationFrame = window.requestAnimationFrame(animate);
      } else {
        clearInlineMotion();
      }
    };

    const resizeObserver = new ResizeObserver(measure);
    resizeObserver.observe(shell);
    pillRefs.current.slice(0, orbitPlayers.length).forEach((pill) => {
      if (pill) resizeObserver.observe(pill);
    });
    motionQuery.addEventListener("change", restartMotion);
    restartMotion();

    return () => {
      window.cancelAnimationFrame(animationFrame);
      shell.removeAttribute("data-orbit-motion");
      resizeObserver.disconnect();
      motionQuery.removeEventListener("change", restartMotion);
    };
  }, [orbitPlayers.length]);

  const visualPlayers = [...orbitPlayers, ...orbitPlayers];

  return (
    <div className="playerOrbit" aria-label={label} ref={shellRef}>
      <svg
        className="playerArcLines"
        viewBox={`0 0 ${geometry.width} ${geometry.height}`}
        preserveAspectRatio="none"
        aria-hidden="true"
      >
        <ellipse
          cx={geometry.centerX}
          cy={geometry.centerY}
          rx={geometry.outerRadiusX}
          ry={geometry.outerRadiusY}
        />
        <ellipse
          cx={geometry.centerX}
          cy={geometry.centerY + (geometry.compact ? 0 : 20)}
          rx={geometry.innerRadiusX}
          ry={geometry.innerRadiusY}
        />
      </svg>
      {visualPlayers.map((player, index) => (
        <span
          aria-hidden={index >= orbitPlayers.length ? "true" : undefined}
          className={`playerPill playerPill${(index % orbitPlayers.length) + 1}${index >= orbitPlayers.length ? " playerPillDuplicate" : ""}`}
          key={`${player}-${index}`}
          ref={(node) => {
            pillRefs.current[index] = node;
          }}
        >
          {player}
        </span>
      ))}
      {centerPlayer && <span className="playerPill playerPill7">{centerPlayer}</span>}
    </div>
  );
}
