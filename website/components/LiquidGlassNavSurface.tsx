"use client";

import { GlassCard } from "@/lib/vendor/bilal-glass/glass-card";
import { useEffect, useRef } from "react";

export function LiquidGlassNavSurface() {
  const surface = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const target = surface.current;
    if (!target) return;

    const nav = target.closest("nav");
    const hero = document.querySelector<HTMLElement>("[data-glass-hero]");
    const section = hero?.closest("section");
    if (!nav || !hero || !section) return;

    const updateForeground = () => {
      const navBox = nav.getBoundingClientRect();
      const heroBox = hero.getBoundingClientRect();
      const navCenter = navBox.top + navBox.height / 2;
      // The first section clips the image to the viewport on short desktop windows.
      const visibleBottom = Math.min(heroBox.bottom, section.getBoundingClientRect().bottom);
      nav.toggleAttribute("data-glass-over-hero", heroBox.top <= navCenter && visibleBottom > navCenter);
    };

    const layoutObserver = new ResizeObserver(updateForeground);
    layoutObserver.observe(nav);
    layoutObserver.observe(hero);
    layoutObserver.observe(section);
    window.addEventListener("scroll", updateForeground, { passive: true });
    updateForeground();

    return () => {
      layoutObserver.disconnect();
      window.removeEventListener("scroll", updateForeground);
      nav.removeAttribute("data-glass-over-hero");
    };
  }, []);

  return (
    <div ref={surface} className="liquidGlassNavSurface" aria-hidden="true">
      <GlassCard data-glass-fixed="" blur={0} tint={0.1} optics={{
        bendCurve: 6, bendDepth: 0.64, refraction: 0.65, saturation: 1.08,
        light: 0.6, borderColor: "#ffffff", borderAlpha: 0.65, borderWidth: 1.1,
      }} />
    </div>
  );
}
