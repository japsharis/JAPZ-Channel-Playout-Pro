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
  var save=new Button{Content="APPLY GRAPHICS TO CHANNEL",Padding=new Thickness(12),Margin=new Thickness(0,12,0,0)};
  var w=new Window{Title="JAPZ V5 | Graphics Studio",Width=780,Height=650,Owner=this,Content=panel};
  save.Click+=(_,_)=>{LogoGeometry.Text=$"{(int)(x*2)},{(int)(y*2)},{(int)size.Value}";LogoOpacity.Text=opacity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);Save_Click(sender,e);w.Close();};
  panel.Children.Add(new TextBlock{Text="LOGO COMPOSITION · 1280 × 720",FontSize=20,Margin=new Thickness(0,0,0,12)});panel.Children.Add(canvas);panel.Children.Add(new TextBlock{Text="Logo width"});panel.Children.Add(size);panel.Children.Add(new TextBlock{Text="Logo opacity"});panel.Children.Add(opacity);panel.Children.Add(save);Draw();w.ShowDialog();
 }
}
