using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shapes;
namespace PromptPocket;
static partial class Design {
 public const string Ink="#172F30",Muted="#637570",Green="#11675C",Paper="#FBFBF8",Soft="#E2F0E9",Line="#DDE4DE",White="#FFFFFF";
 public static SolidColorBrush B(string hex){
  if(!brushes.TryGetValue(hex,out var brush)){brush=new SolidColorBrush(Map(hex));brushes[hex]=brush;}return brush;
 }
 public static TextBlock T(string s,double size=14,string c=Ink,bool bold=false)=>new(){Text=s,FontSize=size,Foreground=B(c),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 public static TextBlock I(string s,double size=18,string color=Green){
   var t=T(s,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return t;
 }
 public static Border Box(UIElement? child,string fill=White,double radius=12,double padding=0,string? line=null)=>new(){Child=child,Background=B(fill),CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),BorderBrush=B(line??fill),BorderThickness=new Thickness(line==null?0:1)};
 public static StackPanel Stack(bool row,params UIElement[] parts){
  var p=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical,VerticalAlignment=VerticalAlignment.Center};
  foreach(var e in parts)p.Children.Add(e);return p;
 }
 public static TSpace M<TSpace>(this TSpace v,double l=0,double t=0,double r=0,double b=0) where TSpace:FrameworkElement {v.Margin=new Thickness(l,t,r,b);return v;}
 public static DockPanel Row(UIElement left,UIElement right){
  var row=new DockPanel();DockPanel.SetDock(right,Dock.Right);row.Children.Add(right);row.Children.Add(left);return row;
 }
 public static Button Btn(object content,Action click,string fill=White,string color=Ink,double h=39,string? outline=Line){
  var button=new Button{Content=content,Padding=new Thickness(15,0,15,0),Background=B(fill),Foreground=B(color),Height=h,BorderBrush=B(outline??fill),BorderThickness=new Thickness(outline==null?0:1),FontSize=14,FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand};
  button.Template=(ControlTemplate)XamlReader.Parse("""
   <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
   <Border Name="border" CornerRadius="9" Background="{TemplateBinding Background}" BorderThickness="{TemplateBinding BorderThickness}" BorderBrush="{TemplateBinding BorderBrush}" Padding="{TemplateBinding Padding}">
   <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"/>
   </Border><ControlTemplate.Triggers>
   <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="border" Property="Opacity" Value="0.78"/></Trigger>
   <Trigger Property="IsPressed" Value="True"><Setter TargetName="border" Property="Opacity" Value="0.56"/></Trigger>
   <Trigger Property="IsEnabled" Value="False"><Setter TargetName="border" Property="Opacity" Value="0.44"/></Trigger>
   </ControlTemplate.Triggers></ControlTemplate>
  """);
  button.HorizontalContentAlignment=HorizontalAlignment.Center;button.Click+=(_,_)=>click();return button;
 }
 public static Button Primary(string s,Action a)=>Btn(s,a,Green,White,41,null);
 public static FrameworkElement Logo(double size=34){
  var view=new Viewbox{Width=size,Height=size};
  view.Child=(FrameworkElement)XamlReader.Parse("""
  <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Width="40" Height="40">
   <Rectangle RadiusX="12" RadiusY="12" Fill="#11675C"/>
   <Path Fill="#ABDBBD" Data="M9,11 L23,7 Q25,7 26,10 L27,14 L10,19 Z"/>
   <Path Fill="White" Data="M9,14 H31 V24 Q31,31 20,33 Q9,31 9,24 Z"/>
   <Path Stroke="#11675C" StrokeThickness="2.5" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round" Data="M15,21 L20,25 L26,20"/>
  </Grid>
  """);return view;
 }
 public static string Symbol(string kind)=>kind switch{"Photo"=>"\uEB9F","Audio"=>"\uE720","Video"=>"\uE714","Note"=>"\uE70B","File"=>"\uE8A5",_=>"\uE8B7"};
 public static (string bg,string fg) Colors(string kind)=>kind switch{"Photo"=>("#E1ECE5",Green),"Audio"=>("#EAE5F4","#675789"),"Video"=>("#E0EAF4","#42648A"),"Note"=>("#F6EAD5","#955C1D"),_=>("#EFEAE2","#865F42")};
 public static FrameworkElement Wave(string color){
  var p=Stack(true);foreach(int h in new[]{6,14,10,22,16,34,23,38,14,18,12,24,8,18,34,48,27,33,18,12,22,12,32,23,18,8,12,6})
   p.Children.Add(new Rectangle{Width=3,Height=h,Fill=B(color),RadiusX=2,RadiusY=2,Margin=new Thickness(1.3,0,1.3,0)});
  return p;
 }
}

