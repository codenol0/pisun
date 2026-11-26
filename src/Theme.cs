// pisun UI theme: palette, type and control templates (loaded at runtime via XamlReader).
namespace Pisun
{
    static class Theme
    {
        // Palette — monochrome. White is the only accent; states never rely on color alone
        // (error = dashed ring, connected = filled ring).
        //   Bg #0A0A0A  Surface #161616  Surface2 #222222  Line #2E2E2E
        //   Text #F5F5F5  Muted #A3A3A3  Dim #6B6B6B  Accent #FFFFFF
        public const string Resources = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Color x:Key='cBg'>#0A0A0A</Color>
  <Color x:Key='cAccent'>#FFFFFF</Color>
  <SolidColorBrush x:Key='Bg' Color='#0A0A0A'/>
  <SolidColorBrush x:Key='Surface' Color='#161616'/>
  <SolidColorBrush x:Key='Surface2' Color='#222222'/>
  <SolidColorBrush x:Key='Line' Color='#2E2E2E'/>
  <SolidColorBrush x:Key='Text' Color='#F5F5F5'/>
  <SolidColorBrush x:Key='Muted' Color='#A3A3A3'/>
  <SolidColorBrush x:Key='Dim' Color='#6B6B6B'/>
  <SolidColorBrush x:Key='Accent' Color='#FFFFFF'/>
  <SolidColorBrush x:Key='AccentSoft' Color='#1AFFFFFF'/>
  <SolidColorBrush x:Key='Danger' Color='#F5F5F5'/>
  <FontFamily x:Key='Display'>Bahnschrift</FontFamily>

  <!-- pisun mark: shaft + two circles as one outline, 24x24 -->
  <CombinedGeometry x:Key='LogoBody' GeometryCombineMode='Union'>
    <CombinedGeometry.Geometry1>
      <CombinedGeometry GeometryCombineMode='Union'>
        <CombinedGeometry.Geometry1><RectangleGeometry Rect='9,2,6,15.5' RadiusX='3' RadiusY='3'/></CombinedGeometry.Geometry1>
        <CombinedGeometry.Geometry2><EllipseGeometry Center='8.3,18.4' RadiusX='3.6' RadiusY='3.6'/></CombinedGeometry.Geometry2>
      </CombinedGeometry>
    </CombinedGeometry.Geometry1>
    <CombinedGeometry.Geometry2><EllipseGeometry Center='15.7,18.4' RadiusX='3.6' RadiusY='3.6'/></CombinedGeometry.Geometry2>
  </CombinedGeometry>
  <PathGeometry x:Key='LogoLine' Figures='M 9.4,6.6 Q 12,8.2 14.6,6.6'/>
  <FontFamily x:Key='Body'>Segoe UI</FontFamily>
  <FontFamily x:Key='Mono'>Consolas</FontFamily>

