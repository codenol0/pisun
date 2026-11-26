// pisun window layout (XAML, parsed at runtime). Names are looked up from App.cs.
namespace Pisun
{
    static class Layout
    {
        const string NS = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

        public static readonly string Main = @"
<Border " + NS + @" CornerRadius='18' Background='{StaticResource Bg}' BorderBrush='{StaticResource Line}' BorderThickness='1'
        TextElement.FontFamily='{StaticResource Body}' TextElement.Foreground='{StaticResource Text}'>
  <Grid Margin='18,10,18,18'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition/>
    </Grid.RowDefinitions>

    <!-- title bar -->
    <Grid x:Name='TitleBar' Background='Transparent' Height='40'>
      <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
        <Viewbox Width='22' Height='22' Margin='0,0,8,0'>
          <Canvas Width='24' Height='24'>
            <Path x:Name='LogoBody' Data='{StaticResource LogoBody}' Stroke='{StaticResource Dim}' StrokeThickness='1.6' StrokeLineJoin='Round'/>
            <Path x:Name='LogoLine' Data='{StaticResource LogoLine}' Stroke='{StaticResource Dim}' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
          </Canvas>
        </Viewbox>
        <TextBlock Text='pisun' FontFamily='{StaticResource Display}' FontSize='20' FontWeight='SemiBold'/>
      </StackPanel>
      <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
        <Button x:Name='BtnMin' Style='{StaticResource WinBtn}' ToolTip='Свернуть в трей' AutomationProperties.Name='Свернуть'>
          <Path Data='M0,0 L10,0' Stroke='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Button}}' StrokeThickness='1.4'/>
        </Button>
        <Button x:Name='BtnClose' Style='{StaticResource WinBtn}' ToolTip='Закрыть' AutomationProperties.Name='Закрыть'>
          <Path Data='M0,0 L10,10 M10,0 L0,10' Stroke='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Button}}' StrokeThickness='1.4'/>
        </Button>
      </StackPanel>
    </Grid>

    <!-- tabs -->
    <Border Grid.Row='1' Background='{StaticResource Surface}' CornerRadius='12' Padding='4' Margin='0,6,0,0'>
      <UniformGrid Rows='1'>
        <RadioButton x:Name='TabHome' Style='{StaticResource NavTab}' GroupName='nav' IsChecked='True' Content='Главная'/>
        <RadioButton x:Name='TabExcl' Style='{StaticResource NavTab}' GroupName='nav' Content='Исключения'/>
        <RadioButton x:Name='TabSub' Style='{StaticResource NavTab}' GroupName='nav' Content='Подписка'/>
      </UniformGrid>
    </Border>

    <!-- HOME -->
    <Grid x:Name='PageHome' Grid.Row='2' Margin='0,18,0,0'>
      <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
      </Grid.RowDefinitions>

      <Button x:Name='BtnPower' Style='{StaticResource Bare}' HorizontalAlignment='Center' Width='172' Height='172'
              AutomationProperties.Name='Подключить или отключить VPN' Focusable='True'>
        <Grid>
          <Ellipse x:Name='Halo' Fill='{StaticResource Accent}' Opacity='0' Margin='14'>
            <Ellipse.Effect><BlurEffect Radius='46'/></Ellipse.Effect>
          </Ellipse>
          <Ellipse x:Name='Track' Stroke='{StaticResource Line}' StrokeThickness='5' Margin='8'/>
          <Path x:Name='Orbit' Stroke='{StaticResource Accent}' StrokeThickness='5' StrokeStartLineCap='Round' StrokeEndLineCap='Round'
                Data='M 86,10.5 A 75.5,75.5 0 0 1 161.5,86' Opacity='0' RenderTransformOrigin='0.5,0.5'>
            <Path.RenderTransform><RotateTransform x:Name='OrbitRot' Angle='0'/></Path.RenderTransform>
          </Path>
          <Ellipse x:Name='Core' Fill='{StaticResource Surface}' Margin='24'/>
          <Ellipse x:Name='FocusMark' Stroke='{StaticResource Accent}' StrokeThickness='2' StrokeDashArray='2 3' Margin='1' Opacity='0'/>
          <Viewbox Width='46' Height='46'>
            <Path x:Name='PowerIcon' Data='M12,2.5 L12,11 M6.4,5.6 A8,8 0 1 0 17.6,5.6' Stroke='{StaticResource Muted}' StrokeThickness='2'
                  StrokeStartLineCap='Round' StrokeEndLineCap='Round' Width='24' Height='24'/>
          </Viewbox>
        </Grid>
      </Button>

