# Settings glass shader

`GlassSurface.fx` and `LiquidGlass.hlsli` come from [Liquid Glass Engineering](https://github.com/rookasrudzianskas/liquid-glass-mac-windows-ios-android/tree/4a8a352419716f851d09d054c843a26c67fb8e99/platforms/windows/src/LiquidGlass.Wpf/Shaders) at commit `4a8a352419716f851d09d054c843a26c67fb8e99`. LyricHover sets the rim contribution to 32% in `GlassSurface.fx`. The compiled `GlassSurface.ps` is loaded as a WPF resource. To rebuild it with the Windows SDK, run `fxc /T ps_3_0 /E main /O3 /Fo GlassSurface.ps GlassSurface.fx` in this directory.

The upstream license and notices accompany the shader. See [LICENSE](LICENSE) and [NOTICE.md](NOTICE.md).
