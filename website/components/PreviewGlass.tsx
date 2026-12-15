"use client";

import type { ComponentProps, ReactElement } from "react";
import { GlassButton } from "@/lib/vendor/bilal-glass/glass-button";
import { GlassCard } from "@/lib/vendor/bilal-glass/glass-card";

const preview = process.env.NEXT_PUBLIC_LIQUID_GLASS_PREVIEW === "1";

export function PreviewAction({ children, primary }: { children: ReactElement; primary?: boolean }) {
  if (!preview) return children;
  return <GlassButton asChild material={primary ? "tinted" : "clear"} tint={primary ? 0.84 : 0.36}>{children}</GlassButton>;
}

export function PreviewPanel({ frosted = false }: { frosted?: boolean }) {
  return preview ? <GlassCard aria-hidden="true" className="previewPanel" tint={0.72} blur={frosted ? 16 : 4} optics={frosted ? { dark: { tintColor: "#ffffff" } } : undefined} /> : null;
}

export function PreviewLink(props: ComponentProps<"a">) {
  return <PreviewAction primary={props.className?.includes("buttonPrimary")}><a {...props} /></PreviewAction>;
}