      <StackPanel Grid.Row='1' HorizontalAlignment='Center' Margin='0,14,0,0'>
        <TextBlock x:Name='TxtState' Text='Отключено' FontFamily='{StaticResource Display}' FontSize='28' FontWeight='SemiBold' HorizontalAlignment='Center'/>
        <TextBlock x:Name='TxtSub' Text='Нажмите на кольцо, чтобы включить' Foreground='{StaticResource Muted}' FontSize='13' HorizontalAlignment='Center' Margin='0,4,0,0'/>
      </StackPanel>

      <StackPanel Grid.Row='2' Margin='0,18,0,0'>
        <TextBlock Text='Сервер' Foreground='{StaticResource Muted}' FontSize='12' Margin='2,0,0,8'/>
        <StackPanel x:Name='ServerList'/>
        <TextBlock x:Name='TxtNoServers' Text='Серверов нет. Добавьте подписку на вкладке «Подписка».' Foreground='{StaticResource Muted}'
                   FontSize='13' TextWrapping='Wrap' Visibility='Collapsed'/>
      </StackPanel>

      <Grid Grid.Row='4' Margin='0,0,0,10'>
        <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='10'/><ColumnDefinition/></Grid.ColumnDefinitions>
        <Border Background='{StaticResource Surface}' CornerRadius='12' Padding='14,10'>
          <StackPanel>
            <TextBlock Text='За сессию' Foreground='{StaticResource Muted}' FontSize='12'/>
            <TextBlock x:Name='TxtDown' Text='—' FontFamily='{StaticResource Display}' FontSize='18' Margin='0,3,0,0'/>
            <TextBlock x:Name='TxtUp' Text='скачано / отправлено' Foreground='{StaticResource Muted}' FontSize='11.5' Margin='0,1,0,0'/>
          </StackPanel>
        </Border>
        <Border Grid.Column='2' Background='{StaticResource Surface}' CornerRadius='12' Padding='14,10'>
          <StackPanel>
            <TextBlock Text='Всего через VPN' Foreground='{StaticResource Muted}' FontSize='12'/>
            <TextBlock x:Name='TxtTotal' Text='—' FontFamily='{StaticResource Display}' FontSize='18' Margin='0,3,0,0'/>
            <TextBlock Text='по данным сервера' Foreground='{StaticResource Muted}' FontSize='11.5' Margin='0,1,0,0'/>
          </StackPanel>
        </Border>
      </Grid>

      <Border Grid.Row='5' Background='{StaticResource Surface}' CornerRadius='12' Padding='14,11'>
        <CheckBox x:Name='ChkRu' Style='{StaticResource Switch}'>
          <StackPanel>
            <TextBlock Text='Российские сайты напрямую' FontSize='13.5'/>
            <TextBlock Text='Открываются без VPN и не видят IP сервера' Foreground='{StaticResource Muted}' FontSize='12' Margin='0,2,0,0'/>
          </StackPanel>
        </CheckBox>
      </Border>
    </Grid>

    <!-- EXCLUSIONS -->
    <Grid x:Name='PageExcl' Grid.Row='2' Margin='0,18,0,0' Visibility='Collapsed'>
      <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition/><RowDefinition Height='Auto'/></Grid.RowDefinitions>
      <StackPanel>
        <TextBlock Text='Программы без VPN' FontFamily='{StaticResource Display}' FontSize='20' FontWeight='SemiBold'/>
        <TextBlock Text='Эти программы ходят в интернет напрямую. Изменения применяются сразу.' Foreground='{StaticResource Muted}'
                   FontSize='13' TextWrapping='Wrap' Margin='0,4,0,14'/>
      </StackPanel>
      <Grid Grid.Row='1'>
        <ListBox x:Name='LstExcl' Background='Transparent' BorderThickness='0' ItemContainerStyle='{StaticResource Row}'
                 ScrollViewer.HorizontalScrollBarVisibility='Disabled'/>
        <TextBlock x:Name='TxtExclEmpty' Text='Список пуст — весь трафик идёт через VPN.' Foreground='{StaticResource Muted}'
                   FontSize='13' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Collapsed'/>
      </Grid>
      <Grid Grid.Row='2' Margin='0,12,0,0'>
        <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='10'/><ColumnDefinition/></Grid.ColumnDefinitions>
        <Button x:Name='BtnAddExe' Style='{StaticResource Primary}' Content='Выбрать .exe'/>
        <Button x:Name='BtnAddRunning' Grid.Column='2' Style='{StaticResource Ghost}' Content='Из запущенных'/>
      </Grid>
    </Grid>

