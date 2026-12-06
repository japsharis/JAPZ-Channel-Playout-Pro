using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace JAPZ.Studio;
public class SponsorEntry {
 public string File {get;set;}="";
 public bool Enabled {get;set;}=true;
 public int Seconds {get;set;}=15;
 public override string ToString()=> $"{(Enabled?"ON":"OFF")} | {Seconds}s | {Path.GetFileName(File)}";
}
public partial class MainWindow {
 static string? PickImage(){var d=new OpenFileDialog{Filter="Image files|*.png;*.jpg;*.jpeg;*.bmp"};return d.ShowDialog()==true?d.FileName:null;}
 static Button GraphicsButton(string title,Action action){var b=new Button{Content=title,Margin=new Thickness(3),Padding=new Thickness(8)};b.Click+=(_,_)=>action();return b;}
 static void ShowImage(Image img,string file){try{var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.UriSource=new Uri(file,UriKind.Absolute);b.EndInit();img.Source=b;}catch{img.Source=null;}}
 void ApplyGraphicChanges(object sender,RoutedEventArgs e){
 if(selected==null)return;
 if(running.TryGetValue(selected,out var live))live.GraphicsEpoch=DateTime.UtcNow;
 if(running.TryGetValue(selected,out var run)&&run.BatchTimeline.Count>0){ApplyFields();SaveData();MessageBox.Show("Saved. Changes will appear at the next encoder launch; the continuous batch is not interrupted.");return;}
 Save_Click(sender,e);
 }
 void SponsorManager_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var items=c.Sponsors.Select(x=>new SponsorEntry{File=x.File,Seconds=x.Seconds,Enabled=x.Enabled}).ToList();
 if(items.Count==0&&File.Exists(c.SponsorLogo))items.Add(new SponsorEntry{File=c.SponsorLogo});
 var panel=new StackPanel{Margin=new Thickness(14)};
 var list=new ListBox{Height=105};panel.Children.Add(list);
 var screen=new Canvas{Width=640,Height=360,Background=Brushes.Black,ClipToBounds=true};panel.Children.Add(screen);
 var image=new Image{Stretch=Stretch.Uniform};screen.Children.Add(image);
 var g=Ints(SponsorGeometryInput.Text,new[]{20,620,150},0,1280);double x=g[0]/2.0,y=g[1]/2.0;
 var width=new Slider{Minimum=20,Maximum=600,Value=Math.Clamp(g[2],20,600)};
 var opacity=new Slider{Minimum=0,Maximum=1,Value=Number(SponsorOpacityInput.Text,1,0,1)};
 var enabled=new CheckBox{Content="Enable selected sponsor"};var seconds=new TextBox{Text="15"};
 bool dragging=false;Point offset=new();
 void Draw(){image.Width=width.Value/2;image.Height=image.Width;image.Opacity=opacity.Value;x=Math.Clamp(x,0,640-image.Width);y=Math.Clamp(y,0,360-image.Height);Canvas.SetLeft(image,x);Canvas.SetTop(image,y);}
 image.MouseLeftButtonDown+=(_,a)=>{dragging=true;offset=a.GetPosition(image);image.CaptureMouse();a.Handled=true;};
 image.MouseMove+=(_,a)=>{if(dragging){var pt=a.GetPosition(screen);x=pt.X-offset.X;y=pt.Y-offset.Y;Draw();}};
 image.MouseLeftButtonUp+=(_,_)=>{dragging=false;image.ReleaseMouseCapture();};image.LostMouseCapture+=(_,_)=>dragging=false;
 width.ValueChanged+=(_,_)=>Draw();opacity.ValueChanged+=(_,_)=>Draw();
 void Refresh(int index){list.ItemsSource=null;list.ItemsSource=items;list.SelectedIndex=items.Count==0?-1:Math.Clamp(index,0,items.Count-1);}
 list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is SponsorEntry entry){ShowImage(image,entry.File);enabled.IsChecked=entry.Enabled;seconds.Text=entry.Seconds.ToString();}else image.Source=null;Draw();};
 var commands=new WrapPanel();panel.Children.Add(commands);
 commands.Children.Add(GraphicsButton("Add sponsor",()=>{var f=PickImage();if(f!=null){items.Add(new SponsorEntry{File=f});Refresh(items.Count-1);}}));
 commands.Children.Add(GraphicsButton("Remove",()=>{if(list.SelectedIndex>=0){var i=list.SelectedIndex;items.RemoveAt(i);Refresh(i);}}));
 commands.Children.Add(GraphicsButton("Up",()=>{var i=list.SelectedIndex;if(i>0){(items[i],items[i-1])=(items[i-1],items[i]);Refresh(i-1);}}));
 commands.Children.Add(GraphicsButton("Down",()=>{var i=list.SelectedIndex;if(i>=0&&i<items.Count-1){(items[i],items[i+1])=(items[i+1],items[i]);Refresh(i+1);}}));
 panel.Children.Add(enabled);panel.Children.Add(new TextBlock{Text="Display seconds per selected sponsor"});panel.Children.Add(seconds);
 panel.Children.Add(GraphicsButton("Update selected sponsor",()=>{if(list.SelectedItem is not SponsorEntry entry)return;if(!int.TryParse(seconds.Text,out var n)||n<1||n>3600){MessageBox.Show("Enter seconds from 1 to 3600.");return;}entry.Seconds=n;entry.Enabled=enabled.IsChecked==true;Refresh(list.SelectedIndex);}));
 panel.Children.Add(new TextBlock{Text="Shared sponsor size"});panel.Children.Add(width);panel.Children.Add(new TextBlock{Text="Transparency / opacity"});panel.Children.Add(opacity);
 var w=new Window{Owner=this,Title="JAPZ | Sponsor logo rotation",Width=730,Height=820,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
 panel.Children.Add(GraphicsButton("Save sponsor list",()=>{if(!CanConfigure())return;c.Sponsors=items;SponsorPathInput.Text="";SponsorGeometryInput.Text=$"{(int)(x*2)},{(int)(y*2)},{(int)width.Value}";SponsorOpacityInput.Text=opacity.Value.ToString(CultureInfo.InvariantCulture);ApplyGraphicChanges(sender,e);w.Close();}));
 Refresh(0);w.ShowDialog();
 }
 void WatermarkManager_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var panel=new StackPanel{Margin=new Thickness(18)};
 var type=new ComboBox{ItemsSource=new[]{"Off","Text","Image"},SelectedItem=c.WatermarkMode};
 var value=new TextBox{Text=c.WatermarkValue};var browse=GraphicsButton("Choose watermark image",()=>{var f=PickImage();if(f!=null){value.Text=f;type.SelectedIndex=2;}});
 var geometry=new TextBox{Text=c.WatermarkGeometry};var opacity=new Slider{Minimum=0,Maximum=1,Value=Math.Clamp(c.WatermarkOpacity,0,1)};
 var preview=new Canvas{Width=640,Height=360,Background=Brushes.Black,ClipToBounds=true};
 var mark=new Border{BorderBrush=Brushes.Gold,BorderThickness=new Thickness(1)};preview.Children.Add(mark);
 var label=new TextBlock{Foreground=Brushes.White};var image=new Image{Stretch=Stretch.Uniform};double x=0,y=0;bool drag=false;Point delta=new();
 void Draw(){var g=Ints(geometry.Text,new[]{480,300,180},0,1280);x=Math.Clamp(g[0]/2.0,0,630);y=Math.Clamp(g[1]/2.0,0,350);mark.Width=Math.Max(10,g[2]/2.0);mark.Height=double.NaN;mark.MinHeight=18;
 if(type.SelectedIndex==2){ShowImage(image,value.Text);mark.Child=image;}else{label.Text=value.Text;label.FontSize=Math.Clamp(g[2]/2.0,8,100);mark.Child=label;mark.Width=double.NaN;}mark.Opacity=opacity.Value;Canvas.SetLeft(mark,x);Canvas.SetTop(mark,y);mark.Visibility=type.SelectedIndex==0?Visibility.Collapsed:Visibility.Visible;}
 mark.MouseLeftButtonDown+=(_,a)=>{delta=a.GetPosition(mark);drag=true;mark.CaptureMouse();a.Handled=true;};mark.MouseMove+=(_,a)=>{if(!drag)return;var pt=a.GetPosition(preview);var g=Ints(geometry.Text,new[]{480,300,180},0,1280);geometry.Text=$"{(int)Math.Clamp((pt.X-delta.X)*2,0,1260)},{(int)Math.Clamp((pt.Y-delta.Y)*2,0,700)},{g[2]}";};mark.MouseLeftButtonUp+=(_,_)=>{drag=false;mark.ReleaseMouseCapture();};mark.LostMouseCapture+=(_,_)=>drag=false;
 type.SelectionChanged+=(_,_)=>Draw();value.TextChanged+=(_,_)=>Draw();geometry.TextChanged+=(_,_)=>Draw();opacity.ValueChanged+=(_,_)=>Draw();
 panel.Children.Add(type);panel.Children.Add(value);panel.Children.Add(browse);panel.Children.Add(preview);panel.Children.Add(new TextBlock{Text="X / Y / image width or text font size (1280 × 720)"});panel.Children.Add(geometry);panel.Children.Add(new TextBlock{Text="Opacity"});panel.Children.Add(opacity);
 var w=new Window{Owner=this,Title="JAPZ | Watermark",Width=730,Height=680,Content=new ScrollViewer{Content=panel},WindowStartupLocation=WindowStartupLocation.CenterOwner};
 panel.Children.Add(GraphicsButton("Save watermark",()=>{if(!CanConfigure())return;var mode=type.SelectedItem as string??"Off";if(mode=="Image"&&!File.Exists(value.Text)){MessageBox.Show("Select an existing image.");return;}c.WatermarkMode=mode;c.WatermarkValue=value.Text;c.WatermarkGeometry=geometry.Text;c.WatermarkOpacity=opacity.Value;ApplyGraphicChanges(sender,e);w.Close();}));Draw();w.ShowDialog();
 }
 void WarningSmoke_Click(object sender,RoutedEventArgs e)=>ToggleWarningDirect(true,sender,e);
 void WarningDrink_Click(object sender,RoutedEventArgs e)=>ToggleWarningDirect(false,sender,e);
 void ToggleWarningDirect(bool smoke,object sender,RoutedEventArgs e){
  if(selected==null||!CanConfigure())return;var c=selected;
  if(!File.Exists(smoke?c.SmokeWarningFile:c.DrinkWarningFile)){ToggleWarning(smoke,sender,e);return;}
  if(smoke)c.SmokeWarning=!c.SmokeWarning;else c.DrinkWarning=!c.DrinkWarning;
  ApplyGraphicChanges(sender,e);
 }
 void ToggleWarning(bool smoke,object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var panel=new StackPanel{Margin=new Thickness(15)};var current=smoke?c.SmokeWarningFile:c.DrinkWarningFile;
 var path=new TextBox{Text=current};panel.Children.Add(new TextBlock{Text=smoke?"Don't Smoke warning logo":"Don't Drink warning logo"});panel.Children.Add(path);
 panel.Children.Add(GraphicsButton("Choose warning logo",()=>{var f=PickImage();if(f!=null)path.Text=f;}));
 var w=new Window{Owner=this,Title="JAPZ | Warning overlay",Width=470,SizeToContent=SizeToContent.Height,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 void Set(bool on){if(!CanConfigure())return;if(on&&!File.Exists(path.Text)){MessageBox.Show("Select a warning image.");return;}if(smoke){c.SmokeWarning=on;c.SmokeWarningFile=path.Text;}else{c.DrinkWarning=on;c.DrinkWarningFile=path.Text;}ApplyGraphicChanges(sender,e);w.Close();}
 panel.Children.Add(GraphicsButton("SHOW ON AIR",()=>Set(true)));panel.Children.Add(GraphicsButton("HIDE FROM AIR",()=>Set(false)));w.ShowDialog();
 }
 void DefaultPlaylist_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;var files=c.DefaultFiles.ToList();var panel=new DockPanel{Margin=new Thickness(16)};
 var actions=new StackPanel();DockPanel.SetDock(actions,Dock.Bottom);panel.Children.Add(actions);var enabled=new CheckBox{Content="Automatically use default playlist after current playlist finishes",IsChecked=c.DefaultPlaylistEnabled};actions.Children.Add(enabled);
 var list=new ListBox();panel.Children.Add(list);
 void Refresh(int i){list.ItemsSource=null;list.ItemsSource=files;list.SelectedIndex=files.Count==0?-1:Math.Clamp(i,0,files.Count-1);}
 actions.Children.Add(GraphicsButton("Add videos",()=>{var d=new OpenFileDialog{Multiselect=true,Filter="Video files|*.mp4;*.mkv;*.mov;*.avi;*.ts;*.mxf;*.webm"};if(d.ShowDialog()==true){files.AddRange(d.FileNames);Refresh(files.Count-1);}}));
 actions.Children.Add(GraphicsButton("Remove selected",()=>{if(list.SelectedIndex>=0){var i=list.SelectedIndex;files.RemoveAt(i);Refresh(i);}}));
 actions.Children.Add(GraphicsButton("Move up",()=>{var i=list.SelectedIndex;if(i>0){(files[i],files[i-1])=(files[i-1],files[i]);Refresh(i-1);}}));
 actions.Children.Add(GraphicsButton("Move down",()=>{var i=list.SelectedIndex;if(i>=0&&i<files.Count-1){(files[i],files[i+1])=(files[i+1],files[i]);Refresh(i+1);}}));
 var w=new Window{Owner=this,Title="JAPZ | Default playlist",Width=780,Height=540,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 actions.Children.Add(GraphicsButton("Save default playlist",()=>{if(!CanConfigure())return;c.DefaultFiles=files;c.DefaultPlaylistEnabled=enabled.IsChecked==true;SaveData();w.Close();}));Refresh(0);w.ShowDialog();
 }
}
