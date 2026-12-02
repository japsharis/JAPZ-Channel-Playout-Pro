using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 void GraphicsAssets_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var folder=Path.Combine(directory,"GraphicsAssets");Directory.CreateDirectory(folder);
 var extensions=new[]{".png",".jpg",".jpeg",".gif",".webm",".mov",".mp4"};
 var panel=new DockPanel{Margin=new Thickness(16)};
 var tools=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(tools,Dock.Top);panel.Children.Add(tools);
 var search=new TextBox{Margin=new Thickness(0,8,0,8)};DockPanel.SetDock(search,Dock.Top);panel.Children.Add(search);
 var status=new TextBlock{TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(status,Dock.Bottom);panel.Children.Add(status);
 var list=new ListBox();panel.Children.Add(list);
 void Refresh(){var files=Directory.EnumerateFiles(folder).Where(f=>extensions.Contains(Path.GetExtension(f).ToLowerInvariant())).ToArray();list.ItemsSource=files.Select(Path.GetFileName).Where(n=>n!=null&&n.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).OrderBy(n=>n).ToArray();status.Text=files.Length+" managed assets | "+(files.Sum(f=>new FileInfo(f).Length)/1048576.0).ToString("F1")+" MB";}
 void Add(string title,Action action){var b=new Button{Content=title,Margin=new Thickness(0,0,6,0)};tools.Children.Add(b);b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(ex.Message);}};}
 Add("IMPORT",()=>{var d=new OpenFileDialog{Multiselect=true,Filter="Graphics media|*.png;*.jpg;*.jpeg;*.gif;*.webm;*.mov;*.mp4"};if(d.ShowDialog()!=true)return;foreach(var f in d.FileNames){if(!extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))continue;var target=Path.Combine(folder,Path.GetFileName(f));if(File.Exists(target))target=Path.Combine(folder,Guid.NewGuid().ToString("N")+"-"+Path.GetFileName(f));File.Copy(f,target,false);}Refresh();});
 Add("USE AS LOGO",()=>{if(list.SelectedItem is not string name)return;var path=Path.Combine(folder,name);if(!File.Exists(path))throw new Exception("Asset missing.");c.Logo=LogoPath.Text=path;SaveData();Log(c.Name+" assigned managed logo "+name);status.Text="Logo saved for next encoder launch.";});
 Add("DISABLE LOGO",()=>{c.Logo=LogoPath.Text="";SaveData();Log(c.Name+" logo disabled");status.Text="Logo disabled for next encoder launch.";});
 Add("OPEN FOLDER",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true}));
 search.TextChanged+=(_,_)=>Refresh();Refresh();
 new Window{Owner=this,Title="JAPZ | Graphics asset library",Width=760,Height=480,Content=panel}.ShowDialog();
 }
}
