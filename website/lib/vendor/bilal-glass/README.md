Source: https://github.com/bilalgursen/liquid-glass/tree/ce60ac1563d41a28db965233eeb793e6608b7774/src/components/liquid-glass

MIT. Selected renderer, card, button, button group, accordion, search, input, lens and dropdown modules. Two dotAll expressions in dom-snapshot.ts use equivalent ES2017 character classes. Layout styles live in app/globals.css.

Local adjustments: engine.ts refreshes reflections on scroll repaint for data-glass-fixed hosts without crossfading. glass-popup.tsx uses the site canvas and ink colours at 36% opacity for triggers and menus, and keeps rim lighting and reflections on detached panels.

GlassSearch keeps a selected label as the playlist filter and closes its results on blur. Its reveal and scoped styles are in components/EasterSongsPage.module.css.
