using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 void BrowseArchive_Click(object sender,RoutedEventArgs e){
  var folder=Path.Combine(directory,"Archive");Directory.CreateDirectory(folder);
  var panel=new DockPanel{Margin=new Thickness(16)};
  var toolbar=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(toolbar,Dock.Top);panel.Children.Add(toolbar);
  var list=new ListBox{MinWidth=600,MinHeight=300,DisplayMemberPath="Name"};
  var storage=new TextBlock{Margin=new Thickness(4,8,4,8),TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(storage,Dock.Top);panel.Children.Add(storage);
  var search=new TextBox{MinWidth=150,Margin=new Thickness(4)};toolbar.Children.Add(search);
  void Refresh(){try{var files=new DirectoryInfo(folder).GetFiles("*.ts").OrderByDescending(f=>f.LastWriteTimeUtc).ToArray();list.ItemsSource=files.Where(f=>f.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();var drive=new DriveInfo(Path.GetPathRoot(folder)!);var free=drive.AvailableFreeSpace;storage.Text=$"Recordings: {files.Length} | Archive: {files.Sum(f=>(double)f.Length)/1073741824:F2} GiB | Free disk: {free/1073741824.0:F2} GiB"+(free<10L*1073741824?" | WARNING: LOW DISK SPACE":"");}catch(Exception ex){storage.Text=ex.Message;}}
  search.TextChanged+=(_,_)=>Refresh();
  var refresh=new Button{Content="REFRESH",Margin=new Thickness(4)};toolbar.Children.Add(refresh);refresh.Click+=(_,_)=>Refresh();
  var preview=new Button{Content="PREVIEW RECORDING",Margin=new Thickness(4)};toolbar.Children.Add(preview);
  var open=new Button{Content="OPEN ARCHIVE FOLDER",Margin=new Thickness(4)};toolbar.Children.Add(open);
  var w=new Window{Title="JAPZ V5 | Broadcast Archive",Owner=this,Width=760,Height=460,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  preview.Click+=(_,_)=>{if(list.SelectedItem is not FileInfo f)return;try{Preview.Stop();Preview.Source=new Uri(f.FullName);Preview.Play();w.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};
  open.Click+=(_,_)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message);}};
  panel.Children.Add(list);Refresh();w.ShowDialog();
 }
}
