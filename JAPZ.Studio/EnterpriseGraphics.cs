using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
namespace JAPZ.Studio;
public partial class MainWindow {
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
  canvas.MouseLeftButtonDown+=(_,a)=>{var p=a.GetPosition(canvas);x=p.X;y=p.Y;Draw();};
  size.ValueChanged+=(_,_)=>Draw();opacity.ValueChanged+=(_,_)=>Draw();
  var presets=new ComboBox{Margin=new Thickness(0,4,0,8),ItemsSource=new[]{"Custom","Top right — channel bug","Top left — news","Bottom right — sports","Bottom left — music","Centered — watermark"},SelectedIndex=0};
  presets.SelectionChanged+=(_,_)=>{switch(presets.SelectedIndex){case 1:size.Value=160;opacity.Value=1;x=549;y=11;break;case 2:size.Value=180;opacity.Value=1;x=12;y=12;break;case 3:size.Value=140;opacity.Value=0.9;x=558;y=278;break;case 4:size.Value=140;opacity.Value=0.85;x=12;y=278;break;case 5:size.Value=260;opacity.Value=0.25;x=255;y=115;break;}Draw();};
  var safe=new CheckBox{Content="Show title-safe guides",Margin=new Thickness(0,4,0,8)};
  var guide=new Border{Width=576,Height=324,BorderBrush=Brushes.Gold,BorderThickness=new Thickness(1),IsHitTestVisible=false,Visibility=Visibility.Collapsed};Canvas.SetLeft(guide,32);Canvas.SetTop(guide,18);canvas.Children.Add(guide);
  safe.Checked+=(_,_)=>guide.Visibility=Visibility.Visible;safe.Unchecked+=(_,_)=>guide.Visibility=Visibility.Collapsed;
  var save=new Button{Content="APPLY GRAPHICS TO CHANNEL",Padding=new Thickness(12),Margin=new Thickness(0,12,0,0)};
  var w=new Window{Title="JAPZ V5 | Graphics Studio",Width=780,Height=740,Owner=this,Content=panel};
  save.Click+=(_,_)=>{LogoGeometry.Text=$"{(int)(x*2)},{(int)(y*2)},{(int)size.Value}";LogoOpacity.Text=opacity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);Save_Click(sender,e);w.Close();};
  panel.Children.Add(new TextBlock{Text="LOGO COMPOSITION · 1280 × 720",FontSize=20,Margin=new Thickness(0,0,0,12)});panel.Children.Add(canvas);panel.Children.Add(presets);panel.Children.Add(safe);panel.Children.Add(new TextBlock{Text="Logo width"});panel.Children.Add(size);panel.Children.Add(new TextBlock{Text="Logo opacity"});panel.Children.Add(opacity);panel.Children.Add(save);Draw();w.ShowDialog();
 }
}
