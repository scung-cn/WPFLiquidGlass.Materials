# WPFLiquidGlass.Materials

适用于 .NET 8 及以上版本的 WPF 类库。 `LiquidGlassBorder` 在内容后方显示高斯模糊、圆角边缘折射、色散和渐变高光。

## 在 WPF 项目中使用

通过项目引用添加 `WPFLiquidGlass.Materials.csproj`，或从本地 NuGet 源安装打包后的 `WPFLiquidGlass.Materials`。在窗口或页面的根元素上声明 XAML 命名空间：

```xaml
xmlns:glass="clr-namespace:WPFLiquidGlass.Materials;assembly=WPFLiquidGlass.Materials"
```

让内容和玻璃控件在同一个 `Grid` 中叠放。控件默认采样同级元素中与它重叠、绘制顺序紧挨在它下方的那一层。

```xaml
<Grid>
    <Grid Background="#DDE9FA">
        <TextBlock Margin="24" FontSize="48" Text="背景内容" />
    </Grid>
    <glass:LiquidGlassBorder
        Margin="32"
        Padding="24,12"
        HorizontalAlignment="Left"
        VerticalAlignment="Top">
        <Button Content="玻璃上的按钮" />
    </glass:LiquidGlassBorder>
</Grid>
```

背景和控件处于不同容器时，给背景层起名，并在 `LiquidGlassBorder` 上设置 `Backdrop="{Binding ElementName=PageBackdrop}"`。背景和玻璃需要位于同一个 WPF 可视树中，背景层应包含所有需要采样的内容。背景不可用时，控件使用 `Background` 显示底色。

| 属性 | 默认值 | 用途 |
| --- | --- | --- |
| `CornerRadius` | 18 | 四角统一的半径 |
| `BlurRadius` | 2 | 高斯模糊强度（标准差），0 关闭模糊 |
| `EdgeWidth` | 6 | 折射与色散影响的边缘宽度，0 关闭两者 |
| `Refraction` | 2 | 折射位移 |
| `Dispersion` | 5 | 色散位移 |
| `HighlightBrush` | 上亮下淡的白色渐变 | 高光颜色，可设为 `{x:Null}` 隐藏 |

尺寸以 WPF DIP 为单位。控件支持普通边框的 `Padding`、`Background`、`BorderBrush` 和 `BorderThickness`，也可以通过 `Effect` 添加外部投影。控件会在布局变化和背景滚动时重新采样。背景只改变颜色或图像且没有触发布局时，可调用控件的 `RefreshBackdrop()`。

## 打包和修改着色器

在仓库根目录运行：

```powershell
dotnet pack .\WPFLiquidGlass.Materials.csproj -c Release
```

编译好的着色器内嵌在库中。修改 `GlassRefraction.fx` 后，用 Windows SDK 的 FXC 重新生成字节码：

```powershell
dotnet msbuild .\WPFLiquidGlass.Materials.csproj -t:RebuildShader
```

FXC 位于自定义位置时，可加上 `-p:FxcPath="C:\path\to\fxc.exe"`。

## 发布到 NuGet.org

推送 `v1.2.3` 这样的 Git 标签会触发 GitHub Actions 的 `publish-nuget.yml`，在 Windows 上构建并打包，再通过 NuGet Trusted Publishing 使用短期凭据发布。工作流也支持 `v1.2.3-rc.1` 这样的预发布版本。

```powershell
git tag v1.2.3
git push origin v1.2.3
```

发布前确认标签指向预期提交，且该版本尚未发布。NuGet.org 上已发布的版本不能覆盖。可信发布策略需要与仓库和工作流文件名一致。

## 作者与许可

作者：刘冲  
邮箱：scung@qq.com  
许可证：Apache License 2.0
