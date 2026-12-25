using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;


namespace WPFLiquidGlass.Materials
{
    internal sealed class LiquidGlassEffect : ShaderEffect
    { //--- 依赖属性定义 ---

        // 背景输入
        public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(LiquidGlassEffect), 0);
        public static readonly DependencyProperty BlurredInputProperty = RegisterPixelShaderSamplerProperty("BlurredInput", typeof(LiquidGlassEffect), 1);
        // Border 尺寸 (Width, Height)
        public static readonly DependencyProperty BorderSizeProperty = DependencyProperty.Register("BorderSize", typeof(Point), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Point(100, 100), PixelShaderConstantCallback(4)));
        // 圆角半径
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register("CornerRadius", typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(15.0, PixelShaderConstantCallback(5)));
        // 折射影响宽度 (WPF DIP)
        public static readonly DependencyProperty EffectWidthProperty = DependencyProperty.Register("EffectWidth", typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(10.0, PixelShaderConstantCallback(6)));
        // 折射位移 (WPF DIP)
        public static readonly DependencyProperty RefractionDipsProperty = DependencyProperty.Register("RefractionDips", typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(3.0, PixelShaderConstantCallback(7)));
        // 红/蓝通道相对绿通道的色散位移 (WPF DIP)
        public static readonly DependencyProperty DispersionDipsProperty = DependencyProperty.Register("DispersionDips", typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(3.0, PixelShaderConstantCallback(8)));

        public LiquidGlassEffect()
        {
            // 加载编译好的 .ps 资源
            PixelShader = new PixelShader { UriSource = new Uri("pack://application:,,,/WPFLiquidGlass.Materials;component/LiquidGlassEffect.ps") };
            UpdateShaderValue(InputProperty);
            UpdateShaderValue(BlurredInputProperty);
            UpdateShaderValue(BorderSizeProperty);
            UpdateShaderValue(CornerRadiusProperty);
            UpdateShaderValue(EffectWidthProperty);
            UpdateShaderValue(RefractionDipsProperty);
            UpdateShaderValue(DispersionDipsProperty);
        }

        //--- 属性暴露 ---
        public Brush? Input { get => (Brush?)GetValue(InputProperty); set => SetValue(InputProperty, value); }
        public Brush? BlurredInput { get => (Brush?)GetValue(BlurredInputProperty); set => SetValue(BlurredInputProperty, value); }
        public Point BorderSize { get => (Point)GetValue(BorderSizeProperty); set => SetValue(BorderSizeProperty, value); }
        public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
        public double EffectWidth { get => (double)GetValue(EffectWidthProperty); set => SetValue(EffectWidthProperty, value); }
        public double RefractionDips { get => (double)GetValue(RefractionDipsProperty); set => SetValue(RefractionDipsProperty, value); }
        public double DispersionDips { get => (double)GetValue(DispersionDipsProperty); set => SetValue(DispersionDipsProperty, value); }
    }
}
