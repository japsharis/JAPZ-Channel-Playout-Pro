using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace JAPZ.Studio;

public partial class MainWindow {
 TextBox SpecialTickerText=null!;
 CheckBox ClockEnabledInput=null!; TextBox ClockFormatInput=null!; TextBox ClockGeometryInput=null!;
 TextBox SponsorPathInput=null!; TextBox SponsorGeometryInput=null!; TextBox SponsorOpacityInput=null!; CheckBox BorderEnabledInput=null!; ComboBox BorderStyleInput=null!;
 // Keep the existing controls and their permission-checked command handlers.
 // This independent operator layout groups secondary commands without changing the engine.
 void OrganizeOperatorWorkspace(){
  if(Channels.Parent is not StackPanel header || LibrarySearch.Parent is not StackPanel library) return;
  var tickerPanel=TickerText.Parent as StackPanel;
  if(tickerPanel!=null){var index=tickerPanel.Children.IndexOf(TickerText);tickerPanel.Children.Insert(index+1,new TextBlock{Text="SPECIAL SCROLL 1",Margin=new Thickness(0,8,0,2)});SpecialTickerText=new TextBox{Height=52,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,ToolTip="Independent upper scrolling text layer"};tickerPanel.Children.Insert(index+2,SpecialTickerText);}
  if(LogoGeometry.Parent is StackPanel graphicsPanel){ClockEnabledInput=new CheckBox{Content="Show channel clock",Foreground=Brushes.White,Margin=new Thickness(0,8,0,4)};ClockFormatInput=new TextBox{ToolTip="Clock format: HH:mm:ss or hh:mm:ss tt"};ClockGeometryInput=new TextBox{ToolTip="Clock X, Y and font size in 1280×720 pixels"};var anchor=graphicsPanel.Children.IndexOf(LogoGeometry);graphicsPanel.Children.Insert(anchor+1,ClockEnabledInput);graphicsPanel.Children.Insert(anchor+2,new TextBlock{Text="Clock format"});graphicsPanel.Children.Insert(anchor+3,ClockFormatInput);graphicsPanel.Children.Insert(anchor+4,new TextBlock{Text="Clock X / Y / size"});graphicsPanel.Children.Insert(anchor+5,ClockGeometryInput);}
  if(LogoGeometry.Parent is StackPanel gfx){SponsorPathInput=new TextBox{ToolTip="Transparent sponsor logo image path"};SponsorGeometryInput=new TextBox{ToolTip="Sponsor logo X / Y / width"};SponsorOpacityInput=new TextBox{ToolTip="Opacity from 0 to 1"};BorderEnabledInput=new CheckBox{Content="Enable video border",Foreground=Brushes.White};BorderStyleInput=new ComboBox{ItemsSource=new[]{"Gold","News Red","Sports Blue","White"},SelectedIndex=0};var at=gfx.Children.IndexOf(LogoGeometry)+6;void Add(string label,UIElement element){gfx.Children.Insert(at++,new TextBlock{Text=label});gfx.Children.Insert(at++,element);}Add("Sponsor logo image path",SponsorPathInput);Add("Sponsor logo X / Y / width",SponsorGeometryInput);Add("Sponsor opacity (0–1)",SponsorOpacityInput);gfx.Children.Insert(at++,BorderEnabledInput);Add("Video border colour",BorderStyleInput);}
  var menu=new Menu{Background=new SolidColorBrush(Color.FromRgb(41,46,54)),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4)};
  MenuItem Group(string title){var group=new MenuItem{Header=title,Foreground=Brushes.White};menu.Items.Add(group);return group;}
  void Move(Button button,MenuItem group,Panel source){
   var command=new MenuItem{Header=button.Content,Foreground=Brushes.Black};
   command.Click+=(_,_)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
   group.Items.Add(command);source.Children.Remove(button);
  }
  var graphics=Group("Graphics");var automation=Group("Automation");var output=Group("Output");var system=Group("System");var remote=Group("Remote");
  foreach(var button in library.Children.OfType<Button>().ToArray()){
   var label=button.Content?.ToString()??"";
   if(label.Contains("IMPORT")||label.Contains("ADD SELECTED"))continue;
   var group=label.Contains("GRAPHICS")||label.Contains("LOWER THIRD")?graphics:
    label.Contains("PLAYLIST")||label.Contains("PROGRAMME")||label.Contains("FAILOVER")||label.Contains("PRIMARY")?automation:
    label.Contains("HARDWARE")||label.Contains("DECKLINK")||label.Contains("ENCODING")||label.Contains("RESOLUTION")||label.Contains("LIVE INPUT")||label.Contains("LIVE NETWORK")||label.Contains("NORMALIZE")?output:system;
   Move(button,group,library);
  }
  foreach(var button in header.Children.OfType<Button>().ToArray()){
   var label=button.Content?.ToString()??"";
   if(label.StartsWith("REMOTE",StringComparison.Ordinal)||label.Contains("REMOTE REQUEST")||label.Contains("REMOTE ACK"))Move(button,remote,header);
   else if(label=="MULTI-CHANNEL")Move(button,system,header);
  }
  // A compact menu fits alongside the selector and clock without hiding media or transport.
  if(header.Parent is Grid top){
   var brand=top.Children.OfType<StackPanel>().FirstOrDefault(p=>p!=header);
   if(brand!=null)brand.Children.Add(menu);else header.Children.Insert(0,menu);
  }else header.Children.Insert(0,menu);

  // Expose timing and media fields separately while retaining the original selected item.
  Playlist.DisplayMemberPath="";
  // A structured row keeps filename and timing readable at narrow widths.
  var row=new FrameworkElementFactory(typeof(StackPanel));row.SetValue(StackPanel.OrientationProperty,Orientation.Vertical);
  var name=new FrameworkElementFactory(typeof(TextBlock));name.SetBinding(TextBlock.TextProperty,new Binding("Name"));name.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);name.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);row.AppendChild(name);
  var timing=new FrameworkElementFactory(typeof(TextBlock));timing.SetBinding(TextBlock.TextProperty,new Binding("Start"){StringFormat="Start estimate: {0:HH:mm:ss}"});timing.SetValue(TextBlock.ForegroundProperty,Brushes.LightGray);row.AppendChild(timing);
  var end=new FrameworkElementFactory(typeof(TextBlock));end.SetBinding(TextBlock.TextProperty,new Binding("EndEstimate"){StringFormat="End estimate: {0:HH:mm:ss}"});end.SetValue(TextBlock.ForegroundProperty,Brushes.LightGray);row.AppendChild(end);
  var duration=new FrameworkElementFactory(typeof(TextBlock));duration.SetBinding(TextBlock.TextProperty,new Binding("Duration"){StringFormat="Duration: {0:hh\\:mm\\:ss}"});duration.SetValue(TextBlock.ForegroundProperty,Brushes.LightGray);row.AppendChild(duration);
  Playlist.ItemTemplate=new DataTemplate{VisualTree=row};
  BuildReferenceDashboard(menu);
 }
}
