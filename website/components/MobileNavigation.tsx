"use client";

import type { ReactNode } from "react";
import { MenuItem } from "@ui-sdk/react/menu";
import {
  GlassDropdownMenu, GlassDropdownMenuContent, GlassDropdownMenuTrigger
} from "@/lib/vendor/bilal-glass/glass-dropdown-menu";

type Props = {
  label: string;
  glass: boolean;
  items: Array<{ href: string; current: boolean; external?: boolean; className?: string; label: ReactNode }>;
};

export function MobileNavigation({ label, glass, items }: Props) {
  const links = items.map(item => {
    const attrs = {
      href: item.href,
      className: item.className,
      "aria-current": item.current ? "page" as const : undefined,
      target: item.external ? "_blank" : undefined,
      rel: item.external ? "noreferrer" : undefined,
    };
    return glass
      ? <MenuItem key={item.href} render={<a {...attrs} />}>{item.label}</MenuItem>
      : <a key={item.href} {...attrs}>{item.label}</a>;
  });

  if (!glass) {
    return (
      <details className="mobileMenu">
        <summary aria-label={label}><span /><span /></summary>
        <div className="mobileMenuPanel">{links}</div>
      </details>
    );
  }

  return (
    <div className="mobileMenu">
      <GlassDropdownMenu tempo="quick">
        <GlassDropdownMenuTrigger className="mobileMenuTrigger" data-glass-fixed="" aria-label={label}>
          <span className="menuBars" aria-hidden="true"><span /><span /></span>
        </GlassDropdownMenuTrigger>
        <GlassDropdownMenuContent className="glassMenuPanel mobileMenuPanel" align="end" aria-label={label}>
          {links}
        </GlassDropdownMenuContent>
      </GlassDropdownMenu>
    </div>
  );
}
