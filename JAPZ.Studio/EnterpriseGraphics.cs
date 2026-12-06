using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
namespace JAPZ.Studio;
public partial class MainWindow {
 void VisualLShape_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;
 var panel=new StackPanel{Margin=new Thickness(16)};
 var canvas=new Canvas{Width=640,Height=360,Background=Brushes.DarkGoldenrod,ClipToBounds=true};
 var programme=new Border{Background=Brushes.DarkSlateGray,BorderBrush=Brushes.White,BorderThickness=new Thickness(1),Child=new TextBlock{Text="PROGRAMME VIDEO",Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
 canvas.Children.Add(programme);panel.Children.Add(canvas);
 var g=Ints(LGeometry.Text,new[]{320,0,960,540},0,1280);
 var width=new Slider{Minimum=320,Maximum=1280,Value=Math.Clamp(g[2],320,1280)};
 var height=new Slider{Minimum=180,Maximum=720,Value=Math.Clamp(g[3],180,720)};
 double x=g[0],y=g[1];
 void Draw(){x=Math.Clamp(x,0,1280-width.Value);y=Math.Clamp(y,0,720-height.Value);programme.Width=width.Value/2;programme.Height=height.Value/2;Canvas.SetLeft(programme,x/2);Canvas.SetTop(programme,y/2);}
 width.ValueChanged+=(_,_)=>Draw();height.ValueChanged+=(_,_)=>Draw();
 canvas.MouseLeftButtonDown+=(_,a)=>{var p=a.GetPosition(canvas);x=p.X*2;y=p.Y*2;Draw();};
 var presets=new ComboBox{ItemsSource=new[]{"Custom","Left + bottom advertisement","Right + bottom advertisement","Left + top advertisement","Right + top advertisement"},SelectedIndex=0};
 presets.SelectionChanged+=(_,_)=>{if(presets.SelectedIndex<=0)return;width.Value=960;height.Value=540;x=presets.SelectedIndex%2==1?320:0;y=presets.SelectedIndex>=3?180:0;Draw();};
 panel.Children.Add(presets);panel.Children.Add(new TextBlock{Text="Programme width"});panel.Children.Add(width);panel.Children.Add(new TextBlock{Text="Programme height"});panel.Children.Add(height);
 var save=new Button{Content="SAVE L-SHAPE LAYOUT",Margin=new Thickness(0,12,0,0)};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="JAPZ | Visual L-shape advertisement editor",SizeToContent=SizeToContent.WidthAndHeight,Content=panel};
 save.Click+=(_,_)=>{if(!CanConfigure())return;LGeometry.Text=$"{(int)x},{(int)y},{(int)width.Value/2*2},{(int)height.Value/2*2}";Save_Click(sender,e);w.Close();};Draw();w.ShowDialog();
 }
 void EnterpriseGraphics_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;
  if(selected==null)return;
  var panel=new StackPanel{Margin=new Thickness(20)};
  var canvas=new Canvas{Width=640,Height=360,Background=Brushes.Black,ClipToBounds=true};
  var marker=new Border{BorderBrush=Brushes.OrangeRed,BorderThickness=new Thickness(2),Height=45,Width=80};
  var image=new Image{Stretch=Stretch.Uniform};marker.Child=image;canvas.Children.Add(marker);
  try{if(File.Exists(LogoPath.Text))image.Source=new BitmapImage(new Uri(LogoPath.Text));}catch{}
  var g=Ints(LogoGeometry.Text,new[]{1098,22,160},0,1280);
  var size=new Slider{Minimum=10,Maximum=640,Value=Math.Clamp(g[2],10,640),Width=400};
  var opacity=new Slider{Minimum=0,Maximum=1,Value=Number(LogoOpacity.Text,1,0,1),Width=400};
  double x=g[0]/2.0,y=g[1]/2.0;
  void Draw(){marker.Width=size.Value/2;marker.Height=marker.Width;image.Opacity=opacity.Value;x=Math.Clamp(x,0,640-marker.Width);y=Math.Clamp(y,0,360-marker.Height);Canvas.SetLeft(marker,x);Canvas.SetTop(marker,y);}
  bool dragging=false;System.Windows.Point dragOffset=new();
  marker.MouseLeftButtonDown+=(_,a)=>{dragOffset=a.GetPosition(marker);dragging=true;marker.CaptureMouse();a.Handled=true;};
  marker.MouseMove+=(_,a)=>{if(!dragging)return;var p=a.GetPosition(canvas);x=p.X-dragOffset.X;y=p.Y-dragOffset.Y;Draw();};
  marker.MouseLeftButtonUp+=(_,a)=>{dragging=false;marker.ReleaseMouseCapture();a.Handled=true;};
  marker.LostMouseCapture+=(_,_)=>dragging=false;
  canvas.MouseLeftButtonDown+=(_,a)=>{var p=a.GetPosition(canvas);x=p.X;y=p.Y;Draw();};
  size.ValueChanged+=(_,_)=>Draw();opacity.ValueChanged+=(_,_)=>Draw();
  var presets=new ComboBox{Margin=new Thickness(0,4,0,8),ItemsSource=new[]{"Custom","Top right — channel bug","Top left — news","Bottom right — sports","Bottom left — music","Centered — watermark"},SelectedIndex=0};
  presets.SelectionChanged+=(_,_)=>{switch(presets.SelectedIndex){case 1:size.Value=160;opacity.Value=1;x=549;y=11;break;case 2:size.Value=180;opacity.Value=1;x=12;y=12;break;case 3:size.Value=140;opacity.Value=0.9;x=558;y=278;break;case 4:size.Value=140;opacity.Value=0.85;x=12;y=278;break;case 5:size.Value=260;opacity.Value=0.25;x=255;y=115;break;}Draw();};
  var safe=new CheckBox{Content="Show title-safe guides",Margin=new Thickness(0,4,0,8)};
  var guide=new Border{Width=576,Height=324,BorderBrush=Brushes.Gold,BorderThickness=new Thickness(1),IsHitTestVisible=false,Visibility=Visibility.Collapsed};Canvas.SetLeft(guide,32);Canvas.SetTop(guide,18);canvas.Children.Add(guide);
  safe.Checked+=(_,_)=>guide.Visibility=Visibility.Visible;safe.Unchecked+=(_,_)=>guide.Visibility=Visibility.Collapsed;
  var newLogo=new Button{Content="BROWSE CHANNEL LOGO"};
  string file=LogoPath.Text;
  newLogo.Click+=(_,_)=>{var d=new Microsoft.Win32.OpenFileDialog{Filter="Logo images|*.png;*.jpg;*.jpeg;*.bmp"};if(d.ShowDialog()!=true)return;try{var bm=new BitmapImage();bm.BeginInit();bm.CacheOption=BitmapCacheOption.OnLoad;bm.UriSource=new Uri(d.FileName);bm.EndInit();image.Source=bm;file=d.FileName;}catch(Exception ex){MessageBox.Show(ex.Message);}};
  var save=new Button{Content="APPLY GRAPHICS TO CHANNEL",Padding=new Thickness(12),Margin=new Thickness(0,12,0,0)};
  var w=new Window{Title="JAPZ V6 | Channel logo editor",Width=780,Height=740,Owner=this,Content=panel};
  save.Click+=(_,_)=>{LogoPath.Text=file;LogoGeometry.Text=$"{(int)(x*2)},{(int)(y*2)},{(int)size.Value}";LogoOpacity.Text=opacity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);Save_Click(sender,e);w.Close();};
  panel.Children.Add(new TextBlock{Text="LOGO COMPOSITION · 1280 × 720",FontSize=20,Margin=new Thickness(0,0,0,12)});panel.Children.Add(canvas);panel.Children.Add(newLogo);panel.Children.Add(presets);panel.Children.Add(safe);panel.Children.Add(new TextBlock{Text="Logo width"});panel.Children.Add(size);panel.Children.Add(new TextBlock{Text="Logo opacity"});panel.Children.Add(opacity);panel.Children.Add(save);Draw();w.ShowDialog();
 }
}
