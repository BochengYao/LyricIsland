using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace LyricHover.App
{
    internal sealed class SettingsGlassEffect : ShaderEffect
    {
        private static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty(
            "Input", typeof(SettingsGlassEffect), 0, SamplingMode.Bilinear);

        private static readonly DependencyProperty[] Constants =
        {
            RegisterConstant("LensGeometry", 0), RegisterConstant("ShapeOptics", 1),
            RegisterConstant("MaterialOptics", 2), RegisterConstant("TintOptics", 3),
            RegisterConstant("GlowOptics", 4), RegisterConstant("FillWeights", 5),
            RegisterConstant("FillOptics", 6), RegisterConstant("FrostedOptics", 8),
            RegisterConstant("SurfaceOptics", 9)
        };

        private static readonly Lazy<PixelShader> Shader = new Lazy<PixelShader>(LoadShader);

        internal static bool IsSupported => RenderCapability.IsPixelShaderVersionSupported(3, 0) &&
            RenderOptions.ProcessRenderMode != RenderMode.SoftwareOnly;

        internal SettingsGlassEffect()
        {
            PixelShader = Shader.Value;
            DdxUvDdyUvRegisterIndex = 7;
            UpdateShaderValue(InputProperty);
            foreach (var property in Constants)
            {
                UpdateShaderValue(property);
            }
        }

        internal void SetGeometry(Size sample, Size surface, double radius, double exponent, double refraction,
            double bevelWidth = 0)
        {
            SetValue(Constants[0], new Point4D(sample.Width, sample.Height, surface.Width, surface.Height));
            SetValue(Constants[1], new Point4D(radius, exponent, refraction, bevelWidth));
        }

        internal void SetFrostedMaterial(bool dark, Color tint, double opacity, double backdropMix = 0.44,
            double edgeMix = 0.55)
        {
            SetValue(Constants[2], new Point4D(0, dark ? 1 : 0, 0, 0));
            SetValue(Constants[3], new Point4D(tint.R / 255d, tint.G / 255d, tint.B / 255d, 1));
            SetValue(Constants[7], new Point4D(1, opacity, backdropMix, edgeMix));
        }

        internal void SetSegmentBodyOptics(double sideDisplacement, bool coversLabels) =>
            SetValue(Constants[8], new Point4D(1, sideDisplacement, 0, coversLabels ? 1 : 0));

        internal void SetCapsuleMaterial(bool dark, Color tint) => SetCapsuleMaterial(dark, tint, tint, 1);

        internal void SetCapsuleMaterial(bool dark, Color tint, Color solidColor, double glassAmount)
        {
            double Blend(byte solid, byte glass) => (solid + (glass - solid) * glassAmount) / 255d;
            SetValue(Constants[2], new Point4D(0, dark ? 1 : 0, 0, 0));
            SetValue(Constants[3], new Point4D(Blend(solidColor.R, tint.R), Blend(solidColor.G, tint.G),
                Blend(solidColor.B, tint.B), 1));
            SetValue(Constants[7], new Point4D(1, 1 - 0.07 * glassAmount, 0.58 * glassAmount, 0.69 * glassAmount));
        }

        internal void SetSegmentLabelOptics(double verticalScale, double sideDisplacement) =>
            SetValue(Constants[8], new Point4D(verticalScale, sideDisplacement, 0, 2));

        internal void SetPopupDiffusion(double radius) =>
            SetValue(Constants[8], new Point4D(0, 0, radius, 0));

        internal void SetGlow(Point position, double radius, double amount) =>
            SetValue(Constants[4], new Point4D(position.X, position.Y, radius, amount));

        internal void Release() => PixelShader = null;

        protected override Freezable CreateInstanceCore() => new SettingsGlassEffect();

        private static DependencyProperty RegisterConstant(string name, int register) =>
            DependencyProperty.Register(name, typeof(Point4D), typeof(SettingsGlassEffect),
                new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(register)));

        private static PixelShader LoadShader()
        {
            var shader = new PixelShader
            {
                UriSource = new Uri("/LyricHover.App;component/Fullscreen/GlassShader/GlassSurface.ps", UriKind.Relative),
                ShaderRenderMode = ShaderRenderMode.HardwareOnly
            };
            shader.Freeze();
            return shader;
        }
    }
}
