// Types for the createGlass options used by the navigation preview.
export function createGlass(
  target: HTMLElement,
  options: {
    mode: "backdrop";
    fit: true;
    radius: number;
    refraction: number;
    bezel: number;
    curvature: number;
    blur: number;
    specular: number;
    fallback: string;
  },
): { destroy(): void };