  <Style x:Key='FocusRing'>
    <Setter Property='Control.Template'>
      <Setter.Value>
        <ControlTemplate>
          <Border Margin='-3' CornerRadius='12' BorderThickness='2' BorderBrush='#FFFFFF' SnapsToDevicePixels='True'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Top navigation tabs -->
  <Style x:Key='NavTab' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{StaticResource Muted}'/>
    <Setter Property='FontFamily' Value='{StaticResource Body}'/>
    <Setter Property='FontSize' Value='13.5'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RadioButton'>
          <Border x:Name='b' CornerRadius='10' Padding='14,7' Background='Transparent'>
            <ContentPresenter HorizontalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter Property='Foreground' Value='{StaticResource Text}'/>
            </Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='b' Property='Background' Value='{StaticResource Surface2}'/>
              <Setter Property='Foreground' Value='{StaticResource Text}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Server pills -->
  <Style x:Key='Pill' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{StaticResource Text}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Margin' Value='0,0,0,8'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RadioButton'>
          <Border x:Name='b' CornerRadius='12' Padding='14,10' Background='{StaticResource Surface}'
                  BorderBrush='{StaticResource Line}' BorderThickness='1'>
            <Grid>
              <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
              <Ellipse x:Name='dot' Width='10' Height='10' Margin='0,0,12,0' Stroke='{StaticResource Dim}' StrokeThickness='2' VerticalAlignment='Center'/>
              <ContentPresenter Grid.Column='1' VerticalAlignment='Center'/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Dim}'/>
            </Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Accent}'/>
              <Setter TargetName='b' Property='Background' Value='{StaticResource AccentSoft}'/>
              <Setter TargetName='dot' Property='Fill' Value='{StaticResource Accent}'/>
              <Setter TargetName='dot' Property='Stroke' Value='{StaticResource Accent}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Buttons -->
  <Style x:Key='Ghost' TargetType='Button'>
    <Setter Property='Foreground' Value='{StaticResource Text}'/>
    <Setter Property='Background' Value='{StaticResource Surface2}'/>
    <Setter Property='FontFamily' Value='{StaticResource Body}'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Padding' Value='14,9'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='b' CornerRadius='10' Padding='{TemplateBinding Padding}' Background='{TemplateBinding Background}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{StaticResource Line}'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.8'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Primary' TargetType='Button' BasedOn='{StaticResource Ghost}'>
    <Setter Property='Background' Value='{StaticResource Accent}'/>
    <Setter Property='Foreground' Value='{StaticResource Bg}'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='b' CornerRadius='10' Padding='{TemplateBinding Padding}' Background='{TemplateBinding Background}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.88'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.75'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='WinBtn' TargetType='Button'>
    <Setter Property='Width' Value='34'/><Setter Property='Height' Value='30'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Foreground' Value='{StaticResource Muted}'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='b' CornerRadius='8' Background='Transparent'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='b' Property='Background' Value='{StaticResource Surface2}'/>
              <Setter Property='Foreground' Value='{StaticResource Text}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Bare' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'><ContentPresenter/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Switch -->
  <Style x:Key='Switch' TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Foreground' Value='{StaticResource Text}'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <Grid Background='Transparent'>
            <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <ContentPresenter VerticalAlignment='Center' Margin='0,0,12,0'/>
            <Border x:Name='track' Grid.Column='1' Width='42' Height='24' CornerRadius='12' Background='{StaticResource Surface2}'
                    BorderBrush='{StaticResource Line}' BorderThickness='1' VerticalAlignment='Center'>
              <Ellipse x:Name='knob' Width='16' Height='16' Fill='{StaticResource Muted}' HorizontalAlignment='Left' Margin='3,0,0,0'/>
            </Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='track' Property='Background' Value='{StaticResource Accent}'/>
              <Setter TargetName='track' Property='BorderBrush' Value='{StaticResource Accent}'/>
              <Setter TargetName='knob' Property='Fill' Value='{StaticResource Bg}'/>
              <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='knob' Property='Margin' Value='0,0,3,0'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Text field -->
  <Style x:Key='Field' TargetType='TextBox'>
    <Setter Property='Foreground' Value='{StaticResource Text}'/>
    <Setter Property='CaretBrush' Value='{StaticResource Accent}'/>
    <Setter Property='SelectionBrush' Value='{StaticResource Accent}'/>
    <Setter Property='FontFamily' Value='{StaticResource Body}'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Padding' Value='10,9'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='b' CornerRadius='10' Background='{StaticResource Surface}' BorderBrush='{StaticResource Line}' BorderThickness='1'>
            <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Top'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Accent}'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Slim scrollbar -->
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='MinWidth' Value='8'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True'>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'>
                    <Border CornerRadius='4' Background='{StaticResource Line}' Margin='1,2'/>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Exclusion list rows -->
  <Style x:Key='Row' TargetType='ListBoxItem'>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBoxItem'><ContentPresenter/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='PickRow' TargetType='ListBoxItem'>
    <Setter Property='Foreground' Value='{StaticResource Text}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBoxItem'>
          <Border x:Name='b' CornerRadius='8' Padding='10,7' Margin='0,1' Background='Transparent'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{StaticResource Surface2}'/></Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='b' Property='Background' Value='{StaticResource AccentSoft}'/>
              <Setter Property='Foreground' Value='{StaticResource Accent}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
    }
}
