using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
namespace JAPZ.Studio;
public partial class MainWindow {
 void BuildReferenceDashboard(Menu menu){
  if(Content is not Grid original)return;
  var middle=original.Children.OfType<Grid>().FirstOrDefault(g=>Grid.GetRow(g)==1);
  var settingsHost=middle?.Children.OfType<Border>().FirstOrDefault(b=>Grid.GetColumn(b)==2);
  if(settingsHost?.Child is not TabControl settings)return;
  var dark=new SolidColorBrush(Color.FromRgb(20,21,23));var surface=new SolidColorBrush(Color.FromRgb(31,32,34));var line=new SolidColorBrush(Color.FromRgb(91,94,98));
  void Detach(FrameworkElement x){if(x.Parent is Panel p)p.Children.Remove(x);else if(x.Parent is Decorator d)d.Child=null;else if(x.Parent is ContentControl c)c.Content=null;}
  TextBlock Label(string text,double size=12)=>new TextBlock{Text=text,Foreground=Brushes.White,FontSize=size,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,2,4,2)};
  Button Cmd(string title,RoutedEventHandler handler){var b=new Button{Content=title,Background=surface,Foreground=Brushes.White,BorderBrush=line,Margin=new Thickness(1),Padding=new Thickness(5,4,5,4),FontWeight=FontWeights.SemiBold};b.Click+=handler;return b;}
  Border Frame(UIElement child)=>new Border{Child=child,Background=dark,BorderBrush=line,BorderThickness=new Thickness(1),Margin=new Thickness(2),Padding=new Thickness(3)};
  void Put(Grid g,UIElement e,int row,int col){Grid.SetRow(e,row);Grid.SetColumn(e,col);g.Children.Add(e);}
  void Move(Panel p,FrameworkElement x){Detach(x);p.Children.Add(x);}
  var root=new Grid{Background=dark};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(46,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(54,GridUnitType.Star)});
  var top=new DockPanel{Background=surface,LastChildFill=true};var brand=Label("JAPZ CHANNEL PLAYOUT PRO / V6",16);DockPanel.SetDock(brand,Dock.Left);top.Children.Add(brand);var ch=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(ch,Dock.Right);top.Children.Add(ch);ch.Children.Add(Label("CHANNEL"));Move(ch,Channels);Channels.Width=170;Move(ch,Clock);Clock.Foreground=Brushes.White;Clock.FontSize=15;ch.Children.Add(Cmd("+",NewChannel_Click));Detach(menu);top.Children.Add(menu);Put(root,top,0,0);
  var upper=new Grid();upper.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(31,GridUnitType.Star)});upper.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(35,GridUnitType.Star)});upper.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(34,GridUnitType.Star)});Put(root,upper,1,0);
  var status=new DockPanel{LastChildFill=true};var st=new StackPanel();DockPanel.SetDock(st,Dock.Top);status.Children.Add(st);
  var statusRow=new StackPanel{Orientation=Orientation.Horizontal};st.Children.Add(statusRow);statusRow.Children.Add(Label("PLAYOUT STATUS",14));Move(statusRow,FooterStatus);FooterStatus.Foreground=Brushes.LightGreen;
  st.Children.Add(Label("Current programme"));Move(st,NowPlaying);NowPlaying.Foreground=Brushes.White;NowPlaying.TextWrapping=TextWrapping.Wrap;
  st.Children.Add(Label("Programme timing"));Move(st,Elapsed);Elapsed.Foreground=Brushes.White;Elapsed.FontSize=15;
  st.Children.Add(Label("Next programme schedule",14));Detach(Events);Events.Background=surface;Events.Foreground=Brushes.White;status.Children.Add(Events);Put(upper,Frame(status),0,0);
  var player=new Grid();player.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});player.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  var screen=new Grid{Background=Brushes.Black};screen.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(17)});screen.ColumnDefinitions.Add(new ColumnDefinition());screen.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(17)});
  Detach(LeftMeter);Detach(RightMeter);foreach(var meter in new[]{LeftMeter,RightMeter}){meter.Orientation=Orientation.Vertical;meter.Width=13;meter.Height=double.NaN;meter.Margin=new Thickness(1);meter.Foreground=Brushes.LimeGreen;meter.Background=surface;}
  Put(screen,LeftMeter,0,0);Put(screen,RightMeter,0,2);Detach(ProgramFrame);Detach(Preview);Put(screen,ProgramFrame,0,1);Put(screen,Preview,0,1);Preview.Visibility=Visibility.Collapsed;Put(player,screen,0,0);
  var transport=new StackPanel();var mode=new WrapPanel();var previewToggle=new CheckBox{Content="Preview",Foreground=Brushes.White,Margin=new Thickness(4),VerticalAlignment=VerticalAlignment.Center};mode.Children.Add(previewToggle);previewToggle.Checked+=(_,_)=>{Preview.Visibility=Visibility.Visible;ProgramFrame.Visibility=Visibility.Collapsed;};previewToggle.Unchecked+=(_,_)=>{Preview.Visibility=Visibility.Collapsed;ProgramFrame.Visibility=Visibility.Visible;};mode.Children.Add(Cmd("PREVIEW",(o,e)=>{previewToggle.IsChecked=true;Preview_Click(o,e);}));mode.Children.Add(Cmd("FULL SCREEN",ProgramFull_Click));Move(mode,LoopPlaylist);transport.Children.Add(mode);Move(transport,PreviewSeek);
  var controls=new WrapPanel();controls.Children.Add(Cmd("PLAY / ON AIR",Start_Click));controls.Children.Add(Cmd("STOP",Stop_Click));controls.Children.Add(Cmd("NEXT",Next_Click));controls.Children.Add(Cmd("PREVIEW PAUSE",Pause_Click));controls.Children.Add(Cmd("PREVIEW RESUME",Resume_Click));controls.Children.Add(Cmd("PREVIEW STOP",PreviewStop_Click));controls.Children.Add(Cmd("EMERGENCY",Emergency_Click));transport.Children.Add(controls);Put(player,transport,1,0);Put(upper,Frame(player),0,1);
  var bottom=new TabControl{Background=surface,Margin=new Thickness(2)};Put(root,bottom,2,0);
  var instant=new TabItem{Header="Instant Play List"};var current=new TabItem{Header="Current Play List"};var flash=new TabItem{Header="Flash News"};var lshape=new TabItem{Header="L Shape Ads"};var config=new TabItem{Header="Settings / Output"};bottom.Items.Add(instant);bottom.Items.Add(current);bottom.Items.Add(flash);bottom.Items.Add(lshape);
  Detach(settings);config.Content=settings;
  Window? settingsWindow=null;
  void OpenSettings(int tab){
   settings.SelectedIndex=tab;
   if(settingsWindow!=null)return;
   config.Content=null;
   var w=new Window{Owner=this,Title="JAPZ | Settings",Width=840,Height=720,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=settings};
   settingsWindow=w;
   try{w.ShowDialog();}finally{w.Content=null;settingsWindow=null;config.Content=settings;}
  }
  var overview=new TabItem{Header="All Settings"};
  var settingsList=new StackPanel{Margin=new Thickness(12),Background=dark};
  overview.Content=new ScrollViewer{Content=settingsList,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  settings.Items.Add(overview);
  void ShowDashboardSettings(){OpenSettings(settings.Items.IndexOf(overview));}
  var settingsButton=Cmd("⚙ SETTINGS",(_,_)=>ShowDashboardSettings());settingsButton.Background=new SolidColorBrush(Color.FromRgb(138,102,35));ch.Children.Add(settingsButton);
  void Section(string title,params (string Name,RoutedEventHandler Action)[] entries){
    settingsList.Children.Add(Label(title,15));var buttons=new WrapPanel();settingsList.Children.Add(buttons);
    foreach(var entry in entries)buttons.Children.Add(Cmd(entry.Name,entry.Action));
  }
  Section("OUTPUT & DISPLAY",("Select output type",SelectDashboardOutput),("HDMI display",(_,_)=>{if(EnsureStoppedForOutput())SelectHdmiDisplay_Click(this,new RoutedEventArgs());}),("Resolution: HD / FHD / 4K",ConfigureResolution_Click),("Encoder / bitrate / FPS",ConfigureEncoding_Click),("Full channel settings",(_,_)=>OpenSettings(0)),("Test encoder",TestEncoder_Click),("DeckLink / SDI diagnostics",DeckLinkCompatibility_Click));
  Section("GRAPHICS & AUDIO",("Audio / volume / mute",(_,_)=>OpenSettings(0)),("Graphics configuration",(_,_)=>OpenSettings(1)),("Graphics studio",EnterpriseGraphics_Click),("L-shape editor",VisualLShape_Click),("Lower third",ConfigureLowerThird_Click));
  Section("SCHEDULING & RECOVERY",("Scheduler settings",(_,_)=>OpenSettings(2)),("Programme scheduler",EnterpriseScheduler_Click),("Folder schedule",FolderScheduler_Click),("Failover configuration",ConfigureFailoverDelay_Click),("Primary retry",ConfigurePrimaryRetry_Click),("Continuous playlist",ToggleContinuousPlaylist_Click),("Media normalization",NormalizeMedia_Click));
  Section("SYSTEM & MONITORING",("Monitoring settings",(_,_)=>OpenSettings(3)),("Channel monitoring",EnterpriseMonitor_Click),("User management",ManageAccounts_Click),("Backup configuration",BackupConfig_Click),("Restore configuration",RestoreConfig_Click),("Activity log",Logs_Click));
  settingsList.Children.Add(Cmd("CLOSE SETTINGS",(_,_)=>settingsWindow?.Close()));
  var right=new DockPanel{LastChildFill=true};var logo=Label("JAPZ / BROADCASTING SOFTWARE",20);logo.Foreground=Brushes.Gold;DockPanel.SetDock(logo,Dock.Top);right.Children.Add(logo);
  var footer=new WrapPanel();DockPanel.SetDock(footer,Dock.Bottom);right.Children.Add(footer);footer.Children.Add(Cmd("⚙ SETTINGS",(_,_)=>ShowDashboardSettings()));footer.Children.Add(Cmd("LIVE",TakeLiveInput_Click));footer.Children.Add(Cmd("SCHEDULER",FolderScheduler_Click));footer.Children.Add(Cmd("DEFAULT PLAYLIST",DefaultPlaylist_Click));footer.Children.Add(Cmd("MULTI-CHANNEL",EnterpriseMonitor_Click));
  var gfx=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};right.Children.Add(gfx);
  void Graphic(string title,RoutedEventHandler action)=>gfx.Children.Add(Cmd(title,action));
  void NotReady(string title){var b=Cmd(title,(_,_)=>{});b.IsEnabled=false;b.ToolTip="Not implemented as an independent broadcast layer";ToolTipService.SetShowOnDisabled(b,true);gfx.Children.Add(b);}
  Graphic("Channel Logo",EnterpriseGraphics_Click);Graphic("Sponsor Logo",SponsorManager_Click);Graphic("Watermark",WatermarkManager_Click);
  Graphic("Bottom Scrolling",ScrollingAds_Click);Graphic("L Shape Ads",LShapeManager_Click);Graphic("Digital Clock",(_,_)=>OpenSettings(1));
  Graphic("Track Title",ConfigureLowerThird_Click);Graphic("Video Border",(_,_)=>OpenSettings(1));Graphic("Don't Smoke",WarningSmoke_Click);Graphic("Don't Drink",WarningDrink_Click);
  Graphic("Default Playlist",DefaultPlaylist_Click);NotReady("Score Board");
  Put(upper,Frame(right),0,2);
  var work=new Grid();work.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(30,GridUnitType.Star)});work.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(70,GridUnitType.Star)});instant.Content=work;
  var media=new DockPanel{LastChildFill=true};var libraryHeader=new StackPanel();DockPanel.SetDock(libraryHeader,Dock.Top);media.Children.Add(libraryHeader);libraryHeader.Children.Add(Label("MEDIA FILES",14));var imports=new WrapPanel();imports.Children.Add(Cmd("IMPORT FILES",Import_Click));imports.Children.Add(Cmd("IMPORT FOLDER",Folder_Click));imports.Children.Add(Cmd("ADD TRACK",AddLibrary_Click));libraryHeader.Children.Add(imports);Move(libraryHeader,LibrarySearch);Detach(Library);Library.Height=double.NaN;Library.Background=surface;Library.Foreground=Brushes.White;media.Children.Add(Library);Put(work,Frame(media),0,0);
  var queue=new DockPanel{LastChildFill=true};var actions=new StackPanel();DockPanel.SetDock(actions,Dock.Right);queue.Children.Add(actions);actions.Children.Add(Cmd("ADD",AddLibrary_Click));actions.Children.Add(Cmd("REMOVE",Remove_Click));actions.Children.Add(Cmd("UP",Up_Click));actions.Children.Add(Cmd("DOWN",Down_Click));actions.Children.Add(Cmd("PREVIEW",(o,e)=>{previewToggle.IsChecked=true;Preview_Click(o,e);}));actions.Children.Add(Cmd("NEXT",Next_Click));actions.Children.Add(Cmd("LOOP",(_,_)=>LoopPlaylist.IsChecked=LoopPlaylist.IsChecked!=true));
  var listHost=new DockPanel{LastChildFill=true};queue.Children.Add(listHost);
  var head=new Grid();var widths=new[]{3.0,1.0,1.1,1.4,1.4,3.0};foreach(var w in widths)head.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});var labels=new[]{"File Name","Type","Duration","Start Time","End Time","File Path"};for(int i=0;i<labels.Length;i++)Put(head,Label(labels[i]),0,i);DockPanel.SetDock(head,Dock.Top);listHost.Children.Add(head);
  Detach(Playlist);Playlist.Background=surface;Playlist.Foreground=Brushes.White;Playlist.HorizontalContentAlignment=HorizontalAlignment.Stretch;listHost.Children.Add(Playlist);
  var template=new FrameworkElementFactory(typeof(Grid));var cols=new FrameworkElementFactory(typeof(StackPanel));cols.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
  void Cell(string binding,string format,double width,string? literal=null){var f=new FrameworkElementFactory(typeof(TextBlock));f.SetValue(TextBlock.WidthProperty,width);f.SetValue(TextBlock.MarginProperty,new Thickness(3,2,3,2));f.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);if(literal!=null)f.SetValue(TextBlock.TextProperty,literal);else f.SetBinding(TextBlock.TextProperty,new Binding(binding){StringFormat=format});cols.AppendChild(f);}
  Cell("Name","{0}",205);Cell("","",60,"Track");Cell("Duration",@"{0:hh\:mm\:ss}",85);Cell("Start","{0:HH:mm:ss}",90);Cell("EndEstimate","{0:HH:mm:ss}",90);Cell("Path","{0}",250);template.AppendChild(cols);Playlist.ItemTemplate=new DataTemplate{VisualTree=template};Put(work,Frame(queue),0,1);
  // Both playlist tabs display the same selected channel, not separate queues.
  current.Content=new StackPanel{Children={Label("Current channel playlist is shared with Instant Play List."),Cmd("OPEN CURRENT QUEUE",(_,_)=>bottom.SelectedItem=instant),Cmd("PROGRAMME OUTCOMES",ProgrammeOutcomes_Click)}};
  flash.Content=new StackPanel{Children={Label("FLASH NEWS / SCROLLING TEXT"),Cmd("SCROLLING ADS MANAGER",ScrollingAds_Click),Cmd("UPDATE LIVE TICKER",LiveTicker_Click),Cmd("LIVE LOWER THIRD",LiveLowerThird_Click)}};
  lshape.Content=new StackPanel{Children={Label("L SHAPE ADS"),Cmd("VISUAL L-SHAPE EDITOR",VisualLShape_Click),Cmd("SCHEDULE ADS",LShapeManager_Click)}};
  Content=root;
 }
 bool EnsureStoppedForOutput(){
  if(!CanConfigure()||selected==null)return false;
  if(running.ContainsKey(selected)){MessageBox.Show("Stop this channel before changing its output destination.");return false;}
  return true;
 }
 void SelectDashboardOutput(object sender,RoutedEventArgs e){
  if(!EnsureStoppedForOutput())return;
  var channel=selected!;
  var p=new StackPanel{Margin=new Thickness(18)};
  p.Children.Add(new TextBlock{Text="Output type for "+channel.Name,FontWeight=FontWeights.Bold});
  var type=new ComboBox{ItemsSource=new[]{"HDMI","RTMP / RTMPS","SRT","HLS file","UDP"},Margin=new Thickness(0,8,0,8)};
  var url=new TextBox{Text=OutputUrl.Text,Margin=new Thickness(0,4,0,8)};
  var tip=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)};
  p.Children.Add(type);p.Children.Add(tip);p.Children.Add(url);
  var save=new Button{Content="APPLY OUTPUT"};p.Children.Add(save);
  var w=new Window{Owner=this,Title="JAPZ | Output selection",Width=590,SizeToContent=SizeToContent.Height,Content=p,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  type.SelectionChanged+=(_,_)=>{
   var t=type.SelectedIndex;url.IsEnabled=t!=0;
   tip.Text=t switch{0=>"Select the Windows display on the next screen.",1=>"Enter an rtmp:// or rtmps:// streaming endpoint.",2=>"Enter an srt:// destination.",3=>"Enter an absolute local path ending in .m3u8.",_=>"Enter a udp:// unicast or multicast destination."};
   save.Content=t==0?"SELECT HDMI DISPLAY":"APPLY OUTPUT";
  };
  var previous=OutputUrl.Text.Trim();
  type.SelectedIndex=previous.StartsWith("hdmi://",StringComparison.OrdinalIgnoreCase)?0:previous.StartsWith("rtmp",StringComparison.OrdinalIgnoreCase)?1:previous.StartsWith("srt://",StringComparison.OrdinalIgnoreCase)?2:previous.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase)?3:4;
  save.Click+=(_,_)=>{
   if(!ReferenceEquals(channel,selected)||!EnsureStoppedForOutput())return;
   if(type.SelectedIndex==0){w.Close();SelectHdmiDisplay_Click(sender,e);return;}
   var value=url.Text.Trim();bool valid=type.SelectedIndex switch{
    1=>(value.StartsWith("rtmp://",StringComparison.Ordinal)||value.StartsWith("rtmps://",StringComparison.Ordinal))&&Uri.TryCreate(value,UriKind.Absolute,out _),
    2=>value.StartsWith("srt://",StringComparison.Ordinal)&&Uri.TryCreate(value,UriKind.Absolute,out _),
    3=>System.IO.Path.IsPathFullyQualified(value)&&value.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase),
    4=>value.StartsWith("udp://",StringComparison.Ordinal)&&Uri.TryCreate(value,UriKind.Absolute,out _),
    _=>false};
   if(!valid){MessageBox.Show("Enter a valid destination for the selected output type.");return;}
   OutputUrl.Text=value;Save_Click(sender,e);w.Close();
  };
  w.ShowDialog();
 }
}