    <!-- SUBSCRIPTION -->
    <Grid x:Name='PageSub' Grid.Row='2' Margin='0,18,0,0' Visibility='Collapsed'>
      <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition/></Grid.RowDefinitions>
      <TextBlock Text='Подписка' FontFamily='{StaticResource Display}' FontSize='20' FontWeight='SemiBold'/>
      <TextBlock Grid.Row='1' Text='Ссылка-подписка https://… или одна ссылка vless:// / hysteria2://' Foreground='{StaticResource Muted}'
                 FontSize='13' TextWrapping='Wrap' Margin='0,4,0,10'/>
      <TextBox x:Name='TxtSource' Grid.Row='2' Style='{StaticResource Field}' TextWrapping='Wrap' Height='72' AcceptsReturn='False'
               AutomationProperties.Name='Ссылка-подписка'/>
      <Grid Grid.Row='3' Margin='0,10,0,16'>
        <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
        <Button x:Name='BtnRefresh' Style='{StaticResource Primary}' Content='Обновить подписку'/>
        <TextBlock x:Name='TxtSubStatus' Grid.Column='1' Foreground='{StaticResource Muted}' FontSize='12.5' VerticalAlignment='Center'
                   TextWrapping='Wrap' Margin='12,0,0,0'/>
      </Grid>
      <Grid Grid.Row='4'>
        <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition/></Grid.RowDefinitions>
        <TextBlock Text='Журнал' Foreground='{StaticResource Muted}' FontSize='12' Margin='2,0,0,6'/>
        <TextBox x:Name='TxtLog' Grid.Row='1' Style='{StaticResource Field}' FontFamily='{StaticResource Mono}' FontSize='11'
                 IsReadOnly='True' TextWrapping='Wrap' VerticalScrollBarVisibility='Auto' Foreground='{StaticResource Muted}'/>
      </Grid>
    </Grid>
  </Grid>
</Border>";

        public static readonly string ExclRow = @"
<DataTemplate " + NS + @">
  <Border Background='{StaticResource Surface}' CornerRadius='12' Padding='10,8' Margin='0,0,0,8'>
    <Grid>
      <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
      <Border Width='34' Height='34' CornerRadius='10' Background='{StaticResource Surface2}'>
        <TextBlock Text='{Binding Initial}' FontFamily='{StaticResource Display}' FontSize='16' FontWeight='SemiBold'
                   Foreground='{StaticResource Accent}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
      </Border>
      <StackPanel Grid.Column='1' Margin='12,0,0,0' VerticalAlignment='Center'>
        <TextBlock Text='{Binding Title}' FontSize='13.5' TextTrimming='CharacterEllipsis'/>
        <TextBlock Text='{Binding Name}' Foreground='{StaticResource Muted}' FontSize='11.5'/>
      </StackPanel>
      <Button Grid.Column='2' Style='{StaticResource WinBtn}' Tag='{Binding Name}' ToolTip='Убрать из исключений'
              AutomationProperties.Name='Убрать из исключений'>
        <Path Data='M0,0 L9,9 M9,0 L0,9' Stroke='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Button}}' StrokeThickness='1.4'/>
      </Button>
    </Grid>
  </Border>
</DataTemplate>";

        public static readonly string Picker = @"
<Border " + NS + @" CornerRadius='16' Background='{StaticResource Bg}' BorderBrush='{StaticResource Line}' BorderThickness='1'
        TextElement.FontFamily='{StaticResource Body}' TextElement.Foreground='{StaticResource Text}'>
  <Grid Margin='16'>
    <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition/><RowDefinition Height='Auto'/></Grid.RowDefinitions>
    <Grid x:Name='PickBar' Background='Transparent'>
      <TextBlock Text='Запущенные программы' FontFamily='{StaticResource Display}' FontSize='18' FontWeight='SemiBold' VerticalAlignment='Center'/>
      <Button x:Name='PickClose' Style='{StaticResource WinBtn}' HorizontalAlignment='Right' AutomationProperties.Name='Закрыть'>
        <Path Data='M0,0 L10,10 M10,0 L0,10' Stroke='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Button}}' StrokeThickness='1.4'/>
      </Button>
    </Grid>
    <TextBox x:Name='PickFilter' Grid.Row='1' Style='{StaticResource Field}' Margin='0,12,0,10' AutomationProperties.Name='Поиск'/>
    <ListBox x:Name='PickList' Grid.Row='2' Background='Transparent' BorderThickness='0' SelectionMode='Extended'
             ItemContainerStyle='{StaticResource PickRow}' FontSize='13'/>
    <Button x:Name='PickOk' Grid.Row='3' Style='{StaticResource Primary}' Content='Добавить выбранные' Margin='0,12,0,0'/>
  </Grid>
</Border>";
    }
}
